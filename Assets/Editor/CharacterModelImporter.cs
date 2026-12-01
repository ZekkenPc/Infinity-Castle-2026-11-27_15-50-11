#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configura automáticamente los personajes animados de Assets/_Project/Models/&lt;Nombre&gt;/&lt;Nombre&gt;.fbx
/// (exportados de Tripo): rig Humanoid, avatar propio y clips con nombres estándar
/// (Idle, Walk, Run, Jump, Attack, Hit, Death).
///
/// Las animaciones de IA de Tripo duran ~5 s pero la acción ocurre en una parte; la tabla
/// <see cref="Specs"/> indica qué tramo de cada toma se usa (medido en cada FBX).
///
/// Raíz: el giro y la altura (basada en los pies) se hornean en la pose; el avance XZ se descarta
/// (Animator.applyRootMotion = false): quien mueve al personaje es su Rigidbody2D.
///
/// Nota: cada reimportación reescribe los clips. Si cambias algo a mano en la pestaña
/// Animation del FBX, hazlo aquí o se perderá.
/// </summary>
public class CharacterModelImporter : AssetPostprocessor
{
    public const string ModelsRoot = "Assets/_Project/Models/";
    public const string StaticFolder = "Static";
    /// <summary>Cambia este valor al modificar la configuración: el constructor reimporta el FBX si no coincide.</summary>
    public const string ImporterVersion = "CharacterModelImporter v5";

    // Al subir este número Unity reimporta los FBX con la nueva configuración
    public override uint GetVersion() => 5;

    /// <summary>Tramo de una toma: <c>key</c> es una palabra del nombre de la toma en Tripo.</summary>
    private struct ClipSpec
    {
        public string key, name;
        public float start, end; // segundos; end &lt; 0 = hasta el final

        public ClipSpec(string key, string name, float start = 0f, float end = -1f)
        {
            this.key = key; this.name = name; this.start = start; this.end = end;
        }
    }

    // Tramos medidos en cada FBX (el resto de las tomas largas es el personaje quieto → Idle)
    private static readonly Dictionary<string, ClipSpec[]> Specs = new Dictionary<string, ClipSpec[]>
    {
        ["Player"] = new[]
        {
            // Salto completo: PlayerAnimator lo detiene a la mitad (AirTime) para no depender del importador
            new ClipSpec("run", "Run"), new ClipSpec("walk", "Walk"), new ClipSpec("jump", "Jump"),
            new ClipSpec("fall", "Death"), new ClipSpec("hit", "Hit"),
            new ClipSpec("sword", "Attack", 0.5f, 2.1f), new ClipSpec("sword", "Idle", 2.4f, 4.9f),
        },
        ["Strigoi"] = new[]
        {
            new ClipSpec("walk", "Walk"), new ClipSpec("fall", "Death"),
            new ClipSpec("claw", "Attack", 0.1f, 2.3f), new ClipSpec("sword", "Idle", 2.4f, 4.9f),
        },
        ["Enano_Guardian"] = new[]
        {
            new ClipSpec("walk", "Walk"), new ClipSpec("fall", "Death"),
            new ClipSpec("claw", "Attack", 0.1f, 2.4f), new ClipSpec("claw", "Idle", 3.0f, 4.9f),
        },
        ["Bruja"] = new[]
        {
            new ClipSpec("walk", "Walk"), new ClipSpec("fall", "Death"),
            new ClipSpec("sword", "Attack", 0.5f, 2.1f), new ClipSpec("sword", "Idle", 2.4f, 4.9f),
        },
        ["Vampiro"] = new[]
        {
            new ClipSpec("fall", "Death"),
            new ClipSpec("sword", "Attack", 0.5f, 2.1f),
            new ClipSpec("fold", "Idle", 2.0f, 4.9f), // brazos cruzados: pose de jefe
        },
    };

