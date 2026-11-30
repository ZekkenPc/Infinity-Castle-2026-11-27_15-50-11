using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú principal: Continuar, Nueva partida, Créditos y Salir.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Botones")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button quitButton;

    [Header("Créditos")]
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private Button closeCreditsButton;

    [Header("Escenas")]
    [SerializeField] private string tutorialScene = "Tutorial";
    [SerializeField] private string lobbyScene = "Lobby";

    [Header("Texto opcional")]
    [SerializeField] private TMP_Text versionText;

    private void Start()
    {
        Time.timeScale = 1f;
        GameManager.Instance.CountTime = false;

        if (versionText != null) versionText.text = "Beta";
        if (creditsPanel != null) creditsPanel.SetActive(false);

        if (continueButton != null)
        {
            continueButton.interactable = SaveSystem.Exists;
            continueButton.onClick.AddListener(OnContinue);
        }
        if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGame);
        if (creditsButton != null) creditsButton.onClick.AddListener(() => creditsPanel.SetActive(true));
        if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(() => creditsPanel.SetActive(false));
        if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
    }

    private void OnNewGame()
    {
        // Borra el guardado anterior y empieza por el tutorial
        GameManager gm = GameManager.Instance;
        gm.NewGame();
        gm.CountTime = true;
        SceneManager.LoadScene(tutorialScene);
    }

    private void OnContinue()
    {
        GameManager gm = GameManager.Instance;
        if (!gm.LoadSave()) return;

        gm.CountTime = true;
        SceneManager.LoadScene(gm.TutorialCompleted ? lobbyScene : tutorialScene);
    }

    private void OnQuit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
