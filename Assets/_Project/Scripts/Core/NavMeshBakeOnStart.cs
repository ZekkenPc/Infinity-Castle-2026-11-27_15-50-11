using UnityEngine;

/// <summary>
/// Hornea la NavMesh 2D (NavMeshPlus) de la sala al empezar la escena.
/// Va en el objeto que tiene NavMeshSurface (rotado a -90° en X) y CollectSources2d.
/// Las paredes, el suelo y las repisas llevan un NavMeshModifier "Not Walkable";
/// la zona de vuelo, uno caminable: los murciélagos vuelan por el aire esquivándolas.
///
/// Usa NavMeshPlus por reflexión: si el paquete no está instalado, el proyecto compila igual.
/// </summary>
public class NavMeshBakeOnStart : MonoBehaviour
{
    private void Start()
    {
        // Start (no Awake): CollectSources2d ya se registró como extensión de la superficie
        foreach (MonoBehaviour mb in GetComponents<MonoBehaviour>())
        {
            if (mb == null || mb.GetType().FullName != "NavMeshPlus.Components.NavMeshSurface") continue;
            System.Reflection.MethodInfo bake = mb.GetType().GetMethod("BuildNavMesh", System.Type.EmptyTypes);
            if (bake != null)
            {
                bake.Invoke(mb, null);
                Debug.Log("Infinity Castle: NavMesh 2D horneada.");
                return;
            }
        }
        Debug.LogWarning("Infinity Castle: no se encontró NavMeshSurface de NavMeshPlus; no se horneó la NavMesh.");
    }
}
