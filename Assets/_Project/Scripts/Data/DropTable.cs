using UnityEngine;

/// <summary>
/// Tabla de drops de un enemigo (ScriptableObject).
/// Crear desde: clic derecho > Create > Infinity Castle > Drop Table
/// </summary>
[CreateAssetMenu(fileName = "Drops_Base", menuName = "Infinity Castle/Drop Table")]
public class DropTable : ScriptableObject
{
    [Header("Monedas")]
    public int coinMin = 1;
    public int coinMax = 5;

    [Header("Experiencia")]
    public int xpAmount = 15;

    [Header("Armas")]
    [Range(0f, 1f)] public float weaponDropChance = 0.15f;
    public WeaponData[] possibleWeapons;

    [Header("Flechas (solo si el jugador lleva un arco)")]
    [Range(0f, 1f)] public float arrowDropChance = 0.3f;
    public int arrowAmount = 3;
}
