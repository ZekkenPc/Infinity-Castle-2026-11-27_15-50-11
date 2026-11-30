using System;
using UnityEngine;

/// <summary>
/// Datos globales de la partida. Se crea solo si no existe y sobrevive al cambio de escena.
/// Guarda lo permanente (monedas, XP, mejoras, progreso) y lo de la partida actual
/// (vida, armadura, pociones y arma), que se pierde al morir.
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

    // ---------- Permanente (sobrevive a la muerte) ----------
    public int Attempt { get; private set; } = 1;
    public int Score { get; private set; }
    public int Coins { get; private set; }
    public int Xp { get; private set; }
    public int MaxFloorReached { get; private set; }
    public bool TutorialCompleted { get; set; }
    public bool HasDiedOnce { get; set; }
    public bool CourtesyPotionGiven { get; set; }
    public bool ShopIntroSeen { get; set; }

    // Historia del Vampiro
    /// <summary>0 = aún no lo enfrenta; 1 = ya perdió contra él; 2 = lo derrotó.</summary>
    public int VampireEncounters { get; set; }
    public bool VampireDefeated { get; set; }
    public bool SpellsUnlocked { get; set; }
    /// <summary>El lobby avisa de las habilidades nuevas (no se guarda).</summary>
    public bool AnnounceVampireUnlocks { get; set; }

    // Tiempo de juego (no cuenta en los menús)
    public float PlayTime { get; private set; }
    public bool CountTime { get; set; } = true;
    public int SeenCastleCount => seenCastles.Count;
    private int abilityMask;
    private readonly System.Collections.Generic.HashSet<string> seenCastles = new System.Collections.Generic.HashSet<string>();

    // ---------- De la partida actual (se pierde al morir) ----------
    public int CurrentFloor { get; private set; }
    /// <summary>Vida con la que se entra al siguiente piso (-1 = vida completa).</summary>
    public int SavedHealth { get; private set; } = -1;
    public int SavedArmor { get; private set; }
    public int Potions { get; private set; }
    public int Arrows { get; private set; }
    public WeaponData EquippedWeapon { get; set; }

    public event Action<int> OnAttemptChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnCoinsChanged;
    public event Action<int> OnXpChanged;
    public event Action<int> OnPotionsChanged;
    public event Action<int> OnArrowsChanged;
    public event Action<Ability> OnAbilityUnlocked;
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

    private void Update()
    {
        if (CountTime) PlayTime += Time.deltaTime;
    }

    // ---------- Puntaje, monedas, XP ----------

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

    // ---------- Pociones ----------

    public void AddPotions(int amount)
    {
        Potions += amount;
        OnPotionsChanged?.Invoke(Potions);
    }

    public bool UsePotion()
    {
        if (Potions <= 0) return false;
        Potions--;
        OnPotionsChanged?.Invoke(Potions);
        return true;
    }

    // ---------- Flechas ----------

    public void AddArrows(int amount)
    {
        Arrows += amount;
        OnArrowsChanged?.Invoke(Arrows);
    }

    public bool TryUseArrow()
    {
        if (Arrows <= 0) return false;
        Arrows--;
        OnArrowsChanged?.Invoke(Arrows);
        return true;
    }

    // ---------- Habilidades ----------

    public bool IsAbilityUnlocked(Ability ability) => (abilityMask & (1 << (int)ability)) != 0;

    public void UnlockAbility(Ability ability)
    {
        abilityMask |= 1 << (int)ability;
        OnAbilityUnlocked?.Invoke(ability);
    }

    // ---------- Pisos y partida ----------

    public void SetCurrentFloor(int floor)
    {
        CurrentFloor = floor;
        MaxFloorReached = Mathf.Max(MaxFloorReached, floor);
    }

    /// <summary>Se llama al cruzar la puerta: guarda vida y armadura para el siguiente piso.</summary>
    public void SaveRunState(int health, int armor)
    {
        SavedHealth = health;
        SavedArmor = armor;
    }

    /// <summary>Compra de armadura en el lobby: vale para toda la partida.</summary>
    public void SetRunArmor(int armor) => SavedArmor = armor;

    /// <summary>En el lobby la vida se restaura por completo.</summary>
    public void HealFull() => SavedHealth = -1;

    /// <summary>Se llama al morir: se pierde todo el equipo (monedas, XP y mejoras se conservan).</summary>
    public void ResetRunState()
    {
        SavedHealth = -1;
        SavedArmor = 0;
        EquippedWeapon = null;
        Potions = 0;
        OnPotionsChanged?.Invoke(Potions);
        Arrows = 0;
        OnArrowsChanged?.Invoke(Arrows);
    }

    /// <summary>Cuenta un nuevo intento (los intentos son infinitos).</summary>
    public void StartNextAttempt()
    {
        Attempt++;
        OnAttemptChanged?.Invoke(Attempt);
    }

    public void ShowMessage(string text) => OnMessage?.Invoke(text);

    // ---------- Castillos conocidos ----------

    public bool HasSeenCastle(string castleName) => seenCastles.Contains(castleName);
    public void MarkCastleSeen(string castleName) => seenCastles.Add(castleName);

    // ---------- Guardado ----------

    public void Save()
    {
        SaveSystem.Save(new SaveData
        {
            coins = Coins,
            xp = Xp,
            score = Score,
            attempt = Attempt,
            maxFloorReached = MaxFloorReached,
            abilityMask = abilityMask,
            tutorialCompleted = TutorialCompleted,
            hasDiedOnce = HasDiedOnce,
            courtesyPotionGiven = CourtesyPotionGiven,
            shopIntroSeen = ShopIntroSeen,
            seenCastles = new System.Collections.Generic.List<string>(seenCastles).ToArray(),
            vampireEncounters = VampireEncounters,
            vampireDefeated = VampireDefeated,
            spellsUnlocked = SpellsUnlocked,
            playTime = PlayTime
        });
    }

    /// <summary>Carga el guardado (para el botón "Continuar" del menú). Devuelve false si no hay.</summary>
    public bool LoadSave()
    {
        SaveData d = SaveSystem.Load();
        if (d == null) return false;

        Coins = d.coins;
        Xp = d.xp;
        Score = d.score;
        Attempt = Mathf.Max(1, d.attempt);
        MaxFloorReached = d.maxFloorReached;
        abilityMask = d.abilityMask;
        TutorialCompleted = d.tutorialCompleted;
        HasDiedOnce = d.hasDiedOnce;
        CourtesyPotionGiven = d.courtesyPotionGiven;
        ShopIntroSeen = d.shopIntroSeen;
        VampireEncounters = d.vampireEncounters;
        VampireDefeated = d.vampireDefeated;
        SpellsUnlocked = d.spellsUnlocked;
        PlayTime = d.playTime;
        seenCastles.Clear();
        if (d.seenCastles != null)
            foreach (string c in d.seenCastles) seenCastles.Add(c);
        ResetRunState();

        OnCoinsChanged?.Invoke(Coins);
        OnXpChanged?.Invoke(Xp);
        OnScoreChanged?.Invoke(Score);
        OnAttemptChanged?.Invoke(Attempt);
        return true;
    }

    /// <summary>Empieza desde cero y borra el guardado ("Nueva partida").</summary>
    public void NewGame()
    {
        SaveSystem.Delete();

        Attempt = 1;
        Score = 0;
        Coins = 0;
        Xp = 0;
        MaxFloorReached = 0;
        abilityMask = 0;
        TutorialCompleted = false;
        HasDiedOnce = false;
        CourtesyPotionGiven = false;
        ShopIntroSeen = false;
        VampireEncounters = 0;
        VampireDefeated = false;
        SpellsUnlocked = false;
        AnnounceVampireUnlocks = false;
        PlayTime = 0f;
        seenCastles.Clear();
        ResetRunState();

        OnCoinsChanged?.Invoke(Coins);
        OnXpChanged?.Invoke(Xp);
        OnScoreChanged?.Invoke(Score);
        OnAttemptChanged?.Invoke(Attempt);
    }
}
