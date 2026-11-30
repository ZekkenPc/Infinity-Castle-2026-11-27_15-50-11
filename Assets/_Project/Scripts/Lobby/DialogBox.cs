using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cuadro de diálogo. Cada línea se escribe como "Quien habla|Texto".
/// Se avanza con F, Enter, clic o el botón superior del gamepad.
/// </summary>
public class DialogBox : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;

    private InputAction advanceAction;

    private void Awake()
    {
        advanceAction = new InputAction("Advance", InputActionType.Button);
        advanceAction.AddBinding("<Keyboard>/f");
        advanceAction.AddBinding("<Keyboard>/enter");
        advanceAction.AddBinding("<Mouse>/leftButton");
        advanceAction.AddBinding("<Gamepad>/buttonNorth");

        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() => advanceAction.Enable();
    private void OnDisable() => advanceAction.Disable();

    public IEnumerator Show(string[] lines)
    {
        if (lines == null || lines.Length == 0) yield break;

        panel.SetActive(true);
        yield return null; // evita que la tecla que abrió el diálogo lo avance

        foreach (string raw in lines)
        {
            string speaker = "";
            string text = raw;

            int bar = raw.IndexOf('|');
            if (bar >= 0)
            {
                speaker = raw.Substring(0, bar);
                text = raw.Substring(bar + 1);
            }

            if (speakerText != null) speakerText.text = speaker;
            if (lineText != null) lineText.text = text;

            yield return null;
            while (!advanceAction.WasPressedThisFrame()) yield return null;
        }

        panel.SetActive(false);
    }
}
