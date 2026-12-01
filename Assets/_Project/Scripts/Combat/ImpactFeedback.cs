using UnityEngine;

/// <summary>
/// Retroalimentación de impactos para cualquier personaje con Health:
/// chispas y sacudida de cámara al recibir un golpe, humo y sacudida al morir y,
/// en el jugador, polvo al saltar y al aterrizar.
/// </summary>
[RequireComponent(typeof(Health))]
public class ImpactFeedback : MonoBehaviour
{
    [Tooltip("El jugador sacude más la cámara al recibir daño")]
    [SerializeField] private bool isPlayer;
    [SerializeField] private float hitShake = 0.12f;
    [SerializeField] private float playerHitShake = 0.35f;
    [SerializeField] private float deathShake = 0.3f;
    [Tooltip("Altura de las chispas respecto a la raíz del personaje")]
    [SerializeField] private float effectHeight = 0.4f;

    private Health health;
    private PlayerController controller;
    private Collider2D col;
    private bool wasGrounded = true;

    private void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
        col = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
        if (controller != null) controller.OnJumped += HandleJumped;
    }

    private void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
        if (controller != null) controller.OnJumped -= HandleJumped;
    }

    private void Update()
    {
        if (controller == null) return;
        bool grounded = controller.IsGrounded;
        if (grounded && !wasGrounded) VfxLibrary.Dust(Feet()); // aterrizaje
        wasGrounded = grounded;
    }

    private Vector3 Feet() =>
        col != null ? new Vector3(col.bounds.center.x, col.bounds.min.y, transform.position.z - 0.3f) : transform.position;

    private Vector3 Center() => transform.position + new Vector3(0f, effectHeight, -0.5f);

    private void HandleDamaged(Vector2 source)
    {
        VfxLibrary.Hit(Center());
        CameraDirector.Shake(isPlayer ? playerHitShake : hitShake);
    }

    private void HandleDied()
    {
        VfxLibrary.Death(Center());
        CameraDirector.Shake(deathShake);
    }

    private void HandleJumped() => VfxLibrary.Dust(Feet());
}
