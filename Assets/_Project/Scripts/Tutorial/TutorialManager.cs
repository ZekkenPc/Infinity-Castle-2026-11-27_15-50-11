using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TutorialCondition
{
    AnyKey,         // cualquier tecla, clic o botón
    MoveDistance,   // alejarse "value" unidades del punto donde empezó el paso
    Jump,           // saltar
    Attack,         // atacar
    WeaponEquipped, // equipar un arma
    EnemyKilled,    // derrotar "value" enemigos
    ReachZone,      // entrar en la zona "zone"
    Wait            // esperar "value" segundos
}

[Serializable]
public class TutorialStep
{
    public string name = "Paso";
    [TextArea(2, 4)] public string instruction;
    public TutorialCondition condition = TutorialCondition.Wait;
    [Tooltip("Distancia, cantidad de enemigos o segundos, según la condición")]
    public float value = 1f;
    [Tooltip("Solo para ReachZone: centro de la zona")]
    public Transform zone;
    public Vector2 zoneSize = new Vector2(2f, 4f);

    [Header("Opciones")]
    public bool lockControl = false;
    public bool standUpOnComplete = false;
    public float pauseAfter = 1f;

    [Header("El mundo cambia")]
    [Tooltip("Objetos que aparecen al empezar el paso")]
    public GameObject[] activateOnStart;
    [Tooltip("Objetos que aparecen al terminar el paso")]
    public GameObject[] activateOnComplete;
    [TextArea(2, 4)] public string memoryOnComplete;
}

