using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Reacciones de vida del jugador: golpe con retroceso, parpadeo de invulnerabilidad,
/// muerte, nuevo intento y reaparición.
/// Si se indica una escena de reaparición (por ahora Floor1, después el lobby),
/// al morir se carga esa escena; si no, reaparece en el punto de reaparición.
/// </summary>
[RequireComponent(typeof(Health), typeof(PlayerController), typeof(Rigidbody2D))]
public class PlayerLife : MonoBehaviour
{
    [Header("Reaparición")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private float respawnDelay = 4.5f; // pantalla "Has caído..." (antes 1.5 s)
    [Tooltip("Escena a cargar al morir (ej. Floor1; luego será el lobby). Vacío = reaparece aquí.")]
    [SerializeField] private string respawnSceneName = "";
    [Tooltip("Si está desactivado, morir no suma intento (útil en el tutorial)")]
    [SerializeField] private bool countsAsAttempt = true;

    [Header("Golpe")]
    [SerializeField] private Vector2 knockback = new Vector2(6f, 5f);
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private Transform visual;
    [SerializeField] private float blinkInterval = 0.08f;

    public event Action OnPlayerDied;
    public event Action OnPlayerRespawned;

    private Health health;
    private PlayerController controller;
    private Rigidbody2D rb;
    private Renderer[] renderers;

    private void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        if (visual != null) renderers = visual.GetComponentsInChildren<Renderer>();
    }

    private void Start()
    {
        // Entra al piso con la vida que traía del piso anterior
        int saved = GameManager.Instance.SavedHealth;
        if (saved > 0) health.SetCurrent(saved);

        int armor = GameManager.Instance.SavedArmor;
        if (armor > 0) health.SetArmor(armor);
    }

    private void OnEnable()
    {
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        health.OnDamaged -= HandleDamaged;
        health.OnDied -= HandleDied;
    }

    private void Update()
    {
        if (renderers == null) return;

        bool visible = true;
        if (!health.IsDead && health.IsInvulnerable)
            visible = ((int)(Time.time / blinkInterval)) % 2 == 0;

        foreach (Renderer r in renderers)
            if (r != null) r.enabled = visible;
    }

    private void HandleDamaged(Vector2 sourcePosition)
    {
        if (health.IsDead) return;

        float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
        if (Mathf.Approximately(dir, 0f)) dir = controller.FacingRight ? -1f : 1f;

        controller.ApplyKnockback(new Vector2(knockback.x * dir, knockback.y), knockbackDuration);
    }

    private void HandleDied()
    {
        controller.SetControlEnabled(false);
        OnPlayerDied?.Invoke();
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        GameManager gm = GameManager.Instance;
        if (countsAsAttempt)
        {
            gm.StartNextAttempt();
            gm.HasDiedOnce = true; // desde la primera muerte, el lobby tiene tienda
        }
        gm.ResetRunState();
        gm.Save();

        if (!string.IsNullOrEmpty(respawnSceneName))
        {
            SceneManager.LoadScene(respawnSceneName);
            yield break;
        }

        if (respawnPoint != null)
            transform.position = respawnPoint.position;

        rb.linearVelocity = Vector2.zero;
        health.ResetHealth();
        controller.SetControlEnabled(true);
        OnPlayerRespawned?.Invoke();
    }
}
