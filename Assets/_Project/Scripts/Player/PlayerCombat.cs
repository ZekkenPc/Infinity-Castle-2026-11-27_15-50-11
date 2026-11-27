using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ataque cuerpo a cuerpo del jugador (Bloque 3). Usa un WeaponData.
/// Detecta enemigos con una caja frente al jugador.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private WeaponData weapon;
    [SerializeField] private LayerMask enemyLayers;
    [Tooltip("Cubo sin collider que muestra el golpe (desactivado al inicio)")]
    [SerializeField] private GameObject attackVisual;

    public WeaponData CurrentWeapon => weapon;
    public bool IsAttacking { get; private set; }

    /// <summary>Se dispara cuando cambia el arma equipada (HUD).</summary>
    public event System.Action<WeaponData> OnWeaponChanged;

    /// <summary>Se dispara en cada ataque (tutorial, sonido, efectos).</summary>
    public event System.Action OnAttacked;

    private PlayerController player;
    private InputAction attackAction;
    private float cooldownTimer;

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
        cooldownTimer = weapon.cooldown;
        OnAttacked?.Invoke();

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

    private Vector2 GetHitboxCenter()
    {
        PlayerController ctrl = player != null ? player : GetComponent<PlayerController>();
        bool facingRight = ctrl != null ? ctrl.FacingRight : true;
        float dir = facingRight ? 1f : -1f;
        float range = weapon != null ? weapon.range : 1f;

        return (Vector2)transform.position + new Vector2(dir * (range * 0.5f + 0.4f), 0f);
    }

    private IEnumerator ShowAttack(Vector2 center, Vector2 size)
    {
        if (attackVisual == null) yield break;

        IsAttacking = true;
        attackVisual.transform.position = new Vector3(center.x, center.y, transform.position.z);
        attackVisual.transform.localScale = new Vector3(size.x, size.y, 0.2f);
        attackVisual.SetActive(true);

        yield return new WaitForSeconds(weapon.attackDuration);

        attackVisual.SetActive(false);
        IsAttacking = false;
    }

    /// <summary>Cambia de arma (tienda, loot, cambio de arma).</summary>
    public void SetWeapon(WeaponData newWeapon)
    {
        weapon = newWeapon;
        GameManager.Instance.EquippedWeapon = newWeapon;
        OnWeaponChanged?.Invoke(weapon);
    }

    private void OnDrawGizmosSelected()
    {
        if (weapon == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(GetHitboxCenter(), new Vector3(weapon.range, weapon.height, 0f));
    }
}
