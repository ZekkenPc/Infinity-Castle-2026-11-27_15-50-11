#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ambiente medieval: textura de piedra en los bloques (repetida según su tamaño, nunca estirada),
/// pilares 3D apilados en el fondo, fachada de ladrillos 3D en suelo/muros/techo y modelos quietos
/// (Models/Static: Pilar, Ladrillos, Valquiria). Cada material conserva el color original del piso:
/// la textura es casi blanca y el color del piso la tiñe.
/// </summary>
public static partial class ICBuild
{
    private const string TexDir = Root + "/Art/Textures";
    private const string StaticDir = ModelsDir + "/Static";
    private const string GeneratedMeshDir = Root + "/Art/Meshes/Generated";

    /// <summary>Metros que cubre una repetición de la textura de ladrillo (2 m = 6 hileras de piedra).</summary>
    private const float BrickTileMeters = 2f;
    /// <summary>Alto de cada tramo de pilar (coincide con la separación de los pisos de las torres).</summary>
    private const float PillarSegment = 2.4f;

    /// <summary>Mientras es true, Block() y Decor(Cube) usan piedra con textura (pisos, tutorial, sala del Vampiro).</summary>
    private static bool stoneMode;

    private static readonly Dictionary<Material, Material> stoneCache = new Dictionary<Material, Material>();

    // ============================================================ MATERIALES

    /// <summary>Copia de <paramref name="baseMat"/> (mismo color) con textura de piedra y relieve.</summary>
    private static Material StoneMat(Material baseMat, bool rough = false)
    {
        if (baseMat == null) return null;
        if (!rough && stoneCache.TryGetValue(baseMat, out Material cached) && cached != null) return cached;

        string kind = rough ? "Rugosa" : "Ladrillo";
        EnsureFolder(MatDir);
        string path = $"{MatDir}/{baseMat.name}_{kind}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/Piedra_{kind}.png");
        Texture2D normal = NormalMap($"{TexDir}/Piedra_{kind}_Normal.png");
        if (albedo != null)
        {
            m.mainTexture = albedo;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
        }
        if (normal != null && m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
        }
        m.color = baseMat.color; // el color de cada piso
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.08f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
        EditorUtility.SetDirty(m);

