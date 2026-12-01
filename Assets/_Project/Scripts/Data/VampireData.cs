using UnityEngine;

/// <summary>
/// Datos de balance del Vampiro (ScriptableObject).
/// Crear desde: clic derecho > Create > Infinity Castle > Vampire Data
/// </summary>
[CreateAssetMenu(fileName = "VampireData", menuName = "Infinity Castle/Vampire Data")]
public class VampireData : ScriptableObject
{
    [Header("Vida por encuentro")]
    public int firstEncounterHealth = 600;
    public int secondEncounterHealth = 200;

    [Header("Fases")]
    [Tooltip("Fracción de vida a la que se dispara la derrota guionizada (solo primer encuentro)")]
    [Range(0.05f, 0.95f)] public float scriptedLossThreshold = 0.7f;
    [Tooltip("Fracción de vida a la que empieza la fase 2")]
    [Range(0.05f, 0.95f)] public float phase2Threshold = 0.5f;

    [Header("Movimiento")]
    public float moveSpeed = 4.5f;
    public float approachMaxTime = 1f;
    public float actionCooldown = 0.55f;
    public float phase2ActionCooldown = 0.3f;

    [Header("Contacto")]
    [Tooltip("Daño al tocar al Vampiro")]
    public int contactDamage = 2;
    public float contactInterval = 0.7f;

    [Header("Zarpazo (cuerpo a cuerpo)")]
    public int meleeDamage = 2;
    public float meleeRange = 3.6f;
    public float meleeWindup = 0.35f;
    public float meleeDuration = 0.25f;

    [Header("Orbe de sangre (a distancia)")]
    public int projectileDamage = 2;
    public float projectileSpeed = 11f;
    public float castWindup = 0.35f;
    public int phase2ProjectileCount = 4;
    public float projectileInterval = 0.18f;

    [Header("Teletransporte (fase 2)")]
    public float teleportOutTime = 0.4f;
    public float teleportDistance = 3f;
}
