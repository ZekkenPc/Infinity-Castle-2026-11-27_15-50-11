using UnityEngine;

/// <summary>
/// Conecta un enemigo (EnemyController) o el Vampiro (VampireController) con el Animator de su modelo 3D.
/// No mueve nada: lee la velocidad del Rigidbody2D y escucha los eventos de ataque y muerte.
///
/// Parámetros del Animator (los crea el constructor): Speed (float), Attack (trigger), Dead (bool).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class CreatureAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int DeadId = Animator.StringToHash("Dead");

    private Rigidbody2D rb;
    private Health health;
    private EnemyController enemy;
    private VampireController vampire;
    private FacingStabilizer stabilizer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        enemy = GetComponent<EnemyController>();
        vampire = GetComponent<VampireController>();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (animator != null) animator.applyRootMotion = false; // la física mueve al personaje
        stabilizer = GetComponentInChildren<FacingStabilizer>(true);
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        if (enemy != null) enemy.OnAttackWindup += HandleAttack;
        if (vampire != null) vampire.OnAttackWindup += HandleAttack;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        if (enemy != null) enemy.OnAttackWindup -= HandleAttack;
        if (vampire != null) vampire.OnAttackWindup -= HandleAttack;
    }

    private void Update()
    {
        // El Vampiro apaga su Visual al teletransportarse: el Animator queda inactivo
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetFloat(SpeedId, Mathf.Abs(rb.linearVelocity.x), 0.05f, Time.deltaTime);
    }

    private void HandleAttack()
    {
        if (animator != null && animator.isActiveAndEnabled && !health.IsDead)
            animator.SetTrigger(AttackId);
        if (stabilizer != null) stabilizer.PauseFor(0.9f); // que no anule el giro del zarpazo
    }

    private void HandleDied()
    {
        if (animator == null) return;
        animator.ResetTrigger(AttackId);
        animator.SetBool(DeadId, true);
        if (stabilizer != null) stabilizer.Paused = true;
    }
}
