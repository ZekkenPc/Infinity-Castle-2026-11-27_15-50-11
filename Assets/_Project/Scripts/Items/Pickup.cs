using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PickupType { Coin, Xp, Weapon, Arrows, Potion }

/// <summary>
/// Objeto recogible: moneda, XP o arma. Cae al suelo, gira, y se recoge al acercarse.
/// Las monedas y la XP son atraídas hacia el jugador (efecto imán).
/// Las armas NO se recogen solas: al pararse encima aparece su nombre y "F para recoger".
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

    [Header("Armas: recoger con F")]
    [SerializeField] private float weaponPromptRadius = 1.1f;
    [SerializeField] private float promptHeight = 1.3f;
    [SerializeField] private float promptSize = 3.2f;
    [SerializeField] private TMP_FontAsset promptFont;

    private InputAction pickupAction;
    private TextMeshPro prompt;

    private Rigidbody2D rb;
    private float age;
    private bool collected;
    private float baseGravity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseGravity = rb.gravityScale;

        if (type == PickupType.Weapon)
        {
            pickupAction = new InputAction("Pickup", InputActionType.Button);
            pickupAction.AddBinding("<Keyboard>/f");
            pickupAction.AddBinding("<Gamepad>/buttonNorth");
            prompt = CreatePrompt();
        }
    }

    private void OnEnable() => pickupAction?.Enable();
    private void OnDisable() => pickupAction?.Disable();

    /// <summary>Texto flotante sobre el arma (se crea en tiempo de ejecución).</summary>
    private TextMeshPro CreatePrompt()
    {
        GameObject go = new GameObject("AvisoRecoger");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, promptHeight, -0.8f);

        TextMeshPro t = go.AddComponent<TextMeshPro>();
        TMP_FontAsset font = promptFont != null ? promptFont : TMP_Settings.defaultFontAsset;
        if (font != null) t.font = font;
        t.fontSize = promptSize;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.rectTransform.sizeDelta = new Vector2(6f, 2f);
        go.SetActive(false);
        return t;
    }

    /// <summary>Armas: aviso con el nombre y se recogen solo al presionar F.</summary>
    private void UpdateWeaponPrompt()
    {
        Collider2D hit = Physics2D.OverlapCircle(transform.position, weaponPromptRadius, playerLayer);
        bool near = hit != null && IsPlayerAlive(hit) && weapon != null;

        if (prompt != null)
        {
            if (near && !prompt.gameObject.activeSelf)
                prompt.text = $"<color=#FFD24A>{weapon.weaponName}</color>\n<size=75%>F para recoger</size>";
            prompt.gameObject.SetActive(near);
            // El texto no gira con el arma ni se voltea
            prompt.transform.rotation = Quaternion.identity;
        }

        if (near && pickupAction != null && pickupAction.WasPressedThisFrame())
            Collect(hit);
    }

    private void Update()
    {
        if (visual != null)
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        age += Time.deltaTime;
        if (age < collectDelay || collected) return;

        if (type == PickupType.Weapon)
        {
            UpdateWeaponPrompt();
            return; // sin imán ni recogida automática
        }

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

            case PickupType.Potion:
                gm.AddPotions(amount);
                gm.ShowMessage(amount == 1 ? "+1 poción (R para usarla)" : $"+{amount} pociones (R para usarlas)");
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

        // Brillo del color del objeto (dorado las monedas, azul la XP, rojo las pociones...)
        Renderer r = visual != null ? visual.GetComponentInChildren<Renderer>() : null;
        VfxLibrary.Sparkle(transform.position + new Vector3(0f, 0f, -0.4f),
                           r != null ? r.sharedMaterial.color : new Color(1f, 0.85f, 0.4f));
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
