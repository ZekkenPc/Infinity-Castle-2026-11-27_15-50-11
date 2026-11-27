using UnityEngine;

/// <summary>
/// Cámara que sigue al jugador en horizontal y en vertical (pisos altos estilo Megaman).
/// Opcionalmente limita la cámara a los bordes del piso.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow2D : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);

    [Header("Suavizado")]
    [SerializeField] private float smoothTimeX = 0.12f;
    [SerializeField] private float smoothTimeY = 0.18f;

    [Header("Límites del piso (opcional)")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-10f, 0f);
    [SerializeField] private Vector2 maxBounds = new Vector2(10f, 40f);

    private Camera cam;
    private float velocityX;
    private float velocityY;
    private float fixedZ;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        fixedZ = transform.position.z;
    }

    private void Start()
    {
        if (target == null) return;
        // Empieza ya centrada en el jugador (sin "volar" al inicio)
        Vector3 start = ClampToBounds(new Vector3(target.position.x + offset.x, target.position.y + offset.y, fixedZ));
        transform.position = start;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float goalX = target.position.x + offset.x;
        float goalY = target.position.y + offset.y;

        float x = Mathf.SmoothDamp(transform.position.x, goalX, ref velocityX, smoothTimeX);
        float y = Mathf.SmoothDamp(transform.position.y, goalY, ref velocityY, smoothTimeY);

        transform.position = ClampToBounds(new Vector3(x, y, fixedZ));
    }

    private Vector3 ClampToBounds(Vector3 pos)
    {
        if (!useBounds || !cam.orthographic) return pos;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = minBounds.x + halfW;
        float maxX = maxBounds.x - halfW;
        float minY = minBounds.y + halfH;
        float maxY = maxBounds.y - halfH;

        // Si el cuarto es más pequeño que la pantalla, se centra
        pos.x = minX > maxX ? (minBounds.x + maxBounds.x) * 0.5f : Mathf.Clamp(pos.x, minX, maxX);
        pos.y = minY > maxY ? (minBounds.y + maxBounds.y) * 0.5f : Mathf.Clamp(pos.y, minY, maxY);
        return pos;
    }

    public void SetTarget(Transform newTarget) => target = newTarget;

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, (minBounds.y + maxBounds.y) * 0.5f, 0f);
        Vector3 size = new Vector3(maxBounds.x - minBounds.x, maxBounds.y - minBounds.y, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
