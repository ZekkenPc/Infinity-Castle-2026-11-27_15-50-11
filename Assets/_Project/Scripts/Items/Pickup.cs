using UnityEngine;

public enum PickupType { Coin, Xp, Weapon, Arrows }

/// <summary>
/// Objeto recogible: moneda, XP o arma. Cae al suelo, gira, y se recoge al acercarse.
/// Las monedas y la XP son atraídas hacia el jugador (efecto imán).
/// La detección usa consultas de física, por lo que el objeto puede estar en una
/// capa "Pickup" que solo colisione con el suelo.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Pickup : MonoBehaviour
{
    [Header("Qué es")]
    [SerializeField] private PickupType type = PickupType.Coin;
    [SerializeField] private int amount = 1;
    [SerializeField] private int scoreValue = 0;
    [SerializeField] private WeaponData weapon;

    [Header("Recolección")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private float collectRadius = 0.6f;
    [SerializeField] private float collectDelay = 0.5f;

    [Header("Imán (0 = desactivado)")]
    [SerializeField] private float magnetRange = 3f;
    [SerializeField] private float magnetSpeed = 12f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 120f;

    private Rigidbody2D rb;
    private float age;
    private bool collected;
    private float baseGravity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseGravity = rb.gravityScale;
    }

    private void Update()
    {
        if (visual != null)
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        age += Time.deltaTime;
        if (age < collectDelay || collected) return;

        // ¿El jugador está lo bastante cerca para recogerlo?
        Collider2D hit = Physics2D.OverlapCircle(transform.position, collectRadius, playerLayer);
        if (hit != null && IsPlayerAlive(hit))
        {
            Collect(hit);
            return;
        }

        // Imán hacia el jugador
        if (magnetRange > 0f)
        {
            Collider2D near = Physics2D.OverlapCircle(transform.position, magnetRange, playerLayer);
            if (near != null && IsPlayerAlive(near))
            {
                rb.gravityScale = 0f;
                Vector2 dir = ((Vector2)near.bounds.center - (Vector2)transform.position).normalized;
                rb.linearVelocity = dir * magnetSpeed;
            }
            else
            {
                rb.gravityScale = baseGravity;
            }
        }
    }

    private static bool IsPlayerAlive(Collider2D col)
    {
        Health h = col.GetComponentInParent<Health>();
        return h != null && !h.IsDead;
    }

    private void Collect(Collider2D playerCol)
    {
        collected = true;
        GameManager gm = GameManager.Instance;

        switch (type)
        {
            case PickupType.Coin:
                gm.AddCoins(amount);
                break;

            case PickupType.Xp:
                gm.AddXp(amount);
                break;

            case PickupType.Arrows:
                gm.AddArrows(amount);
                gm.ShowMessage($"+{amount} flechas");
                break;

            case PickupType.Weapon:
                PlayerCombat combat = playerCol.GetComponentInParent<PlayerCombat>();
                if (combat != null && weapon != null)
                {
                    combat.SetWeapon(weapon);
                    gm.ShowMessage($"Arma: {weapon.weaponName}");
                }
                break;
        }

        if (scoreValue > 0) gm.AddScore(scoreValue);
        Destroy(gameObject);
    }

    // ---- Configuración desde otros scripts ----

    public void SetAmount(int value) => amount = value;
    public void SetWeapon(WeaponData value) => weapon = value;

    /// <summary>Lanza el objeto hacia arriba al soltarse de un enemigo.</summary>
    public void Pop(Vector2 velocity)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = velocity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, collectRadius);
        if (magnetRange > 0f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, magnetRange);
        }
    }
}
