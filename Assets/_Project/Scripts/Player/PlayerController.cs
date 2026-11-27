using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador del jugador (Bloque 1): movimiento lateral, salto con coyote time,
/// buffer de salto, salto variable y caída más rápida.
/// Física 2D con visual 3D (hijo "Visual").
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float acceleration = 70f;
    [SerializeField] private float deceleration = 90f;

    [Header("Salto")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
    [SerializeField] private float fallGravityMultiplier = 1.6f;

    [Header("Detección de suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.6f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [Tooltip("Cuánto baja el visual al estar tumbado (para que apoye en el suelo)")]
    [SerializeField] private float lieDrop = 0.45f;

    // Estado público (otros scripts lo usarán en bloques siguientes)
    public bool IsGrounded { get; private set; }
    public bool FacingRight { get; private set; } = true;
    public float MoveInput { get; private set; }
    public bool ControlEnabled { get; private set; } = true;
    public bool IsLying => lying;

    /// <summary>Se dispara cada vez que el jugador salta de verdad (tutorial, sonido).</summary>
    public event System.Action OnJumped;

    private Rigidbody2D rb;
    private InputAction moveAction;
    private InputAction jumpAction;
    private float baseGravity;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float knockbackTimer;
    private bool lying;
    private float lieAngle;
    private Vector3 visualBasePos;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseGravity = rb.gravityScale;
        if (visual != null) visualBasePos = visual.localPosition;

        // Acciones definidas en código (reasignables más adelante)
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick/x", processors: "axisDeadzone(min=0.2)");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
    }

    private void Update()
    {
        knockbackTimer -= Time.deltaTime;
        MoveInput = (ControlEnabled && knockbackTimer <= 0f) ? moveAction.ReadValue<float>() : 0f;

        CheckGround();
        UpdateTimers();
        HandleJump();
        UpdateFacing();
    }

    private void FixedUpdate()
    {
        // Caída más pesada para que el salto se sienta firme
        rb.gravityScale = rb.linearVelocity.y < -0.1f ? baseGravity * fallGravityMultiplier : baseGravity;

        // Durante el retroceso no se sobreescribe la velocidad horizontal
        if (knockbackTimer > 0f) return;

        float targetSpeed = MoveInput * moveSpeed;
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }

    private void CheckGround()
    {
        IsGrounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
    }

    private void UpdateTimers()
    {
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - Time.deltaTime;

        if (ControlEnabled && jumpAction.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;
    }

    private void HandleJump()
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            OnJumped?.Invoke();
        }

        // Salto variable: soltar el botón corta el ascenso
        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }
    }

    private void UpdateFacing()
    {
        if (MoveInput > 0.01f) FacingRight = true;
        else if (MoveInput < -0.01f) FacingRight = false;

        // Tumbado (despertar del tutorial): el visual gira 90° y baja para apoyar en el suelo
        lieAngle = Mathf.MoveTowards(lieAngle, lying ? 90f : 0f, 150f * Time.deltaTime);

        if (visual != null)
        {
            visual.localRotation = Quaternion.Euler(0f, FacingRight ? 0f : 180f, lieAngle);
            visual.localPosition = visualBasePos + Vector3.down * (lieDrop * (lieAngle / 90f));
        }
    }

    /// <summary>Tumba o levanta al jugador. instant = sin animación (al empezar la escena).</summary>
    public void SetLying(bool value, bool instant = false)
    {
        lying = value;
        if (instant) lieAngle = value ? 90f : 0f;
    }

    /// <summary>Empuja al jugador al recibir un golpe y bloquea el movimiento un instante.</summary>
    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        knockbackTimer = duration;
        rb.linearVelocity = velocity;
    }

    /// <summary>Bloquea o libera el control (tutorial, eventos, muerte).</summary>
    public void SetControlEnabled(bool enabled)
    {
        ControlEnabled = enabled;
        if (!enabled) MoveInput = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}
