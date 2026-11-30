using UnityEngine;

public enum ShopItemType { Weapon, Potion, Armor, Arrows }

/// <summary>
/// Artículo de la tienda (ScriptableObject). Crear desde:
/// clic derecho > Create > Infinity Castle > Shop Item
/// </summary>
[CreateAssetMenu(fileName = "NewShopItem", menuName = "Infinity Castle/Shop Item")]
public class ShopItemData : ScriptableObject
{
    public string itemName = "Artículo";
    [TextArea] public string description;
    public ShopItemType type = ShopItemType.Weapon;
    public int price = 10;

    [Tooltip("Solo para armas")]
    public WeaponData weapon;

    [Tooltip("Cantidad que entrega (pociones) o puntos de armadura")]
    public int amount = 1;

    [Tooltip("Piso más alto que debe haberse alcanzado para que aparezca (0 = siempre)")]
    public int minFloorReached = 0;
}
