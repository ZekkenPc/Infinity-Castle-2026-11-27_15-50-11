using UnityEngine;

/// <summary>
/// Daña a lo que toque (trampas, pinchos, enemigos con daño por contacto).
/// Funciona con colliders normales o en modo Is Trigger.
/// </summary>
public class ContactDamage : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private LayerMask targetLayers;

    private void OnTriggerStay2D(Collider2D other) => TryDamage(other);
    private void OnCollisionStay2D(Collision2D collision) => TryDamage(collision.collider);

    private void TryDamage(Collider2D other)
    {
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        Health health = other.GetComponentInParent<Health>();
        if (health != null)
            health.TakeDamage(damage, transform.position);
    }
}
