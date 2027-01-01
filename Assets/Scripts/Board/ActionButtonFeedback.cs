using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hover glow and press sound for the board's round action button.
/// Game logic should subscribe to the Button's onClick; this only handles feedback.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Button), typeof(AudioSource))]
public class ActionButtonFeedback : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISubmitHandler, ICanvasRaycastFilter
{
    [Header("Glow")]
    [SerializeField] private UnityEngine.UI.Graphic glow;
    [SerializeField, Range(0f, 1f)] private float hoverGlowAlpha = 1f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.15f;

    [Header("Sound")]
    [SerializeField] private AudioClip pressSound;
    [SerializeField, Range(0f, 1f)] private float pressVolume = 0.8f;

    private UnityEngine.UI.Button button;
    private AudioSource audioSource;
    private bool isHovered;

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        audioSource = GetComponent<AudioSource>();
        SetGlowAlpha(0f);
    }

    private void OnDisable()
    {
        isHovered = false;
        SetGlowAlpha(0f);
    }

    private void Update()
    {
        if (glow == null) return;

        float target = isHovered && button.IsInteractable() ? hoverGlowAlpha : 0f;
        float current = glow.color.a;
        if (Mathf.Approximately(current, target)) return;

        float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
        SetGlowAlpha(Mathf.MoveTowards(current, target, step));
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) PlayPressSound();
    }

    // Keyboard or gamepad activation.
    public void OnSubmit(BaseEventData eventData) => PlayPressSound();

    // The image is square but the button is round, so ignore the corners.
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        var rectTransform = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
            return false;

        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        return (local - rect.center).sqrMagnitude <= radius * radius;
    }

    private void PlayPressSound()
    {
        if (pressSound != null && button.IsInteractable()) audioSource.PlayOneShot(pressSound, pressVolume);
    }

    private void SetGlowAlpha(float alpha)
    {
        if (glow == null) return;
        Color color = glow.color;
        color.a = alpha;
        glow.color = color;
    }
}
