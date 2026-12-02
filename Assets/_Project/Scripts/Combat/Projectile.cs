using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Proyectil genérico: se mueve en línea recta y daña lo que toque en las capas objetivo.
/// Lo usan el Vampiro (orbes de sangre) y, más adelante, las flechas y la bola de fuego.
/// No necesita Rigidbody ni collider: detecta con consultas de física.
/// </summary>
public class Projectile : MonoBehaviour
{
    [SerializeField] private float radius = 0.3f;
    [SerializeField] private float lifetime = 4f;
    [Tooltip("Gira el visual mientras viaja (opcional)")]
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 360f;
    [Tooltip("Gira el objeto para que apunte hacia donde viaja (flechas)")]
    [SerializeField] private bool alignToDirection = false;
    [Tooltip("Sacudida de cámara al impactar (solo la bola de fuego la usa)")]
    [SerializeField] private float shakeOnHit = 0f;

    private Vector2 direction = Vector2.right;
    private float speed = 6f;
    private int damage = 1;
    private LayerMask targetLayers;
    private LayerMask obstacleLayers;
    private bool pierce;
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    public void Setup(Vector2 dir, float projectileSpeed, int projectileDamage,
                      LayerMask targets, LayerMask obstacles, bool piercesTargets = false)
    {
        direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        if (alignToDirection)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        speed = projectileSpeed;
        damage = projectileDamage;
        targetLayers = targets;
        obstacleLayers = obstacles;
        pierce = piercesTargets;
    }

    private void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        if (visual != null) visual.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 pos = transform.position;

        Collider2D hit = Physics2D.OverlapCircle(pos, radius, targetLayers);
        if (hit != null)
        {
            Health h = hit.GetComponentInParent<Health>();
            if (h != null && !alreadyHit.Contains(h))
            {
                if (h.TakeDamage(damage, pos) && shakeOnHit > 0f) CameraDirector.Shake(shakeOnHit);
                alreadyHit.Add(h);
                if (!pierce)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }

        if (obstacleLayers.value != 0 && Physics2D.OverlapCircle(pos, radius, obstacleLayers) != null)
            Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
