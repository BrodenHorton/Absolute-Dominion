using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>The Lobby scene's screen: create or join a lobby, then wait in it until the host starts the game.</summary>
public class LobbyScreen : MonoBehaviour
{
    private const string NamePreference = "PlayerName";
    private const string DefaultName = "Player";

    [SerializeField, Tooltip("Created the first time this scene opens, then kept for the rest of the game.")]
    private LobbySession sessionPrefab;
    [SerializeField, Tooltip("Problems and progress, shown under either panel.")]
    private TMP_Text messageText;

    [Header("Menu")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private UnityEngine.UI.Button createButton;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private UnityEngine.UI.Button joinButton;

    [Header("Lobby")]
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private TMP_Text codeText;
    [SerializeField] private UnityEngine.UI.Button copyButton;
    [SerializeField, Tooltip("One label for each player, host first.")]
    private TMP_Text[] playerTexts;
    [SerializeField] private UnityEngine.UI.Button startButton;
    [SerializeField] private UnityEngine.UI.Button leaveButton;

    private LobbySession session;

    private void Awake()
    {
        // Still there when coming back from a game.
        session = LobbySession.Instance != null ? LobbySession.Instance : Instantiate(sessionPrefab);
        nameInput.text = PlayerPrefs.GetString(NamePreference, DefaultName);

        createButton.onClick.AddListener(Create);
        joinButton.onClick.AddListener(Join);
        codeInput.onSubmit.AddListener(_ => Join());
        copyButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = session.JoinCode);
        startButton.onClick.AddListener(() => session.StartGame());
        leaveButton.onClick.AddListener(() => _ = session.LeaveAsync());
    }

    private void OnEnable()
    {
        session.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => session.Changed -= Refresh;

    private void Create() => _ = session.CreateAsync(SaveName());

    private void Join()
    {
        string code = codeInput.text.Trim().ToUpperInvariant();
        if (code == "") messageText.text = "Enter a join code.";
        else _ = session.JoinAsync(code, SaveName());
    }

    private string SaveName()
    {
        string playerName = nameInput.text.Trim();
        if (playerName == "") playerName = DefaultName;
        nameInput.text = playerName;
        PlayerPrefs.SetString(NamePreference, playerName);
        return playerName;
    }

    private void Refresh()
    {
        menuPanel.SetActive(!session.IsInLobby);
        lobbyPanel.SetActive(session.IsInLobby);
        messageText.text = GetMessage();

        bool canEdit = !session.IsBusy;
        nameInput.interactable = canEdit;
        createButton.interactable = canEdit;
        codeInput.interactable = canEdit;
        joinButton.interactable = canEdit;
        if (!session.IsInLobby) return;

        codeText.text = session.JoinCode;
        List<LobbyPlayer> players = session.GetPlayers();
        for (int i = 0; i < playerTexts.Length; i++)
            playerTexts[i].text = i < players.Count ? Describe(players[i]) : "Waiting for a player...";

        startButton.gameObject.SetActive(session.IsHost);
        startButton.interactable = session.CanStartGame;
    }

    private string GetMessage()
    {
        if (session.Message != "") return session.Message;
        if (session.IsBusy) return "Please wait...";
        if (!session.IsInLobby) return "";
        if (!session.IsHost) return "Waiting for the host to start the game.";
        return session.AreBothPlayersConnected ? "Both players are here." : "Share the join code with your opponent.";
    }

    private static string Describe(LobbyPlayer player)
    {
        string role = player.IsHost ? "Host" : "Guest";
        return player.IsLocal ? $"{player.Name} ({role}, you)" : $"{player.Name} ({role})";
    }
}
