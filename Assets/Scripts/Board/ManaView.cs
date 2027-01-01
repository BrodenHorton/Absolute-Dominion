using TMPro;
using UnityEngine;

/// <summary>Shows one player's mana and spell mana as numbers and lit pips.</summary>
public class ManaView : MonoBehaviour
{
    [Header("Mana")]
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private UnityEngine.UI.Image[] manaPips;
    [SerializeField] private Sprite manaPipFull;
    [SerializeField] private Sprite manaPipEmpty;

    [Header("Spell Mana")]
    [SerializeField] private TMP_Text spellManaText;
    [SerializeField] private UnityEngine.UI.Image[] spellManaPips;
    [SerializeField] private Sprite spellManaPipFull;
    [SerializeField] private Sprite spellManaPipEmpty;

    public void Show(int mana, int spellMana)
    {
        manaText.text = mana.ToString();
        spellManaText.text = spellMana.ToString();
        LightPips(manaPips, mana, manaPipFull, manaPipEmpty);
        LightPips(spellManaPips, spellMana, spellManaPipFull, spellManaPipEmpty);
    }

    private static void LightPips(UnityEngine.UI.Image[] pips, int litCount, Sprite full, Sprite empty)
    {
        for (int i = 0; i < pips.Length; i++) pips[i].sprite = i < litCount ? full : empty;
    }
}
