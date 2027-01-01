using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Shows one player's bench, or the attacker side of their attack zone. Each child is a slot, filled from left to right, and the cards are kept centered as a group.</summary>
public class BenchView : MonoBehaviour
{
    [SerializeField, Tooltip("Cards dragged from here and dropped inside this area attack. The target player's whole attack zone. Only needed for the player's bench.")]
    private RectTransform attackArea;

    private readonly List<HandCard> cards = new List<HandCard>();

    /// <summary>Raised when the player starts dragging a card from here.</summary>
    public event Action CardDragStarted;

    /// <summary>
    /// Raised when the player drops a card they dragged from here. It glides back to its slot, unless it is
    /// told to wait where it was dropped until it is removed from the bench or returned to it.
    /// </summary>
    public event Action<HandCard, PointerEventData> CardDropped;

    /// <summary>Raised with a card's id when the player left-clicks it while it is clickable.</summary>
    public event Action<int> CardClicked;

    public int Count => cards.Count;

    /// <summary>Moves a card into the next empty slot.</summary>
    public void AddCard(HandCard card)
    {
        cards.Add(card);
        MoveToSlot(cards.Count - 1);
        CenterCards();
    }

    /// <summary>Takes a card out of its slot and closes the gap it leaves. Add it somewhere else afterwards.</summary>
    public HandCard RemoveCard(int index)
    {
        HandCard card = cards[index];
        cards.RemoveAt(index);
        for (int i = index; i < cards.Count; i++) MoveToSlot(i);
        CenterCards();
        return card;
    }

    /// <summary>Sets whether a card can be dragged to an attack zone, and glows to show it.</summary>
    public void SetDraggable(int index, bool draggable) => cards[index].SetPlayable(draggable);

    /// <summary>Sets whether every card here can be clicked, and glows to show it.</summary>
    public void SetClickable(bool clickable)
    {
        foreach (HandCard card in cards) card.SetClickable(clickable);
    }

    /// <summary>Sets whether a card glows to show that the card being dragged can be dropped on it.</summary>
    public void SetDropTarget(int index, bool dropTarget) => cards[index].SetDropTarget(dropTarget);

    /// <summary>Sends a card that was dropped, but can't attack or defend, back to its slot.</summary>
    public void ReturnCard(int id)
    {
        HandCard card = cards.Find(held => held.Id == id);
        if (card != null) card.StopWaiting();
    }

    /// <summary>Whether a dragged card is over the area where dropping it attacks.</summary>
    public bool IsOverAttackArea(PointerEventData eventData) =>
        attackArea != null && RectTransformUtility.RectangleContainsScreenPoint(attackArea, eventData.position, eventData.pressEventCamera);

    /// <summary>Returns the position of the card here that a dragged card is over, or -1.</summary>
    public int FindCardUnder(PointerEventData eventData) => cards.FindIndex(card =>
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)card.transform, eventData.position, eventData.pressEventCamera));

    private void MoveToSlot(int index)
    {
        cards[index].MoveToSlot((RectTransform)transform.GetChild(index));
        cards[index].DragStarted += OnCardDragStarted;
        cards[index].Dropped += OnCardDropped;
        cards[index].Clicked += OnCardClicked;
    }

    // Shifts every card by the same amount, so the filled slots sit in the middle of the whole row.
    private void CenterCards()
    {
        if (cards.Count == 0) return;

        Vector2 offset = GetCenteringOffset(transform, cards.Count);
        foreach (HandCard card in cards) card.SetSlotOffset(offset);
    }

    /// <summary>Returns how far to shift cards so that the first slots, when filled, sit in the middle of the whole row.</summary>
    public static Vector2 GetCenteringOffset(Transform slots, int filledCount)
    {
        Vector2 lastSlot = slots.GetChild(slots.childCount - 1).localPosition;
        Vector2 lastFilledSlot = slots.GetChild(filledCount - 1).localPosition;
        return (lastSlot - lastFilledSlot) * 0.5f;
    }

    private void OnCardClicked(HandCard card) => CardClicked?.Invoke(card.Id);

    private void OnCardDragStarted(HandCard card) => CardDragStarted?.Invoke();

    private void OnCardDropped(HandCard card, PointerEventData eventData) => CardDropped?.Invoke(card, eventData);
}
