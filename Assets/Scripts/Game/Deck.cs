using System.Collections.Generic;
using UnityEngine;

/// <summary>A player's draw pile.</summary>
public class Deck
{
    private readonly List<CardData> cards = new List<CardData>();

    public int Count => cards.Count;

    /// <summary>Fills a deck by picking each card at random from the pool. Cards can repeat.</summary>
    public static Deck CreateRandom(IReadOnlyList<CardData> pool, int size)
    {
        var deck = new Deck();
        for (int i = 0; i < size; i++) deck.cards.Add(pool[Random.Range(0, pool.Count)]);
        return deck;
    }

    /// <summary>Takes the top card. Returns false when the deck is empty.</summary>
    public bool TryDraw(out CardData card)
    {
        if (cards.Count == 0)
        {
            card = null;
            return false;
        }

        int top = cards.Count - 1;
        card = cards[top];
        cards.RemoveAt(top);
        return true;
    }
}
