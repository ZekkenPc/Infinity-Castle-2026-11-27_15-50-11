using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa (Esc o Start). Se agrega al Canvas de cada escena de juego.
/// No se abre mientras la tienda o el «Recuerdo del castillo» están abiertos.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Para no abrirse encima de otras pantallas (opcional)")]
    [SerializeField] private ShopUI shop;
    [SerializeField] private CastleMemoryPanel castlePanel;

    private InputAction pauseAction;
    private bool paused;
    private bool shopWasOpen;

    private void Awake()
    {
        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");

        if (panel != null) panel.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (menuButton != null) menuButton.onClick.AddListener(ToMenu);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    private void OnEnable() => pauseAction.Enable();

    private void OnDisable()
    {
        pauseAction.Disable();
        if (paused) Time.timeScale = 1f;
    }

    private void Update()
    {
        bool blocked = shopWasOpen || (castlePanel != null && castlePanel.IsOpen);

        if (pauseAction.WasPressedThisFrame() && !blocked)
        {
            if (paused) Resume();
            else Pause();
        }
    }

    private void LateUpdate()
    {
        // La tienda también se cierra con Esc; así no se pausa en el mismo cuadro
        shopWasOpen = shop != null && shop.IsOpen;
    }

    private void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
    }

    private void Resume()
    {
        paused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
    }

    private void ToMenu()
    {
        GameManager.Instance.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    private void Quit()
    {
        GameManager.Instance.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