        if (!rough) stoneCache[baseMat] = m;
        return m;
    }

    private static Texture2D NormalMap(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ============================================================ BLOQUES CON TEXTURA REPETIDA

    /// <summary>
    /// Convierte un cubo (ya escalado) a piedra: material con textura y UVs proporcionales a su tamaño real,
    /// para que una plataforma de 20 m repita la piedra 10 veces en lugar de estirarla.
    /// </summary>
    private static void MakeStone(GameObject cube)
    {
        Renderer r = cube.GetComponent<Renderer>();
        MeshFilter mf = cube.GetComponent<MeshFilter>();
        if (r == null || mf == null || mf.sharedMesh == null) return;

        r.sharedMaterial = StoneMat(r.sharedMaterial);

        Vector3 s = cube.transform.localScale;
        Mesh m = Object.Instantiate(mf.sharedMesh);
        m.name = "CuboPiedra";
        Vector3[] v = m.vertices;
        Vector3[] n = m.normals;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = Vector3.Scale(v[i], s) / BrickTileMeters;
            Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            if (a.z >= a.x && a.z >= a.y) uv[i] = new Vector2(p.x, p.y);       // frente / fondo
            else if (a.x >= a.y) uv[i] = new Vector2(p.z, p.y);                // lados
            else uv[i] = new Vector2(p.x, p.z);                                // arriba / abajo
        }
        m.uv = uv;
        m.RecalculateTangents();
        mf.sharedMesh = m; // se guarda dentro de la escena
    }

    // ============================================================ MODELOS QUIETOS (Models/Static)

    private static string StaticPath(string name) => $"{StaticDir}/{name}/{name}.fbx";

    private static readonly Dictionary<string, Mesh> boxUvCache = new Dictionary<string, Mesh>();

    /// <summary>
    /// Malla del modelo con UVs de proyección por caras (los FBX de Tripo sin textura no traen UVs útiles).
    /// <paramref name="tile"/> = unidades del modelo por repetición de la textura.
    /// </summary>
    private static Mesh BoxUvMesh(string name, Mesh src, float tile)
    {
        if (boxUvCache.TryGetValue(name, out Mesh cached) && cached != null) return cached;

        EnsureFolder(GeneratedMeshDir);
        string path = $"{GeneratedMeshDir}/{name}_UV.asset";
        AssetDatabase.DeleteAsset(path);

        Mesh m = Object.Instantiate(src);
        m.name = name + "_UV";
        Vector3[] v = m.vertices;
        Vector3[] n = m.normals;
        if (n == null || n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; }
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i] / tile;
            Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            if (a.y >= a.x && a.y >= a.z) uv[i] = new Vector2(p.x, p.z);
            else if (a.x >= a.z) uv[i] = new Vector2(p.z, p.y);
            else uv[i] = new Vector2(p.x, p.y);
        }
        m.uv = uv;
        m.RecalculateTangents();
        AssetDatabase.CreateAsset(m, path);
        boxUvCache[name] = m;
        return m;
    }

    /// <summary>
    /// Coloca el modelo quieto &lt;name&gt; con su base en <paramref name="basePos"/> (mundo), del alto indicado.
    /// Si <paramref name="boxUvTile"/> &gt; 0 se le generan UVs (para usar la textura de piedra).
    /// Devuelve el contenedor, o null si el modelo no existe.
    /// </summary>
    private static GameObject TryAddStatic(string name, Vector3 basePos, float height, float yaw, Material mat,
                                           Transform parent = null, float boxUvTile = 0f)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(StaticPath(name));
        if (fbx == null) return null;

        GameObject holder = new GameObject(name);
        if (parent != null) holder.transform.SetParent(parent, false);
        holder.transform.position = basePos;
        holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        GameObject model = Object.Instantiate(fbx, holder.transform, false);
        model.name = "Modelo";

        foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            if (boxUvTile > 0f && mf.sharedMesh != null)
                mf.sharedMesh = BoxUvMesh(name, mf.sharedMesh, boxUvTile);

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = new[] { mat };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        FitModel(model, height, 0f);
        MarkStatic(holder); // pilares, ladrillos y NPC no se mueven: static batching
        return holder;
    }

    /// <summary>Material con la textura propia del modelo quieto (&lt;name&gt;_BaseColor.jpg).</summary>
    private static Material StaticTexturedMat(string name)
    {
        string dir = $"{StaticDir}/{name}";
        string path = $"{dir}/Mat_{name}.mat";
        if (!AssetDatabase.IsValidFolder(dir)) return null;

        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{name}_BaseColor.jpg");
        if (tex != null)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        m.color = Color.white;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ============================================================ PIEZAS DEL CASTILLO

    /// <summary>
    /// Columna del fondo de <paramref name="yBottom"/> a <paramref name="yTop"/>: pilares 3D apilados en tramos
    /// de 2.4 m (base y capitel en cada nivel). Sin modelo, el cilindro de siempre.
    /// </summary>
    private static void BackgroundColumn(string objName, float x, float yBottom, float yTop, float z, float width, Material tint)
    {
        Material stone = StoneMat(tint, true);
        float h = yTop - yBottom;
        int count = Mathf.Max(1, Mathf.RoundToInt(h / PillarSegment));
        float seg = h / count;

        GameObject parent = new GameObject(objName);
        bool any = false;
        for (int i = 0; i < count; i++)
        {
            GameObject p = TryAddStatic("Pilar", new Vector3(x, yBottom + i * seg, z), seg, 0f, stone, parent.transform, 0.35f);
            if (p == null) break;
            any = true;
        }

        if (!any)
        {
            Object.DestroyImmediate(parent);
            Decor(PrimitiveType.Cylinder, objName, new Vector3(x, (yBottom + yTop) / 2f, z), new Vector3(width, h / 2f, width), tint);
        }
    }

    /// <summary>
    /// Fachada de ladrillos 3D sobre la cara frontal de un bloque (relieve real). Se reparten piezas de ~1 m
    /// ajustadas al tamaño exacto del bloque. No hace nada si no existe el modelo Ladrillos.
    /// </summary>
    private static void BrickFacade(string objName, Vector2 center, Vector2 size, Material tint, float frontZ = -1f)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(StaticPath("Ladrillos")) == null) return;

        Material stone = StoneMat(tint, true);
        int nx = Mathf.Max(1, Mathf.RoundToInt(size.x));
        int ny = Mathf.Max(1, Mathf.RoundToInt(size.y));
        float w = size.x / nx, hh = size.y / ny;

        GameObject parent = new GameObject(objName);
        for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
            {
                float x = center.x - size.x / 2f + (ix + 0.5f) * w;
                float yb = center.y - size.y / 2f + iy * hh;
                GameObject piece = TryAddStatic("Ladrillos", new Vector3(x, yb, frontZ), hh, 0f, stone, parent.transform, 0.5f);
                if (piece == null) continue;
                // El modelo mide 1 x 1: se ajusta el ancho al tramo exacto (casi sin deformar)
                piece.transform.localScale = new Vector3(w / hh, 1f, 1f);
            }
    }

    /// <summary>Bloque sólido + fachada de ladrillos 3D (suelo, muros y techo de los pisos).</summary>
    private static GameObject WallBlock(string objName, Vector2 center, Vector2 size, Material mat)
    {
        GameObject go = Block(objName, center, size, mat);
        BrickFacade(objName + "_Ladrillos", center, size, mat);
        return go;
    }

    // ============================================================ TAJO DEL JUGADOR

    private const string SlashSpritePath = Root + "/Art/VFX/Tajo.png";
    /// <summary>Tajo de enemigos y Vampiro: gris, un poco más apagado que el blanco del jugador.</summary>
    private static readonly Color EnemySlashColor = new Color(0.62f, 0.62f, 0.68f, 0.95f);

    /// <summary>Tajo en media luna (sprite de 512 px = 1 unidad; SlashEffect lo escala a la caja de golpe).</summary>
    private static SlashEffect BuildSlash(Transform owner, Color? tint = null)
    {
        TextureImporter importer = AssetImporter.GetAtPath(SlashSpritePath) as TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, 512f) ||
            importer.mipmapEnabled)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 512f;
            importer.filterMode = FilterMode.Bilinear; // brillo suave (no es pixel art)
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlashSpritePath);
        if (sprite == null) return null;

        GameObject go = new GameObject("Tajo");
        go.transform.SetParent(owner, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 50;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.enabled = false;
        SlashEffect fx = go.AddComponent<SlashEffect>();
        if (tint.HasValue) Set(fx, "tint", tint.Value);
        return fx;
    }

    // ============================================================ VALQUIRIA (NPC del lobby)

    /// <summary>
    /// La Valquiria (modelo quieto de Models/Static/Valquiria) como NPC: mira hacia la cámara.
    /// Devuelve false si el modelo no existe.
    /// </summary>
    private static bool TryAddValkyrie(Transform npc, float height, float feetLocalY)
    {
        Material mat = StaticTexturedMat("Valquiria");
        if (mat == null) return false;

        // El modelo mira a +Z; la cámara está en -Z: 180° la pone de frente (165° = tres cuartos, más natural)
        GameObject v = TryAddStatic("Valquiria", npc.position + new Vector3(0f, feetLocalY, 0f), height, 165f, mat, npc);
        return v != null;
    }
}
#endif
