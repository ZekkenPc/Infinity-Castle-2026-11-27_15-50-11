using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Hechizos del jugador. Bola de fuego estilo Hollow Knight: atraviesa enemigos,
/// cuesta 50 de maná (se pueden lanzar 2 seguidas). Se desbloquea tras perder
/// contra el Vampiro por primera vez.
/// Control: clic derecho, L o gatillo derecho del gamepad.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(PlayerMana))]
public class PlayerSpells : MonoBehaviour
{
    [Header("Bola de fuego")]
    [SerializeField] private Projectile fireballPrefab;
    [SerializeField] private int manaCost = 50;
    [SerializeField] private int damage = 40;
    [SerializeField] private float speed = 12f;
    [SerializeField] private float cooldown = 0.4f;
    [SerializeField] private Vector2 spawnOffset = new Vector2(0.8f, 0.2f);

    [Header("Capas")]
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private LayerMask groundLayer;

    [Header("Pruebas")]
    [Tooltip("Permite lanzar hechizos aunque no estén desbloqueados (solo para probar)")]
    [SerializeField] private bool unlockForTesting = false;

    /// <summary>Se dispara al lanzar un hechizo (sonido, efectos).</summary>
    public event Action OnSpellCast;

    private PlayerController player;
    private PlayerMana mana;
    private InputAction castAction;
    private float cooldownTimer;
    private float nextNoManaMessage;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        mana = GetComponent<PlayerMana>();

        castAction = new InputAction("CastSpell", InputActionType.Button);
        castAction.AddBinding("<Mouse>/rightButton");
        castAction.AddBinding("<Keyboard>/l");
        castAction.AddBinding("<Gamepad>/rightTrigger");
    }

    private void OnEnable() => castAction.Enable();
    private void OnDisable() => castAction.Disable();

    private void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (!player.ControlEnabled || player.IsDashing || fireballPrefab == null) return;
        if (!castAction.WasPressedThisFrame() || cooldownTimer > 0f) return;

        GameManager gm = GameManager.Instance;
        if (!unlockForTesting && !gm.SpellsUnlocked) return;

        if (!mana.TrySpend(manaCost))
        {
            if (Time.time >= nextNoManaMessage)
            {
                nextNoManaMessage = Time.time + 1.5f;
                gm.ShowMessage("Sin maná.");
            }
            return;
        }

        Cast();
    }

    private void Cast()
    {
        cooldownTimer = cooldown;

        float dir = player.FacingRight ? 1f : -1f;
        Vector3 origin = transform.position + new Vector3(dir * spawnOffset.x, spawnOffset.y, 0f);

        Projectile fireball = Instantiate(fireballPrefab, origin, Quaternion.identity);
        fireball.Setup(new Vector2(dir, 0f), speed, damage, enemyLayers, groundLayer, true);

        OnSpellCast?.Invoke();
    }
}
