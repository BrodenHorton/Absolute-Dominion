using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Shows one player's bench, or the attacker side of their attack zone. Each child is a slot, filled from left to right.</summary>
public class BenchView : MonoBehaviour
{
    [SerializeField, Tooltip("Cards dragged from here and dropped inside this area attack. The target player's whole attack zone. Only needed for the player's bench.")]
    private RectTransform attackArea;

    private readonly List<HandCard> cards = new List<HandCard>();

    /// <summary>
    /// Raised with a card's id when the player drops it on the attack area. The card waits there until it
    /// is removed from the bench or returned to it.
    /// </summary>
    public event Action<int> CardDroppedOnAttackArea;

    public int Count => cards.Count;

    /// <summary>Moves a card into the next empty slot.</summary>
    public void AddCard(HandCard card)
    {
        cards.Add(card);
        MoveToSlot(cards.Count - 1);
    }

    /// <summary>Takes a card out of its slot and closes the gap it leaves. Add it somewhere else afterwards.</summary>
    public HandCard RemoveCard(int index)
    {
        HandCard card = cards[index];
        cards.RemoveAt(index);
        for (int i = index; i < cards.Count; i++) MoveToSlot(i);
        return card;
    }

    /// <summary>Sets whether a card can be dragged to the attack area, and glows to show it.</summary>
    public void SetDraggable(int index, bool draggable) => cards[index].SetPlayable(draggable);

    /// <summary>Sends a card that was dropped on the attack area, but can't attack, back to its slot.</summary>
    public void ReturnCard(int id)
    {
        HandCard card = cards.Find(held => held.Id == id);
        if (card != null) card.StopWaiting();
    }

    private void MoveToSlot(int index)
    {
        cards[index].MoveToSlot((RectTransform)transform.GetChild(index));
        cards[index].Dropped += OnCardDropped;
    }

    // A card dropped anywhere else glides back to its slot.
    private void OnCardDropped(HandCard card, PointerEventData eventData)
    {
        if (attackArea == null
            || !RectTransformUtility.RectangleContainsScreenPoint(attackArea, eventData.position, eventData.pressEventCamera)) return;

        card.WaitWhereDropped();
        CardDroppedOnAttackArea?.Invoke(card.Id);
    }
}
