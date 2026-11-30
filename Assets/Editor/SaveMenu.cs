#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SaveMenu
{
    [MenuItem("Infinity Castle/Borrar guardado")]
    public static void DeleteSave()
    {
        SaveSystem.Delete();
        Debug.Log("Infinity Castle: guardado borrado.");
    }
}
#endif
