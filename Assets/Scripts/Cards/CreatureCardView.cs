using TMPro;
using UnityEngine;

/// <summary>
/// Shows a creature on the card prefab. Call Display to show a creature's printed values,
/// then the Set methods when a value changes during a match.
/// </summary>
public class CreatureCardView : MonoBehaviour
{
    [SerializeField, Tooltip("Creature shown on start. Can be left empty and set with Display.")]
    private CreatureCardData data;

    [Header("Card Parts")]
    [SerializeField] private UnityEngine.UI.Image splashArt;
    [SerializeField] private UnityEngine.UI.Image domainIcon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text creatureTypeText;
    [SerializeField] private TMP_Text manaCostText;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text healthText;

    [Header("Changed Stats")]
    [SerializeField, Tooltip("Attack or health above the printed value.")]
    private Color raisedStatColor = new Color(0.3f, 1f, 0.35f);
    [SerializeField, Tooltip("Attack or health below the printed value.")]
    private Color loweredStatColor = new Color(1f, 0.2f, 0.2f);

    private bool hasDisplayed;
    private Color printedAttackColor;
    private Color printedHealthColor;

    public CreatureCardData Data => data;

    /// <summary>The attack shown on the card now, which can differ from the printed value.</summary>
    public int Attack { get; private set; }

    /// <summary>The health shown on the card now, which can differ from the printed value.</summary>
    public int Health { get; private set; }

    private void Awake()
    {
        // A card filled in while inactive wakes up later; don't reset its values.
        if (!hasDisplayed && data != null) Display(data);
    }

    /// <summary>Shows a creature's printed values, replacing whatever was on the card.</summary>
    public void Display(CreatureCardData creature)
    {
        if (creature == null)
        {
            Debug.LogError("Cannot display a card without creature data.", this);
            return;
        }

        if (!hasDisplayed)
        {
            printedAttackColor = attackText.color;
            printedHealthColor = healthText.color;
        }

        data = creature;
        hasDisplayed = true;
        nameText.text = creature.CreatureName;
        creatureTypeText.text = creature.CreatureType;
        SetSprite(splashArt, creature.SplashArt);
        SetSprite(domainIcon, creature.DomainIcon);
        SetManaCost(creature.ManaCost);
        SetAttack(creature.Attack);
        SetHealth(creature.Health);
    }

    public void SetManaCost(int value) => manaCostText.text = value.ToString();

    /// <summary>Shows the creature's current attack, in green or red when it is above or below the printed value.</summary>
    public void SetAttack(int value)
    {
        Attack = value;
        ShowStat(attackText, value, data.Attack, printedAttackColor);
    }

    /// <summary>Shows the creature's current health, in green or red when it is above or below the printed value.</summary>
    public void SetHealth(int value)
    {
        Health = value;
        ShowStat(healthText, value, data.Health, printedHealthColor);
    }

    private void ShowStat(TMP_Text text, int value, int printedValue, Color printedColor)
    {
        text.text = value.ToString();
        text.color = value > printedValue ? raisedStatColor : value < printedValue ? loweredStatColor : printedColor;
    }

    // An Image with no sprite draws a white box, so hide it instead.
    private static void SetSprite(UnityEngine.UI.Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

#if UNITY_EDITOR
    // Preview the assigned creature on cards placed in a scene.
    private void OnValidate()
    {
        if (Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this)) return;

        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying && data != null && healthText != null) Display(data);
        };
    }
#endif
}
