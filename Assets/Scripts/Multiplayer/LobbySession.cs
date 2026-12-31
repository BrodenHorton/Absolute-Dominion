using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The lobby this player is in and the network connection that goes with it. Lives on the network
/// manager, so it stays alive from the Lobby scene into the board scene.
/// </summary>
[AutoStaticsCleanup]
[RequireComponent(typeof(NetworkManager))]
public partial class LobbySession : MonoBehaviour
{
    public const int MaxPlayers = 2;
    private const string LobbyScene = "Lobby";
    private const string BoardScene = "TwoPlayerBoard";
    private const string NameProperty = "name";

    private NetworkManager networkManager;
    private ISession session;
    // Remembered from when the lobby was entered: the service promotes the guest when the host leaves,
    // but only the original host runs the network.
    private bool isHost;
    private bool isGameStarted;

    public static LobbySession Instance { get; private set; }

    /// <summary>Raised when anything the lobby screen shows may have changed.</summary>
    public event Action Changed;

    public bool IsInLobby => session != null;
    public bool IsHost => IsInLobby && isHost;
    public string JoinCode => session?.Code;

    /// <summary>True while creating, joining or leaving a lobby. Nothing else can be started until it ends.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>The last problem to tell the player about, or an empty string.</summary>
    public string Message { get; private set; } = "";

    // A player is listed in the lobby slightly before their connection to the host is ready.
    public bool AreBothPlayersConnected => IsHost
        && session.PlayerCount == MaxPlayers
        && networkManager.IsListening
        && networkManager.ConnectedClientsIds.Count == MaxPlayers;

    public bool CanStartGame => AreBothPlayersConnected && !isGameStarted && !IsBusy;

    private void Awake()
    {
        Instance = this;
        networkManager = GetComponent<NetworkManager>();
        networkManager.OnClientConnectedCallback += OnClientConnected;
        networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        networkManager.OnClientStopped += OnNetworkStopped;
    }

    private void OnDestroy()
    {
        networkManager.OnClientConnectedCallback -= OnClientConnected;
        networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        networkManager.OnClientStopped -= OnNetworkStopped;
        if (session != null) StopListening(session);
        if (Instance == this) Instance = null;
    }

    /// <summary>The players in the lobby, host first.</summary>
    public List<LobbyPlayer> GetPlayers()
    {
        var players = new List<LobbyPlayer>();
        if (session == null) return players;

        foreach (IReadOnlyPlayer player in session.Players)
        {
            string playerName = player.Properties.TryGetValue(NameProperty, out PlayerProperty property) ? property.Value : "Player";
            var entry = new LobbyPlayer(playerName, player.Id == session.Host, player.Id == session.CurrentPlayer?.Id);
            players.Insert(entry.IsHost ? 0 : players.Count, entry);
        }
        return players;
    }

    public Task CreateAsync(string playerName) => EnterAsync(true, async () =>
    {
        // Private lobbies can only be joined with the code. Relay lets players connect from different networks.
        var options = new SessionOptions
        {
            MaxPlayers = MaxPlayers,
            IsPrivate = true,
            PlayerProperties = CreatePlayerProperties(playerName)
        }.WithRelayNetwork();
        return await MultiplayerService.Instance.CreateSessionAsync(options);
    });

    public Task JoinAsync(string joinCode, string playerName) => EnterAsync(false, () =>
    {
        var options = new JoinSessionOptions { PlayerProperties = CreatePlayerProperties(playerName) };
        return MultiplayerService.Instance.JoinSessionByCodeAsync(joinCode, options);
    });

    /// <summary>Leaves the lobby. It closes for both players when the host leaves.</summary>
    public async Task LeaveAsync()
    {
        if (session == null) return;

        ISession leaving = session;
        StopListening(leaving);
        session = null;
        isGameStarted = false;
        IsBusy = true;
        Changed?.Invoke();

        try
        {
            // This can run while the network is part way through stopping, so let that finish first.
            await Awaitable.NextFrameAsync();
            if (isHost && leaving.IsHost) await leaving.AsHost().DeleteAsync();
            else if (leaving.IsMember) await leaving.LeaveAsync();
        }
        catch (Exception exception)
        {
            // The player is out either way. The service removes them by itself once they stop responding.
            Debug.LogWarning($"Could not leave the lobby cleanly: {exception.Message}", this);
        }

        // Normally stopped along with the lobby.
        if (networkManager.IsListening) networkManager.Shutdown();
        IsBusy = false;
        Changed?.Invoke();
    }

