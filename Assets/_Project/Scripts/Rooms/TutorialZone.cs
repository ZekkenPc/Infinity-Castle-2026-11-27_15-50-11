using System;
using UnityEngine;

/// <summary>
/// Zona del tutorial: un trigger que avisa cuando el jugador entra (colisión).
/// Ponla en un objeto con Collider2D (se marca Is Trigger solo) y, si quieres,
/// un cubo hijo como marca visual. El TutorialManager decide qué zona espera en cada paso.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TutorialZone : MonoBehaviour
{
    /// <summary>El jugador entró en la zona.</summary>
    public static event Action<TutorialZone> OnZoneEntered;

    /// <summary>True mientras el jugador está dentro (por si ya estaba al empezar el paso).</summary>
    public bool PlayerInside { get; private set; }

    private void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    private void OnDisable() => PlayerInside = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() == null) return;

        PlayerInside = true;
        OnZoneEntered?.Invoke(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController>() != null)
            PlayerInside = false;
    }

    private void OnDrawGizmos()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c == null) return;

        Gizmos.color = new Color(0.1f, 0.9f, 0.9f, 0.9f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
