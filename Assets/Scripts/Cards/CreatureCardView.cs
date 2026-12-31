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

    private bool hasDisplayed;

    public CreatureCardData Data => data;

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

    public void SetAttack(int value) => attackText.text = value.ToString();

    public void SetHealth(int value) => healthText.text = value.ToString();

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
