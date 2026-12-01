using System;
using UnityEngine;

/// <summary>
/// Controla un piso: cuenta enemigos, abre la puerta al derrotarlos a todos,
/// muestra el «Recuerdo del castillo» la primera vez y avisa con eventos.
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
    [Tooltip("Información educativa del castillo de este piso")]
    [SerializeField] private CastleData castle;
    [Tooltip("Se usa solo si no hay CastleData")]
    [SerializeField] private string castleName = "Castillo";

    [Header("Recuerdo del castillo")]
    [SerializeField] private CastleMemoryPanel memoryPanel;
    [SerializeField] private PlayerController player;
    [Tooltip("Narración breve abajo al entrar (si existe, reemplaza al panel grande; el panel sigue en pausa)")]
    [SerializeField] private NarrationBox narration;
    [SerializeField] private string protagonistName = "Explorador";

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

        GameManager gm = GameManager.Instance;
        gm.SetCurrentFloor(floorNumber);

        string displayName = castle != null ? castle.castleName : castleName;
        OnFloorEntered?.Invoke(floorNumber, displayName);
        OnEnemiesChanged?.Invoke(remaining, total);

        if (remaining == 0)
        {
            if (exitDoor != null) exitDoor.Unlock();
        }
        else if (exitDoor != null)
        {
            exitDoor.Lock();
        }

        // Primera vez en este castillo: el protagonista lo recuerda en voz alta
        // (el recuerdo completo, con historia y leyenda, está en el menú de pausa)
        if (castle != null && !gm.HasSeenCastle(castle.castleName))
        {
            bool hasLines = castle.arrivalLines != null && castle.arrivalLines.Length > 0;
            if (narration != null && hasLines)
            {
                gm.MarkCastleSeen(castle.castleName);
                narration.Play(protagonistName, castle.arrivalLines);
                gm.Save();
            }
            else if (memoryPanel != null)
            {
                gm.MarkCastleSeen(castle.castleName);
                memoryPanel.Show(castle, player);
                gm.Save();
            }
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
