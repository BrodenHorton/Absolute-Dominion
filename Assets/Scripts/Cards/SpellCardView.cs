using TMPro;
using UnityEngine;

/// <summary>
/// Shows a spell on the card prefab. Call Display to show a spell's printed values,
/// then the Set methods when a value changes during a match.
/// </summary>
public class SpellCardView : MonoBehaviour
{
    [SerializeField, Tooltip("Spell shown on start. Can be left empty and set with Display.")]
    private SpellCardData data;

    [Header("Card Parts")]
    [SerializeField] private UnityEngine.UI.Image splashArt;
    [SerializeField] private UnityEngine.UI.Image domainIcon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text manaCostText;
    [SerializeField] private TMP_Text effectText;

    private bool hasDisplayed;

    public SpellCardData Data => data;

    private void Awake()
    {
        // A card filled in while inactive wakes up later; don't reset its values.
        if (!hasDisplayed && data != null) Display(data);
    }

    /// <summary>Shows a spell's printed values, replacing whatever was on the card.</summary>
    public void Display(SpellCardData spell)
    {
        if (spell == null)
        {
            Debug.LogError("Cannot display a card without spell data.", this);
            return;
        }

        data = spell;
        hasDisplayed = true;
        nameText.text = spell.SpellName;
        SetSprite(splashArt, spell.SplashArt);
        SetSprite(domainIcon, spell.DomainIcon);
        SetManaCost(spell.ManaCost);
        SetEffectText(spell.EffectText);
    }

    public void SetManaCost(int value) => manaCostText.text = value.ToString();

    public void SetEffectText(string value) => effectText.text = value;

    // An Image with no sprite draws a white box, so hide it instead.
    private static void SetSprite(UnityEngine.UI.Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

#if UNITY_EDITOR
    // Preview the assigned spell on cards placed in a scene.
    private void OnValidate()
    {
        if (Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this)) return;

        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying && data != null && effectText != null) Display(data);
        };
    }
#endif
}
