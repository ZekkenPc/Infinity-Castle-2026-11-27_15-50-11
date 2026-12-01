using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pantalla «Recuerdo del castillo»: se muestra la primera vez que el jugador entra
/// a un castillo. Presenta nombre, país, historia, leyenda y enemigos locales.
/// Pausa el juego mientras está abierta. Se cierra con el botón, F, Enter o el
/// botón superior del gamepad.
/// </summary>
public class CastleMemoryPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text quoteText;
    [SerializeField] private TMP_Text historyText;
    [SerializeField] private TMP_Text legendText;
    [SerializeField] private TMP_Text enemiesText;
    [SerializeField] private TMP_Text sourcesText;
    [SerializeField] private Button closeButton;

    public bool IsOpen { get; private set; }

    private PlayerController player;
    private InputAction closeAction;
    private float openedAt;

    private void Awake()
    {
        closeAction = new InputAction("CloseMemory", InputActionType.Button);
        closeAction.AddBinding("<Keyboard>/f");
        closeAction.AddBinding("<Keyboard>/enter");
        closeAction.AddBinding("<Gamepad>/buttonNorth");

        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() => closeAction.Enable();

    private void OnDisable()
    {
        closeAction.Disable();
        if (IsOpen) Time.timeScale = 1f;
    }

    private void Update()
    {
        // Time.timeScale = 0 mientras está abierta, por eso se usa tiempo sin escala
        if (IsOpen && Time.unscaledTime - openedAt > 0.5f && closeAction.WasPressedThisFrame())
            Close();
    }

    public void Show(CastleData data, PlayerController playerController)
    {
        if (data == null || panel == null) return;

        player = playerController;

        if (titleText != null) titleText.text = $"Recuerdo del castillo\n<size=70%>{data.castleName} ({data.country})</size>";
        if (quoteText != null) quoteText.text = string.IsNullOrEmpty(data.explorerQuote) ? "" : $"<i>«{data.explorerQuote}»</i>";
        if (historyText != null) historyText.text = $"<b>Lo que recuerdo</b>\n{data.history}";
        if (legendText != null) legendText.text = $"<b>Lo que se cuenta</b>\n{data.legend}";

        if (enemiesText != null)
        {
            string list = data.enemyNames != null ? string.Join(", ", data.enemyNames) : "";
            enemiesText.text = $"<b>Criaturas de este castillo</b>\n{list}";
        }

        if (sourcesText != null) sourcesText.text = $"<size=75%>Fuentes: {data.sources}</size>";

        IsOpen = true;
        openedAt = Time.unscaledTime;
        panel.SetActive(true);
        Time.timeScale = 0f;
        if (player != null) player.SetControlEnabled(false);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        panel.SetActive(false);
        Time.timeScale = 1f;
        if (player != null) player.SetControlEnabled(true);

        GameManager.Instance.ShowMessage("Recuerdo guardado.");
    }
}
