#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crea la estructura de carpetas del proyecto con un clic:
/// menú Infinity Castle > Crear carpetas del proyecto.
/// </summary>
public static class CreateProjectFolders
{
    private static readonly string[] Folders =
    {
        "Assets/_Project/Scripts/Player",
        "Assets/_Project/Scripts/Enemies",
        "Assets/_Project/Scripts/Combat",
        "Assets/_Project/Scripts/Items",
        "Assets/_Project/Scripts/Rooms",
        "Assets/_Project/Scripts/UI",
        "Assets/_Project/Scripts/Core",
        "Assets/_Project/Scripts/Data",
        "Assets/_Project/Data",
        "Assets/_Project/Prefabs/Player",
        "Assets/_Project/Prefabs/Enemies",
        "Assets/_Project/Prefabs/Items",
        "Assets/_Project/Prefabs/Rooms",
        "Assets/_Project/Scenes",
        "Assets/_Project/Art/Materials",
        "Assets/_Project/Art/Models",
        "Assets/_Project/Audio",
        "Assets/_Project/UI"
    };

    [MenuItem("Infinity Castle/Crear carpetas del proyecto")]
    public static void Create()
    {
        foreach (string folder in Folders)
            Directory.CreateDirectory(folder);

        AssetDatabase.Refresh();
        Debug.Log("Infinity Castle: carpetas creadas.");
    }
}
#endif
