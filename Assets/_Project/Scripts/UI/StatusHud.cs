using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra pociones, armadura, flechas, maná y habilidades de movilidad.
/// Se agrega al Canvas junto al HudController.
/// </summary>
public class StatusHud : MonoBehaviour
{
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerMana playerMana;

    [Header("Textos")]
    [SerializeField] private TMP_Text potionsText;
    [SerializeField] private TMP_Text armorText;
    [SerializeField] private TMP_Text arrowsText;
    [SerializeField] private TMP_Text abilitiesText;

    [Header("Maná")]
    [Tooltip("Image de tipo Filled (Horizontal)")]
    [SerializeField] private Image manaFill;
    [SerializeField] private TMP_Text manaText;

    private void OnEnable()
    {
        GameManager gm = GameManager.Instance;
        gm.OnPotionsChanged += UpdatePotions;
        gm.OnArrowsChanged += UpdateArrows;
        gm.OnAbilityUnlocked += HandleAbilityUnlocked;

        if (playerHealth != null) playerHealth.OnArmorChanged += UpdateArmor;
        if (playerMana != null) playerMana.OnManaChanged += UpdateMana;
    }

    private void OnDisable()
    {
        if (GameManager.HasInstance)
        {
            GameManager gm = GameManager.Instance;
            gm.OnPotionsChanged -= UpdatePotions;
            gm.OnArrowsChanged -= UpdateArrows;
            gm.OnAbilityUnlocked -= HandleAbilityUnlocked;
        }

        if (playerHealth != null) playerHealth.OnArmorChanged -= UpdateArmor;
        if (playerMana != null) playerMana.OnManaChanged -= UpdateMana;
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        UpdatePotions(gm.Potions);
        UpdateArrows(gm.Arrows);
        if (playerHealth != null) UpdateArmor(playerHealth.Armor);
        if (playerMana != null) UpdateMana(playerMana.Current, playerMana.Max);
        RefreshAbilities();
    }

    private void UpdatePotions(int v) { if (potionsText != null) potionsText.text = $"Pociones: {v} (R)"; }
    private void UpdateArmor(int v) { if (armorText != null) armorText.text = $"Armadura: {v}"; }
    private void UpdateArrows(int v) { if (arrowsText != null) arrowsText.text = $"Flechas: {v}"; }

    private void UpdateMana(float current, int max)
    {
        if (manaFill != null) manaFill.fillAmount = max > 0 ? current / max : 0f;
        if (manaText != null) manaText.text = $"Maná: {Mathf.FloorToInt(current)}/{max}";
    }

    private void HandleAbilityUnlocked(Ability a) => RefreshAbilities();

    private void RefreshAbilities()
    {
        if (abilitiesText == null) return;

        GameManager gm = GameManager.Instance;
        List<string> names = new List<string>();

        if (gm.IsAbilityUnlocked(Ability.Dash)) names.Add("Dash");
        if (gm.IsAbilityUnlocked(Ability.DoubleJump)) names.Add("Doble salto");
        if (gm.IsAbilityUnlocked(Ability.WallGrab)) names.Add("Agarre de pared");
        if (gm.IsAbilityUnlocked(Ability.WallJump)) names.Add("Salto de pared");

        abilitiesText.text = names.Count > 0 ? "Movilidad: " + string.Join(", ", names) : "Movilidad: ninguna";
    }
}
