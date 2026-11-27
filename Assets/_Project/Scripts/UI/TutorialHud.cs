using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// HUD del tutorial: la instrucción del paso actual y el fundido desde negro al despertar.
/// Se agrega al Canvas junto al HudController. Escucha los eventos del TutorialManager.
/// </summary>
public class TutorialHud : MonoBehaviour
{
    [Header("Instrucción del paso")]
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private TMP_Text counterText;

    [Header("Despertar (pantalla negra)")]
    [Tooltip("Imagen negra a pantalla completa con un CanvasGroup. El texto de introducción va como hijo.")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private TMP_Text introText;
    [SerializeField] private float holdBlackTime = 2f;
    [SerializeField] private float fadeTime = 2f;

    private void Awake()
    {
        if (promptPanel != null) promptPanel.SetActive(false);
    }

    private void OnEnable()
    {
        TutorialManager.OnTutorialStarted += HandleStarted;
        TutorialManager.OnStepStarted += HandleStepStarted;
        TutorialManager.OnStepCompleted += HandleStepCompleted;
        TutorialManager.OnTutorialCompleted += HandleCompleted;
    }

    private void OnDisable()
    {
        TutorialManager.OnTutorialStarted -= HandleStarted;
        TutorialManager.OnStepStarted -= HandleStepStarted;
        TutorialManager.OnStepCompleted -= HandleStepCompleted;
        TutorialManager.OnTutorialCompleted -= HandleCompleted;
    }

    private void HandleStarted(string intro) => StartCoroutine(WakeRoutine(intro));

    private IEnumerator WakeRoutine(string intro)
    {
        if (blackScreen != null)
        {
            blackScreen.gameObject.SetActive(true);
            blackScreen.alpha = 1f;
        }

        if (introText != null)
        {
            introText.text = intro;
            introText.gameObject.SetActive(true);
        }

        yield return new WaitForSeconds(holdBlackTime);

        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            if (blackScreen != null) blackScreen.alpha = 1f - Mathf.Clamp01(t / fadeTime);
            yield return null;
        }

        if (blackScreen != null) blackScreen.gameObject.SetActive(false);
    }

    private void HandleStepStarted(int index, int total, string prompt)
    {
        if (promptPanel != null) promptPanel.SetActive(true);
        if (promptText != null) promptText.text = prompt;
        if (counterText != null) counterText.text = $"Tutorial {index}/{total}";
    }

    private void HandleStepCompleted(int index)
    {
        if (promptPanel != null) promptPanel.SetActive(false);
    }

    private void HandleCompleted()
    {
        if (promptPanel != null) promptPanel.SetActive(false);
    }
}
