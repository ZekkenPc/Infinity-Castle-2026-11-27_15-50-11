using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[Serializable]
public class AbilityOffer
{
    public Ability ability = Ability.Dash;
    public string displayName = "Dash";
    public int xpCost = 100;
}

/// <summary>
/// Tienda del lobby: equipo con monedas y mejoras de movilidad con XP.
/// Las opciones se crean por código a partir de las listas del Inspector.
/// </summary>
public class ShopUI : MonoBehaviour
{
    [Header("Contenido")]
    [SerializeField] private ShopItemData[] items;
    [SerializeField] private AbilityOffer[] abilityOffers;

    [Header("Interfaz")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Transform listContainer;
    [Tooltip("Botón de plantilla (desactivado) con un TMP_Text hijo")]
    [SerializeField] private Button buttonTemplate;
    [Tooltip("Texto de plantilla (desactivado) para los títulos de sección")]
    [SerializeField] private TMP_Text headerTemplate;
    [SerializeField] private TMP_Text balanceText;

    [Header("Jugador")]
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Health playerHealth;

    public bool IsOpen { get; private set; }

    private readonly List<GameObject> spawned = new List<GameObject>();
    private InputAction closeAction;

    private void Awake()
    {
        closeAction = new InputAction("CloseShop", InputActionType.Button);
        closeAction.AddBinding("<Keyboard>/escape");
        closeAction.AddBinding("<Gamepad>/buttonEast");

        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() => closeAction.Enable();
    private void OnDisable() => closeAction.Disable();

    private void Update()
    {
        if (IsOpen && closeAction.WasPressedThisFrame()) Close();
    }

    public void Open()
    {
        IsOpen = true;
        panel.SetActive(true);
        Rebuild();
    }

    public void Close()
    {
        IsOpen = false;
        panel.SetActive(false);
    }

    // ---------------- Construcción de la lista ----------------

    private void Rebuild()
    {
        foreach (GameObject go in spawned)
            if (go != null) Destroy(go);
        spawned.Clear();

        GameManager gm = GameManager.Instance;

        if (balanceText != null)
            balanceText.text = $"Monedas: {gm.Coins}    XP: {gm.Xp}";

        AddHeader("EQUIPO (monedas)");
        foreach (ShopItemData item in items)
        {
            if (item == null || gm.MaxFloorReached < item.minFloorReached) continue;

            bool equipped = item.type == ShopItemType.Weapon && playerCombat != null && playerCombat.CurrentWeapon == item.weapon;
            string price = item.price <= 0 ? "gratis" : $"{item.price} monedas";
            string label = equipped ? $"{item.itemName} (equipada)" : $"{item.itemName}: {price}";

            ShopItemData captured = item;
            AddButton(label, !equipped && gm.Coins >= item.price, () => BuyItem(captured));
        }

        AddHeader("HABILIDADES (XP)");
        bool anyAbility = false;
        foreach (AbilityOffer offer in abilityOffers)
        {
            if (gm.IsAbilityUnlocked(offer.ability)) continue;
            anyAbility = true;

            AbilityOffer captured = offer;
            AddButton($"{offer.displayName}: {offer.xpCost} XP", gm.Xp >= offer.xpCost, () => BuyAbility(captured));
        }
        if (!anyAbility) AddHeader("(todas desbloqueadas)");

        AddButton("Cerrar (Esc)", true, Close);
    }

    private void AddHeader(string text)
    {
        TMP_Text header = Instantiate(headerTemplate, listContainer);
        header.gameObject.SetActive(true);
        header.text = text;
        spawned.Add(header.gameObject);
    }

    private void AddButton(string label, bool interactable, UnityEngine.Events.UnityAction onClick)
    {
        Button button = Instantiate(buttonTemplate, listContainer);
        button.gameObject.SetActive(true);
        button.interactable = interactable;
        button.onClick.AddListener(onClick);

        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        if (text != null) text.text = label;

        spawned.Add(button.gameObject);
    }

    // ---------------- Compras ----------------

    private void BuyItem(ShopItemData item)
    {
        GameManager gm = GameManager.Instance;
        if (!gm.SpendCoins(item.price))
        {
            gm.ShowMessage("No tienes suficientes monedas.");
            return;
        }

        switch (item.type)
        {
            case ShopItemType.Weapon:
                if (playerCombat != null && item.weapon != null) playerCombat.SetWeapon(item.weapon);
                break;

            case ShopItemType.Potion:
                gm.AddPotions(item.amount);
                break;

            case ShopItemType.Armor:
                gm.SetRunArmor(item.amount);
                if (playerHealth != null) playerHealth.SetArmor(item.amount);
                break;

            case ShopItemType.Arrows:
                gm.AddArrows(item.amount);
                break;
        }

        gm.ShowMessage($"Compraste: {item.itemName}");
        gm.Save();
        Rebuild();
    }

    private void BuyAbility(AbilityOffer offer)
    {
        GameManager gm = GameManager.Instance;
        if (!gm.SpendXp(offer.xpCost))
        {
            gm.ShowMessage("No tienes suficiente XP.");
            return;
        }

        gm.UnlockAbility(offer.ability);
        gm.ShowMessage($"Habilidad desbloqueada: {offer.displayName}");
        gm.Save();
        Rebuild();
    }
}
