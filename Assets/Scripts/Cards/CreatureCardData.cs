using UnityEngine;

/// <summary>
/// The printed values of a creature card. Create one asset per creature.
/// Treat as read-only at runtime; changes during a match belong on the match's own state.
/// </summary>
[CreateAssetMenu(fileName = "NewCreature", menuName = "Absolute Dominion/Creature Card")]
public class CreatureCardData : CardData
{
    [SerializeField] private string creatureName;
    [SerializeField] private string creatureType;
    [SerializeField, Min(0)] private int manaCost;
    [SerializeField, Min(0)] private int attack;
    [SerializeField, Min(1)] private int health = 1;

    [Header("Art")]
    [SerializeField, Tooltip("Use 5:7 art, such as 1200x1680. Other shapes are stretched.")]
    private Sprite splashArt;
    [SerializeField] private Sprite domainIcon;

    public string CreatureName => creatureName;
    public string CreatureType => creatureType;
    public override int ManaCost => manaCost;
    public int Attack => attack;
    public int Health => health;
    public Sprite SplashArt => splashArt;
    public Sprite DomainIcon => domainIcon;
}
