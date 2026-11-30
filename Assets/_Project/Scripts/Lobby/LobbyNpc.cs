using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// La tabernera del lobby. Primera visita: diálogo y poción de cortesía.
/// Antes de la primera muerte no vende nada. Después de morir, abre la tienda.
/// </summary>
public class LobbyNpc : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerController player;
    [SerializeField] private DialogBox dialog;
    [SerializeField] private ShopUI shop;
    [SerializeField] private ExitDoor exitDoor;
    [Tooltip("Letrero «F: Hablar» (se muestra cuando el jugador está cerca)")]
    [SerializeField] private GameObject promptObject;

    [Header("Detección")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private Vector2 interactSize = new Vector2(3.5f, 3f);

    [Header("Diálogos (formato «Quien habla|Texto»)")]
    [SerializeField]
    private string[] firstVisitLines =
    {
        "Tabernera|...Vaya. Alguien despierta en mi taberna sin pagar la cuenta.",
        "Explorador|No recuerdo cómo llegué aquí. Ni siquiera recuerdo quién soy.",
        "Tabernera|Eres una persona muy rara, ¿lo sabías? Toma, una poción de cortesía. Invita la casa.",
        "Tabernera|Cuando vuelvas, quizá tenga algo que venderte. La puerta es esa."
    };

    [SerializeField]
    private string[] noStockLines =
    {
        "Tabernera|Aún no tengo nada que venderte, rarito.",
        "Tabernera|Vuelve cuando el castillo te haya dado una lección. Siempre lo hace."
    };

    [SerializeField]
    private string[] shopIntroLines =
    {
        "Tabernera|Ya volviste, como todos. Y con la cartera algo más ligera, seguro.",
        "Tabernera|Ahora sí tengo mercancía. Equipo por monedas; y lo que recuerdes, por experiencia."
    };

    private InputAction interactAction;
    private bool busy;

    private void Awake()
    {
        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/f");
        interactAction.AddBinding("<Gamepad>/buttonNorth");

        if (promptObject != null) promptObject.SetActive(false);
    }

    private void OnEnable() => interactAction.Enable();
    private void OnDisable() => interactAction.Disable();

    private void Update()
    {
        bool near = Physics2D.OverlapBox(transform.position, interactSize, 0f, playerLayer) != null;

        if (promptObject != null) promptObject.SetActive(near && !busy);

        if (near && !busy && interactAction.WasPressedThisFrame())
            StartCoroutine(Interact());
    }

    private IEnumerator Interact()
    {
        busy = true;
        player.SetControlEnabled(false);
        GameManager gm = GameManager.Instance;

        if (!gm.CourtesyPotionGiven)
        {
            yield return dialog.Show(firstVisitLines);
            gm.AddPotions(1);
            gm.CourtesyPotionGiven = true;
            gm.ShowMessage("Recibes: poción de cortesía");
            if (exitDoor != null) exitDoor.Unlock();
            gm.Save();
        }
        else if (!gm.HasDiedOnce)
        {
            yield return dialog.Show(noStockLines);
        }
        else
        {
            if (!gm.ShopIntroSeen)
            {
                yield return dialog.Show(shopIntroLines);
                gm.ShopIntroSeen = true;
            }

            shop.Open();
            while (shop.IsOpen) yield return null;
        }

        player.SetControlEnabled(true);
        busy = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, new Vector3(interactSize.x, interactSize.y, 0f));
    }
}
