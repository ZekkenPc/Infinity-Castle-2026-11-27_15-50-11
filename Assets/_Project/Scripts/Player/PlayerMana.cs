using System;
using UnityEngine;

/// <summary>
/// Maná del jugador: máximo 100, se recarga completo en unos 10 segundos (10 por segundo).
/// </summary>
public class PlayerMana : MonoBehaviour
{
    [SerializeField] private int maxMana = 100;
    [SerializeField] private float regenPerSecond = 10f;
    [Tooltip("Segundos de espera tras gastar maná antes de empezar a recargar")]
    [SerializeField] private float regenDelay = 0f;

    public float Current { get; private set; }
    public int Max => maxMana;

    /// <summary>(maná actual, maná máximo)</summary>
    public event Action<float, int> OnManaChanged;

    private float nextRegenTime;

    private void Awake() => Current = maxMana;

    private void Start() => OnManaChanged?.Invoke(Current, maxMana);

    private void Update()
    {
        if (Current >= maxMana || Time.time < nextRegenTime) return;

        Current = Mathf.Min(maxMana, Current + regenPerSecond * Time.deltaTime);
        OnManaChanged?.Invoke(Current, maxMana);
    }

    public bool TrySpend(int amount)
    {
        if (Current < amount) return false;

        Current -= amount;
        nextRegenTime = Time.time + regenDelay;
        OnManaChanged?.Invoke(Current, maxMana);
        return true;
    }

    public void Refill()
    {
        Current = maxMana;
        OnManaChanged?.Invoke(Current, maxMana);
    }
}
