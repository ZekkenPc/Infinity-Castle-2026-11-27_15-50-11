using System;
using UnityEngine;

/// <summary>
/// Vida por corazones/puntos. Sirve para el jugador (5) y para enemigos (30).
/// Lanza eventos para que HUD, sonido y otros sistemas reaccionen.
/// </summary>
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityTime = 0f;
    [SerializeField] private bool logDamage = false;

    public int Current { get; private set; }
    public int Max => maxHealth;
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    /// <summary>(vidaActual, vidaMaxima)</summary>
    public event Action<int, int> OnHealthChanged;
    /// <summary>Posición de quien hizo el daño.</summary>
    public event Action<Vector2> OnDamaged;
    public event Action OnDied;

    private float invulnerableUntil;

    private void Awake()
    {
        Current = maxHealth;
    }

    /// <summary>Devuelve true si el daño se aplicó.</summary>
    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (IsDead || IsInvulnerable || amount <= 0) return false;

        Current = Mathf.Max(0, Current - amount);
        invulnerableUntil = Time.time + invulnerabilityTime;

        if (logDamage) Debug.Log($"{name} recibe {amount} de daño. Vida: {Current}/{maxHealth}");

        OnDamaged?.Invoke(sourcePosition);
        OnHealthChanged?.Invoke(Current, maxHealth);

        if (Current <= 0)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    /// <summary>Fija la vida actual (por ejemplo al cargar un piso).</summary>
    public void SetCurrent(int value)
    {
        if (IsDead) return;
        Current = Mathf.Clamp(value, 1, maxHealth);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    /// <summary>Restaura la vida completa y revive (nuevo intento).</summary>
    public void ResetHealth()
    {
        IsDead = false;
        Current = maxHealth;
        invulnerableUntil = 0f;
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    public void SetMaxHealth(int value, bool refill = true)
    {
        maxHealth = Mathf.Max(1, value);
        if (refill) Current = maxHealth;
        else Current = Mathf.Min(Current, maxHealth);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }
}
