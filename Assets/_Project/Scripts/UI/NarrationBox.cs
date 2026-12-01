using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Narración breve del protagonista en la parte de abajo de la pantalla (al entrar a un castillo).
/// No detiene el juego: cada frase se muestra unos segundos y pasa sola; Enter la adelanta.
/// </summary>
public class NarrationBox : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private CanvasGroup group;

    [Header("Tiempos")]
    [SerializeField] private float baseSeconds = 2.2f;
    [SerializeField] private float secondsPerChar = 0.045f;
    [SerializeField] private float fadeSeconds = 0.25f;

    private InputAction skipAction;
    private Coroutine routine;

    private void Awake()
    {
        skipAction = new InputAction("SkipNarration", InputActionType.Button);
        skipAction.AddBinding("<Keyboard>/enter");
        skipAction.AddBinding("<Gamepad>/buttonEast");
        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() => skipAction.Enable();
    private void OnDisable() => skipAction.Disable();

    /// <summary>Muestra las frases una tras otra. Formato de cada una: «Quien|Texto» o solo «Texto».</summary>
    public void Play(string speaker, string[] lines)
    {
        if (lines == null || lines.Length == 0 || panel == null) return;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run(speaker, lines));
    }

    private IEnumerator Run(string speaker, string[] lines)
    {
        panel.SetActive(true);

        foreach (string raw in lines)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;

            string who = speaker, text = raw;
            int bar = raw.IndexOf('|');
            if (bar >= 0) { who = raw.Substring(0, bar); text = raw.Substring(bar + 1); }

            if (speakerText != null) speakerText.text = who;
            if (lineText != null) lineText.text = text;

            yield return Fade(0f, 1f);

            float wait = baseSeconds + text.Length * secondsPerChar;
            float t = 0f;
            yield return null; // que el Enter que abrió algo antes no salte la frase
            while (t < wait && !skipAction.WasPressedThisFrame())
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return Fade(1f, 0f);
        }

        panel.SetActive(false);
        routine = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (group == null) yield break;
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
            yield return null;
        }
        group.alpha = to;
    }
}
