#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Atajos para probar sin repetir partidas. Solo funcionan con el juego en Play.
/// Menú: Infinity Castle > Pruebas.
/// </summary>
public static class DebugCheats
{
    private static bool Playing()
    {
        if (Application.isPlaying) return true;
        Debug.LogWarning("Infinity Castle: este atajo solo funciona con el juego en Play.");
        return false;
    }

    [MenuItem("Infinity Castle/Pruebas/Dar 500 XP")]
    public static void GiveXp()
    {
        if (Playing()) GameManager.Instance.AddXp(500);
    }

    [MenuItem("Infinity Castle/Pruebas/Dar 500 monedas")]
    public static void GiveCoins()
    {
        if (Playing()) GameManager.Instance.AddCoins(500);
    }

    [MenuItem("Infinity Castle/Pruebas/Desbloquear todas las habilidades")]
    public static void UnlockAll()
    {
        if (!Playing()) return;
        foreach (Ability a in System.Enum.GetValues(typeof(Ability)))
            GameManager.Instance.UnlockAbility(a);
    }

    [MenuItem("Infinity Castle/Pruebas/Dar 20 flechas")]
    public static void GiveArrows()
    {
        if (Playing()) GameManager.Instance.AddArrows(20);
    }

    [MenuItem("Infinity Castle/Pruebas/Desbloquear hechizos")]
    public static void UnlockSpells()
    {
        if (Playing()) GameManager.Instance.SpellsUnlocked = true;
    }
}
#endif
