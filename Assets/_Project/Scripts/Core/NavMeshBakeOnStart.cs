using UnityEngine;

/// <summary>
/// Hornea la NavMesh 2D (NavMeshPlus) de la sala al empezar la escena.
/// Va en el objeto que tiene NavMeshSurface (rotado a -90° en X) y CollectSources2d.
/// Las paredes, el suelo y las repisas llevan un NavMeshModifier "Not Walkable";
/// la zona de vuelo, uno caminable: los murciélagos vuelan por el aire esquivándolas.
/// </summary>
[RequireComponent(typeof(NavMeshPlus.Components.NavMeshSurface))]
public class NavMeshBakeOnStart : MonoBehaviour
{
    private void Start()
    {
        // Start (no Awake): CollectSources2d ya se registró como extensión de la superficie
        GetComponent<NavMeshPlus.Components.NavMeshSurface>().BuildNavMesh();
    }
}
