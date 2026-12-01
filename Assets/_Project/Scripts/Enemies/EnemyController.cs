using System;
using UnityEngine;

/// <summary>
/// Enemigo base (Bloque 4). Máquina de estados:
/// Patrulla -> Persecución -> Aviso (windup) -> Ataque -> Enfriamiento.
/// Todos los enemigos de la beta usan este script con el mismo EnemyData;
/// cada prefab solo cambia de nombre, castillo y apariencia.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(Collider2D))]
public class EnemyController : MonoBehaviour
{
    public enum State { Patrol, Chase, Windup, Attack, Cooldown, Hurt, Dead }

    [Header("Identidad (para el libro y los textos educativos)")]
    [SerializeField] private string displayName = "Enemigo";
    [SerializeField] private string castleName = "Castillo";

    [Header("Datos")]
    [SerializeField] private EnemyData data;

    [Header("Referencias")]
    [SerializeField] private Transform visual;
    [Tooltip("Tajo visual (gris). Si está asignado, reemplaza al cubo de ataque.")]
    [SerializeField] private SlashEffect slashEffect;
    [Tooltip("Cubo sin collider que muestra el golpe (solo si no hay tajo)")]
    [SerializeField] private GameObject attackVisual;

    [Header("Capas")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask playerLayer;

    [Header("Colores de aviso")]
    [SerializeField] private Color warningColor = new Color(1f, 0.85f, 0.1f);
    [SerializeField] private Color hurtColor = Color.white;

    [Header("Muerte")]
    [Tooltip("Segundos antes de desaparecer al morir (más largo si el modelo tiene animación de muerte)")]
    [SerializeField] private float destroyDelay = 0.3f;

    /// <summary>Se dispara cuando cualquier enemigo muere (puertas, puntaje, libro).</summary>
    public static event Action<EnemyController> OnAnyEnemyDied;
    /// <summary>Se dispara al empezar el aviso de un ataque (animación del golpe).</summary>
    public event Action OnAttackWindup;

    public string DisplayName => displayName;
    public string CastleName => castleName;
    public State Current => state;

    private Rigidbody2D rb;
    private Health health;
    private Collider2D col;
    private Renderer rend;

    private Transform player;
    private Health playerHealth;

    private State state = State.Patrol;
    private float stateTimer;
    private float moveDir;
    private int patrolDir = 1;
    private float spawnX;
    private bool facingRight = true;
    private Color baseColor = Color.white;
    private float nextContactTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        col = GetComponent<Collider2D>();

        if (visual != null)
        {
            rend = visual.GetComponentInChildren<Renderer>();
            if (rend != null) baseColor = rend.material.color;
        }

        if (attackVisual != null) attackVisual.SetActive(false);

        spawnX = transform.position.x;
        patrolDir = UnityEngine.Random.value < 0.5f ? -1 : 1;
    }

    private void Start()
    {
        if (data != null) health.SetMaxHealth(data.maxHealth);
        FindPlayer();
    }

    private void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    private void Update()
    {
        if (state == State.Dead || data == null) return;

        if (player == null) FindPlayer();

        stateTimer -= Time.deltaTime;

        switch (state)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Chase: UpdateChase(); break;
            case State.Windup:
                moveDir = 0f;
                if (stateTimer <= 0f) StartAttack();
                break;
            case State.Attack:
                moveDir = 0f;
                if (stateTimer <= 0f) SetState(State.Cooldown);
                break;
            case State.Cooldown:
                moveDir = 0f;
                if (stateTimer <= 0f) SetState(State.Patrol);
                break;
            case State.Hurt:
                moveDir = 0f;
                if (stateTimer <= 0f)
                    SetState(PlayerDetected(data.detectionRange) ? State.Chase : State.Patrol);
                break;
        }

        if (state != State.Hurt) CheckContactDamage();

