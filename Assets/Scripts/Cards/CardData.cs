using UnityEngine;

/// <summary>Base for every kind of card, so decks and hands can hold a mix of them.</summary>
public abstract class CardData : ScriptableObject
{
    public abstract int ManaCost { get; }
}
