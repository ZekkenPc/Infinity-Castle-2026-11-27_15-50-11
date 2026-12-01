#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configura automáticamente los modelos animados de Assets/_Project/Models/Player:
/// rig Humanoid, avatar propio y clips con nombres limpios (Idle, Walk, Run, Jump, Attack, Hit, Death).
///
/// Las animaciones de Tripo traen movimiento de raíz (caminan hacia adelante).
/// Aquí la altura y el giro se "hornean" en la pose y el avance en XZ se descarta
/// (el Animator tiene applyRootMotion = false): quien mueve al jugador es su Rigidbody2D.
///
/// Nota: cada reimportación reescribe los clips. Si cambias algo a mano en la pestaña
/// Animation del FBX, hazlo aquí o se perderá.
/// </summary>
public class PlayerModelImporter : AssetPostprocessor
{
    public const string ModelFolder = "Assets/_Project/Models/Player/";
    /// <summary>Cambia este valor al modificar la configuración: el constructor reimporta el FBX si no coincide.</summary>
    public const string ImporterVersion = "PlayerModelImporter v2";

    // El ataque generado por IA dura ~5 s, pero el golpe solo ocurre entre 0.5 s y 2.1 s.
    // El resto es el personaje quieto, que se aprovecha como Idle si el FBX no trae uno.
    private const float LongClipSeconds = 3f;
    private static readonly Vector2 AttackWindow = new Vector2(0.5f, 2.1f);
    private static readonly Vector2 IdleWindowFromAttack = new Vector2(2.4f, 4.9f);

    // Al subir este número Unity reimporta solo el FBX con la nueva configuración
    public override uint GetVersion() => 2;

    private bool IsPlayerModel => assetPath.StartsWith(ModelFolder) &&
                                  assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

    private void OnPreprocessModel()
    {
        if (!IsPlayerModel) return;

        ModelImporter importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        // El material lo crea el constructor (Mat_Player) con la textura de la carpeta
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    private void OnPreprocessAnimation()
    {
        if (!IsPlayerModel) return;

        ModelImporter importer = (ModelImporter)assetImporter;
        ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
        if (defaults == null || defaults.Length == 0) return;

        var clips = new List<ModelImporterClipAnimation>();
        var used = new HashSet<string>();
        ModelImporterClipAnimation longAttack = null;
        float longAttackFps = 24f;

        foreach (ModelImporterClipAnimation src in defaults)
        {
            string name = CleanName(src.takeName);
            if (name == null || used.Contains(name)) continue;

            float fps = SampleRate(importer, src.takeName);
            ModelImporterClipAnimation clip = Configure(src, name);

            float seconds = (src.lastFrame - src.firstFrame) / fps;
            if (name == "Attack" && seconds > LongClipSeconds)
            {
                longAttack = src;
                longAttackFps = fps;
                clip.firstFrame = src.firstFrame + AttackWindow.x * fps;
                clip.lastFrame = src.firstFrame + AttackWindow.y * fps;
            }

            clips.Add(clip);
            used.Add(name);
        }

        if (!used.Contains("Idle") && longAttack != null)
        {
            ModelImporterClipAnimation idle = Configure(longAttack, "Idle");
            idle.firstFrame = longAttack.firstFrame + IdleWindowFromAttack.x * longAttackFps;
            idle.lastFrame = Mathf.Min(longAttack.lastFrame, longAttack.firstFrame + IdleWindowFromAttack.y * longAttackFps);
            clips.Add(idle);
            used.Add("Idle");
        }

        importer.clipAnimations = clips.ToArray();
        importer.userData = ImporterVersion;
    }

    private static ModelImporterClipAnimation Configure(ModelImporterClipAnimation src, string name)
    {
        bool loop = name == "Idle" || name == "Walk" || name == "Run";
        return new ModelImporterClipAnimation
        {
            name = name,
            takeName = src.takeName,
            firstFrame = src.firstFrame,
            lastFrame = src.lastFrame,
            loopTime = loop,
            loopPose = loop,
            // Giro y altura dentro de la pose; el avance XZ queda como root motion (descartado).
            // Altura "basada en los pies": los pies quedan en el origen del modelo (el suelo).
            // Con "Original" el cuerpo se hundía en el piso.
            lockRootRotation = true,
            keepOriginalOrientation = true,
            lockRootHeightY = true,
            keepOriginalPositionY = false,
            heightFromFeet = true,
            lockRootPositionXZ = false,
            keepOriginalPositionXZ = false,
        };
    }

    /// <summary>Convierte el nombre de la toma de Tripo ("run.001", "quick horizontal sword slash...") en un nombre estándar.</summary>
    public static string CleanName(string takeName)
    {
        if (string.IsNullOrEmpty(takeName)) return null;
        string n = takeName.ToLowerInvariant();

        // El orden importa: los prompts de IA son frases largas ("... slash attack ..., returns to idle pose")
        if (n.Contains("attack") || n.Contains("slash") || n.Contains("sword") || n.Contains("punch")) return "Attack";
        if (n.Contains("hit") || n.Contains("hurt") || n.Contains("damage")) return "Hit";
        if (n.Contains("death") || n.Contains("die") || n.Contains("dead") || n.Contains("fall")) return "Death";
        if (n.Contains("jump")) return "Jump";
        if (n.Contains("run") || n.Contains("sprint")) return "Run";
        if (n.Contains("walk")) return "Walk";
        if (n.Contains("idle") || n.Contains("breath") || n.Contains("stand")) return "Idle";
        return null; // tomas desconocidas (o la toma vacía de Blender) se ignoran
    }

    private static float SampleRate(ModelImporter importer, string takeName)
    {
        TakeInfo[] takes = importer.importedTakeInfos;
        if (takes != null)
            foreach (TakeInfo t in takes)
                if (t.name == takeName && t.sampleRate > 0f) return t.sampleRate;
        return 24f;
    }
}
#endif
