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
    public float moveSpeed = 3.5f;
    public float approachMaxTime = 1.5f;
    public float actionCooldown = 1.2f;
    public float phase2ActionCooldown = 0.8f;

    [Header("Zarpazo (cuerpo a cuerpo)")]
    public int meleeDamage = 1;
    public float meleeRange = 1.6f;
    public float meleeWindup = 0.7f;
    public float meleeDuration = 0.2f;

    [Header("Orbe de sangre (a distancia)")]
    public int projectileDamage = 1;
    public float projectileSpeed = 7f;
    public float castWindup = 0.6f;
    public int phase2ProjectileCount = 3;
    public float projectileInterval = 0.3f;

    [Header("Teletransporte (fase 2)")]
    public float teleportOutTime = 0.5f;
    public float teleportDistance = 3f;
}
