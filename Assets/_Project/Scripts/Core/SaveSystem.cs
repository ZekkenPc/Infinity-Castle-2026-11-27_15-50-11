using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public int coins;
    public int xp;
    public int score;
    public int attempt = 1;
    public int maxFloorReached;
    public int abilityMask;
    public bool tutorialCompleted;
    public bool hasDiedOnce;
    public bool courtesyPotionGiven;
    public bool shopIntroSeen;
    public string[] seenCastles = new string[0];
    public int vampireEncounters;
    public bool vampireDefeated;
    public bool spellsUnlocked;
    public float playTime;
}

/// <summary>
/// Guardado en archivo JSON con copia de respaldo (.bak).
/// Se guardan solo los datos permanentes: monedas, XP, intentos, progreso y mejoras.
/// El equipo de la partida se pierde al morir, por eso no se guarda.
/// </summary>
public static class SaveSystem
{
    private static string SavePath => Path.Combine(Application.persistentDataPath, "infinity_castle_save.json");
    private static string BackupPath => SavePath + ".bak";

    public static bool Exists => File.Exists(SavePath) || File.Exists(BackupPath);

    public static void Save(SaveData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
            File.WriteAllText(SavePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo guardar la partida: " + e.Message);
        }
    }

    public static SaveData Load()
    {
        foreach (string path in new[] { SavePath, BackupPath })
        {
            try
            {
                if (!File.Exists(path)) continue;
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null) return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Guardado dañado en " + path + ": " + e.Message);
            }
        }
        return null;
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo borrar el guardado: " + e.Message);
        }
    }
}
