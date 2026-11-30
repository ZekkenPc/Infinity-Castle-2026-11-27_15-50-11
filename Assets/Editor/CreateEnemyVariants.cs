#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crea los 8 prefabs de enemigos (variantes de Enemy_Base) con nombre, castillo,
/// forma y color propios. Uso:
/// 1) Selecciona el prefab Enemy_Base en la ventana Project.
/// 2) Menú Infinity Castle > Crear variantes de enemigos.
/// </summary>
public static class CreateEnemyVariants
{
    private struct Entry
    {
        public string prefabName;
        public string displayName;
        public string castle;
        public string mesh;
        public Vector3 scale;
        public Color color;

        public Entry(string prefabName, string displayName, string castle, string mesh, Vector3 scale, Color color)
        {
            this.prefabName = prefabName;
            this.displayName = displayName;
            this.castle = castle;
            this.mesh = mesh;
            this.scale = scale;
            this.color = color;
        }
    }

    private const string Neuschwanstein = "Castillo de Neuschwanstein (Alemania)";
    private const string Edimburgo = "Castillo de Edimburgo (Escocia)";
    private const string Bran = "Castillo de Bran (Rumania)";

    private static readonly Vector3 Capsule = new Vector3(0.8f, 0.9f, 0.8f);
    private static readonly Vector3 CapsuleWide = new Vector3(1.1f, 0.9f, 1.1f);
    private static readonly Vector3 CapsuleThin = new Vector3(0.6f, 0.9f, 0.6f);
    private static readonly Vector3 CubeTall = new Vector3(1.1f, 1.8f, 1.0f);
    private static readonly Vector3 Ghost = new Vector3(1.4f, 1.4f, 1.4f);

    private static readonly Entry[] Entries =
    {
        new Entry("Enano_Guardian",   "Enano guardián",    Neuschwanstein, "Capsule.fbx",  CapsuleWide, new Color(0.55f, 0.35f, 0.15f)),
        new Entry("Valquiria",        "Valquiria",         Neuschwanstein, "Capsule.fbx",  CapsuleThin, new Color(0.60f, 0.75f, 0.95f)),
        new Entry("Dragon_Fafnir",    "Dragón (Fafnir)",   Neuschwanstein, "Cube.fbx",     CubeTall,    new Color(0.20f, 0.60f, 0.25f)),

        new Entry("Gaitero_Fantasma", "Gaitero fantasma",  Edimburgo,      "Sphere.fbx",   Ghost,       new Color(0.80f, 0.85f, 0.90f)),
        new Entry("Bruja",            "Bruja",             Edimburgo,      "Cylinder.fbx", Capsule,     new Color(0.50f, 0.20f, 0.60f)),
        new Entry("Perro_Fantasma",   "Perro fantasma",    Edimburgo,      "Capsule.fbx",  Capsule,     new Color(0.60f, 0.70f, 0.75f)),

        new Entry("Strigoi",          "Strigoi",           Bran,           "Capsule.fbx",  Capsule,     new Color(0.50f, 0.10f, 0.10f)),
        new Entry("Iele",             "Iele",              Bran,           "Cylinder.fbx", CapsuleThin, new Color(0.90f, 0.55f, 0.80f)),
    };

    [MenuItem("Infinity Castle/Crear variantes de enemigos")]
    public static void Create()
    {
        GameObject basePrefab = Selection.activeObject as GameObject;
        if (basePrefab == null || !PrefabUtility.IsPartOfPrefabAsset(basePrefab) ||
            basePrefab.GetComponent<EnemyController>() == null)
        {
            EditorUtility.DisplayDialog("Infinity Castle",
                "Selecciona primero el prefab Enemy_Base (en la ventana Project) y vuelve a usar el menú.", "OK");
            return;
        }

        const string prefabFolder = "Assets/_Project/Prefabs/Enemies";
        const string materialFolder = "Assets/_Project/Art/Materials";
        Directory.CreateDirectory(prefabFolder);
        Directory.CreateDirectory(materialFolder);
        AssetDatabase.Refresh();

        foreach (Entry e in Entries)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = e.prefabName;

            EnemyController controller = instance.GetComponent<EnemyController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("displayName").stringValue = e.displayName;
            so.FindProperty("castleName").stringValue = e.castle;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform visual = instance.transform.Find("Visual");
            if (visual != null)
            {
                visual.localScale = e.scale;

                MeshFilter mf = visual.GetComponent<MeshFilter>();
                Mesh mesh = Resources.GetBuiltinResource<Mesh>(e.mesh);
                if (mf != null && mesh != null) mf.sharedMesh = mesh;

                MeshRenderer mr = visual.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    Material mat = new Material(mr.sharedMaterial) { color = e.color };
                    string matPath = $"{materialFolder}/Mat_{e.prefabName}.mat";
                    AssetDatabase.CreateAsset(mat, matPath);
                    mr.sharedMaterial = mat;
                }
            }

            // Guardar una instancia de prefab como nuevo asset crea una Prefab Variant
            PrefabUtility.SaveAsPrefabAsset(instance, $"{prefabFolder}/{e.prefabName}.prefab");
            Object.DestroyImmediate(instance);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Infinity Castle: 8 variantes de enemigos creadas en " + prefabFolder);
    }
}
#endif
