using TMPro;
using UnityEngine;

/// <summary>
/// Shows a domain on the card prefab. Call Display to show a domain's printed values,
/// then SetManaCost if its cost changes during a match.
/// </summary>
public class DomainCardView : MonoBehaviour
{
    [SerializeField, Tooltip("Domain shown on start. Can be left empty and set with Display.")]
    private DomainCardData data;

    [Header("Card Parts")]
    [SerializeField] private UnityEngine.UI.Image splashArt;
    [SerializeField] private UnityEngine.UI.Image domainIcon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text manaCostText;

    private bool hasDisplayed;

    public DomainCardData Data => data;

    private void Awake()
    {
        // A card filled in while inactive wakes up later; don't reset its values.
        if (!hasDisplayed && data != null) Display(data);
    }

    /// <summary>Shows a domain's printed values, replacing whatever was on the card.</summary>
    public void Display(DomainCardData domain)
    {
        if (domain == null)
        {
            Debug.LogError("Cannot display a card without domain data.", this);
            return;
        }

        data = domain;
        hasDisplayed = true;
        nameText.text = domain.DomainName;
        SetSprite(splashArt, domain.SplashArt);
        SetSprite(domainIcon, domain.DomainIcon);
        SetManaCost(domain.ManaCost);
    }

    public void SetManaCost(int value) => manaCostText.text = value.ToString();

    // An Image with no sprite draws a white box, so hide it instead.
    private static void SetSprite(UnityEngine.UI.Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

#if UNITY_EDITOR
    // Preview the assigned domain on cards placed in a scene.
    private void OnValidate()
    {
        if (Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this)) return;

        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying && data != null && manaCostText != null) Display(data);
        };
    }
#endif
}
