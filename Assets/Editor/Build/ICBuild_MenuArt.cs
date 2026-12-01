#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Portada del menú principal: castillo low poly de noche (torres facetadas con techos rojos, muralla con
/// almenas y ventanas encendidas), luna, murciélagos que vuelan, rayos y árboles. Las mallas se generan
/// aquí con caras planas (estilo low poly) y se guardan dentro de la escena MainMenu.
/// </summary>
public static partial class ICBuild
{
    // ============================================================ MALLAS LOW POLY

    /// <summary>
    /// Prisma de <paramref name="sides"/> caras (puede abrirse hacia arriba: rTop &gt; rBottom), base en y=0.
    /// Una cara queda mirando a la cámara (-Z). Caras planas: cada cara tiene sus propios vértices.
    /// </summary>
    private static Mesh PrismMesh(int sides, float rBottom, float rTop, float height, bool caps = true)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        float step = 360f / sides;
        Vector3 P(float r, int k, float y)
        {
            float a = (-90f + (k + 0.5f) * step) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }
        for (int k = 0; k < sides; k++)
        {
            int i = v.Count;
            v.Add(P(rBottom, k, 0f)); v.Add(P(rBottom, k + 1, 0f));
            v.Add(P(rTop, k + 1, height)); v.Add(P(rTop, k, height));
            t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }
        if (caps)
        {
            int top = v.Count;
            v.Add(new Vector3(0f, height, 0f));
            for (int k = 0; k <= sides; k++) v.Add(P(rTop, k, height));
            for (int k = 0; k < sides; k++) t.AddRange(new[] { top, top + k + 2, top + k + 1 });
            int bot = v.Count;
            v.Add(Vector3.zero);
            for (int k = 0; k <= sides; k++) v.Add(P(rBottom, k, 0f));
            for (int k = 0; k < sides; k++) t.AddRange(new[] { bot, bot + k + 1, bot + k + 2 });
        }
        return BuildFlat(v, t, "Prisma");
    }

    /// <summary>Pirámide de <paramref name="sides"/> caras, base en y=0 (radio r) y punta en y=h.</summary>
    private static Mesh PyramidMesh(int sides, float r, float h, bool inverted = false)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        float step = 360f / sides;
        Vector3 P(int k)
        {
            float a = (-90f + (k + 0.5f) * step) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }
        Vector3 tip = new Vector3(0f, inverted ? -h : h, 0f);
        for (int k = 0; k < sides; k++)
        {
            int i = v.Count;
            v.Add(P(k)); v.Add(P(k + 1)); v.Add(tip);
            if (inverted) t.AddRange(new[] { i, i + 1, i + 2 });
            else t.AddRange(new[] { i, i + 2, i + 1 });
        }
        return BuildFlat(v, t, "Piramide");
    }

    /// <summary>Polígono plano (frente y reverso) en el plano XY; triangulado en abanico desde el primer punto.</summary>
    private static Mesh FlatPolygonMesh(Vector2[] pts)
    {
        var v = new List<Vector3>();
        var t = new List<int>();
        foreach (Vector2 p in pts) v.Add(p);
        int n = pts.Length;
        for (int k = 1; k < n - 1; k++) t.AddRange(new[] { 0, k, k + 1 });
        for (int k = 1; k < n - 1; k++) t.AddRange(new[] { 0, k + 1, k }); // cara trasera
        return BuildFlat(v, t, "Plano");
    }

    /// <summary>Separa vértices por triángulo para que cada cara se vea plana (sombreado facetado).</summary>
    private static Mesh BuildFlat(List<Vector3> v, List<int> t, string meshName)
    {
        var fv = new Vector3[t.Count];
        var ft = new int[t.Count];
        for (int i = 0; i < t.Count; i++) { fv[i] = v[t[i]]; ft[i] = i; }
        var m = new Mesh { name = meshName, vertices = fv, triangles = ft };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static GameObject MeshObj(string objName, Mesh mesh, Material mat, Transform parent, Vector3 localPos,
                                      Vector3? euler = null, Vector3? scale = null)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        go.transform.localScale = scale ?? Vector3.one;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Material plano (sin brillo) para el estilo low poly; con brillo propio si glow &gt; 0.</summary>
    private static Material FlatMat(string matName, Color color, float glow = 0f)
    {
        Material m = Mat(matName, color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        if (glow > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", color * glow);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ============================================================ RAYO

    /// <summary>Material transparente con color por vértice para las líneas del rayo.</summary>
    private static Material BoltMaterial()
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/Mat_MenuRayo.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    private static LineRenderer MakeLine(string objName, Material mat, Color color, float startWidth, float endWidth)
    {
        GameObject go = new GameObject(objName);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat;
        lr.useWorldSpace = true;
        lr.startWidth = startWidth;
        lr.endWidth = endWidth;
        lr.startColor = color;
        lr.endColor = color;
        lr.numCornerVertices = 2;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.positionCount = 2;
        lr.enabled = false;
        return lr;
    }

    // ============================================================ PIEZAS DE LA PORTADA

    private static Material mStone, mRoof, mWindow, mPine, mWood, mBat, mGround;

    /// <summary>Torre facetada que se abre hacia arriba, con techo rojo de dos piezas y una ventana.</summary>
    private static void MenuTower(string n, Transform parent, Vector3 pos, int sides, float r, float h,
                                  float roofR, float roofH, float windowY)
    {
        GameObject tower = new GameObject(n);
        tower.transform.SetParent(parent, false);
        tower.transform.localPosition = pos;

        MeshObj("Cuerpo", PrismMesh(sides, r, r * 1.14f, h), mStone, tower.transform, Vector3.zero);
        // Techo: alero invertido corto + pirámide alta (como un diamante)
        MeshObj("Alero", PyramidMesh(sides, roofR, roofH * 0.25f, true), mRoof, tower.transform, new Vector3(0f, h + roofH * 0.25f, 0f));
        MeshObj("Techo", PyramidMesh(sides, roofR, roofH), mRoof, tower.transform, new Vector3(0f, h + roofH * 0.25f, 0f));

        if (windowY > 0f)
        {
            float front = r * 1.14f * Mathf.Cos(Mathf.PI / sides) * Mathf.Lerp(0.88f, 1f, windowY / h);
            MeshObj("Ventana", PrismMesh(4, 0.22f * r / 0.85f, 0.22f * r / 0.85f, 0.55f * r / 0.85f), mWindow,
                    tower.transform, new Vector3(0f, windowY, -front - 0.012f), Vector3.zero, new Vector3(0.75f, 1f, 0.15f));
        }
    }

    private static void MenuPine(Transform parent, Vector3 pos, float size)
    {
        GameObject tree = new GameObject("Pino");
        tree.transform.SetParent(parent, false);
        tree.transform.localPosition = pos;
        MeshObj("Tronco", PrismMesh(5, 0.08f * size, 0.06f * size, 0.5f * size), mWood, tree.transform, Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            float r = (0.62f - i * 0.15f) * size;
            MeshObj("Copa" + i, PyramidMesh(6, r, 0.85f * size), mPine, tree.transform,
                    new Vector3(0f, (0.35f + i * 0.45f) * size, 0f), new Vector3(0f, i * 20f, 0f));
        }
    }

    /// <summary>Árbol seco: tronco y ramas que se dividen (recursivo).</summary>
    private static void MenuDeadTree(Transform parent, Vector3 pos, float size, int seed)
    {
        var rng = new System.Random(seed);
        GameObject tree = new GameObject("ArbolSeco");
        tree.transform.SetParent(parent, false);
        tree.transform.localPosition = pos;

        void Branch(Transform at, float len, float rad, int depth)
        {
            GameObject b = MeshObj("Rama", PrismMesh(5, rad, rad * 0.6f, len, false), mWood, at, Vector3.zero);
            if (depth <= 0) return;
            int kids = depth == 3 ? 3 : 2;
            for (int i = 0; i < kids; i++)
            {
                GameObject joint = new GameObject("Nudo");
                joint.transform.SetParent(b.transform, false);
                joint.transform.localPosition = new Vector3(0f, len * (0.65f + 0.3f * (float)rng.NextDouble()), 0f);
                float side = (i % 2 == 0 ? -1f : 1f) * (25f + 25f * (float)rng.NextDouble());
                joint.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, (float)rng.NextDouble() * 60f - 30f, side);
                Branch(joint.transform, len * 0.62f, rad * 0.6f, depth - 1);
            }
        }
        Branch(tree.transform, 1.1f * size, 0.11f * size, 3);
    }

    /// <summary>Murciélago plano (de frente a la cámara) con dos alas que aletean (MenuAtmosphere).</summary>
    private static Transform MenuBat(Transform parent, Vector3 pos, float size)
    {
        GameObject bat = new GameObject("Murcielago");
        bat.transform.SetParent(parent, false);
        bat.transform.localPosition = pos;
        bat.transform.localScale = Vector3.one * size;

        Vector2[] wing =
        {
            new Vector2(0f, 0.02f), new Vector2(0.3f, 0.16f), new Vector2(0.62f, 0.12f), new Vector2(0.8f, 0.02f),
            new Vector2(0.62f, -0.06f), new Vector2(0.48f, -0.01f), new Vector2(0.34f, -0.08f), new Vector2(0.18f, -0.02f),
        };
        Vector2[] mirrored = new Vector2[wing.Length];
        for (int i = 0; i < wing.Length; i++) mirrored[i] = new Vector2(-wing[i].x, wing[i].y);

        MeshObj("Cuerpo", PrismMesh(5, 0.07f, 0.05f, 0.18f), mBat, bat.transform, new Vector3(0f, -0.09f, 0f));
        MeshObj("AlaDer", FlatPolygonMesh(wing), mBat, bat.transform, Vector3.zero);
        MeshObj("AlaIzq", FlatPolygonMesh(mirrored), mBat, bat.transform, Vector3.zero);
        return bat.transform;
    }

    /// <summary>
    /// Arma la portada completa. <paramref name="center"/> = centro de la base del castillo (mundo).
    /// Devuelve los murciélagos para que MenuAtmosphere los anime.
    /// </summary>
    private static void BuildMenuCastle(Vector3 center, float scale, Vector3 moonPos, out Transform[] bats,
                                        out Transform moon)
    {
        mStone = FlatMat("MenuPiedra", new Color(0.46f, 0.52f, 0.62f));
        mRoof = FlatMat("MenuTecho", new Color(0.56f, 0.24f, 0.25f));
        mWindow = FlatMat("MenuVentana", new Color(1f, 0.82f, 0.38f), 1.6f);
        mPine = FlatMat("MenuPino", new Color(0.3f, 0.38f, 0.34f));
        mWood = FlatMat("MenuMadera", new Color(0.36f, 0.25f, 0.2f));
        mBat = FlatMat("MenuMurcielago", new Color(0.28f, 0.27f, 0.33f));
        mGround = FlatMat("MenuSuelo", new Color(0.08f, 0.07f, 0.12f));

        GameObject root = new GameObject("Portada");
        root.transform.position = center;
        root.transform.localScale = Vector3.one * scale;
        root.transform.rotation = Quaternion.Euler(6f, 0f, 0f); // un poco desde arriba: se ven las almenas
        Transform r = root.transform;

        // Muralla con almenas y ventanas
        MeshObj("Muralla", PrismMesh(4, 1f, 1f, 1f), mStone, r, Vector3.zero, Vector3.zero, new Vector3(6.2f, 2.3f, 0.9f));
        for (float x = -3.9f; x <= 3.95f; x += 0.95f)
        {
            if (Mathf.Abs(x) < 1.2f) continue; // detrás de la torre central
            MeshObj("Almena", PrismMesh(4, 1f, 1f, 1f), mStone, r, new Vector3(x, 2.3f, -0.55f), Vector3.zero,
                    new Vector3(0.36f, 0.5f, 0.18f));
        }
        for (int i = 0; i < 6; i++)
        {
            float x = -3.1f + i * 1.24f;
            MeshObj("VentanaMuro" + i, PrismMesh(4, 1f, 1f, 1f), mWindow, r, new Vector3(x, 0.75f, -0.66f), Vector3.zero,
                    new Vector3(0.2f, 0.55f, 0.04f));
        }

        // Torres: pequeñas detrás, grandes a los lados y la del homenaje al centro
        MenuTower("TorreChicaIzq", r, new Vector3(-2.45f, 0f, 0.9f), 8, 0.42f, 3.4f, 0.62f, 1.0f, 2.5f);
        MenuTower("TorreChicaDer", r, new Vector3(2.45f, 0f, 0.9f), 8, 0.42f, 3.4f, 0.62f, 1.0f, 2.5f);
        MenuTower("TorreIzq", r, new Vector3(-4.15f, 0f, 0f), 8, 0.88f, 4.3f, 1.25f, 1.45f, 3.0f);
        MenuTower("TorreDer", r, new Vector3(4.15f, 0f, 0f), 8, 0.88f, 4.3f, 1.25f, 1.45f, 3.0f);
        MenuTower("TorreCentro", r, new Vector3(0f, 0f, 0.2f), 4, 1.45f, 5.3f, 1.95f, 1.7f, 3.6f);

        // Suelo oscuro, pinos y árboles secos al frente
        MeshObj("Suelo", PrismMesh(10, 7.5f, 7.2f, 0.6f), mGround, r, new Vector3(0f, -0.6f, 0.5f), null, new Vector3(1f, 1f, 0.35f));
        float[] pines = { -5.4f, -3.9f, -2.6f, -1.6f, 2.9f, 4.9f, 5.8f };
        for (int i = 0; i < pines.Length; i++)
            MenuPine(r, new Vector3(pines[i], -0.25f, -1.6f - (i % 2) * 0.4f), 0.95f + 0.25f * ((i * 7) % 3) / 2f);
        MenuDeadTree(r, new Vector3(-4.7f, -0.25f, -1.9f), 1.05f, 3);
        MenuDeadTree(r, new Vector3(1.9f, -0.25f, -1.9f), 1.0f, 11);
        MenuDeadTree(r, new Vector3(3.9f, -0.25f, -2.1f), 1.15f, 27);

        // Luna (brilla sola) y murciélagos alrededor
        GameObject moonGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(moonGo.GetComponent<Collider>());
        moonGo.name = "Luna";
        moonGo.transform.position = moonPos;
        moonGo.transform.localScale = Vector3.one * 1.9f;
        moonGo.GetComponent<Renderer>().sharedMaterial = FlatMat("MenuLuna", new Color(0.97f, 0.95f, 0.84f), 0.9f);
        moon = moonGo.transform;

        var list = new List<Transform>();
        GameObject flock = new GameObject("Murcielagos");
        for (int i = 0; i < 14; i++)
            list.Add(MenuBat(flock.transform, moonPos + new Vector3(0f, 0f, -1f), 0.55f + 0.25f * (i % 3) / 2f));
        bats = list.ToArray();
    }
}
#endif
