using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD: corazones, intento, puntaje, monedas, XP, arma, avisos y pantalla de caída.
/// </summary>
public class HudController : MonoBehaviour
{
    [Header("Jugador")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerLife playerLife;
    [SerializeField] private PlayerCombat playerCombat;

    [Header("Corazones")]
    [SerializeField] private Transform heartsContainer;
    [Tooltip("Imagen de plantilla (objeto desactivado de la escena o un prefab)")]
    [SerializeField] private Image heartTemplate;
    [SerializeField] private Color fullColor = new Color(0.9f, 0.1f, 0.15f);
    [SerializeField] private Color emptyColor = new Color(0.25f, 0.25f, 0.25f);
    [Tooltip("Pixel art: si se asignan, se cambia de imagen en lugar de teñir el color")]
    [SerializeField] private Sprite fullSprite;
    [SerializeField] private Sprite emptySprite;

    [Header("Textos")]
    [SerializeField] private TMP_Text attemptText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text xpText;
    [SerializeField] private TMP_Text weaponText;

    [Header("Avisos")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float messageDuration = 2f;

    [Header("Pantalla de caída")]
    [SerializeField] private GameObject deathPanel;

    private readonly List<Image> hearts = new List<Image>();
    private Coroutine messageRoutine;

    private void Start()
    {
        if (deathPanel != null) deathPanel.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);

        if (playerHealth != null)
            UpdateHearts(playerHealth.Current, playerHealth.Max);

        GameManager gm = GameManager.Instance;
        UpdateAttempt(gm.Attempt);
        UpdateScore(gm.Score);
        UpdateCoins(gm.Coins);
        UpdateXp(gm.Xp);

        if (playerCombat != null) UpdateWeapon(playerCombat.CurrentWeapon);
    }

    private void OnEnable()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged += UpdateHearts;
        if (playerCombat != null) playerCombat.OnWeaponChanged += UpdateWeapon;
        if (playerLife != null)
        {
            playerLife.OnPlayerDied += ShowDeath;
            playerLife.OnPlayerRespawned += HideDeath;
        }

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.OnAttemptChanged += UpdateAttempt;
            gm.OnScoreChanged += UpdateScore;
            gm.OnCoinsChanged += UpdateCoins;
            gm.OnXpChanged += UpdateXp;
            gm.OnMessage += ShowMessage;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.OnHealthChanged -= UpdateHearts;
        if (playerCombat != null) playerCombat.OnWeaponChanged -= UpdateWeapon;
        if (playerLife != null)
        {
            playerLife.OnPlayerDied -= ShowDeath;
            playerLife.OnPlayerRespawned -= HideDeath;
        }

        if (GameManager.HasInstance)
        {
            GameManager gm = GameManager.Instance;
            gm.OnAttemptChanged -= UpdateAttempt;
            gm.OnScoreChanged -= UpdateScore;
            gm.OnCoinsChanged -= UpdateCoins;
            gm.OnXpChanged -= UpdateXp;
            gm.OnMessage -= ShowMessage;
        }
    }

    // ---------------- Corazones ----------------

    private void UpdateHearts(int current, int max)
    {
        if (heartTemplate == null || heartsContainer == null) return;

        if (hearts.Count != max) BuildHearts(max);

        bool useSprites = fullSprite != null && emptySprite != null;
        for (int i = 0; i < hearts.Count; i++)
        {
            bool full = i < current;
            if (useSprites)
            {
                hearts[i].sprite = full ? fullSprite : emptySprite;
                hearts[i].color = Color.white;
            }
            else hearts[i].color = full ? fullColor : emptyColor;
        }
    }

    private void BuildHearts(int max)
    {
        foreach (Image h in hearts)
            if (h != null) Destroy(h.gameObject);
        hearts.Clear();

        for (int i = 0; i < max; i++)
        {
            Image heart = Instantiate(heartTemplate, heartsContainer);
            heart.gameObject.SetActive(true);
            hearts.Add(heart);
        }
    }

    // ---------------- Textos ----------------

    private void UpdateAttempt(int v) { if (attemptText != null) attemptText.text = $"Intento: {v}"; }
    private void UpdateScore(int v) { if (scoreText != null) scoreText.text = $"Puntaje: {v}"; }
    private void UpdateCoins(int v) { if (coinsText != null) coinsText.text = $"Monedas: {v}"; }
    private void UpdateXp(int v) { if (xpText != null) xpText.text = $"XP: {v}"; }

    private void UpdateWeapon(WeaponData w)
    {
        if (weaponText != null) weaponText.text = w != null ? $"Arma: {w.weaponName}" : "Arma: ninguna";
    }

    // ---------------- Avisos ----------------

    private void ShowMessage(string text)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text));
    }

    private IEnumerator MessageRoutine(string text)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSeconds(messageDuration);
        messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }

    // ---------------- Muerte ----------------

    private void ShowDeath() { if (deathPanel != null) deathPanel.SetActive(true); }
    private void HideDeath() { if (deathPanel != null) deathPanel.SetActive(false); }
}
