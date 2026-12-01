using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Cámaras de Cinemachine de cada escena con jugador:
/// - followCamera sigue al jugador y está limitada al piso (CinemachineConfiner2D).
/// - focusCamera enfoca otro objetivo (el Vampiro al aparecer); al activarla, el CinemachineBrain
///   hace la transición suave entre las dos.
/// - Shake(): sacudida de cámara con un CinemachineImpulseSource ante golpes y muertes.
/// </summary>
public class CameraDirector : MonoBehaviour
{
    public static CameraDirector Instance { get; private set; }

    [SerializeField] private CinemachineCamera followCamera;
    [SerializeField] private CinemachineCamera focusCamera;
    [SerializeField] private CinemachineImpulseSource impulse;
    [Tooltip("Multiplica la fuerza de todas las sacudidas (0 = sin sacudidas)")]
    [SerializeField] private float shakeMultiplier = 1f;

    private void Awake()
    {
        Instance = this;
        if (focusCamera != null) focusCamera.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Enfoca otro objetivo con una transición de cámara.</summary>
    public void Focus(Transform target)
    {
        if (focusCamera == null || target == null) return;
        focusCamera.Follow = target;
        focusCamera.gameObject.SetActive(true);
    }

    /// <summary>Regresa a la cámara que sigue al jugador.</summary>
    public void Release()
    {
        if (focusCamera != null) focusCamera.gameObject.SetActive(false);
    }

    /// <summary>Sacude la cámara (fuerza aproximada en unidades del mundo).</summary>
    public static void Shake(float force)
    {
        if (Instance == null || Instance.impulse == null || force <= 0f) return;
        Instance.impulse.GenerateImpulseWithForce(force * Instance.shakeMultiplier);
    }
}