    /// <summary>Nombre de la carpeta del modelo (Models/&lt;Nombre&gt;/...), o null si el archivo no es un personaje.</summary>
    private string ModelName
    {
        get
        {
            if (!assetPath.StartsWith(ModelsRoot) ||
                !assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return null;
            string rest = assetPath.Substring(ModelsRoot.Length);
            int slash = rest.IndexOf('/');
            if (slash <= 0) return null;
            string name = rest.Substring(0, slash);
            // Models/Static/...: objetos sin esqueleto (pilares, ladrillos, NPC quietos); no son Humanoid
            return name == StaticFolder ? null : name;
        }
    }

    private void OnPreprocessModel()
    {
        if (ModelName == null) return;

        ModelImporter importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        // El material lo crea el constructor (Mat_<Nombre>) con la textura de la carpeta
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    private void OnPreprocessAnimation()
    {
        string model = ModelName;
        if (model == null) return;

        ModelImporter importer = (ModelImporter)assetImporter;
        ModelImporterClipAnimation[] clips = BuildClips(importer, model);
        if (clips == null) return;
        importer.clipAnimations = clips;
        importer.userData = ImporterVersion;
    }

    /// <summary>
    /// Clips que debe tener el modelo &lt;model&gt; (Idle, Walk, Attack...). Lo usa este importador y también
    /// el constructor, que lo aplica y guarda en el .meta para no depender de la reimportación automática.
    /// </summary>
    public static ModelImporterClipAnimation[] BuildClips(ModelImporter importer, string model)
    {
        ModelImporterClipAnimation[] takes = importer.defaultClipAnimations;
        if (takes == null || takes.Length == 0) return null;

        var clips = new List<ModelImporterClipAnimation>();
        var used = new HashSet<string>();

        if (Specs.TryGetValue(model, out ClipSpec[] specs))
        {
            foreach (ClipSpec s in specs)
            {
                if (used.Contains(s.name)) continue;
                ModelImporterClipAnimation take = FindTake(takes, s.key);
                if (take == null) continue;

                float fps = SampleRate(importer, take.takeName);
                ModelImporterClipAnimation clip = Configure(take, s.name);
                clip.firstFrame = take.firstFrame + s.start * fps;
                if (s.end >= 0f) clip.lastFrame = Mathf.Min(take.lastFrame, take.firstFrame + s.end * fps);
                clips.Add(clip);
                used.Add(s.name);
            }
        }
        else
        {
            // Modelo nuevo sin tabla: se adivina por el nombre de cada toma y se usa completa
            foreach (ModelImporterClipAnimation take in takes)
            {
                string name = GuessName(take.takeName);
                if (name == null || used.Contains(name)) continue;
                clips.Add(Configure(take, name));
                used.Add(name);
            }
        }

        return clips.Count > 0 ? clips.ToArray() : null;
    }

    /// <summary>True si los clips actuales del importador ya tienen la configuración deseada.</summary>
    public static bool SameClips(ModelImporterClipAnimation[] a, ModelImporterClipAnimation[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i].name != b[i].name || a[i].takeName != b[i].takeName ||
                !Mathf.Approximately(a[i].firstFrame, b[i].firstFrame) ||
                !Mathf.Approximately(a[i].lastFrame, b[i].lastFrame) ||
                a[i].loopTime != b[i].loopTime ||
                a[i].keepOriginalOrientation != b[i].keepOriginalOrientation ||
                a[i].heightFromFeet != b[i].heightFromFeet ||
                a[i].lockRootRotation != b[i].lockRootRotation)
                return false;
        }
        return true;
    }

    private static ModelImporterClipAnimation FindTake(ModelImporterClipAnimation[] takes, string key)
    {
        foreach (ModelImporterClipAnimation t in takes)
            if (!string.IsNullOrEmpty(t.takeName) && t.takeName.ToLowerInvariant().Contains(key)) return t;
        return null;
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
            // Altura "basada en los pies": los pies quedan en el origen del modelo (el suelo).
            // Giro "Body Orientation" (no "Original"): las caderas de Tripo vienen giradas ~90°
            // y con "Original" el personaje miraba hacia la pared del fondo.
            lockRootRotation = true,
            keepOriginalOrientation = false,
            lockRootHeightY = true,
            keepOriginalPositionY = false,
            heightFromFeet = true,
            lockRootPositionXZ = false,
            keepOriginalPositionXZ = false,
        };
    }

    /// <summary>Nombre estándar a partir de la toma de Tripo (para modelos que no están en la tabla).</summary>
    public static string GuessName(string takeName)
    {
        if (string.IsNullOrEmpty(takeName)) return null;
        string n = takeName.ToLowerInvariant();

        // El orden importa: los prompts de IA son frases largas ("... slash attack ..., returns to idle pose")
        if (n.Contains("attack") || n.Contains("slash") || n.Contains("sword") || n.Contains("claw") || n.Contains("punch")) return "Attack";
        if (n.Contains("hit") || n.Contains("hurt") || n.Contains("damage")) return "Hit";
        if (n.Contains("death") || n.Contains("die") || n.Contains("dead") || n.Contains("fall")) return "Death";
        if (n.Contains("jump")) return "Jump";
        if (n.Contains("run") || n.Contains("sprint")) return "Run";
        if (n.Contains("walk")) return "Walk";
        if (n.Contains("idle") || n.Contains("breath") || n.Contains("stand")) return "Idle";
        return null;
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
