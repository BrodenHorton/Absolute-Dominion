using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a hand as a centered fan at the edge of the board. Cards rest partly off screen,
/// and the player's cards rise to full size when pointed at. Playable ones glow and can be
/// dragged onto the field.
/// </summary>
public class HandView : MonoBehaviour
{
    [SerializeField, Tooltip("Lay the fan out from the top of the board, as seen from across the table.")]
    private bool isOpponent;
    [SerializeField, Tooltip("Drawn cards fly in from here.")]
    private RectTransform deck;
    [SerializeField, Tooltip("The areas that make up the field. Cards dropped inside any of them are played. Not needed for the opponent.")]
    private List<RectTransform> fieldAreas = new List<RectTransform>();

    [Header("Card Prefabs")]
    [SerializeField] private CreatureCardView creatureCardPrefab;
    [SerializeField] private SpellCardView spellCardPrefab;
    [SerializeField] private DomainCardView domainCardPrefab;
    [SerializeField] private RectTransform cardBackPrefab;

    [Header("Fan")]
    [SerializeField, Min(0.01f)] private float cardScale = 0.55f;
    [SerializeField, Min(1f), Tooltip("How much larger every card gets while any card in the hand is pointed at.")]
    private float hoverGrowth = 1.3f;
    [SerializeField, Tooltip("Height of the middle of the fan, measured from this object towards the board.")]
    private float restingHeight = -62f;
    [SerializeField, Min(1f), Tooltip("Distance between cards. Shrinks when the hand is too wide.")]
    private float cardSpacing = 130f;
    [SerializeField, Min(1f)] private float maxWidth = 860f;
    [SerializeField, Min(0.01f), Tooltip("Degrees between cards. Shrinks when the hand is too wide.")]
    private float cardAngle = 4f;
    [SerializeField, Min(0.01f)] private float maxAngle = 24f;
    [SerializeField, Min(0f), Tooltip("How much closer to the camera each card is than the one before it. Keeps text from flickering where cards overlap.")]
    private float cardDepth = 1f;

    private readonly List<HandCard> cards = new List<HandCard>();
    private bool isHovered;

    /// <summary>
    /// Raised with a card's id when the player drops it on the field. The card waits there until it is
    /// removed from the hand or returned to it.
    /// </summary>
    public event Action<int> CardDroppedOnField;

    /// <summary>Raised when the player right-clicks a face-up card from this hand, including after it has been played.</summary>
    public event Action<HandCard> CardRightClicked;

    private void LateUpdate()
    {
        bool isPointedAt = cards.Exists(card => card.IsPointedAt);
        if (isPointedAt == isHovered) return;

        isHovered = isPointedAt;
        ArrangeFan(true);
    }

    /// <summary>Adds a face-up card that can be pointed at to read it.</summary>
    public void AddCard(int id, CardData card)
    {
        RectTransform face = CreateFace(card);
        if (face == null) return;

        HandCard added = Add(face, true);
        added.Id = id;
        added.Data = card;
        added.RightClicked += () => CardRightClicked?.Invoke(added);
    }

    /// <summary>Adds a face-down card.</summary>
    public void AddHiddenCard() => Add(Instantiate(cardBackPrefab), false);

    /// <summary>Sets whether a card can be dragged onto the field, and glows to show it.</summary>
    public void SetPlayable(int index, bool playable) => cards[index].SetPlayable(playable);

    /// <summary>Takes a card out of the hand and closes the gap it leaves.</summary>
    public HandCard RemoveCard(int index)
    {
        HandCard card = cards[index];
        cards.RemoveAt(index);
        ArrangeFan();
        return card;
    }

    /// <summary>Takes a face-down card out of the hand and turns it face up where it was.</summary>
    public HandCard RevealCard(int index, CardData card)
    {
        HandCard hidden = RemoveCard(index);
        HandCard revealed = HandCard.Create(transform, CreateFace(card), hidden.transform.localPosition, false);
        revealed.transform.localRotation = hidden.transform.localRotation;
        revealed.transform.localScale = hidden.transform.localScale;
        revealed.Data = card;
        revealed.RightClicked += () => CardRightClicked?.Invoke(revealed);
        Destroy(hidden.gameObject);
        return revealed;
    }

    /// <summary>Sends a card that was dropped on the field, but not played, back to its place in the fan.</summary>
    public void ReturnCard(int id)
    {
        HandCard card = cards.Find(held => held.Id == id);
        if (card != null) card.StopWaiting();
    }

    /// <summary>Makes a face-up copy of a card. Returns null when it has no prefab.</summary>
    public RectTransform CreateFace(CardData card)
    {
        switch (card)
        {
            case CreatureCardData creature:
                CreatureCardView creatureView = Instantiate(creatureCardPrefab);
                creatureView.Display(creature);
                return (RectTransform)creatureView.transform;
            case SpellCardData spell:
                SpellCardView spellView = Instantiate(spellCardPrefab);
                spellView.Display(spell);
                return (RectTransform)spellView.transform;
            case DomainCardData domain:
                DomainCardView domainView = Instantiate(domainCardPrefab);
                domainView.Display(domain);
                return (RectTransform)domainView.transform;
            default:
                Debug.LogError($"No card prefab for {card}.", this);
                return null;
        }
    }

    private HandCard Add(RectTransform visual, bool canPreview)
    {
        Vector2 start = deck != null ? (Vector2)transform.InverseTransformPoint(deck.position) : Vector2.zero;
        HandCard card = HandCard.Create(transform, visual, start, canPreview);
        card.Dropped += OnCardDropped;
        cards.Add(card);
        ArrangeFan();
        return card;
    }

    // A card dropped anywhere else glides back to its place in the fan.
    private void OnCardDropped(HandCard card, PointerEventData eventData)
    {
        bool isOnField = fieldAreas.Exists(area =>
            RectTransformUtility.RectangleContainsScreenPoint(area, eventData.position, eventData.pressEventCamera));
        if (!isOnField) return;

        card.WaitWhereDropped();
        CardDroppedOnField?.Invoke(card.Id);
    }

    // Spreads the cards along the top of a large circle so the hand curves and stays centered.
    private void ArrangeFan(bool isHoverChange = false)
    {
        if (cards.Count == 0) return;

        int gaps = Mathf.Max(1, cards.Count - 1);
        float cardWidth = cards[0].Size.x * cardScale;
        float spacing = Mathf.Min(cardSpacing, (maxWidth - cardWidth) / gaps);
        float angleStep = Mathf.Min(cardAngle, maxAngle / gaps);
        float growth = isHovered ? hoverGrowth : 1f;
        // Spacing grows with the cards, so they overlap no more than they did at rest. The middle of
        // the fan stays put, so the hand is centered whichever card is pointed at.
        float radius = spacing * growth / (angleStep * Mathf.Deg2Rad);

        for (int i = 0; i < cards.Count; i++)
        {
            float angle = (i - (cards.Count - 1) * 0.5f) * angleStep;
            float radians = angle * Mathf.Deg2Rad;
            var position = new Vector2(Mathf.Sin(radians) * radius, restingHeight - (1f - Mathf.Cos(radians)) * radius);
            float rotation = -angle;

            // The opponent's hand is the same fan turned around to face them.
            if (isOpponent)
            {
                position = -position;
                rotation += 180f;
            }

            cards[i].SetRestingPose(position, -i * cardDepth, rotation, cardScale * growth, isHoverChange);
        }
    }
}
