using UnityEngine;

/// <summary>
/// Mantiene al modelo animado mirando hacia su lado (derecha o izquierda), sin importar cómo vengan
/// giradas las caderas en cada animación de Tripo (algunas lo dejaban mirando a la pared del fondo).
///
/// Va en el contenedor "Modelo" (hijo de "Visual"). Después de cada animación mide hacia dónde quedó
/// el cuerpo (perpendicular a la línea entre las caderas) y gira el contenedor poco a poco para que
/// coincida con la dirección de "Visual" (+X de Visual = hacia donde mira el personaje).
/// </summary>
public class FacingStabilizer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Qué tan rápido corrige (por segundo). Bajo = no frena el balanceo natural al caminar")]
    [SerializeField] private float followSpeed = 5f;

    /// <summary>Se pausa al morir, al estar tumbado y durante un ataque (para no anular el giro del golpe).</summary>
    public bool Paused { get; set; }

    private Transform leftLeg, rightLeg;
    private bool firstFrame = true;
    private float pauseUntil;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.isHuman)
        {
            leftLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        }
    }

    /// <summary>Pausa la corrección unos segundos (ataques).</summary>
    public void PauseFor(float seconds) => pauseUntil = Mathf.Max(pauseUntil, Time.time + seconds);

    private void LateUpdate()
    {
        if (Paused || Time.time < pauseUntil || leftLeg == null || rightLeg == null || transform.parent == null) return;

        Vector3 right = rightLeg.position - leftLeg.position;
        right.y = 0f;
        if (right.sqrMagnitude < 1e-6f) return;

        Vector3 forward = Vector3.Cross(right.normalized, Vector3.up);
        Vector3 wanted = transform.parent.right;
        wanted.y = 0f;
        if (wanted.sqrMagnitude < 1e-6f) return;

        float error = Vector3.SignedAngle(forward, wanted, Vector3.up);
        float k = firstFrame ? 1f : Mathf.Clamp01(Time.deltaTime * followSpeed);
        firstFrame = false;
        transform.Rotate(0f, error * k, 0f, Space.World);
    }
}
