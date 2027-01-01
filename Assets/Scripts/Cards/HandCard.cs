using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// One card in a hand. This object keeps its place in the fan while the card drawn inside it
/// rises to be read. Both catch the pointer while the card is raised: the card so its whole
/// face responds, and the resting place so the card never flickers by moving off the pointer.
/// On the board the card stays in its slot. Only a playable card, or a creature that can attack or defend, glows and can be dragged. It follows the pointer, and glides back to its
/// place unless it is played. A card dropped on the field waits there for the server's answer.
/// An attacker or defender that can return from the attack zone glows too, and is clicked instead of dragged. A right click reports the card, in the hand or on the board.
/// </summary>
public class HandCard : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler,
    IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float MoveSpeed = 12f;
    private const float HoverSpeed = 28f; // Raising, lowering and resizing as the pointer comes and goes.
    private const float PreviewScale = 1f;
    private const float PreviewBottom = -40f; // Just above the bottom edge of the board.
    private const float DragScale = 0.6f; // Small enough to see the field around it.
    private const int PreviewSortingOrder = 10;

    private RectTransform visual;
    private CardGlow glow; // Card backs have none.
    private Canvas visualCanvas;
    private UnityEngine.UI.GraphicRaycaster visualRaycaster;
    private Vector3 restingPosition;
    private Quaternion restingRotation = Quaternion.identity;
    private float restingScale;
    private float moveSpeed = MoveSpeed;
    private float previewAmount;
    private bool isPointedAt;
    private Vector2 dragPosition;
    private bool isPlayable;
    private bool isClickable;
    private bool isDropTarget;
    private bool isOnBoard;
    private bool isDragged;
    private bool isReturning;
    private bool isWaiting; // Dropped on the field, until the server answers.

    /// <summary>Raised when the player starts dragging this card.</summary>
    public event Action<HandCard> DragStarted;

    /// <summary>Raised when the player lets go of this card after dragging it.</summary>
    public event Action<HandCard, PointerEventData> Dropped;

    /// <summary>Raised when the player left-clicks this card while it is clickable.</summary>
    public event Action<HandCard> Clicked;

    /// <summary>Raised when the player right-clicks this card, including after it has been played.</summary>
    public event Action RightClicked;

    /// <summary>The server's id for this card. Not set for face-down cards.</summary>
    public int Id { get; set; }

    /// <summary>The card drawn here. Not set for face-down cards.</summary>
    public CardData Data { get; set; }

    public bool IsPointedAt => isPointedAt;
    public Vector2 Size => visual.rect.size;

    public static HandCard Create(Transform hand, RectTransform visual, Vector2 startPosition, bool canPreview)
    {
        var cardObject = new GameObject("HandCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        cardObject.layer = hand.gameObject.layer;

        var rectTransform = (RectTransform)cardObject.transform;
        rectTransform.SetParent(hand, false);
        rectTransform.sizeDelta = visual.rect.size;
        rectTransform.localPosition = startPosition;
        rectTransform.localScale = Vector3.zero;

        MakeHitArea(cardObject.GetComponent<UnityEngine.UI.Image>(), canPreview);

        visual.SetParent(rectTransform, false);
        visual.localPosition = Vector3.zero;

        var card = cardObject.AddComponent<HandCard>();
        card.visual = visual;
        card.glow = visual.GetComponentInChildren<CardGlow>();
        if (canPreview) card.AddPreviewCanvas();
        return card;
    }

    // Its own canvas lets the raised card draw over its neighbors, and catch the pointer
    // before them, without reordering the hand.
    private void AddPreviewCanvas()
    {
        visualCanvas = visual.gameObject.AddComponent<Canvas>();
        visualRaycaster = visual.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        visualRaycaster.enabled = false;

        var hitObject = new GameObject("HitArea", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        hitObject.layer = visual.gameObject.layer;
        var hitTransform = (RectTransform)hitObject.transform;
        hitTransform.SetParent(visual, false);
        hitTransform.anchorMin = Vector2.zero;
        hitTransform.anchorMax = Vector2.one;
        hitTransform.offsetMin = hitTransform.offsetMax = Vector2.zero;
        MakeHitArea(hitObject.GetComponent<UnityEngine.UI.Image>(), true);
    }

    // Invisible, only there to catch the pointer.
    private static void MakeHitArea(UnityEngine.UI.Image image, bool catchPointer)
    {
        image.color = Color.clear;
        image.raycastTarget = catchPointer;
    }

    public void SetRestingPose(Vector2 position, float depth, float rotation, float scale, bool isHoverChange = false)
    {
        moveSpeed = isHoverChange ? HoverSpeed : MoveSpeed;
        restingPosition = new Vector3(position.x, position.y, depth);
        // Take the new depth at once, so cards never share one while they move.
        transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, depth);
        restingRotation = Quaternion.Euler(0f, 0f, rotation);
        restingScale = scale;
    }

    /// <summary>Sets whether the card can be dragged, and glows to show it.</summary>
    public void SetPlayable(bool playable)
    {
        isPlayable = playable;
        UpdateGlow();
    }

    /// <summary>Sets whether the card responds to left clicks, and glows to show it.</summary>
    public void SetClickable(bool clickable)
    {
        isClickable = clickable;
        UpdateGlow();
    }

    /// <summary>Glows to show that the card being dragged can be dropped on this one.</summary>
    public void SetDropTarget(bool dropTarget)
    {
        isDropTarget = dropTarget;
        UpdateGlow();
    }

    /// <summary>Shows a creature's current attack and health. Does nothing for other cards.</summary>
    public void SetStats(int attack, int health) => ShowStats(visual, attack, health);

    /// <summary>Shows this creature's current attack and health on another copy of the card. Does nothing for other cards.</summary>
    public void CopyStatsTo(RectTransform face)
    {
        if (visual.TryGetComponent(out CreatureCardView shown)) ShowStats(face, shown.Attack, shown.Health);
    }

    private static void ShowStats(RectTransform face, int attack, int health)
    {
        if (!face.TryGetComponent(out CreatureCardView creature)) return;

        creature.SetAttack(attack);
        creature.SetHealth(health);
    }

    private void UpdateGlow()
    {
        if (glow != null) glow.SetShown(isPlayable || isClickable || isDropTarget);
    }

    // Other cards stay down while one is dragged across them. The move handler lets a card rise
    // once the drag ends, if the pointer is already over it.
    public void OnPointerEnter(PointerEventData eventData) => isPointedAt = !eventData.dragging && !isWaiting;

    public void OnPointerMove(PointerEventData eventData) => isPointedAt = !eventData.dragging && !isWaiting;

    public void OnPointerExit(PointerEventData eventData) => isPointedAt = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isDragged) return;

        if (eventData.button == PointerEventData.InputButton.Right) RightClicked?.Invoke();
        else if (eventData.button == PointerEventData.InputButton.Left && isClickable) Clicked?.Invoke(this);
    }

    // Clearing the drag target stops the event system from ever starting the drag.
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        if (!isPlayable || isWaiting || eventData.button != PointerEventData.InputButton.Left) eventData.pointerDrag = null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        EndPreview();
        isPointedAt = false;
        isDragged = true;
        FollowPointer(eventData);
        DragStarted?.Invoke(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragged && eventData.button == PointerEventData.InputButton.Left) FollowPointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragged || eventData.button != PointerEventData.InputButton.Left) return;

        isDragged = false;
        isReturning = true;
        Dropped?.Invoke(this, eventData);
    }

    /// <summary>Keeps the card where it was just dropped, until it is played or StopWaiting is called.</summary>
    public void WaitWhereDropped() => isWaiting = true;

    /// <summary>Lets the card glide back to its place in the hand.</summary>
    public void StopWaiting() => isWaiting = false;

    private void FollowPointer(PointerEventData eventData)
    {
        var hand = (RectTransform)transform.parent;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hand, eventData.position, eventData.pressEventCamera, out Vector2 position))
            dragPosition = position;
    }

    // Moves this object to where the raised card is drawn, so it can glide on from there.
    private void EndPreview()
    {
        Vector3 position = visual.position;
        Quaternion rotation = visual.rotation;
        Vector3 scale = transform.localScale * visual.localScale.x;

        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = scale;
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;
        previewAmount = 0f;
    }

    /// <summary>
    /// Takes the card out of the hand and glides it from where it is now drawn into a slot on the
    /// board, sized to fit. It no longer rises, and responds only to right clicks until it is made
    /// playable or clickable again. Clears everything listening for it to be dragged, dropped or left-clicked.
    /// </summary>
    public void MoveToSlot(RectTransform slot)
    {
        DragStarted = null;
        Dropped = null;
        Clicked = null;
        isWaiting = false;
        isReturning = false;
        isOnBoard = true;
        SetPlayable(false);
        SetClickable(false);
        SetDropTarget(false);
        foreach (var image in GetComponentsInChildren<UnityEngine.UI.Image>()) image.raycastTarget = false;
        GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

        // Start from the raised card, not from its resting place in the fan.
        EndPreview();
        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;
        Vector3 scale = transform.localScale;

        if (visualCanvas != null)
        {
            visualRaycaster.enabled = false;
            visualCanvas.overrideSorting = false;
        }

        transform.SetParent(slot, false);
        transform.SetPositionAndRotation(position, rotation);
        transform.localScale = scale;

        float fit = Mathf.Min(slot.rect.width / Size.x, slot.rect.height / Size.y);
        SetRestingPose(Vector2.zero, 0f, 0f, fit);
    }

    /// <summary>Glides a card on the board to a position relative to the slot it is in.</summary>
    public void SetSlotOffset(Vector2 offset) => SetRestingPose(offset, 0f, 0f, restingScale);

    private void OnDisable()
    {
        isPointedAt = false;
        isDragged = false;
    }

    private void Update()
    {
        bool isAtDragPosition = isDragged || isWaiting;
        Vector3 position = isAtDragPosition ? new Vector3(dragPosition.x, dragPosition.y, restingPosition.z) : restingPosition;
        Quaternion rotation = isAtDragPosition ? Quaternion.identity : restingRotation;
        float scale = isAtDragPosition ? DragScale : restingScale;

        float step = 1f - Mathf.Exp(-(isAtDragPosition ? HoverSpeed : moveSpeed) * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, position, step);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, rotation, step);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, step);

        if (isReturning && !isWaiting && (transform.localPosition - restingPosition).sqrMagnitude < 1f) isReturning = false;

        if (visualCanvas != null) UpdateCanvas();
    }

    private void UpdateCanvas()
    {
        if (!isOnBoard)
        {
            UpdatePreview(1f - Mathf.Exp(-HoverSpeed * Time.deltaTime));
            return;
        }

        // Dragged over the other slots, until it is back in its own.
        visualCanvas.overrideSorting = isDragged || isReturning;
        if (visualCanvas.overrideSorting) visualCanvas.sortingOrder = PreviewSortingOrder;
    }

    private void UpdatePreview(float step)
    {
        previewAmount = Mathf.Lerp(previewAmount, isPointedAt ? 1f : 0f, step);
        if (!isPointedAt && previewAmount < 0.001f) previewAmount = 0f;

        // A dragged card stays above the board until it is back in its place.
        visualCanvas.overrideSorting = previewAmount > 0f || isDragged || isReturning;
        if (visualCanvas.overrideSorting) visualCanvas.sortingOrder = PreviewSortingOrder + (isPointedAt || isDragged ? 1 : 0);
        visualRaycaster.enabled = isPointedAt;

        // Upright, full size and fully on screen, converted into this card's tilted space.
        float scale = Mathf.Max(transform.localScale.x, 0.01f);
        Quaternion upright = Quaternion.Inverse(transform.localRotation);
        var previewPosition = new Vector3(transform.localPosition.x, PreviewBottom + Size.y * PreviewScale * 0.5f, transform.localPosition.z);
        Vector3 offset = upright * (previewPosition - transform.localPosition) / scale;

        visual.localPosition = Vector3.Lerp(Vector3.zero, offset, previewAmount);
        visual.localRotation = Quaternion.Slerp(Quaternion.identity, upright, previewAmount);
        visual.localScale = Vector3.Lerp(Vector3.one, Vector3.one * (PreviewScale / scale), previewAmount);
    }
}
