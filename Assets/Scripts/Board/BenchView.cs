using UnityEngine;

/// <summary>Shows one player's bench. Each child is a slot, filled from left to right.</summary>
public class BenchView : MonoBehaviour
{
    private int cardCount;

    /// <summary>Moves a card into the next empty slot.</summary>
    public void AddCard(HandCard card)
    {
        card.MoveToSlot((RectTransform)transform.GetChild(cardCount));
        cardCount++;
    }
}
