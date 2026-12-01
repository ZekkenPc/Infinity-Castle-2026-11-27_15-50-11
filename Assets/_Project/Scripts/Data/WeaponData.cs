using UnityEngine;

public enum WeaponType { Melee, Bow }

/// <summary>
/// Datos de un arma (ScriptableObject). Crear desde:
/// clic derecho > Create > Infinity Castle > Weapon
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Infinity Castle/Weapon")]
public class WeaponData : ScriptableObject
{
    public string weaponName = "Espada";
    public WeaponType type = WeaponType.Melee;
    public int damage = 12;
    [Tooltip("Segundos entre ataques")]
    public float cooldown = 0.45f;

    [Header("Cuerpo a cuerpo")]
    [Tooltip("Alcance horizontal del golpe")]
    public float range = 1.3f;
    [Tooltip("Altura de la zona de golpe")]
    public float height = 1.4f;
    [Tooltip("Segundos de preparación antes de que el golpe haga daño (armas lentas)")]
    public float windup = 0f;
    [Tooltip("Segundos que se ve el golpe")]
    public float attackDuration = 0.12f;

    [Header("Arco")]
    public float projectileSpeed = 16f;
}
