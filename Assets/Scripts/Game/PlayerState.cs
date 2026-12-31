using System;
using System.Collections.Generic;

/// <summary>The cards and mana one player has during a match.</summary>
public class PlayerState
{
    public const int BenchSize = 6;
    public const int MaxMana = 10;

    private readonly List<CardData> hand = new List<CardData>();
    private readonly List<CardData> bench = new List<CardData>();

    public PlayerState(Deck deck, int mana, int spellMana)
    {
        Deck = deck;
        SetMana(mana);
        SpellMana = spellMana;
    }

    public Deck Deck { get; }
    public IReadOnlyList<CardData> Hand => hand;
    public IReadOnlyList<CardData> Bench => bench;
    public int Mana { get; private set; }
    public int SpellMana { get; private set; }

    /// <summary>Sets the current mana, kept between 0 and the maximum.</summary>
    public void SetMana(int value) => Mana = Math.Clamp(value, 0, MaxMana);

    /// <summary>Moves the top card of the deck into the hand. Returns false when the deck is empty.</summary>
    public bool TryDraw(out CardData card)
    {
        if (!Deck.TryDraw(out card)) return false;
        hand.Add(card);
        return true;
    }

    /// <summary>Whether there is enough mana for a card in the hand and room for it on the bench.</summary>
    public bool CanPlay(int handIndex) => hand[handIndex].ManaCost <= Mana && bench.Count < BenchSize;

    /// <summary>
    /// Pays for a card and moves it from the hand to the bench. Returns false, changing nothing,
    /// when the card cannot be played.
    /// </summary>
    public bool TryPlay(int handIndex)
    {
        if (!CanPlay(handIndex)) return false;

        CardData card = hand[handIndex];
        Mana -= card.ManaCost;
        hand.RemoveAt(handIndex);
        bench.Add(card);
        return true;
    }
}
