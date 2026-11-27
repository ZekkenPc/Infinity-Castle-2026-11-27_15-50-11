using TMPro;
using UnityEngine;

/// <summary>
/// Muestra el piso actual, el castillo y los enemigos restantes.
/// Se agrega al Canvas junto al HudController.
/// </summary>
public class FloorHud : MonoBehaviour
{
    [SerializeField] private TMP_Text floorText;
    [SerializeField] private TMP_Text enemiesText;

    private void OnEnable()
    {
        FloorManager.OnFloorEntered += UpdateFloor;
        FloorManager.OnEnemiesChanged += UpdateEnemies;
    }

    private void OnDisable()
    {
        FloorManager.OnFloorEntered -= UpdateFloor;
        FloorManager.OnEnemiesChanged -= UpdateEnemies;
    }

    private void UpdateFloor(int floor, string castle)
    {
        if (floorText != null) floorText.text = $"Piso {floor}: {castle}";
    }

    private void UpdateEnemies(int remaining, int total)
    {
        if (enemiesText != null) enemiesText.text = $"Enemigos: {remaining}/{total}";
    }
}
