using UnityEngine;

/// <summary>A glow behind a card's border that fades in and out. Hidden until shown.</summary>
[RequireComponent(typeof(UnityEngine.UI.Image))]
public class CardGlow : MonoBehaviour
{
    [SerializeField, Min(0f)] private float fadeDuration = 0.15f;

    private UnityEngine.UI.Image image;
    private float shownAlpha;
    private bool isShown;

    private void Awake()
    {
        image = GetComponent<UnityEngine.UI.Image>();
        shownAlpha = image.color.a;
        SetAlpha(0f);
    }

    public void SetShown(bool shown) => isShown = shown;

    private void Update()
    {
        float target = isShown ? shownAlpha : 0f;
        if (Mathf.Approximately(image.color.a, target)) return;

        float step = fadeDuration > 0f ? Time.deltaTime / fadeDuration : 1f;
        SetAlpha(Mathf.MoveTowards(image.color.a, target, step));
    }

    private void SetAlpha(float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
        image.enabled = alpha > 0f;
    }
}
