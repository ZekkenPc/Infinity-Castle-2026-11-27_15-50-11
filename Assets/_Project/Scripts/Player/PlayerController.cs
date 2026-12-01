using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador del jugador: movimiento lateral, salto (coyote time, buffer, salto variable),
/// y habilidades de movilidad que se desbloquean con XP o por historia:
/// Dash, Doble salto, Agarre de pared y Salto de pared.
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

    [Header("Doble salto")]
    [SerializeField] private float doubleJumpForce = 12.5f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashCooldown = 0.6f;
    [Tooltip("Invulnerabilidad durante el dash (segundos)")]
    [SerializeField] private float dashInvulnerability = 0.25f;

    [Header("Pared")]
    [SerializeField] private float wallCheckDistance = 0.08f;
    [Tooltip("Velocidad máxima de caída al agarrarse a la pared")]
    [SerializeField] private float wallSlideSpeed = 2f;
    [SerializeField] private Vector2 wallJumpForce = new Vector2(9f, 13f);
    [SerializeField] private float wallJumpLockTime = 0.18f;

    [Header("Rampas")]
    [Tooltip("Pendiente máxima (grados) sobre la que el jugador se queda quieto sin resbalar")]
    [SerializeField] private float maxSlopeAngle = 55f;

    [Header("Detección de suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.6f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [Tooltip("Cuánto baja el visual al estar tumbado (para que quede sobre el suelo)")]
    [SerializeField] private float lyingOffsetY = -0.5f;
    [Tooltip("Gira el visual 90° al estar tumbado. Desactívalo si el modelo tiene su propia animación de tumbado (PlayerAnimator).")]
    [SerializeField] private bool rotateVisualWhenLying = true;

    [Header("Pruebas")]
    [Tooltip("Activa todas las habilidades sin importar lo desbloqueado (solo para probar)")]
    [SerializeField] private bool unlockAllAbilities = false;

    // Estado público
    public bool IsGrounded { get; private set; }
    public bool FacingRight { get; private set; } = true;
    public float MoveInput { get; private set; }
    public bool ControlEnabled { get; private set; } = true;
    public bool LyingDown { get; private set; }
    public bool IsDashing { get; private set; }
    public bool IsWallSliding { get; private set; }

    /// <summary>Se dispara al saltar desde el suelo (tutorial, sonido).</summary>
    public event System.Action OnJumped;
    /// <summary>Se dispara al usar una habilidad de movilidad (sonido, efectos).</summary>
    public event System.Action<Ability> OnAbilityUsed;

    private Rigidbody2D rb;
    private Collider2D col;
    private Health health;

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;

    private float baseGravity;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool jumpPressedThisFrame;
    private float knockbackTimer;
    private float slopeIgnoreTimer; // tras saltar o recibir un golpe, la rampa no "pega" al jugador
    private float wallJumpLockTimer;
    private Vector3 visualBasePos;

    private int wallDir; // -1 pared a la izquierda, 1 a la derecha, 0 ninguna
    private int airJumpsUsed;
    private bool airDashAvailable = true;
    private float dashTimer;
    private float dashCooldownTimer;
    private float dashDir = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();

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

        dashAction = new InputAction("Dash", InputActionType.Button);
        dashAction.AddBinding("<Keyboard>/leftShift");
        dashAction.AddBinding("<Keyboard>/k");
        dashAction.AddBinding("<Gamepad>/rightShoulder");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
        dashAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
        dashAction.Disable();
    }

    private bool Has(Ability ability) =>
        unlockAllAbilities || GameManager.Instance.IsAbilityUnlocked(ability);

    // ======================== Update ========================

    private void Update()
    {
        knockbackTimer -= Time.deltaTime;
        wallJumpLockTimer -= Time.deltaTime;
        dashCooldownTimer -= Time.deltaTime;

        bool canMove = ControlEnabled && knockbackTimer <= 0f && wallJumpLockTimer <= 0f && !IsDashing;
        MoveInput = canMove ? moveAction.ReadValue<float>() : 0f;

        CheckGround();
        CheckWalls();
        UpdateTimers();
        HandleJumps();
        HandleDash();
        UpdateWallSlide();
        UpdateFacing();
    }

    private void CheckGround()
    {
        IsGrounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);

        if (IsGrounded)
        {
            airJumpsUsed = 0;
            airDashAvailable = true;
        }
    }

    private void CheckWalls()
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(wallCheckDistance * 2f, b.size.y * 0.7f);

        bool left = Physics2D.OverlapBox(new Vector2(b.min.x - wallCheckDistance, b.center.y), size, 0f, groundLayer);
        bool right = Physics2D.OverlapBox(new Vector2(b.max.x + wallCheckDistance, b.center.y), size, 0f, groundLayer);

        wallDir = right ? 1 : (left ? -1 : 0);
    }

    private void UpdateTimers()
    {
        coyoteTimer = IsGrounded ? coyoteTime : coyoteTimer - Time.deltaTime;

        jumpPressedThisFrame = ControlEnabled && jumpAction.WasPressedThisFrame();

        if (jumpPressedThisFrame) jumpBufferTimer = jumpBufferTime;
        else jumpBufferTimer -= Time.deltaTime;
    }

    private void HandleJumps()
    {
        if (ControlEnabled && !IsDashing && jumpBufferTimer > 0f)
        {
            if (coyoteTimer > 0f)
            {
                // Salto normal (incluye coyote time)
                DoJump(jumpForce);
                OnJumped?.Invoke();
            }
            else if (!IsGrounded && wallDir != 0 && Has(Ability.WallJump))
            {
                DoWallJump();
            }
            else if (jumpPressedThisFrame && !IsGrounded && airJumpsUsed < 1 && Has(Ability.DoubleJump))
            {
                airJumpsUsed++;
                DoJump(doubleJumpForce);
                OnAbilityUsed?.Invoke(Ability.DoubleJump);
            }
        }

        // Salto variable: soltar el botón corta el ascenso
        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f && !IsDashing)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }
    }

    private void DoJump(float force)
    {
        slopeIgnoreTimer = 0.2f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
    }

    private void DoWallJump()
    {
        slopeIgnoreTimer = 0.2f;
        // Sale rebotando en dirección contraria a la pared
        float dir = -wallDir;
        rb.linearVelocity = new Vector2(dir * wallJumpForce.x, wallJumpForce.y);
        FacingRight = dir > 0f;
        wallJumpLockTimer = wallJumpLockTime;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        OnAbilityUsed?.Invoke(Ability.WallJump);
    }

    private void HandleDash()
    {
        if (IsDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f) EndDash();
            return;
        }

        if (!ControlEnabled || LyingDown || !Has(Ability.Dash)) return;

        bool pressed = dashAction.WasPressedThisFrame();
        if (pressed && dashCooldownTimer <= 0f && (IsGrounded || airDashAvailable))
            StartDash();
    }

    private void StartDash()
    {
        IsDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashDuration + dashCooldown;

        dashDir = Mathf.Abs(MoveInput) > 0.01f ? Mathf.Sign(MoveInput) : (FacingRight ? 1f : -1f);
        FacingRight = dashDir > 0f;

        if (!IsGrounded) airDashAvailable = false;

        if (health != null) health.GrantInvulnerability(dashInvulnerability);
        OnAbilityUsed?.Invoke(Ability.Dash);
    }

    private void EndDash()
    {
        IsDashing = false;
        rb.linearVelocity = new Vector2(dashDir * moveSpeed, 0f);
    }

    private void UpdateWallSlide()
    {
        IsWallSliding = Has(Ability.WallGrab) && !IsGrounded && !IsDashing &&
                        wallDir != 0 && MoveInput * wallDir > 0.01f &&
                        rb.linearVelocity.y <= 0.1f;
    }

    private void UpdateFacing()
    {
        if (MoveInput > 0.01f) FacingRight = true;
        else if (MoveInput < -0.01f) FacingRight = false;

        if (visual == null) return;

        if (LyingDown && rotateVisualWhenLying)
        {
            // Tumbado: el modelo se acuesta de lado
            visual.localRotation = Quaternion.Euler(0f, 0f, FacingRight ? -90f : 90f);
            visual.localPosition = visualBasePos + new Vector3(0f, lyingOffsetY, 0f);
        }
        else
        {
            visual.localRotation = Quaternion.Euler(0f, FacingRight ? 0f : 180f, 0f);
            visual.localPosition = visualBasePos;
        }
    }

    // ======================== FixedUpdate ========================

    private void FixedUpdate()
    {
        if (IsDashing)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = new Vector2(dashDir * dashSpeed, 0f);
            return;
        }

        // Caída más pesada para que el salto se sienta firme
        rb.gravityScale = rb.linearVelocity.y < -0.1f ? baseGravity * fallGravityMultiplier : baseGravity;

        // Durante el retroceso o el rebote de pared no se sobreescribe la velocidad horizontal
        if (knockbackTimer > 0f || wallJumpLockTimer > 0f) return;

        float targetSpeed = MoveInput * moveSpeed;
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);

        // En una rampa: sin gravedad y moviéndose a lo largo de la pendiente (no resbala ni sale volando)
        if (TryGetSlope(out Vector2 slopeNormal))
        {
            rb.gravityScale = 0f;
            Vector2 along = new Vector2(slopeNormal.y, -slopeNormal.x); // tangente hacia +X
            rb.linearVelocity = along * newX;
            return;
        }

        float newY = rb.linearVelocity.y;
        if (IsWallSliding && newY < -wallSlideSpeed) newY = -wallSlideSpeed;

        rb.linearVelocity = new Vector2(newX, newY);
    }

    /// <summary>True si está parado sobre una pendiente (no plana) que puede subir.</summary>
    private bool TryGetSlope(out Vector2 normal)
    {
        normal = Vector2.up;
        slopeIgnoreTimer -= Time.fixedDeltaTime;
        if (!IsGrounded || slopeIgnoreTimer > 0f || rb.linearVelocity.y > 2f) return false;

        Bounds b = col.bounds;
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.1f), Vector2.down, 0.6f, groundLayer);
        if (!hit) return false;

        float angle = Vector2.Angle(hit.normal, Vector2.up);
        if (angle < 3f || angle > maxSlopeAngle) return false;

        normal = hit.normal;
        return true;
    }

    // ======================== API pública ========================

    /// <summary>Empuja al jugador al recibir un golpe y bloquea el movimiento un instante.</summary>
    public void ApplyKnockback(Vector2 velocity, float duration)
    {
        slopeIgnoreTimer = duration + 0.1f;
        if (IsDashing) EndDash();
        knockbackTimer = duration;
        rb.linearVelocity = velocity;
    }

    /// <summary>Bloquea o libera el control (tutorial, eventos, muerte).</summary>
    public void SetControlEnabled(bool enabled)
    {
        ControlEnabled = enabled;
        if (!enabled)
        {
            MoveInput = 0f;
            if (IsDashing) EndDash();
        }
    }

    /// <summary>Acuesta o levanta al personaje (inicio del tutorial).</summary>
    public void SetLyingDown(bool value) => LyingDown = value;

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }

        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Bounds b = c.bounds;
        Vector3 size = new Vector3(wallCheckDistance * 2f, b.size.y * 0.7f, 0f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(b.min.x - wallCheckDistance, b.center.y, 0f), size);
        Gizmos.DrawWireCube(new Vector3(b.max.x + wallCheckDistance, b.center.y, 0f), size);
    }
}
