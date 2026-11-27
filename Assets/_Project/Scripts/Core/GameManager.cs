using System;
using UnityEngine;

/// <summary>
/// Datos globales de la partida: intento, puntaje, monedas y XP.
/// Se crea solo si no existe en la escena y sobrevive al cambio de escena.
/// </summary>
public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    private static bool quitting;

    public static bool HasInstance => instance != null;

    public static GameManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                instance = FindFirstObjectByType<GameManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    instance = go.AddComponent<GameManager>();
                }
            }
            return instance;
        }
    }

    public int Attempt { get; private set; } = 1;
    public int Score { get; private set; }
    public int Coins { get; private set; }
    public int Xp { get; private set; }

    // Estado de la partida que debe sobrevivir al cambio de piso
    public int CurrentFloor { get; private set; }
    public int MaxFloorReached { get; private set; }
    /// <summary>Vida con la que se entra al siguiente piso (-1 = vida completa).</summary>
    public int SavedHealth { get; private set; } = -1;
    public WeaponData EquippedWeapon { get; set; }

    public event Action<int> OnAttemptChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnCoinsChanged;
    public event Action<int> OnXpChanged;
    public event Action<string> OnMessage;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnApplicationQuit() => quitting = true;

    public void AddScore(int amount)
    {
        Score += amount;
        OnScoreChanged?.Invoke(Score);
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        OnCoinsChanged?.Invoke(Coins);
    }

    public bool SpendCoins(int amount)
    {
        if (Coins < amount) return false;
        Coins -= amount;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

    public void AddXp(int amount)
    {
        Xp += amount;
        OnXpChanged?.Invoke(Xp);
    }

    public bool SpendXp(int amount)
    {
        if (Xp < amount) return false;
        Xp -= amount;
        OnXpChanged?.Invoke(Xp);
        return true;
    }

    public void SetCurrentFloor(int floor)
    {
        CurrentFloor = floor;
        MaxFloorReached = Mathf.Max(MaxFloorReached, floor);
    }

    public void SaveRunHealth(int value) => SavedHealth = value;

    /// <summary>Al morir se pierde el equipo y la vida guardada (monedas y XP se conservan).</summary>
    public void ResetRunState()
    {
        SavedHealth = -1;
        EquippedWeapon = null;
    }

    /// <summary>Muestra un aviso corto en la HUD (arma recogida, mejora, etc.).</summary>
    public void ShowMessage(string text) => OnMessage?.Invoke(text);

    /// <summary>Se llama al morir: cuenta un nuevo intento (los intentos son infinitos).</summary>
    public void StartNextAttempt()
    {
        Attempt++;
        OnAttemptChanged?.Invoke(Attempt);
    }
}