    /// <summary>Loads the board for both players. Does nothing unless this is the host of a full lobby.</summary>
    public void StartGame()
    {
        if (!CanStartGame) return;

        SceneEventProgressStatus status = networkManager.SceneManager.LoadScene(BoardScene, LoadSceneMode.Single);
        isGameStarted = status == SceneEventProgressStatus.Started;
        if (!isGameStarted) Debug.LogError($"Could not load {BoardScene}: {status}", this);
        Message = isGameStarted ? "" : "Could not start the game. Please try again.";
        Changed?.Invoke();
    }

    private async Task EnterAsync(bool asHost, Func<Task<ISession>> enter)
    {
        if (IsBusy || IsInLobby) return;

        IsBusy = true;
        Message = "";
        Changed?.Invoke();

        try
        {
            await SignInAsync();
            ISession entered = await enter();
            isHost = asHost;
            isGameStarted = false;
            session = entered;
            StartListening(entered);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not {(asHost ? "create" : "join")} a lobby: {exception}", this);
            Message = Describe(exception);
        }

        IsBusy = false;
        Changed?.Invoke();
    }

    private static async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private static Dictionary<string, PlayerProperty> CreatePlayerProperties(string playerName) =>
        new Dictionary<string, PlayerProperty>
        {
            [NameProperty] = new PlayerProperty(playerName, VisibilityPropertyOptions.Member)
        };

    private void StartListening(ISession target)
    {
        target.Changed += OnSessionChanged;
        target.SessionHostChanged += OnSessionHostChanged;
        target.Deleted += OnSessionLost;
        target.RemovedFromSession += OnSessionLost;
    }

    private void StopListening(ISession target)
    {
        target.Changed -= OnSessionChanged;
        target.SessionHostChanged -= OnSessionHostChanged;
        target.Deleted -= OnSessionLost;
        target.RemovedFromSession -= OnSessionLost;
    }

    private void OnSessionChanged() => Changed?.Invoke();

    private void OnSessionHostChanged(string playerId) => OnSessionLost();

    private void OnSessionLost() => Close(isHost ? "Lost connection to the lobby." : "The host left or the connection was lost.");

    private void OnClientConnected(ulong clientId) => Changed?.Invoke();

    private void OnClientDisconnected(ulong clientId)
    {
        // The host's own network stopping also disconnects the guest. OnNetworkStopped handles that.
        if (networkManager.ShutdownInProgress) return;

        if (IsHost && isGameStarted && clientId != NetworkManager.ServerClientId) Close("The other player left the game.");
        else Changed?.Invoke();
    }

    private void OnNetworkStopped(bool wasHost) => OnSessionLost();

    /// <summary>Ends a lobby that can't go on, and brings this player back to the Lobby scene to read why.</summary>
    private async void Close(string message)
    {
        if (session == null || Application.exitCancellationToken.IsCancellationRequested) return;

        Message = message;
        _ = LeaveAsync();
        while (networkManager.IsListening || networkManager.ShutdownInProgress) await Awaitable.NextFrameAsync();
        SceneManager.LoadScene(LobbyScene);
    }

    private static string Describe(Exception exception)
    {
        if (exception is SessionException sessionException)
        {
            switch (sessionException.Error)
            {
                case SessionError.SessionNotFound: return "No lobby has that code.";
                case SessionError.RateLimitExceeded: return "Too many attempts. Wait a moment and try again.";
                case SessionError.NetworkSetupFailed:
                case SessionError.NetworkManagerStartFailed: return "Could not connect. Please try again.";
            }

            // The service reports these only in the text of the error.
            string details = sessionException.Message.ToLowerInvariant();
            if (details.Contains("full")) return "That lobby is full.";
            if (details.Contains("session code")) return "No lobby has that code.";
        }
        // Signing in failed, usually because there is no internet connection.
        if (exception is RequestFailedException) return "Could not sign in online. Check your connection and try again.";
        return "Something went wrong. Please try again.";
    }
}

/// <summary>A player as shown in the lobby.</summary>
public readonly struct LobbyPlayer
{
    public LobbyPlayer(string name, bool isHost, bool isLocal)
    {
        Name = name;
        IsHost = isHost;
        IsLocal = isLocal;
    }

    public string Name { get; }
    public bool IsHost { get; }
    public bool IsLocal { get; }
}
