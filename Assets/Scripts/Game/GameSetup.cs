using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Runs a match between the two players in the lobby. The server alone holds both players' decks, hands
/// and mana, moves the match through its phases, and decides whether a card can be played. Each player's game asks it to play cards, and shows
/// the results it sends back, with that player at the bottom of the board. A player is only told which
/// cards the other holds once they are played.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class GameSetup : NetworkBehaviour
{
    [SerializeField, Tooltip("Every card that can appear in a deck. Add new creature, spell and domain cards here.")]
    private List<CardData> cardPool = new List<CardData>();
    [SerializeField, Min(1)] private int deckSize = 40;
    [SerializeField, Min(0)] private int openingHandSize = 4;
    [SerializeField, Min(0f), Tooltip("Seconds between each card dealt.")]
    private float dealInterval = 0.15f;

    [Header("Mana")]
    [SerializeField, Range(0, PlayerState.MaxMana)] private int startingMana = 1;
    [SerializeField, Min(0)] private int startingSpellMana = 0;
    [SerializeField] private ManaView playerMana;
    [SerializeField] private ManaView opponentMana;

    [Header("Hands")]
    [SerializeField] private HandView playerHand;
    [SerializeField] private HandView opponentHand;

    [Header("Bench")]
    [SerializeField] private BenchView playerBench;
    [SerializeField] private BenchView opponentBench;

    [Header("Attack Zone")]
    [SerializeField, Tooltip("The attacker side of the player's attack zone. Creatures attacking the player go here.")]
    private BenchView playerAttackerSide;
    [SerializeField, Tooltip("The attacker side of the opponent's attack zone. The player's own creatures go here when they attack.")]
    private BenchView opponentAttackerSide;

    [Header("Domain")]
    [SerializeField] private RectTransform playerDomainSlot;
    [SerializeField] private RectTransform opponentDomainSlot;

    [Header("Turn")]
    [SerializeField, Tooltip("Ends the main phases. Only enabled while this player can press it.")]
    private UnityEngine.UI.Button actionButton;

    [Header("Inspecting")]
    [SerializeField] private CardInspector cardInspector;

    // Only used on the server, by client id.
    private readonly HashSet<ulong> readyPlayers = new HashSet<ulong>();
    private readonly Dictionary<ulong, PlayerState> players = new Dictionary<ulong, PlayerState>();
    private ulong activePlayerId;
    private GamePhase phase;

    // The phase this player was last told about.
    private GamePhase shownPhase;

    /// <summary>Whether the server has started the match, as far as this player has been told.</summary>
    public bool HasStarted { get; private set; }

    private void Awake() => actionButton.interactable = false;

    private void Start()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            Debug.LogWarning("The match needs two connected players. Start from the Lobby scene.", this);
    }

    public override void OnNetworkSpawn()
    {
        playerHand.CardDroppedOnField += RequestPlay;
        playerHand.CardRightClicked += Inspect;
        opponentHand.CardRightClicked += Inspect;
        playerBench.CardDroppedOnAttackArea += RequestAttack;
        actionButton.onClick.AddListener(RequestEndPhase);
        if (IsClient) ReadyRpc();
    }

    public override void OnNetworkDespawn()
    {
        StopAllCoroutines();
        playerHand.CardDroppedOnField -= RequestPlay;
        playerHand.CardRightClicked -= Inspect;
        opponentHand.CardRightClicked -= Inspect;
        playerBench.CardDroppedOnAttackArea -= RequestAttack;
        actionButton.onClick.RemoveListener(RequestEndPhase);
        actionButton.interactable = false;
    }

    private void RequestPlay(int cardId) => PlayRpc(cardId);

    private void RequestEndPhase() => EndPhaseRpc(shownPhase);

    private void RequestAttack(int cardId) => AttackRpc(cardId);

    /// <summary>Asks the server to change this player's mana. For testing: ignored by release builds.</summary>
    public void SetPlayerMana(int value) => SetManaRpc(value);

    private void Inspect(CardData card)
    {
        RectTransform face = playerHand.CreateFace(card);
        if (face != null) cardInspector.Show(face);
    }

    #region Requests, run on the server

    // The match waits for both players' boards to load, so neither misses any of it.
    [Rpc(SendTo.Server)]
    private void ReadyRpc(RpcParams rpcParams = default)
    {
        if (!readyPlayers.Add(rpcParams.Receive.SenderClientId) || readyPlayers.Count != LobbySession.MaxPlayers) return;

        StartCoroutine(StartMatch());
    }

    [Rpc(SendTo.Server)]
    private void PlayRpc(int cardId, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!players.TryGetValue(clientId, out PlayerState player)) return;

        int handIndex = -1;
        CardData card = null;
        if (!IsInMainPhase(clientId) || !player.TryPlay(cardId, out handIndex, out card))
        {
            RejectPlayRpc(cardId, RpcTarget.Single(clientId, RpcTargetUse.Temp));
            return;
        }

        ShowPlayedRpc(clientId, handIndex, cardPool.IndexOf(card));
        SendMana(clientId);
        SendPlayable(clientId);
    }

    // The phase says which one the player meant to end, so a late second click can't end the next one too.
    [Rpc(SendTo.Server)]
    private void EndPhaseRpc(GamePhase endedPhase, RpcParams rpcParams = default)
    {
        if (endedPhase != phase || !IsInMainPhase(rpcParams.Receive.SenderClientId)) return;

        EnterPhase(phase == GamePhase.FirstMain ? GamePhase.Combat : GamePhase.End);
    }

    [Rpc(SendTo.Server)]
    private void AttackRpc(int cardId, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        int benchIndex = -1;
        if (!CanAttack(clientId) || !players[clientId].TryAttack(cardId, players[OpponentOf(clientId)], out benchIndex))
        {
            RejectAttackRpc(cardId, RpcTarget.Single(clientId, RpcTargetUse.Temp));
            return;
        }

        ShowAttackRpc(clientId, benchIndex);
        SendPlayable(clientId);
    }

    [Rpc(SendTo.Server)]
    private void SetManaRpc(int value, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!Debug.isDebugBuild || !players.TryGetValue(clientId, out PlayerState player)) return;

        player.SetMana(value);
        SendMana(clientId);
        SendPlayable(clientId);
    }

    #endregion

    #region Server

    // The initialization phase.
    private IEnumerator StartMatch()
    {
        if (cardPool.Count == 0 || cardPool.Contains(null))
        {
            Debug.LogError("Cannot start the game: the card pool is empty or has an empty entry.", this);
            yield break;
        }

        foreach (ulong clientId in readyPlayers)
        {
            players[clientId] = new PlayerState(Deck.CreateRandom(cardPool, deckSize), startingMana, startingSpellMana);
            SendMana(clientId);
        }

        for (int i = 0; i < openingHandSize; i++)
        {
            foreach (ulong clientId in readyPlayers) Draw(clientId);
            yield return new WaitForSeconds(dealInterval);
        }

        activePlayerId = readyPlayers.ElementAt(Random.Range(0, readyPlayers.Count));
        EnterPhase(GamePhase.Draw);
    }

    // Phases that need nothing from the player go straight on to the next one.
    private void EnterPhase(GamePhase next)
    {
        phase = next;
        ShowPhaseRpc(activePlayerId, phase);
        foreach (ulong clientId in readyPlayers) SendPlayable(clientId);

        switch (phase)
        {
            case GamePhase.Draw:
                Draw(activePlayerId);
                EnterPhase(GamePhase.FirstMain);
                break;
            case GamePhase.Combat:
                players[activePlayerId].ReturnAttackersFrom(players[OpponentOf(activePlayerId)]);
                ShowAttackersReturnedRpc(activePlayerId);
                EnterPhase(GamePhase.SecondMain);
                break;
            case GamePhase.End:
                activePlayerId = OpponentOf(activePlayerId);
                EnterPhase(GamePhase.Draw);
                break;
        }
    }

    // When a player can play cards and press the action button.
    private bool IsInMainPhase(ulong clientId) => clientId == activePlayerId && phase.IsMain();

    private bool CanAttack(ulong clientId) => clientId == activePlayerId && phase == GamePhase.FirstMain;

    // With two players, the other one is always the target of an attack.
    private ulong OpponentOf(ulong clientId) => readyPlayers.First(otherId => otherId != clientId);

    // The other player is never told which card was drawn, only that there is one.
    private void Draw(ulong clientId)
    {
        if (!players[clientId].TryDraw(out MatchCard card)) return;

        AddCardRpc(card.Id, cardPool.IndexOf(card.Data), RpcTarget.Single(clientId, RpcTargetUse.Temp));
        AddHiddenCardRpc(RpcTarget.Not(clientId, RpcTargetUse.Temp));
        SendPlayable(clientId);
    }

    private void SendMana(ulong clientId) => ShowManaRpc(clientId, players[clientId].Mana, players[clientId].SpellMana);

    // Call after anything that changes the phase, or a player's hand, mana or bench.
    private void SendPlayable(ulong clientId)
    {
        PlayerState player = players[clientId];
        var playable = new bool[player.Hand.Count];
        for (int i = 0; i < playable.Length; i++) playable[i] = IsInMainPhase(clientId) && player.CanPlay(i);
        var canAttack = new bool[player.Bench.Count];
        for (int i = 0; i < canAttack.Length; i++) canAttack[i] = CanAttack(clientId) && player.CanAttack(i);
        ShowPlayableRpc(playable, canAttack, RpcTarget.Single(clientId, RpcTargetUse.Temp));
    }

    #endregion

    #region Results, shown to the players

    // Cards are sent as their position in the card pool, which is the same for both players.
    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void AddCardRpc(int cardId, int poolIndex, RpcParams rpcParams) => playerHand.AddCard(cardId, cardPool[poolIndex]);

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void AddHiddenCardRpc(RpcParams rpcParams) => opponentHand.AddHiddenCard();

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void ShowPlayableRpc(bool[] playable, bool[] canAttack, RpcParams rpcParams)
    {
        for (int i = 0; i < playable.Length; i++) playerHand.SetPlayable(i, playable[i]);
        for (int i = 0; i < canAttack.Length; i++) playerBench.SetDraggable(i, canAttack[i]);
    }

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void RejectPlayRpc(int cardId, RpcParams rpcParams) => playerHand.ReturnCard(cardId);

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void RejectAttackRpc(int cardId, RpcParams rpcParams) => playerBench.ReturnCard(cardId);

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void ShowManaRpc(ulong ownerId, int mana, int spellMana)
    {
        HasStarted = true;
        (IsLocalPlayerId(ownerId) ? playerMana : opponentMana).Show(mana, spellMana);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void ShowPhaseRpc(ulong activeId, GamePhase newPhase)
    {
        shownPhase = newPhase;
        actionButton.interactable = IsLocalPlayerId(activeId) && newPhase.IsMain();
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void ShowAttackRpc(ulong initiatorId, int benchIndex)
    {
        bool isMine = IsLocalPlayerId(initiatorId);
        HandCard card = (isMine ? playerBench : opponentBench).RemoveCard(benchIndex);
        (isMine ? opponentAttackerSide : playerAttackerSide).AddCard(card);
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void ShowAttackersReturnedRpc(ulong initiatorId)
    {
        bool isMine = IsLocalPlayerId(initiatorId);
        BenchView attackers = isMine ? opponentAttackerSide : playerAttackerSide;
        BenchView bench = isMine ? playerBench : opponentBench;
        while (attackers.Count > 0) bench.AddCard(attackers.RemoveCard(0));
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void ShowPlayedRpc(ulong ownerId, int handIndex, int poolIndex)
    {
        bool isMine = IsLocalPlayerId(ownerId);
        CardData data = cardPool[poolIndex];
        HandCard card = isMine ? playerHand.RemoveCard(handIndex) : opponentHand.RevealCard(handIndex, data);

        if (data is DomainCardData)
        {
            // Only one domain can be in play, so the new one replaces the old.
            RectTransform slot = isMine ? playerDomainSlot : opponentDomainSlot;
            foreach (Transform oldDomain in slot) Destroy(oldDomain.gameObject);
            card.MoveToSlot(slot);
        }
        else (isMine ? playerBench : opponentBench).AddCard(card);
    }

    private bool IsLocalPlayerId(ulong clientId) => clientId == NetworkManager.LocalClientId;

    #endregion
}
