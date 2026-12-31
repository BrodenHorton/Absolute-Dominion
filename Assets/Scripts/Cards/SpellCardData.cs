using UnityEngine;

/// <summary>
/// The printed values of a spell card. Create one asset per spell.
/// Treat as read-only at runtime; changes during a match belong on the match's own state.
/// </summary>
[CreateAssetMenu(fileName = "NewSpell", menuName = "Absolute Dominion/Spell Card")]
public class SpellCardData : CardData
{
    [SerializeField] private string spellName;
    [SerializeField, Min(0)] private int manaCost;
    [SerializeField, TextArea(2, 5), Tooltip("Rules text. Supports TextMeshPro tags such as <b> and <color>.")]
    private string effectText;

    [Header("Art")]
    [SerializeField, Tooltip("Use square art, such as 1200x1200. Other shapes are stretched, and the corners are hidden by the circle.")]
    private Sprite splashArt;
    [SerializeField] private Sprite domainIcon;

    public string SpellName => spellName;
    public override int ManaCost => manaCost;
    public string EffectText => effectText;
    public Sprite SplashArt => splashArt;
    public Sprite DomainIcon => domainIcon;
}