        ApplyVisuals();
    }

    /// <summary>Tocar al enemigo (sin que ataque) también hace daño.</summary>
    private void CheckContactDamage()
    {
        if (data.contactDamage <= 0 || Time.time < nextContactTime) return;
        if (playerHealth == null || playerHealth.IsDead) return;

        Bounds b = col.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center, b.size * 0.9f, 0f, playerLayer);
        if (hit == null) return;

        Health h = hit.GetComponentInParent<Health>();
        if (h != null && h.TakeDamage(data.contactDamage, transform.position))
            nextContactTime = Time.time + data.contactInterval;
    }

    private void FixedUpdate()
    {
        if (state == State.Dead || state == State.Hurt || data == null) return;
        rb.linearVelocity = new Vector2(moveDir * data.moveSpeed, rb.linearVelocity.y);
    }

    // ---------------- Estados ----------------

    private void UpdatePatrol()
    {
        if (PlayerDetected(data.detectionRange))
        {
            SetState(State.Chase);
            return;
        }

        float offset = transform.position.x - spawnX;
        bool reachedLimit = (patrolDir > 0 && offset >= data.patrolDistance) ||
                            (patrolDir < 0 && offset <= -data.patrolDistance);

        if (reachedLimit || IsBlockedAhead(patrolDir))
            patrolDir = -patrolDir;

        SetFacing(patrolDir > 0);
        moveDir = patrolDir * data.patrolSpeedMultiplier;
    }

    private void UpdateChase()
    {
        // Pierde al jugador si se aleja mucho
        if (!PlayerDetected(data.detectionRange * 1.5f))
        {
            SetState(State.Patrol);
            return;
        }

        float dx = player.position.x - transform.position.x;
        float dir = dx >= 0f ? 1f : -1f;
        SetFacing(dir > 0f);

        float engageDistance = col.bounds.extents.x + data.attackRange;
        if (Mathf.Abs(dx) <= engageDistance)
        {
            SetState(State.Windup);
            return;
        }

        moveDir = IsBlockedAhead(dir) ? 0f : dir;
    }

    private void StartAttack()
    {
        SetState(State.Attack);

        Vector2 center = GetAttackCenter(out Vector2 size);

        Collider2D hit = Physics2D.OverlapBox(center, size, 0f, playerLayer);
        if (hit != null)
        {
            Health h = hit.GetComponentInParent<Health>();
            if (h != null) h.TakeDamage(data.damage, transform.position);
        }

        if (slashEffect != null)
        {
            slashEffect.Play(center, size, facingRight);
        }
        else if (attackVisual != null)
        {
            attackVisual.transform.position = new Vector3(center.x, center.y, transform.position.z);
            attackVisual.transform.localScale = new Vector3(size.x, size.y, 0.2f);
            attackVisual.SetActive(true);
        }
    }

    private void SetState(State newState)
    {
        state = newState;

        switch (newState)
        {
            case State.Windup:
                stateTimer = data.attackWindup;
                OnAttackWindup?.Invoke();
                break;
            case State.Attack: stateTimer = data.attackDuration; break;
            case State.Cooldown: stateTimer = data.attackCooldown; break;
            case State.Hurt: stateTimer = data.hurtTime; break;
        }

        if (newState != State.Attack && attackVisual != null)
            attackVisual.SetActive(false);
    }

    // ---------------- Eventos de vida ----------------

    private void HandleDamaged(Vector2 sourcePosition)
    {
        if (state == State.Dead || data == null) return;

        float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
        if (Mathf.Approximately(dir, 0f)) dir = 1f;

        rb.linearVelocity = new Vector2(dir * data.knockback.x, data.knockback.y);
        SetState(State.Hurt);
    }

    private void HandleDied()
    {
        state = State.Dead;
        moveDir = 0f;
        if (attackVisual != null) attackVisual.SetActive(false);

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        if (data != null) GameManager.Instance.AddScore(data.scoreValue);
        OnAnyEnemyDied?.Invoke(this);

        Destroy(gameObject, destroyDelay);
    }

    // ---------------- Utilidades ----------------

    private void FindPlayer()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc == null) return;

        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
    }

    private bool PlayerDetected(float range)
    {
        if (player == null || playerHealth == null || playerHealth.IsDead) return false;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        return dx <= range && dy <= data.verticalSight;
    }

    /// <summary>True si hay pared o vacío justo adelante.</summary>
    private bool IsBlockedAhead(float dir)
    {
        Bounds b = col.bounds;
        float sign = dir >= 0f ? 1f : -1f;

        bool wall = Physics2D.Raycast(b.center, Vector2.right * sign, b.extents.x + 0.2f, groundLayer);

        Vector2 ledgeOrigin = new Vector2(b.center.x + sign * (b.extents.x + 0.1f), b.min.y + 0.1f);
        bool ground = Physics2D.Raycast(ledgeOrigin, Vector2.down, 0.6f, groundLayer);

        return wall || !ground;
    }

    private Vector2 GetAttackCenter(out Vector2 size)
    {
        Bounds b = col.bounds;
        float sign = facingRight ? 1f : -1f;
        size = new Vector2(data.attackRange, b.size.y);
        return new Vector2(b.center.x + sign * (b.extents.x + data.attackRange * 0.5f), b.center.y);
    }

    private void SetFacing(bool right)
    {
        facingRight = right;
        if (visual != null)
            visual.localRotation = Quaternion.Euler(0f, right ? 0f : 180f, 0f);
    }

    private void ApplyVisuals()
    {
        if (rend == null) return;

        if (state == State.Windup) rend.material.color = warningColor;
        else if (state == State.Hurt) rend.material.color = hurtColor;
        else rend.material.color = baseColor;
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, data.detectionRange);

        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Gizmos.color = Color.red;
        float sign = facingRight ? 1f : -1f;
        Vector3 center = new Vector3(c.bounds.center.x + sign * (c.bounds.extents.x + data.attackRange * 0.5f), c.bounds.center.y, 0f);
        Gizmos.DrawWireCube(center, new Vector3(data.attackRange, c.bounds.size.y, 0f));
    }
}
