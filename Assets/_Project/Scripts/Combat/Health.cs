using System;
using UnityEngine;

/// <summary>
/// Vida por corazones/puntos, con armadura opcional que absorbe el daño primero.
/// Sirve para el jugador (5) y para enemigos (30).
/// </summary>
public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float invulnerabilityTime = 0f;
    [SerializeField] private bool logDamage = false;

    public int Current { get; private set; }
    public int Max => maxHealth;
    public int Armor { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    /// <summary>(vidaActual, vidaMaxima)</summary>
    public event Action<int, int> OnHealthChanged;
    public event Action<int> OnArmorChanged;
    /// <summary>Posición de quien hizo el daño.</summary>
    public event Action<Vector2> OnDamaged;
    public event Action OnDied;

    private float invulnerableUntil;

    private void Awake()
    {
        Current = maxHealth;
    }

    /// <summary>Devuelve true si el golpe se aplicó (aunque la armadura lo absorba).</summary>
    public bool TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (IsDead || IsInvulnerable || amount <= 0) return false;

        int remaining = amount;

        if (Armor > 0)
        {
            // La armadura bloquea el golpe COMPLETO (aunque sea doble); gasta tantos puntos como el daño
            Armor = Mathf.Max(0, Armor - amount);
            remaining = 0;
            OnArmorChanged?.Invoke(Armor);
        }

        if (remaining > 0)
            Current = Mathf.Max(0, Current - remaining);

        invulnerableUntil = Time.time + invulnerabilityTime;

        if (logDamage) Debug.Log($"{name} recibe {amount} de daño. Vida: {Current}/{maxHealth}, armadura: {Armor}");

        OnDamaged?.Invoke(sourcePosition);
        if (remaining > 0) OnHealthChanged?.Invoke(Current, maxHealth);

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

    public void SetArmor(int value)
    {
        Armor = Mathf.Max(0, value);
        OnArmorChanged?.Invoke(Armor);
    }

    /// <summary>Da invulnerabilidad temporal (por ejemplo durante el dash).</summary>
    public void GrantInvulnerability(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    /// <summary>Mata al instante, ignorando invulnerabilidad y armadura (eventos de historia).</summary>
    public void Kill(Vector2 sourcePosition)
    {
        if (IsDead) return;

        Armor = 0;
        Current = 0;
        IsDead = true;

        OnArmorChanged?.Invoke(Armor);
        OnDamaged?.Invoke(sourcePosition);
        OnHealthChanged?.Invoke(Current, maxHealth);
        OnDied?.Invoke();
    }

    /// <summary>Restaura la vida completa y revive (nuevo intento). La armadura se pierde.</summary>
    public void ResetHealth()
    {
        IsDead = false;
        Current = maxHealth;
        Armor = 0;
        invulnerableUntil = 0f;
        OnHealthChanged?.Invoke(Current, maxHealth);
        OnArmorChanged?.Invoke(Armor);
    }

    public void SetMaxHealth(int value, bool refill = true)
    {
        maxHealth = Mathf.Max(1, value);
        if (refill) Current = maxHealth;
        else Current = Mathf.Min(Current, maxHealth);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }
}
