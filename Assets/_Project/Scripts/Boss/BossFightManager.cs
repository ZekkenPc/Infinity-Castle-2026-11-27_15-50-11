using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dirige el combate contra el Vampiro y sus eventos de historia.
/// Primer encuentro: vida muy alta y derrota guionizada (siempre pierdes); desbloquea
/// los hechizos y el salto de pared. Segundo encuentro: se puede ganar; termina la beta.
/// </summary>
public class BossFightManager : MonoBehaviour
{
    public static event Action OnBossFightStarted;
    public static event Action OnScriptedDefeat;
    public static event Action OnBossDefeated;

    [Header("Referencias")]
    [SerializeField] private VampireData data;
    [SerializeField] private VampireController vampire;
    [SerializeField] private PlayerController player;
    [SerializeField] private DialogBox dialog;
    [SerializeField] private BossHealthBar bossBar;
    [Tooltip("Cámara que sigue al jugador: enfoca al Vampiro cuando aparece y cuando cae")]
    [SerializeField] private CameraFollow2D cameraFollow;
    [Tooltip("Segundos que la cámara tarda en llegar al Vampiro antes de que hable")]
    [SerializeField] private float focusDelay = 0.9f;
    [Tooltip("Imagen negra de pantalla completa para el fundido (opcional)")]
    [SerializeField] private Image fadeImage;

    [Header("Escenas")]
    [SerializeField] private string endSceneName = "EndBeta";
    [SerializeField] private string lobbySceneName = "Lobby";

    [Header("Diálogos (formato «Quien habla|Texto»)")]
    [SerializeField]
    private string[] firstIntroLines =
    {
        "Vampiro|Así que llegaste hasta aquí, explorador. Qué valiente... y qué tonto.",
        "Explorador|¿Quién eres? ¿Por qué estoy atrapado en este lugar?",
        "Vampiro|Este castillo es tu mente, y yo soy su dueño. Nadie sale de aquí."
    };

    [SerializeField]
    private string[] secondIntroLines =
    {
        "Vampiro|Otra vez tú. Eres terco, explorador.",
        "Vampiro|Esta vez no te será tan fácil... o quizá sí."
    };

    [SerializeField]
    private string[] scriptedLossLines =
    {
        "Vampiro|Basta. Esto ya me aburre.",
        "Vampiro|Ja, ja, ja... ¿De verdad creías que podías vencerme?",
        "Vampiro|Vuelve a intentarlo. Me divierte verte caer. Y cada vez que lo hagas, recordarás un poco más."
    };

    [SerializeField]
    private string[] victoryLines =
    {
        "Vampiro|Imposible... Me venciste.",
        "Vampiro|Pero esto no ha terminado. Te esperaré en el último piso: el piso 20.",
        "Explorador|Entonces allí te encontraré."
    };

    private Health vampireHealth;
    private Health playerHealth;
    private bool firstFight;
    private bool scriptedDone;
    private bool victoryStarted;

    private void Awake()
    {
        vampireHealth = vampire.GetComponent<Health>();
        playerHealth = player.GetComponent<Health>();
    }

