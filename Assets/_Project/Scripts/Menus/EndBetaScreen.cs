using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantalla final de la beta: resumen de la partida y regreso al menú.
/// El juego termina aquí (no se cicla).
/// </summary>
public class EndBetaScreen : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private Button menuButton;
    [SerializeField] private string menuSceneName = "MainMenu";

    private void Start()
    {
        Time.timeScale = 1f;

        GameManager gm = GameManager.Instance;
        gm.CountTime = false;
        gm.Save();

        if (titleText != null) titleText.text = "Fin de la beta";

        if (messageText != null)
            messageText.text = "Derrotaste al Vampiro, pero él te espera en el último piso: el piso 20.\n\nGracias por jugar Infinity Castle.";

        int minutes = Mathf.FloorToInt(gm.PlayTime / 60f);
        int seconds = Mathf.FloorToInt(gm.PlayTime % 60f);

        int abilities = 0;
        foreach (Ability a in System.Enum.GetValues(typeof(Ability)))
            if (gm.IsAbilityUnlocked(a)) abilities++;

        if (statsText != null)
        {
            statsText.text =
                $"Puntaje: {gm.Score}\n" +
                $"Intentos: {gm.Attempt}\n" +
                $"Tiempo de juego: {minutes:00}:{seconds:00}\n" +
                $"Monedas: {gm.Coins}    XP: {gm.Xp}\n" +
                $"Castillos recordados: {gm.SeenCastleCount}/3\n" +
                $"Habilidades de movilidad: {abilities}/4";
        }

        if (menuButton != null)
            menuButton.onClick.AddListener(() => SceneManager.LoadScene(menuSceneName));
    }
}
