using UnityEngine;

/// <summary>
/// The printed values of a domain card. Create one asset per domain card.
/// Treat as read-only at runtime; changes during a match belong on the match's own state.
/// </summary>
[CreateAssetMenu(fileName = "NewDomain", menuName = "Absolute Dominion/Domain Card")]
public class DomainCardData : CardData
{
    [SerializeField] private string domainName;
    [SerializeField, Min(0)] private int manaCost;

    [Header("Art")]
    [SerializeField, Tooltip("Use 5:7 art, such as 1200x1680. Other shapes are stretched.")]
    private Sprite splashArt;
    [SerializeField] private Sprite domainIcon;

    public string DomainName => domainName;
    public override int ManaCost => manaCost;
    public Sprite SplashArt => splashArt;
    public Sprite DomainIcon => domainIcon;
}
