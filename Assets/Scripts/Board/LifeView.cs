using TMPro;
using UnityEngine;

/// <summary>Shows one player's life points.</summary>
public class LifeView : MonoBehaviour
{
    [SerializeField] private TMP_Text lifeText;

    public void Show(int life) => lifeText.text = life.ToString();
}
