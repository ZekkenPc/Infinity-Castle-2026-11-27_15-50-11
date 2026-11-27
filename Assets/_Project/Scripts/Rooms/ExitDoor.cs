using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Puerta de salida del piso (arriba del todo). Está sellada hasta que el FloorManager
/// la abre; al tocarla abierta guarda la vida y carga el siguiente piso.
/// </summary>
public class ExitDoor : MonoBehaviour
{
    /// <summary>La puerta se abrió.</summary>
    public static event Action OnDoorOpened;
    /// <summary>El jugador entró por la puerta (nombre de la escena siguiente).</summary>
    public static event Action<string> OnDoorEntered;

    [Header("Destino")]
    [Tooltip("Nombre exacto de la escena del siguiente piso (debe estar en Build Settings)")]
    [SerializeField] private string nextSceneName = "";

    [Header("Detección")]
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private Vector2 triggerSize = new Vector2(1.5f, 2.5f);

    [Header("Visual")]
    [SerializeField] private Renderer doorRenderer;
    [SerializeField] private Color lockedColor = new Color(0.8f, 0.15f, 0.15f);
    [SerializeField] private Color openColor = new Color(0.2f, 0.8f, 0.3f);

    [Header("Avisos")]
    [SerializeField] private string lockedMessage = "La puerta está sellada. Derrota a todos los enemigos.";
    [SerializeField] private float messageCooldown = 2.5f;

    public bool IsLocked { get; private set; } = true;

    private bool entered;
    private float nextMessageTime;
    private float nextEnterTime;

    private void Awake() => ApplyColor();

    private void Update()
    {
        if (entered || Time.time < nextEnterTime) return;

        Collider2D hit = Physics2D.OverlapBox(transform.position, triggerSize, 0f, playerLayer);
        if (hit == null) return;

        Health playerHealth = hit.GetComponentInParent<Health>();
        if (playerHealth == null || playerHealth.IsDead) return;

        if (IsLocked)
        {
            if (Time.time >= nextMessageTime)
            {
                nextMessageTime = Time.time + messageCooldown;
                GameManager.Instance.ShowMessage(lockedMessage);
            }
            return;
        }

        Enter(playerHealth);
    }

    private void Enter(Health playerHealth)
    {
        entered = true;
        GameManager gm = GameManager.Instance;
        gm.SaveRunHealth(playerHealth.Current);

        OnDoorEntered?.Invoke(nextSceneName);

        if (string.IsNullOrEmpty(nextSceneName))
        {
            gm.ShowMessage("Fin de la beta: aún no hay un piso siguiente.");
            entered = false;
            nextEnterTime = Time.time + messageCooldown;
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }

    public void Unlock()
    {
        if (!IsLocked) return;
        IsLocked = false;
        ApplyColor();
        OnDoorOpened?.Invoke();
    }

    public void Lock()
    {
        IsLocked = true;
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (doorRenderer != null)
            doorRenderer.material.color = IsLocked ? lockedColor : openColor;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position, new Vector3(triggerSize.x, triggerSize.y, 0f));
    }
}
