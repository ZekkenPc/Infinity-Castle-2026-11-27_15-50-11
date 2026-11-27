using UnityEngine;

/// <summary>
/// Datos de un arma (ScriptableObject). Crear desde:
/// clic derecho > Create > Infinity Castle > Weapon
/// </summary>
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Infinity Castle/Weapon")]
public class WeaponData : ScriptableObject
{
    public string weaponName = "Espada";
    public int damage = 12;
    [Tooltip("Alcance horizontal del golpe")]
    public float range = 1.3f;
    [Tooltip("Altura de la zona de golpe")]
    public float height = 1.4f;
    [Tooltip("Segundos entre ataques")]
    public float cooldown = 0.45f;
    [Tooltip("Segundos que se ve el golpe")]
    public float attackDuration = 0.12f;
}
