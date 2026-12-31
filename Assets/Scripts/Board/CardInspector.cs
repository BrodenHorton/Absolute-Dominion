using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Shows one card large in the middle of the screen. The see-through background covers the board and
/// catches every click, so nothing behind it responds. Escape or a click off the card closes it.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Image))]
public class CardInspector : MonoBehaviour, IPointerClickHandler
{
    [SerializeField, Tooltip("The card is placed here, at this object's scale. Catches clicks on the card so they don't close the view.")]
    private RectTransform cardHolder;

    private RectTransform shownCard;

    /// <summary>Opens the view with a card made for it, which is destroyed when the view closes.</summary>
    public void Show(RectTransform card)
    {
        RemoveCard();
        shownCard = card;
        card.SetParent(cardHolder, false);
        card.anchoredPosition = Vector2.zero;
        gameObject.SetActive(true);

        // Otherwise Enter could still press the last clicked button.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        RemoveCard();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Clicks on the card also arrive here, from the holder below this object.
        bool isOnBackground = eventData.pointerPressRaycast.gameObject == gameObject
            && eventData.pointerCurrentRaycast.gameObject == gameObject;
        if (isOnBackground) Close();
    }

    private void Update()
    {
        // The debug command line turns the event system off while it is open. Escape then belongs to it.
        if (EventSystem.current == null) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void RemoveCard()
    {
        if (shownCard != null) Destroy(shownCard.gameObject);
        shownCard = null;
    }
}
