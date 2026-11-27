using System;
using UnityEngine;

/// <summary>
/// Controla un piso: cuenta enemigos, abre la puerta al derrotarlos a todos
/// y avisa con eventos (HUD, sonido, libro, etc.).
/// Poner uno por escena de piso.
/// </summary>
public class FloorManager : MonoBehaviour
{
    /// <summary>(número de piso, nombre del castillo)</summary>
    public static event Action<int, string> OnFloorEntered;
    public static event Action OnFloorCleared;
    /// <summary>(enemigos restantes, enemigos totales)</summary>
    public static event Action<int, int> OnEnemiesChanged;

    [Header("Piso")]
    [SerializeField] private int floorNumber = 1;
    [SerializeField] private string castleName = "Castillo de Neuschwanstein (Alemania)";

    [Header("Puerta y recompensa")]
    [SerializeField] private ExitDoor exitDoor;
    [SerializeField] private int clearBonusScore = 200;

    private int total;
    private int remaining;

    private void OnEnable() => EnemyController.OnAnyEnemyDied += HandleEnemyDied;
    private void OnDisable() => EnemyController.OnAnyEnemyDied -= HandleEnemyDied;

    private void Start()
    {
        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        total = enemies.Length;
        remaining = total;

        GameManager.Instance.SetCurrentFloor(floorNumber);
        OnFloorEntered?.Invoke(floorNumber, castleName);
        OnEnemiesChanged?.Invoke(remaining, total);

        if (remaining == 0)
        {
            if (exitDoor != null) exitDoor.Unlock();
        }
        else if (exitDoor != null)
        {
            exitDoor.Lock();
        }
    }

    private void HandleEnemyDied(EnemyController enemy)
    {
        remaining = Mathf.Max(0, remaining - 1);
        OnEnemiesChanged?.Invoke(remaining, total);

        if (remaining == 0) ClearFloor();
    }

    private void ClearFloor()
    {
        if (exitDoor != null) exitDoor.Unlock();

        GameManager gm = GameManager.Instance;
        gm.AddScore(clearBonusScore);
        gm.ShowMessage("¡Piso despejado! La puerta está abierta.");
        OnFloorCleared?.Invoke();
    }
}
