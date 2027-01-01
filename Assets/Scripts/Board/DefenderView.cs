using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows the defender side of one player's attack zone. Each child is a slot, across from the same
/// numbered slot on the attacker side, so every defender faces the attacker it was declared against.
/// </summary>
public class DefenderView : MonoBehaviour
{
    // By the position of the attacker each one faces.
    private readonly SortedDictionary<int, HandCard> cards = new SortedDictionary<int, HandCard>();

    /// <summary>Raised with a card's id when the player left-clicks it while it is clickable.</summary>
    public event Action<int> CardClicked;

    /// <summary>Whether the attacker at this position already has a defender.</summary>
    public bool HasDefender(int attackerIndex) => cards.ContainsKey(attackerIndex);

    /// <summary>Moves a card across from an attacker. The attackers are centered as a group, so their number sets where that is.</summary>
    public void AddCard(HandCard card, int attackerIndex, int attackerCount)
    {
        cards.Add(attackerIndex, card);
        card.MoveToSlot((RectTransform)transform.GetChild(attackerIndex));
        card.SetSlotOffset(BenchView.GetCenteringOffset(transform, attackerCount));
        card.Clicked += OnCardClicked;
    }

    /// <summary>Takes out the card facing an attacker. Add it somewhere else afterwards.</summary>
    public HandCard RemoveCard(int attackerIndex)
    {
        HandCard card = cards[attackerIndex];
        cards.Remove(attackerIndex);
        return card;
    }

    /// <summary>Shows the current attack and health of the card facing an attacker.</summary>
    public void SetStats(int attackerIndex, int attack, int health) => cards[attackerIndex].SetStats(attack, health);

    /// <summary>Takes out every card, in the order of the attackers they face. Add them somewhere else afterwards.</summary>
    public List<HandCard> RemoveAllCards()
    {
        var removed = new List<HandCard>(cards.Values);
        cards.Clear();
        return removed;
    }

    /// <summary>Sets whether every card here can be clicked, and glows to show it.</summary>
    public void SetClickable(bool clickable)
    {
        foreach (HandCard card in cards.Values) card.SetClickable(clickable);
    }

    private void OnCardClicked(HandCard card) => CardClicked?.Invoke(card.Id);
}
