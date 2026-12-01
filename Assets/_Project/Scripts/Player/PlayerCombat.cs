using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ataque del jugador. Cuerpo a cuerpo: detecta enemigos con una caja frente al jugador.
/// Arco: dispara una flecha (gasta 1 flecha por disparo).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private WeaponData weapon;
    [Tooltip("Arma con la que se reaparece si no traes ninguna (después de la primera muerte en los pisos)")]
    [SerializeField] private WeaponData defaultWeapon;
    [SerializeField] private LayerMask enemyLayers;
    [Tooltip("Tajo visual (media luna). Si está asignado, reemplaza al cubo de ataque.")]
    [SerializeField] private SlashEffect slashEffect;
    [Tooltip("Cubo sin collider que muestra el golpe (solo si no hay tajo)")]
    [SerializeField] private GameObject attackVisual;

    [Header("Arco")]
    [SerializeField] private Projectile arrowPrefab;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector2 arrowSpawnOffset = new Vector2(0.7f, 0.2f);

    public WeaponData CurrentWeapon => weapon;
    public bool IsAttacking { get; private set; }

    /// <summary>Se dispara cuando cambia el arma equipada (HUD).</summary>
    public event System.Action<WeaponData> OnWeaponChanged;
    /// <summary>Se dispara cada vez que el jugador ataca.</summary>
    public event System.Action OnAttackPerformed;

    private PlayerController player;
    private InputAction attackAction;
    private float cooldownTimer;
    private float nextNoArrowsMessage;

    private void Awake()
    {
        player = GetComponent<PlayerController>();

        attackAction = new InputAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Mouse>/leftButton");
        attackAction.AddBinding("<Keyboard>/j");
        attackAction.AddBinding("<Gamepad>/buttonWest");

        if (attackVisual != null) attackVisual.SetActive(false);

        // El arma equipada sobrevive al cambio de piso
        GameManager gm = GameManager.Instance;
        // Tras morir en los pisos se pierde el arma: se vuelve con la daga para poder salir del lobby
        if (gm.EquippedWeapon == null && gm.HasDiedOnce && defaultWeapon != null) gm.EquippedWeapon = defaultWeapon;
        if (gm.EquippedWeapon != null) weapon = gm.EquippedWeapon;
        else gm.EquippedWeapon = weapon;
    }

    private void OnEnable() => attackAction.Enable();
    private void OnDisable() => attackAction.Disable();

    private void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (!player.ControlEnabled || weapon == null) return;

        if (attackAction.WasPressedThisFrame() && cooldownTimer <= 0f)
            Attack();
    }

    private void Attack()
    {
        if (weapon.type == WeaponType.Bow)
        {
            ShootArrow();
            return;
        }

        // Con cooldown 0 (daga) se puede spamear el ataque sin espera
        cooldownTimer = weapon.cooldown + weapon.windup;
        OnAttackPerformed?.Invoke();

        if (weapon.windup > 0f) StartCoroutine(StrikeAfterDelay(weapon));
        else Strike();
    }

    private IEnumerator StrikeAfterDelay(WeaponData used)
    {
        yield return new WaitForSeconds(used.windup);
        if (weapon == used && player.ControlEnabled) Strike();
    }

    private void Strike()
    {
        Vector2 center = GetHitboxCenter();
        Vector2 size = new Vector2(weapon.range, weapon.height);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, enemyLayers);
        foreach (Collider2D col in hits)
        {
            Health h = col.GetComponentInParent<Health>();
            if (h != null) h.TakeDamage(weapon.damage, transform.position);
        }

        StartCoroutine(ShowAttack(center, size));
    }

    private void ShootArrow()
    {
        GameManager gm = GameManager.Instance;

        if (arrowPrefab == null || !gm.TryUseArrow())
        {
            if (Time.time >= nextNoArrowsMessage)
            {
                nextNoArrowsMessage = Time.time + 1.5f;
                gm.ShowMessage("Sin flechas.");
            }
            return;
        }

        cooldownTimer = weapon.cooldown;
        OnAttackPerformed?.Invoke();

        float dir = player.FacingRight ? 1f : -1f;
        Vector3 origin = transform.position + new Vector3(dir * arrowSpawnOffset.x, arrowSpawnOffset.y, 0f);

        Projectile arrow = Instantiate(arrowPrefab, origin, Quaternion.identity);
        arrow.Setup(new Vector2(dir, 0f), weapon.projectileSpeed, weapon.damage, enemyLayers, groundLayer);
    }

    private Vector2 GetHitboxCenter()
    {
        if (player == null) player = GetComponent<PlayerController>(); // en el editor Awake no corre
        float dir = player.FacingRight ? 1f : -1f;
        return (Vector2)transform.position + new Vector2(dir * (weapon.range * 0.5f + 0.4f), 0f);
    }

    private IEnumerator ShowAttack(Vector2 center, Vector2 size)
    {
        if (slashEffect != null)
        {
            IsAttacking = true;
            slashEffect.Play(center, size, player.FacingRight);
            yield return new WaitForSeconds(weapon.attackDuration);
            IsAttacking = false;
            yield break;
        }

        if (attackVisual == null) yield break;

        IsAttacking = true;
        attackVisual.transform.position = new Vector3(center.x, center.y, transform.position.z);
        attackVisual.transform.localScale = new Vector3(size.x, size.y, 0.2f);
        attackVisual.SetActive(true);

        yield return new WaitForSeconds(weapon.attackDuration);

        attackVisual.SetActive(false);
        IsAttacking = false;
    }

    /// <summary>Cambia de arma (tienda, loot).</summary>
    public void SetWeapon(WeaponData newWeapon)
    {
        weapon = newWeapon;
        GameManager.Instance.EquippedWeapon = newWeapon;
        OnWeaponChanged?.Invoke(weapon);
    }

    private void OnDrawGizmosSelected()
    {
        if (weapon == null || weapon.type != WeaponType.Melee) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(GetHitboxCenter(), new Vector3(weapon.range, weapon.height, 0f));
    }
}