/// <summary>
/// Tutorial del piso -1, guiado por pasos y eventos. El protagonista despierta en el suelo,
/// aprende a moverse, saltar y atacar, y el mundo cambia conforme recuerda cosas.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    /// <summary>Se dispara cuando termina el último paso.</summary>
    public static event Action OnTutorialCompleted;

    [Header("Pasos")]
    [SerializeField] private TutorialStep[] steps;
    [SerializeField] private bool startLying = true;

    [Header("Referencias")]
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private ExitDoor exitDoor;

    [Header("Textos")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text memoryText;
    [SerializeField] private float memoryDuration = 5f;
    [TextArea(2, 3)]
    [SerializeField] private string finalMessage = "Entra por la puerta para continuar.";

    private int current = -1;
    private bool transitioning;
    private bool finished;
    private float stepTimer;
    private float stepStartX;
    private bool jumped, attacked, weaponEquipped;
    private int kills;
    private Coroutine memoryRoutine;

    private void OnEnable()
    {
        if (player != null) player.OnJumped += HandleJumped;
        if (combat != null)
        {
            combat.OnAttackPerformed += HandleAttacked;
            combat.OnWeaponChanged += HandleWeaponChanged;
        }
        EnemyController.OnAnyEnemyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        if (player != null) player.OnJumped -= HandleJumped;
        if (combat != null)
        {
            combat.OnAttackPerformed -= HandleAttacked;
            combat.OnWeaponChanged -= HandleWeaponChanged;
        }
        EnemyController.OnAnyEnemyDied -= HandleEnemyDied;
    }

    private void Start()
    {
        GameManager.Instance.SetCurrentFloor(-1);

        if (memoryText != null) memoryText.gameObject.SetActive(false);
        if (startLying && player != null) player.SetLyingDown(true);

        if (steps == null || steps.Length == 0)
        {
            FinishTutorial();
            return;
        }
        StartStep(0);
    }

    private void Update()
    {
        if (finished || transitioning || current < 0 || current >= steps.Length) return;

        stepTimer += Time.deltaTime;
        if (IsConditionMet(steps[current]))
            StartCoroutine(CompleteStep());
    }

    // ---------------- Eventos ----------------

    private void HandleJumped() => jumped = true;
    private void HandleAttacked() => attacked = true;
    private void HandleWeaponChanged(WeaponData w) { if (w != null) weaponEquipped = true; }
    private void HandleEnemyDied(EnemyController e) => kills++;

    // ---------------- Pasos ----------------

    private void StartStep(int index)
    {
        current = index;
        TutorialStep step = steps[index];

        jumped = attacked = weaponEquipped = false;
        kills = 0;
        stepTimer = 0f;
        stepStartX = player != null ? player.transform.position.x : 0f;

        if (instructionText != null)
        {
            instructionText.text = step.instruction;
            instructionText.gameObject.SetActive(true);
        }

        if (player != null) player.SetControlEnabled(!step.lockControl);
        ActivateWithEffect(step.activateOnStart);
    }

    private IEnumerator CompleteStep()
    {
        transitioning = true;
        TutorialStep step = steps[current];

        if (instructionText != null) instructionText.gameObject.SetActive(false);

        if (step.standUpOnComplete && player != null)
        {
            player.SetLyingDown(false);
            player.SetControlEnabled(true);
        }

        ActivateWithEffect(step.activateOnComplete);

        if (!string.IsNullOrEmpty(step.memoryOnComplete))
            ShowMemory(step.memoryOnComplete);

        yield return new WaitForSeconds(step.pauseAfter);

        if (current + 1 >= steps.Length) FinishTutorial();
        else StartStep(current + 1);

        transitioning = false;
    }

    private bool IsConditionMet(TutorialStep step)
    {
        switch (step.condition)
        {
            case TutorialCondition.AnyKey:
                return stepTimer > 0.4f && AnyKeyPressed();

            case TutorialCondition.MoveDistance:
                return player != null && Mathf.Abs(player.transform.position.x - stepStartX) >= step.value;

            case TutorialCondition.Jump:
                return jumped;

            case TutorialCondition.Attack:
                return attacked;

            case TutorialCondition.WeaponEquipped:
                return weaponEquipped;

            case TutorialCondition.EnemyKilled:
                return kills >= Mathf.RoundToInt(step.value);

            case TutorialCondition.ReachZone:
                return step.zone != null &&
                       Physics2D.OverlapBox(step.zone.position, step.zoneSize, 0f, playerLayer) != null;

            case TutorialCondition.Wait:
                return stepTimer >= step.value;
        }
        return false;
    }

    private static bool AnyKeyPressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) return true;

        Gamepad gp = Gamepad.current;
        if (gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame)) return true;

        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
    }

    private void FinishTutorial()
    {
        finished = true;

        if (instructionText != null)
        {
            instructionText.text = finalMessage;
            instructionText.gameObject.SetActive(true);
        }

        if (player != null) player.SetControlEnabled(true);
        if (exitDoor != null) exitDoor.Unlock();

        GameManager.Instance.TutorialCompleted = true;
        OnTutorialCompleted?.Invoke();
    }

    // ---------------- Efectos ----------------

    private void ActivateWithEffect(GameObject[] objects)
    {
        if (objects == null) return;
        foreach (GameObject go in objects)
        {
            if (go == null) continue;
            go.SetActive(true);
            StartCoroutine(PopIn(go.transform));
        }
    }

    private IEnumerator PopIn(Transform t)
    {
        Vector3 target = t.localScale;
        t.localScale = Vector3.zero;

        float time = 0f;
        const float duration = 0.45f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / duration);
            // Rebote suave al aparecer
            float eased = 1f + 2.7f * Mathf.Pow(k - 1f, 3f) + 1.7f * Mathf.Pow(k - 1f, 2f);
            if (t != null) t.localScale = target * eased;
            yield return null;
        }
        if (t != null) t.localScale = target;
    }

    private void ShowMemory(string text)
    {
        if (memoryText == null) return;
        if (memoryRoutine != null) StopCoroutine(memoryRoutine);
        memoryRoutine = StartCoroutine(MemoryRoutine(text));
    }

    private IEnumerator MemoryRoutine(string text)
    {
        memoryText.text = text;
        memoryText.gameObject.SetActive(true);
        yield return new WaitForSeconds(memoryDuration);
        memoryText.gameObject.SetActive(false);
        memoryRoutine = null;
    }

    private void OnDrawGizmosSelected()
    {
        if (steps == null) return;
        Gizmos.color = Color.cyan;
        foreach (TutorialStep s in steps)
            if (s.condition == TutorialCondition.ReachZone && s.zone != null)
                Gizmos.DrawWireCube(s.zone.position, new Vector3(s.zoneSize.x, s.zoneSize.y, 0f));
    }
}
