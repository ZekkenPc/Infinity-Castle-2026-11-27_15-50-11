using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Qué tiene que pasar para dar por terminado un paso del tutorial.</summary>
public enum StepCondition
{
    Timer,           // pasan N segundos
    EnterZone,       // el jugador llega a una TutorialZone
    Jump,            // el jugador salta N veces
    EquipWeapon,     // el jugador recoge/equipa un arma
    Attack,          // el jugador ataca N veces
    TargetDefeated,  // muere un objeto con Health (muñeco de práctica)
    EnterDoor        // el jugador entra por una ExitDoor
}

/// <summary>Un paso del tutorial. Se edita desde el Inspector del TutorialManager.</summary>
[Serializable]
public class TutorialStep
{
    public string name = "Paso";
    [TextArea(2, 4)] public string prompt;
    public StepCondition condition;

    [Tooltip("Saltos o ataques necesarios (Jump / Attack)")]
    public int count = 1;
    [Tooltip("Segundos de espera (Timer)")]
    public float seconds = 3f;
    [Tooltip("Zona que hay que alcanzar (EnterZone)")]
    public TutorialZone zone;
    [Tooltip("Objeto que hay que derrotar (TargetDefeated)")]
    public Health target;

    [Tooltip("Objetos que aparecen al empezar el paso (zona, espada, puerta...)")]
    public GameObject[] activateOnStart;
    [Tooltip("Puerta que se abre al empezar el paso")]
    public ExitDoor unlockDoor;
    [Tooltip("Aviso que sale en la HUD al terminar el paso")]
    public string completeMessage;
}

