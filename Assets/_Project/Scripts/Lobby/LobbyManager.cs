using UnityEngine;

/// <summary>
/// Controla el lobby (piso 0): restaura la vida, bloquea la puerta hasta que
/// el jugador reciba la poción de cortesía y muestra la tienda tras la primera muerte.
/// </summary>
public class LobbyManager : MonoBehaviour
{
    [SerializeField] private ExitDoor exitDoor;
    [Tooltip("Mostrador o cajas de mercancía que aparecen tras la primera muerte")]
    [SerializeField] private GameObject shopDisplay;

    private void Awake()
    {
        GameManager gm = GameManager.Instance;
        gm.SetCurrentFloor(0);
        gm.HealFull(); // se ejecuta antes que el Start del jugador
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;

        if (exitDoor != null)
        {
            if (gm.CourtesyPotionGiven) exitDoor.Unlock();
            else exitDoor.Lock();
        }

        if (shopDisplay != null) shopDisplay.SetActive(gm.HasDiedOnce);

        // Tras el primer encuentro con el Vampiro
        if (gm.AnnounceVampireUnlocks)
        {
            gm.AnnounceVampireUnlocks = false;
            gm.ShowMessage("Recuerdas cosas nuevas: ¡hechizos y salto de pared!");
        }

        gm.Save();
    }
}
