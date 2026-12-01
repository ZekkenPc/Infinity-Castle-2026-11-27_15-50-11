using System.Collections;
using UnityEngine;

/// <summary>
/// El Vampiro (jefe de la beta). Fase 1: zarpazo y orbes de sangre.
/// Fase 2 (menos del 50 % de vida): más rápido, tres orbes y teletransporte.
/// El BossFightManager decide la vida y los eventos de historia.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(Collider2D))]
public class VampireController : MonoBehaviour
{
    private enum State
    {
        Frozen, Approach, MeleeWindup, Melee, CastWindup, Casting,
        TeleportOut, TeleportIn, Cooldown, Dead
    }

    [Header("Datos")]
    [SerializeField] private VampireData data;

    [Header("Referencias")]
    [SerializeField] private Transform visual;
    [Tooltip("Tajo visual (gris). Si está asignado, reemplaza al cubo del zarpazo.")]
    [SerializeField] private SlashEffect slashEffect;
    [SerializeField] private GameObject attackVisual;
    [SerializeField] private Projectile projectilePrefab;

    [Header("Capas")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private LayerMask groundLayer;

    [Header("Límites de la arena")]
    [SerializeField] private Transform leftLimit;
    [SerializeField] private Transform rightLimit;

    [Header("Colores")]
    [SerializeField] private Color meleeWarningColor = new Color(1f, 0.85f, 0.1f);
    [SerializeField] private Color castWarningColor = new Color(0.7f, 0.3f, 1f);
    [SerializeField] private Color phase2Color = new Color(0.8f, 0.05f, 0.1f);
    [SerializeField] private Color hitFlashColor = Color.white;

    [Header("Muerte")]
    [Tooltip("Segundos de la animación de muerte antes de encogerse (0 = se encoge de inmediato)")]
    [SerializeField] private float deathAnimTime = 0f;

    public bool IsDead => state == State.Dead;
    /// <summary>Se dispara al empezar el aviso de un zarpazo o de un lanzamiento (animación del ataque).</summary>
    public event System.Action OnAttackWindup;

    private Rigidbody2D rb;
    private Health health;
    private Collider2D col;
    private Renderer rend;

    private Transform player;
    private Health playerHealth;

    private State state = State.Frozen;
    private float stateTimer;
    private float moveDir;
    private bool facingRight = false;
    private bool phase2;
    private Color baseColor = Color.white;
    private Color currentWarning;
    private float flashUntil;
    private float nextContactTime;
    private float groundY = 1.5f; // última altura segura (para teletransporte y red de seguridad)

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
    }

    private void Start() => FindPlayer();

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

    /// <summary>Congela al Vampiro (diálogos) o lo libera para pelear.</summary>
    public void SetFrozen(bool frozen)
    {
        if (state == State.Dead) return;

        if (frozen)
        {
            StopAllCoroutines();
            if (attackVisual != null) attackVisual.SetActive(false);
            if (!visual.gameObject.activeSelf) visual.gameObject.SetActive(true);
            col.enabled = true;
            rb.simulated = true;
            moveDir = 0f;
            state = State.Frozen;
        }
        else if (state == State.Frozen)
        {
            SetState(State.Cooldown, 0.8f);
        }
    }

    private void Update()
    {
        if (state == State.Dead || state == State.Frozen || data == null) return;
        if (player == null) FindPlayer();

        stateTimer -= Time.deltaTime;

        if (!phase2 && health.Current <= health.Max * data.phase2Threshold)
            EnterPhase2();

        switch (state)
        {
            case State.Approach: UpdateApproach(); break;

            case State.MeleeWindup:
                moveDir = 0f;
                FacePlayer();
                if (stateTimer <= 0f) DoMelee();
                break;

            case State.Melee:
                moveDir = 0f;
                if (stateTimer <= 0f) EndAction();
                break;

            case State.CastWindup:
                moveDir = 0f;
                FacePlayer();
                if (stateTimer <= 0f)
                {
                    SetState(State.Casting, 99f);
                    StartCoroutine(FireRoutine());
                }
                break;

            case State.TeleportOut:
                if (stateTimer <= 0f) Reappear();
                break;

            case State.TeleportIn:
                if (stateTimer <= 0f) SetState(State.MeleeWindup, data.meleeWindup * 0.7f);
                break;

            case State.Cooldown:
                moveDir = 0f;
                if (stateTimer <= 0f) DecideNext();
                break;
        }

        if (state != State.TeleportOut) CheckContactDamage();

        ApplyVisuals();
    }

