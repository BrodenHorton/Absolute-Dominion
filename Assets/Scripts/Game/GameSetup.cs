using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Starts a match: gives both players a random deck and starting mana, deals their opening hands,
/// then plays the cards the player drags onto the field.</summary>
public class GameSetup : MonoBehaviour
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

    [Header("Inspecting")]
    [SerializeField] private CardInspector cardInspector;

    public PlayerState Player { get; private set; }
    public PlayerState Opponent { get; private set; }

    private IEnumerator Start()
    {
        cardPool.RemoveAll(card => card == null);
        if (cardPool.Count == 0)
        {
            Debug.LogError("Cannot start the game: the card pool is empty.", this);
            yield break;
        }

        Player = new PlayerState(Deck.CreateRandom(cardPool, deckSize), startingMana, startingSpellMana);
        Opponent = new PlayerState(Deck.CreateRandom(cardPool, deckSize), startingMana, startingSpellMana);
        playerMana.Show(Player.Mana, Player.SpellMana);
        opponentMana.Show(Opponent.Mana, Opponent.SpellMana);
        playerHand.CardDroppedOnField += PlayFromHand;
        playerHand.CardRightClicked += Inspect;

        for (int i = 0; i < openingHandSize; i++)
        {
            DrawForPlayer();
            DrawForOpponent();
            yield return new WaitForSeconds(dealInterval);
        }
    }

    public void SetPlayerMana(int value)
    {
        Player.SetMana(value);
        playerMana.Show(Player.Mana, Player.SpellMana);
        UpdatePlayableCards();
    }

    private void PlayFromHand(int handIndex)
    {
        if (!Player.TryPlay(handIndex)) return;

        playerBench.AddCard(playerHand.RemoveCard(handIndex));
        playerMana.Show(Player.Mana, Player.SpellMana);
        UpdatePlayableCards();
    }

    private void Inspect(CardData card)
    {
        RectTransform face = playerHand.CreateFace(card);
        if (face != null) cardInspector.Show(face);
    }

    // Call after anything that changes the player's hand, mana or bench.
    private void UpdatePlayableCards()
    {
        for (int i = 0; i < Player.Hand.Count; i++) playerHand.SetPlayable(i, Player.CanPlay(i));
    }

    public void DrawForPlayer()
    {
        if (!Player.TryDraw(out CardData card)) return;

        playerHand.AddCard(card);
        UpdatePlayableCards();
    }

    // The opponent's view is never told which card was drawn, only that there is one.
    public void DrawForOpponent()
    {
        if (Opponent.TryDraw(out _)) opponentHand.AddHiddenCard();
    }
}