/// <summary>
/// Tutorial del piso -1 (Bloque 8). El protagonista despierta tumbado y sin recuerdos;
/// después, cada paso se completa con un EVENTO del juego (llegar a una zona, saltar,
/// equipar un arma, atacar, derrotar al muñeco, entrar por la puerta).
/// Cuenta la historia: al "recordar" las armas aparece la espada y al "recordar"
/// los castillos aparece la puerta al lobby.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    /// <summary>Empieza el tutorial (texto de introducción).</summary>
    public static event Action<string> OnTutorialStarted;
    /// <summary>(número de paso desde 1, total de pasos, texto de instrucción)</summary>
    public static event Action<int, int, string> OnStepStarted;
    /// <summary>Número de paso (desde 1) que se completó.</summary>
    public static event Action<int> OnStepCompleted;
    /// <summary>Se completaron todos los pasos.</summary>
    public static event Action OnTutorialCompleted;

    [Header("Jugador (si se dejan vacíos se buscan solos)")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat combat;

    [Header("Despertar")]
    [TextArea(2, 4)]
    [SerializeField] private string introText = "Despiertas en el suelo...\nNo recuerdas nada.";
    [Tooltip("Segundos hasta que el protagonista empieza a levantarse (≈ hold + fade de la HUD)")]
    [SerializeField] private float introDuration = 4.5f;
    [SerializeField] private float getUpDuration = 0.8f;

    [Header("Pasos")]
    [SerializeField] private float pauseBetweenSteps = 0.8f;
    [SerializeField] private List<TutorialStep> steps = new List<TutorialStep>();

    private TutorialStep current;
    private int currentIndex;
    private int counter;
    private float timer;
    private bool stepDone = true;

    // ---------------- Valores por defecto ----------------

    /// <summary>Al agregar el componente se llena la lista con los 7 pasos de la beta.</summary>
    private void Reset()
    {
        steps = new List<TutorialStep>
        {
            new TutorialStep
            {
                name = "Moverse",
                prompt = "Muévete con A y D (o las flechas).\nCamina hasta la marca.",
                condition = StepCondition.EnterZone,
                completeMessage = "¡Bien!"
            },
            new TutorialStep
            {
                name = "Saltar",
                prompt = "Salta con ESPACIO.\nMantenlo pulsado para saltar más alto.",
                condition = StepCondition.Jump,
                count = 2
            },
            new TutorialStep
            {
                name = "Subir a la plataforma",
                prompt = "Sube a la plataforma.",
                condition = StepCondition.EnterZone,
                completeMessage = "¡Bien!"
            },
            new TutorialStep
            {
                name = "Recordar las armas",
                prompt = "Recuerdas que existían las armas...\nRecoge la espada.",
                condition = StepCondition.EquipWeapon
            },
            new TutorialStep
            {
                name = "Atacar",
                prompt = "Ataca con clic izquierdo o J.",
                condition = StepCondition.Attack,
                count = 3
            },
            new TutorialStep
            {
                name = "Muñeco de práctica",
                prompt = "Derrota al muñeco de práctica.",
                condition = StepCondition.TargetDefeated,
                completeMessage = "¡Derrotado!"
            },
            new TutorialStep
            {
                name = "Recordar los castillos",
                prompt = "Recuerdas los castillos...\nHa aparecido una puerta. Entra.",
                condition = StepCondition.EnterDoor,
                completeMessage = "¡Tutorial completado!"
            }
        };
    }

    // ---------------- Ciclo de vida ----------------

    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (combat == null && player != null) combat = player.GetComponent<PlayerCombat>();
    }

    private void OnEnable()
    {
        if (player != null) player.OnJumped += HandleJumped;
        if (combat != null)
        {
            combat.OnAttacked += HandleAttacked;
            combat.OnWeaponChanged += HandleWeaponChanged;
        }
        TutorialZone.OnZoneEntered += HandleZoneEntered;
        ExitDoor.OnDoorEntered += HandleDoorEntered;
    }

    private void OnDisable()
    {
        if (player != null) player.OnJumped -= HandleJumped;
        if (combat != null)
        {
            combat.OnAttacked -= HandleAttacked;
            combat.OnWeaponChanged -= HandleWeaponChanged;
        }
        TutorialZone.OnZoneEntered -= HandleZoneEntered;
        ExitDoor.OnDoorEntered -= HandleDoorEntered;

        if (current != null && !stepDone && current.target != null)
            current.target.OnDied -= HandleTargetDied;
    }

    private void Start() => StartCoroutine(Run());

    // ---------------- Flujo principal ----------------

    private IEnumerator Run()
    {
        if (steps.Count == 0)
        {
            Debug.LogWarning("TutorialManager: no hay pasos. Agrega el componente de nuevo o usa Reset en el menú ⋮.");
            yield break;
        }

        // Despierta tumbado y sin poder moverse
        if (player != null)
        {
            player.SetControlEnabled(false);
            player.SetLying(true, true);
        }

        OnTutorialStarted?.Invoke(introText);
        yield return new WaitForSeconds(introDuration);

        if (player != null) player.SetLying(false);
        yield return new WaitForSeconds(getUpDuration);
        if (player != null) player.SetControlEnabled(true);

        for (int i = 0; i < steps.Count; i++)
        {
            BeginStep(i);

            while (!stepDone)
            {
                if (current.condition == StepCondition.Timer)
                {
                    timer -= Time.deltaTime;
                    if (timer <= 0f) CompleteStep();
                }
                yield return null;
            }

            if (i < steps.Count - 1)
                yield return new WaitForSeconds(pauseBetweenSteps);
        }
    }

    private void BeginStep(int index)
    {
        currentIndex = index;
        current = steps[index];
        stepDone = false;
        counter = 0;
        timer = current.seconds;

        if (current.activateOnStart != null)
            foreach (GameObject go in current.activateOnStart)
                if (go != null) go.SetActive(true);

        if (current.unlockDoor != null) current.unlockDoor.Unlock();

        if (current.condition == StepCondition.TargetDefeated && current.target != null)
            current.target.OnDied += HandleTargetDied;

        OnStepStarted?.Invoke(index + 1, steps.Count, current.prompt);

        CheckAlreadyMet();
    }

    /// <summary>Por si la condición ya se cumplía al empezar el paso (o el paso está mal configurado).</summary>
    private void CheckAlreadyMet()
    {
        switch (current.condition)
        {
            case StepCondition.EnterZone:
                if (current.zone == null)
                {
                    Debug.LogWarning($"TutorialManager: el paso '{current.name}' no tiene zona asignada.");
                    CompleteStep();
                }
                else if (current.zone.PlayerInside) CompleteStep();
                break;

            case StepCondition.TargetDefeated:
                if (current.target == null)
                {
                    Debug.LogWarning($"TutorialManager: el paso '{current.name}' no tiene objetivo asignado.");
                    CompleteStep();
                }
                else if (current.target.IsDead) CompleteStep();
                break;

            case StepCondition.EquipWeapon:
                if (combat != null && combat.CurrentWeapon != null) CompleteStep();
                break;
        }
    }

    private void CompleteStep()
    {
        if (stepDone || current == null) return;
        stepDone = true;

        if (current.condition == StepCondition.TargetDefeated && current.target != null)
            current.target.OnDied -= HandleTargetDied;

        OnStepCompleted?.Invoke(currentIndex + 1);

        if (!string.IsNullOrEmpty(current.completeMessage))
            GameManager.Instance.ShowMessage(current.completeMessage);

        // Se avisa aquí (no en la corrutina) porque la última puerta puede cargar otra escena
        if (currentIndex >= steps.Count - 1)
            OnTutorialCompleted?.Invoke();
    }

    private bool Is(StepCondition condition) =>
        current != null && !stepDone && current.condition == condition;

    // ---------------- Eventos que completan pasos ----------------

    private void HandleJumped()
    {
        if (!Is(StepCondition.Jump)) return;
        counter++;
        if (counter >= current.count) CompleteStep();
    }

    private void HandleAttacked()
    {
        if (!Is(StepCondition.Attack)) return;
        counter++;
        if (counter >= current.count) CompleteStep();
    }

    private void HandleWeaponChanged(WeaponData weapon)
    {
        if (Is(StepCondition.EquipWeapon) && weapon != null) CompleteStep();
    }

    private void HandleZoneEntered(TutorialZone zone)
    {
        if (Is(StepCondition.EnterZone) && current.zone == zone) CompleteStep();
    }

    private void HandleTargetDied()
    {
        if (Is(StepCondition.TargetDefeated)) CompleteStep();
    }

    private void HandleDoorEntered(string nextScene)
    {
        if (Is(StepCondition.EnterDoor)) CompleteStep();
    }
}