    /// <summary>Tocar al Vampiro también hace daño.</summary>
    private void CheckContactDamage()
    {
        if (data.contactDamage <= 0 || Time.time < nextContactTime || !PlayerAlive()) return;

        Bounds b = col.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center, b.size * 0.9f, 0f, playerLayer);
        if (hit == null) return;

        Health h = hit.GetComponentInParent<Health>();
        if (h != null && h.TakeDamage(data.contactDamage, transform.position))
            nextContactTime = Time.time + data.contactInterval;
    }

    private void FixedUpdate()
    {
        if (state == State.Dead || data == null) return;

        if (!rb.simulated) return; // teletransportándose: sin física

        if (Mathf.Abs(rb.linearVelocity.y) < 0.05f && transform.position.y > 0f) groundY = transform.position.y;
        if (transform.position.y < -3f) // red de seguridad: nunca debe salir de la arena
        {
            rb.linearVelocity = Vector2.zero;
            transform.position = new Vector3(transform.position.x, groundY + 0.5f, transform.position.z);
        }

        float vx = state == State.Approach ? moveDir * data.moveSpeed * (phase2 ? 1.3f : 1f) : 0f;

        // No salir de la arena
        if (leftLimit != null && transform.position.x <= leftLimit.position.x && vx < 0f) vx = 0f;
        if (rightLimit != null && transform.position.x >= rightLimit.position.x && vx > 0f) vx = 0f;

        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    // ---------------- Decisiones ----------------

    private void DecideNext()
    {
        if (!PlayerAlive())
        {
            SetState(State.Cooldown, 0.5f);
            return;
        }

        float dist = Mathf.Abs(player.position.x - transform.position.x);
        float engage = col.bounds.extents.x + data.meleeRange;
        float roll = Random.value;

        if (dist <= engage * 1.2f)
        {
            SetState(State.MeleeWindup, data.meleeWindup);
            currentWarning = meleeWarningColor;
        }
        else if (phase2 && roll < 0.35f)
        {
            StartTeleport();
        }
        else if (roll < (phase2 ? 0.7f : 0.4f))
        {
            SetState(State.CastWindup, data.castWindup);
            currentWarning = castWarningColor;
        }
        else
        {
            SetState(State.Approach, data.approachMaxTime);
        }
    }

    private void UpdateApproach()
    {
        if (!PlayerAlive())
        {
            moveDir = 0f;
            SetState(State.Cooldown, 0.5f);
            return;
        }

        FacePlayer();
        float dx = player.position.x - transform.position.x;
        float engage = col.bounds.extents.x + data.meleeRange;

        if (Mathf.Abs(dx) <= engage)
        {
            moveDir = 0f;
            currentWarning = meleeWarningColor;
            SetState(State.MeleeWindup, data.meleeWindup);
            return;
        }

        moveDir = dx >= 0f ? 1f : -1f;
        if (stateTimer <= 0f)
        {
            moveDir = 0f;
            SetState(State.Cooldown, 0.2f);
        }
    }

    private void EndAction()
    {
        if (attackVisual != null) attackVisual.SetActive(false);
        SetState(State.Cooldown, phase2 ? data.phase2ActionCooldown : data.actionCooldown);
    }

    // ---------------- Ataques ----------------

    private void DoMelee()
    {
        SetState(State.Melee, data.meleeDuration);

        Bounds b = col.bounds;
        float sign = facingRight ? 1f : -1f;
        Vector2 size = new Vector2(data.meleeRange, b.size.y);
        Vector2 center = new Vector2(b.center.x + sign * (b.extents.x + data.meleeRange * 0.5f), b.center.y);

        Collider2D hit = Physics2D.OverlapBox(center, size, 0f, playerLayer);
        if (hit != null)
        {
            Health h = hit.GetComponentInParent<Health>();
            if (h != null) h.TakeDamage(data.meleeDamage, transform.position);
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

    private IEnumerator FireRoutine()
    {
        int count = phase2 ? data.phase2ProjectileCount : 1;

        for (int i = 0; i < count; i++)
        {
            if (state == State.Dead) yield break;
            FacePlayer();
            SpawnProjectile();
            yield return new WaitForSeconds(data.projectileInterval);
        }

        EndAction();
    }

    private void SpawnProjectile()
    {
        if (projectilePrefab == null) return;

        float sign = facingRight ? 1f : -1f;
        Vector3 origin = transform.position + new Vector3(sign * 0.8f, 0.2f, 0f);

        Vector2 dir = new Vector2(sign, 0f);
        if (PlayerAlive())
            dir = ((Vector2)player.position - (Vector2)origin).normalized;

        Projectile p = Instantiate(projectilePrefab, origin, Quaternion.identity);
        p.Setup(dir, data.projectileSpeed, data.projectileDamage, playerLayer, groundLayer);
    }

    private void StartTeleport()
    {
        SetState(State.TeleportOut, data.teleportOutTime);
        moveDir = 0f;
        rb.linearVelocity = Vector2.zero;
        groundY = transform.position.y;
        rb.simulated = false; // evita que caiga por el piso mientras no tiene collider
        col.enabled = false;
        if (visual != null) visual.gameObject.SetActive(false);
    }

    private void Reappear()
    {
        float x = transform.position.x;
        if (PlayerAlive())
        {
            float side = transform.position.x < player.position.x ? 1f : -1f;
            x = player.position.x + side * data.teleportDistance;

            if (leftLimit != null) x = Mathf.Max(x, leftLimit.position.x);
            if (rightLimit != null) x = Mathf.Min(x, rightLimit.position.x);
        }

        transform.position = new Vector3(x, groundY, transform.position.z);
        rb.simulated = true;
        col.enabled = true;
        if (visual != null) visual.gameObject.SetActive(true);
        FacePlayer();
        currentWarning = meleeWarningColor;
        SetState(State.TeleportIn, 0.25f);
    }

    // ---------------- Reacciones ----------------

    private void HandleDamaged(Vector2 source)
    {
        flashUntil = Time.time + 0.08f;
    }

    private void HandleDied()
    {
        StopAllCoroutines();
        state = State.Dead;
        moveDir = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        if (attackVisual != null) attackVisual.SetActive(false);
        if (visual != null && !visual.gameObject.activeSelf) visual.gameObject.SetActive(true);

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        if (visual == null) yield break;

        if (deathAnimTime > 0f) yield return new WaitForSeconds(deathAnimTime);

        Vector3 start = visual.localScale;
        float t = 0f;
        const float duration = 1.2f;
        while (t < duration)
        {
            t += Time.deltaTime;
            visual.localScale = Vector3.Lerp(start, Vector3.zero, t / duration);
            yield return null;
        }
        visual.gameObject.SetActive(false);
    }

    private void EnterPhase2()
    {
        phase2 = true;
        baseColor = phase2Color;
        GameManager.Instance.ShowMessage("¡El Vampiro se enfurece!");
    }

    // ---------------- Utilidades ----------------

    private void SetState(State newState, float timer)
    {
        state = newState;
        stateTimer = timer;
        if (newState != State.Melee && attackVisual != null) attackVisual.SetActive(false);
        if (newState == State.MeleeWindup || newState == State.CastWindup) OnAttackWindup?.Invoke();
    }

    private void FindPlayer()
    {
        PlayerController pc = FindFirstObjectByType<PlayerController>();
        if (pc == null) return;
        player = pc.transform;
        playerHealth = pc.GetComponent<Health>();
    }

    private bool PlayerAlive() => player != null && playerHealth != null && !playerHealth.IsDead;

    private void FacePlayer()
    {
        if (!PlayerAlive()) return;
        facingRight = player.position.x >= transform.position.x;
        if (visual != null)
            visual.localRotation = Quaternion.Euler(0f, facingRight ? 0f : 180f, 0f);
    }

    private void ApplyVisuals()
    {
        if (rend == null) return;

        if (Time.time < flashUntil) rend.material.color = hitFlashColor;
        else if (state == State.MeleeWindup || state == State.CastWindup) rend.material.color = currentWarning;
        else rend.material.color = baseColor;
    }
}
