using UnityEngine;

/// <summary>
/// Estadísticas de un enemigo (ScriptableObject). En la beta todos los enemigos
/// comparten el mismo asset; cada uno puede tener el suyo más adelante.
/// Crear desde: clic derecho > Create > Infinity Castle > Enemy Data
/// </summary>
[CreateAssetMenu(fileName = "EnemyData_Base", menuName = "Infinity Castle/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Vida y puntaje")]
    public int maxHealth = 30;
    public int scoreValue = 100;

    [Header("Movimiento")]
    public float moveSpeed = 2.5f;
    [Tooltip("Multiplicador de velocidad al patrullar")]
    public float patrolSpeedMultiplier = 0.5f;
    [Tooltip("Distancia máxima a cada lado desde donde apareció")]
    public float patrolDistance = 4f;

    [Header("Detección")]
    public float detectionRange = 8f;
    [Tooltip("Diferencia de altura máxima para ver al jugador")]
    public float verticalSight = 2.5f;

    [Header("Ataque")]
    public int damage = 1;
    [Tooltip("Alcance del golpe, medido desde el borde del cuerpo")]
    public float attackRange = 1.1f;
    [Tooltip("Aviso visual antes de golpear (el jugador puede esquivar)")]
    public float attackWindup = 0.6f;
    public float attackDuration = 0.2f;
    public float attackCooldown = 1.2f;

    [Header("Contacto")]
    [Tooltip("Daño al tocar al jugador (sin atacar)")]
    public int contactDamage = 1;
    [Tooltip("Segundos mínimos entre daños por contacto")]
    public float contactInterval = 0.7f;

    [Header("Reacción al daño")]
    public float hurtTime = 0.25f;
    public Vector2 knockback = new Vector2(3f, 3f);
}