    private void OnEnable()
    {
        vampireHealth.OnHealthChanged += HandleBossHealth;
        vampireHealth.OnDied += HandleBossDied;
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void OnDisable()
    {
        vampireHealth.OnHealthChanged -= HandleBossHealth;
        vampireHealth.OnDied -= HandleBossDied;
        playerHealth.OnDied -= HandlePlayerDied;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        gm.SetCurrentFloor(3);

        firstFight = gm.VampireEncounters == 0;
        vampireHealth.SetMaxHealth(firstFight ? data.firstEncounterHealth : data.secondEncounterHealth);

        if (fadeImage != null) SetFade(0f);

        StartCoroutine(IntroRoutine());
    }

    // ---------------- Inicio ----------------

    private IEnumerator IntroRoutine()
    {
        yield return null; // deja que los demás scripts terminen su Start

        player.SetControlEnabled(false);
        vampire.SetFrozen(true);

        // La cámara viaja hasta el Vampiro: que el jugador lo vea antes de que hable
        if (cameraFollow != null)
        {
            cameraFollow.Focus(vampire.transform);
            yield return new WaitForSeconds(focusDelay);
        }

        yield return dialog.Show(firstFight ? firstIntroLines : secondIntroLines);

        if (cameraFollow != null)
        {
            cameraFollow.Release();
            yield return new WaitForSeconds(focusDelay * 0.6f);
        }

        player.SetControlEnabled(true);
        vampire.SetFrozen(false);
        if (bossBar != null) bossBar.Show(vampireHealth, "El Vampiro");

        OnBossFightStarted?.Invoke();
    }

    // ---------------- Eventos de vida ----------------

    private void HandleBossHealth(int current, int max)
    {
        if (firstFight && !scriptedDone && current <= max * data.scriptedLossThreshold)
        {
            scriptedDone = true;
            StartCoroutine(ScriptedLossRoutine());
        }
    }

    private void HandlePlayerDied()
    {
        // Si el jugador muere antes del umbral en el primer encuentro, también cuenta como derrota del evento
        if (firstFight && !scriptedDone)
        {
            scriptedDone = true;
            UnlockVampireRewards();
            GameManager.Instance.ShowMessage("El Vampiro se ríe de ti...");
        }

        vampire.SetFrozen(true);
        if (bossBar != null) bossBar.Hide();
    }

    private void HandleBossDied()
    {
        if (victoryStarted) return;
        victoryStarted = true;
        StartCoroutine(VictoryRoutine());
    }

    // ---------------- Derrota guionizada ----------------

    private IEnumerator ScriptedLossRoutine()
    {
        vampire.SetFrozen(true);
        player.SetControlEnabled(false);
        if (bossBar != null) bossBar.Hide();

        Time.timeScale = 0f;
        yield return dialog.Show(scriptedLossLines);

        if (fadeImage != null) yield return FadeTo(1f, 0.6f);
        Time.timeScale = 1f;

        UnlockVampireRewards();
        OnScriptedDefeat?.Invoke();

        // El jugador cae ignorando invulnerabilidad: PlayerLife lo lleva al lobby
        playerHealth.Kill(vampire.transform.position);
    }

    /// <summary>Tras el primer encuentro: hechizos y salto de pared gratis.</summary>
    private void UnlockVampireRewards()
    {
        GameManager gm = GameManager.Instance;
        gm.VampireEncounters = Mathf.Max(1, gm.VampireEncounters);
        gm.SpellsUnlocked = true;
        gm.UnlockAbility(Ability.WallJump);
        gm.AnnounceVampireUnlocks = true;
        gm.Save();
    }

    // ---------------- Victoria ----------------

    private IEnumerator VictoryRoutine()
    {
        player.SetControlEnabled(false);
        if (bossBar != null) bossBar.Hide();

        // La cámara muestra cómo cae el Vampiro mientras dice sus últimas palabras
        if (cameraFollow != null) cameraFollow.Focus(vampire.transform);

        yield return new WaitForSeconds(1.5f);
        yield return dialog.Show(victoryLines);

        GameManager gm = GameManager.Instance;
        gm.VampireEncounters = 2;
        gm.VampireDefeated = true;
        gm.AddScore(1000);
        gm.Save();

        OnBossDefeated?.Invoke();

        if (fadeImage != null) yield return FadeTo(1f, 0.8f);

        if (!string.IsNullOrEmpty(endSceneName) && Application.CanStreamedLevelBeLoaded(endSceneName))
        {
            SceneManager.LoadScene(endSceneName);
        }
        else
        {
            gm.ShowMessage("Fin de la beta (falta crear la escena EndBeta).");
            SceneManager.LoadScene(lobbySceneName);
        }
    }

    // ---------------- Fundido ----------------

    private void SetFade(float alpha)
    {
        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    private IEnumerator FadeTo(float target, float duration)
    {
        float start = fadeImage.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime; // funciona con Time.timeScale = 0
            SetFade(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        SetFade(target);
    }
}
