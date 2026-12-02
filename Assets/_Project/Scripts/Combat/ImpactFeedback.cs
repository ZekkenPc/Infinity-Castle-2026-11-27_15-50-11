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
    [Tooltip("Sacudida al golpear a un enemigo (0: solo la bola de fuego sacude, desde Projectile)")]
    [SerializeField] private float hitShake = 0f;
    [SerializeField] private float playerHitShake = 0.35f;
    [Tooltip("Sacudida al morir (0 en enemigos normales; el jugador y el Vampiro sí sacuden)")]
    [SerializeField] private float deathShake = 0f;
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
        float shake = isPlayer ? playerHitShake : hitShake;
        if (shake > 0f) CameraDirector.Shake(shake);
    }

    private void HandleDied()
    {
        VfxLibrary.Death(Center());
        if (deathShake > 0f) CameraDirector.Shake(deathShake);
    }

    private void HandleJumped() => VfxLibrary.Dust(Feet());
}
