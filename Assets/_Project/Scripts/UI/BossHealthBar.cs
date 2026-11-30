using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Barra de vida del jefe. Image de tipo Filled (Horizontal) como relleno.</summary>
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text nameText;

    private Health target;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Show(Health boss, string bossName)
    {
        Hide();
        target = boss;
        target.OnHealthChanged += UpdateBar;

        if (nameText != null) nameText.text = bossName;
        UpdateBar(target.Current, target.Max);
        panel.SetActive(true);
    }

    public void Hide()
    {
        if (target != null) target.OnHealthChanged -= UpdateBar;
        target = null;
        if (panel != null) panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (target != null) target.OnHealthChanged -= UpdateBar;
    }

    private void UpdateBar(int current, int max)
    {
        if (fillImage != null) fillImage.fillAmount = max > 0 ? (float)current / max : 0f;
    }
}
