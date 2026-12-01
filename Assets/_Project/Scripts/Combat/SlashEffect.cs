using System.Collections;
using UnityEngine;

/// <summary>
/// Tajo visual estilo "media luna" (inspirado en Hollow Knight): aparece frente al personaje,
/// se abre rápido, barre un poco hacia abajo y se desvanece. Solo es visual: el daño lo calcula PlayerCombat.
/// Va como hijo del jugador para seguirlo mientras dura.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SlashEffect : MonoBehaviour
{
    [Tooltip("Duración total del tajo (segundos)")]
    [SerializeField] private float duration = 0.18f;
    [Tooltip("Tamaño del tajo respecto a la caja de golpe del arma")]
    [SerializeField] private Vector2 sizeMultiplier = new Vector2(1.35f, 1.6f);
    [Tooltip("Giro del barrido: de arriba (inicio) a abajo (final), en grados")]
    [SerializeField] private Vector2 sweepAngles = new Vector2(18f, -8f);
    [Tooltip("Color del tajo (blanco el jugador, gris los enemigos)")]
    [SerializeField] private Color tint = Color.white;
    [Tooltip("Qué tanto se acerca a la cámara para dibujarse delante de los modelos")]
    [SerializeField] private float towardCamera = 0.8f;

    private SpriteRenderer sr;
    private Coroutine routine;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.enabled = false;
    }

    /// <summary>Muestra el tajo centrado en la caja de golpe (<paramref name="center"/>, <paramref name="size"/>, en mundo).</summary>
    public void Play(Vector2 center, Vector2 size, bool facingRight)
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate(center, size, facingRight));
    }

    private IEnumerator Animate(Vector2 center, Vector2 size, bool facingRight)
    {
        Transform owner = transform.parent;
        Vector3 offset = (Vector3)center - (owner != null ? owner.position : Vector3.zero);
        offset.z = -towardCamera;

        float sign = facingRight ? 1f : -1f;
        sr.flipX = !facingRight;
        sr.enabled = true;

        Vector3 full = new Vector3(size.x * sizeMultiplier.x, size.y * sizeMultiplier.y, 1f);
        float t = 0f;
        while (t < duration)
        {
            float k = t / duration;
            float open = 1f - (1f - Mathf.Clamp01(k / 0.45f)) * (1f - Mathf.Clamp01(k / 0.45f)); // ease-out

            transform.localPosition = owner != null ? offset : (Vector3)center;
            transform.localScale = new Vector3(full.x * Mathf.Lerp(0.55f, 1.08f, open), full.y * Mathf.Lerp(0.85f, 1.05f, open), 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, sign * Mathf.Lerp(sweepAngles.x, sweepAngles.y, open));

            Color c = tint;
            c.a = tint.a * (k < 0.35f ? 1f : 1f - (k - 0.35f) / 0.65f);
            sr.color = c;

            t += Time.deltaTime;
            yield return null;
        }

        sr.enabled = false;
        routine = null;
    }
}
