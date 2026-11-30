using UnityEngine;

/// <summary>
/// Al morir, da puntaje al jugador y (opcional) destruye el objeto.
/// Más adelante también sueltará monedas, XP y armas.
/// </summary>
[RequireComponent(typeof(Health))]
public class ScoreOnDeath : MonoBehaviour
{
    [SerializeField] private int points = 100;
    [SerializeField] private bool destroyOnDeath = true;
    [SerializeField] private float destroyDelay = 0.1f;

    private Health health;

    private void Awake() => health = GetComponent<Health>();
    private void OnEnable() => health.OnDied += HandleDeath;
    private void OnDisable() => health.OnDied -= HandleDeath;

    private void HandleDeath()
    {
        GameManager.Instance.AddScore(points);
        if (destroyOnDeath) Destroy(gameObject, destroyDelay);
    }
}
