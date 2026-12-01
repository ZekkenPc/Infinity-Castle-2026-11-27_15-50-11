using UnityEngine;

/// <summary>
/// Conecta el estado del jugador con el Animator del modelo 3D (hijo de "Visual").
/// No mueve nada: solo lee lo que ya hacen PlayerController, PlayerCombat, Health y PlayerLife.
///
/// Parámetros del Animator (los crea el constructor en Player.controller):
/// Speed (float), Grounded (bool), Attack (trigger), Hit (trigger), Dead (bool), Lying (bool).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Capa del Animator con el ataque y el golpe (solo parte superior del cuerpo)")]
    [SerializeField] private int upperBodyLayer = 1;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int HitId = Animator.StringToHash("Hit");
    private static readonly int DeadId = Animator.StringToHash("Dead");
    private static readonly int LyingId = Animator.StringToHash("Lying");
    private static readonly int LyingStateId = Animator.StringToHash("Tendido");

    private bool wasLying;

    private PlayerController controller;
    private PlayerCombat combat;
    private PlayerLife life;
    private Health health;
    private Rigidbody2D rb;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        combat = GetComponent<PlayerCombat>();
        life = GetComponent<PlayerLife>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false; // la física mueve al jugador
    }

    private void OnEnable()
    {
        if (combat != null) combat.OnAttackPerformed += HandleAttack;
        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }
        if (life != null) life.OnPlayerRespawned += HandleRespawned;
    }

    private void OnDisable()
    {
        if (combat != null) combat.OnAttackPerformed -= HandleAttack;
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }
        if (life != null) life.OnPlayerRespawned -= HandleRespawned;
    }

    private void Update()
    {
        if (animator == null) return;

        UpdateLying();

        bool grounded = controller.IsGrounded || controller.IsWallSliding;
        animator.SetFloat(SpeedId, Mathf.Abs(rb.linearVelocity.x), 0.05f, Time.deltaTime);
        animator.SetBool(GroundedId, grounded);
    }

    /// <summary>Tumbado (inicio del tutorial): salta directo a la pose final del estado "Tendido".</summary>
    private void UpdateLying()
    {
        bool lyingNow = controller.LyingDown;
        animator.SetBool(LyingId, lyingNow);

        if (lyingNow && !wasLying)
        {
            animator.Play(LyingStateId, 0, 0.999f);
            SetUpperBodyWeight(0f);
        }
        else if (!lyingNow && wasLying && !IsDead())
        {
            SetUpperBodyWeight(1f);
        }
        wasLying = lyingNow;
    }

    private void HandleAttack()
    {
        if (animator != null && !IsDead()) animator.SetTrigger(AttackId);
    }

    private void HandleDamaged(Vector2 _)
    {
        if (animator != null && !IsDead()) animator.SetTrigger(HitId);
    }

    private void HandleDied()
    {
        if (animator == null) return;
        animator.ResetTrigger(AttackId);
        animator.ResetTrigger(HitId);
        animator.SetBool(DeadId, true);
        SetUpperBodyWeight(0f);
    }

    private void HandleRespawned()
    {
        if (animator == null) return;
        animator.SetBool(DeadId, false);
        SetUpperBodyWeight(1f);
    }

    private bool IsDead() => health != null && health.IsDead;

    private void SetUpperBodyWeight(float weight)
    {
        if (upperBodyLayer > 0 && upperBodyLayer < animator.layerCount)
            animator.SetLayerWeight(upperBodyLayer, weight);
    }
}
