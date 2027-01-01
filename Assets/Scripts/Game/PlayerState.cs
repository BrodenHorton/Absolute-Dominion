using System;
using System.Collections.Generic;

/// <summary>The cards and mana one player has during a match. Only the server has these.</summary>
public class PlayerState
{
    public const int BenchSize = 6;
    public const int MaxMana = 10;

    private readonly List<MatchCard> hand = new List<MatchCard>();
    private readonly List<MatchCard> bench = new List<MatchCard>();
    private readonly List<MatchCard> attackers = new List<MatchCard>();
    private int attackingCount; // This player's creatures that are in another player's attack zone.
    private int nextCardId;

    public PlayerState(Deck deck, int mana, int spellMana)
    {
        Deck = deck;
        SetMana(mana);
        SpellMana = spellMana;
    }

    public Deck Deck { get; }
    public IReadOnlyList<MatchCard> Hand => hand;
    public IReadOnlyList<MatchCard> Bench => bench;

    /// <summary>The creatures attacking this player, on the attacker side of this player's attack zone.</summary>
    public IReadOnlyList<MatchCard> Attackers => attackers;

    /// <summary>The domain card in play, or null. It has its own slot, so it takes no room on the bench.</summary>
    public DomainCardData Domain { get; private set; }

    public int Mana { get; private set; }
    public int SpellMana { get; private set; }

    /// <summary>Sets the current mana, kept between 0 and the maximum.</summary>
    public void SetMana(int value) => Mana = Math.Clamp(value, 0, MaxMana);

    /// <summary>Moves the top card of the deck into the hand. Returns false when the deck is empty.</summary>
    public bool TryDraw(out MatchCard card)
    {
        card = default;
        if (!Deck.TryDraw(out CardData data)) return false;

        card = new MatchCard(nextCardId++, data);
        hand.Add(card);
        return true;
    }

    /// <summary>
    /// Whether there is enough mana for a card in the hand and room for it on the bench.
    /// A domain card always has room, since it replaces the one in play. Creatures that are attacking
    /// keep their room on the bench, since they come back to it.
    /// </summary>
    public bool CanPlay(int handIndex)
    {
        CardData card = hand[handIndex].Data;
        bool hasRoom = card is DomainCardData || bench.Count + attackingCount < BenchSize;
        return hasRoom && card.ManaCost <= Mana;
    }

    /// <summary>
    /// Pays for a card and moves it from the hand to the bench, or to the domain slot in place of
    /// any domain already there. Returns false, changing nothing, when the card is not in the hand
    /// or cannot be played.
    /// </summary>
    public bool TryPlay(int cardId, out int handIndex, out CardData card)
    {
        card = null;
        handIndex = hand.FindIndex(held => held.Id == cardId);
        if (handIndex < 0 || !CanPlay(handIndex)) return false;

        MatchCard played = hand[handIndex];
        card = played.Data;
        Mana -= card.ManaCost;
        hand.RemoveAt(handIndex);
        if (card is DomainCardData domain) Domain = domain;
        else bench.Add(played);
        return true;
    }

    /// <summary>Whether a card on the bench can attack. Only creatures can.</summary>
    public bool CanAttack(int benchIndex) => bench[benchIndex].Data is CreatureCardData;

    /// <summary>
    /// Moves a creature from the bench to the attacker side of the target player's attack zone. Returns
    /// false, changing nothing, when the card is not on the bench or cannot attack.
    /// </summary>
    public bool TryAttack(int cardId, PlayerState target, out int benchIndex)
    {
        benchIndex = bench.FindIndex(card => card.Id == cardId);
        if (benchIndex < 0 || !CanAttack(benchIndex)) return false;

        target.attackers.Add(bench[benchIndex]);
        bench.RemoveAt(benchIndex);
        attackingCount++;
        return true;
    }

    /// <summary>
    /// Moves every creature attacking the target player to the end of this player's bench, in order.
    /// They are all this player's, since only the player whose turn it is attacks.
    /// </summary>
    public void ReturnAttackersFrom(PlayerState target)
    {
        bench.AddRange(target.attackers);
        attackingCount -= target.attackers.Count;
        target.attackers.Clear();
    }
}

/// <summary>One of a player's cards. The id tells copies apart and stays the same as the card moves from the hand to the board.</summary>
public readonly struct MatchCard
{
    public MatchCard(int id, CardData data)
    {
        Id = id;
        Data = data;
    }

    public int Id { get; }
    public CardData Data { get; }
}
