#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Utilidades del constructor automático: materiales, primitivas, UI y asignación de campos.
/// </summary>
public static partial class ICBuild
{
    // ------------------------------------------------------------ rutas
    private const string Root = "Assets/_Project";
    private const string MatDir = Root + "/Art/Materials/Generated";
    private const string UiDir = Root + "/Art/UI";
    private const string DataDir = Root + "/Data";
    private const string PrefabDir = Root + "/Prefabs";
    private const string SceneDir = Root + "/Scenes";

    // ------------------------------------------------------------ capas
    private static int LGround, LPlayer, LEnemy, LPickup;
    private static LayerMask MaskGround, MaskPlayer, MaskEnemy;

    private static int EnsureLayer(SerializedProperty layers, string layerName)
    {
        for (int i = 0; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return i;

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                return i;
            }
        }
        Debug.LogError("Infinity Castle: no hay espacio para la capa " + layerName);
        return 0;
    }

    private static void EnsureLayers()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        LGround = EnsureLayer(layers, "Ground");
        LPlayer = EnsureLayer(layers, "Player");
        LEnemy = EnsureLayer(layers, "Enemy");
        LPickup = EnsureLayer(layers, "Pickup");
        tagManager.ApplyModifiedProperties();

        MaskGround = 1 << LGround;
        MaskPlayer = 1 << LPlayer;
        MaskEnemy = 1 << LEnemy;
    }

    // ------------------------------------------------------------ carpetas y assets
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>Carga el asset si existe; si no, lo crea. Así se puede volver a construir sin duplicar.</summary>
    private static T GetOrCreate<T>(string folder, string fileName) where T : ScriptableObject
    {
        EnsureFolder(folder);
        string path = folder + "/" + fileName + ".asset";
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    private static Material Mat(string matName, Color color)
    {
        EnsureFolder(MatDir);
        string path = MatDir + "/Mat_" + matName + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static PhysicsMaterial2D noFriction;

    private static PhysicsMaterial2D NoFriction()
    {
        if (noFriction != null) return noFriction;
        EnsureFolder(Root + "/Art/Physics");
        string path = Root + "/Art/Physics/NoFriction.physicsMaterial2D";
        noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(noFriction, path);
        }
        return noFriction;
    }

    private static Sprite whiteSprite;

    private static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;

        EnsureFolder(UiDir);
        string path = UiDir + "/White.png";
        if (!File.Exists(path))
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        return whiteSprite;
    }

    /// <summary>
    /// Sprite de pixel art: filtro Point (pixeles marcados, sin difuminar), sin compresión ni mipmaps.
    /// </summary>
    private static Sprite PixelSprite(string path, float pixelsPerUnit = 16f)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;

        bool changed = importer.textureType != TextureImporterType.Sprite ||
                       importer.filterMode != FilterMode.Point ||
                       importer.textureCompression != TextureImporterCompression.Uncompressed ||
                       importer.mipmapEnabled ||
                       !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit);
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------ asignar campos serializados
    private static void Set(Object target, string field, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError($"Infinity Castle: {target.GetType().Name} no tiene el campo '{field}'.");
            return;
        }
        Assign(p, value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Assign(SerializedProperty p, object v)
    {
        if (v == null)
        {
            if (p.propertyType == SerializedPropertyType.ObjectReference) p.objectReferenceValue = null;
            return;
        }

        if (v is System.Enum) v = System.Convert.ToInt32(v);
        if (v is LayerMask) v = ((LayerMask)v).value;

        switch (p.propertyType)
        {
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.LayerMask:
                p.intValue = System.Convert.ToInt32(v); break;
            case SerializedPropertyType.Enum:
                p.enumValueIndex = System.Convert.ToInt32(v); break;
            case SerializedPropertyType.Float:
                p.floatValue = System.Convert.ToSingle(v); break;
            case SerializedPropertyType.Boolean:
                p.boolValue = (bool)v; break;
            case SerializedPropertyType.String:
                p.stringValue = (string)v; break;
            case SerializedPropertyType.Color:
                p.colorValue = (Color)v; break;
            case SerializedPropertyType.Vector2:
                p.vector2Value = (Vector2)v; break;
            case SerializedPropertyType.Vector3:
                p.vector3Value = (Vector3)v; break;
            case SerializedPropertyType.ObjectReference:
                p.objectReferenceValue = (Object)v; break;
            default:
                if (p.isArray && v is System.Collections.IList)
                {
                    System.Collections.IList list = (System.Collections.IList)v;
                    p.arraySize = list.Count;
                    for (int i = 0; i < list.Count; i++)
                        Assign(p.GetArrayElementAtIndex(i), list[i]);
                }
                else
                {
                    Debug.LogError("Infinity Castle: tipo no soportado en " + p.propertyPath);
                }
                break;
        }
    }

    private static void Rel(SerializedProperty parent, string field, object value)
    {
        SerializedProperty p = parent.FindPropertyRelative(field);
        if (p == null)
        {
            Debug.LogError("Infinity Castle: no existe el campo relativo " + field);
            return;
        }
        Assign(p, value);
    }

    // ------------------------------------------------------------ primitivas 3D
    /// <summary>Crea una primitiva SIN collider 3D (la física del juego es 2D).</summary>
    private static GameObject Prim(PrimitiveType type, string objName, Transform parent,
                                   Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);

        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Bloque sólido de la escena (cubo 3D con BoxCollider2D, capa Ground).</summary>
    private static GameObject Block(string objName, Vector2 center, Vector2 size, Material mat, float depth = 2f)
    {
        GameObject go = Prim(PrimitiveType.Cube, objName, null, new Vector3(center.x, center.y, 0f),
                             new Vector3(size.x, size.y, depth), mat);
        go.layer = LGround;
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        if (stoneMode) MakeStone(go); // piedra medieval con el mismo color
        MarkStatic(go);               // static batching
        return go;
    }

    private static GameObject Decor(PrimitiveType type, string objName, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
    {
        GameObject go = Prim(type, objName, parent, Vector3.zero, scale, mat);
        go.transform.position = pos;
        if (stoneMode && type == PrimitiveType.Cube) MakeStone(go);
        MarkStatic(go);
        return go;
    }

    private static GameObject Marker(string objName, Vector3 pos)
    {
        GameObject go = new GameObject(objName);
        go.transform.position = pos;
        return go;
    }

    // ------------------------------------------------------------ UI
    private static readonly Vector2 TL = new Vector2(0f, 1f);
    private static readonly Vector2 TR = new Vector2(1f, 1f);
    private static readonly Vector2 TC = new Vector2(0.5f, 1f);
    private static readonly Vector2 MC = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 BC = new Vector2(0.5f, 0f);
    private static readonly Vector2 BR = new Vector2(1f, 0f);

    private static Canvas MakeCanvas(string canvasName, int sortOrder = 0)
    {
        GameObject go = new GameObject(canvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static RectTransform Rt(string objName, Transform parent)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Pos(RectTransform r, Vector2 anchor, Vector2 position, Vector2 size)
    {
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    private static void Stretch(RectTransform r, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
    }

    private static Image Img(string objName, Transform parent, Color color, bool raycast = false)
    {
        RectTransform r = Rt(objName, parent);
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = WhiteSprite();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // ------------------------------------------------------------ fuente
    private const string UiFontTtf = Root + "/Art/Fonts/Tiny5Duo/Tiny5Duo-Regular.ttf";
    private const string UiFontAssetPath = Root + "/Art/Fonts/Tiny5Duo/Tiny5Duo SDF.asset";
    private static TMP_FontAsset uiFont;

    /// <summary>
    /// Fuente de toda la interfaz (Tiny5 Duo, licencia SIL OFL). Se crea una vez como fuente dinámica de
    /// TextMeshPro; los caracteres que no tenga los toma de la fuente por defecto. Sin el .ttf, la de siempre.
    /// </summary>
    private static TMP_FontAsset UiFont()
    {
        if (uiFont != null) return uiFont;

        uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontAssetPath);
        if (uiFont == null)
        {
            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(UiFontTtf);
            if (ttf == null) return uiFont = TMP_Settings.defaultFontAsset;

            // SDF a 72 pt: bordes rectos y nítidos a cualquier tamaño (y admite contorno)
            uiFont = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
            if (uiFont == null) return uiFont = TMP_Settings.defaultFontAsset;

            uiFont.name = "Tiny5Duo SDF";
            AssetDatabase.CreateAsset(uiFont, UiFontAssetPath);
            if (uiFont.material != null)
            {
                uiFont.material.name = "Tiny5Duo SDF Material";
                AssetDatabase.AddObjectToAsset(uiFont.material, uiFont);
            }
            foreach (Texture2D atlas in uiFont.atlasTextures)
            {
                if (atlas == null) continue;
                atlas.name = "Tiny5Duo SDF Atlas";
                AssetDatabase.AddObjectToAsset(atlas, uiFont);
            }
        }

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (fallback != null && fallback != uiFont)
        {
            if (uiFont.fallbackFontAssetTable == null) uiFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            if (!uiFont.fallbackFontAssetTable.Contains(fallback)) uiFont.fallbackFontAssetTable.Add(fallback);
        }
        EditorUtility.SetDirty(uiFont);
        AssetDatabase.SaveAssets();
        return uiFont;
    }

    private static TextMeshProUGUI Txt(string objName, Transform parent, string text, float size,
                                       TextAlignmentOptions align, Color? color = null)
    {
        RectTransform r = Rt(objName, parent);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = UiFont();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color ?? Color.white;
        t.raycastTarget = false;
        return t;
    }

    private static Button Btn(string objName, Transform parent, string label, float fontSize = 32f)
    {
        Image bg = Img(objName, parent, Color.white, true);
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;

        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.22f, 0.22f, 0.32f, 0.95f);
        cb.highlightedColor = new Color(0.40f, 0.40f, 0.62f, 1f);
        cb.pressedColor = new Color(0.30f, 0.30f, 0.45f, 1f);
        cb.selectedColor = cb.highlightedColor;
        cb.disabledColor = new Color(0.12f, 0.12f, 0.15f, 0.7f);
        b.colors = cb;

        TextMeshProUGUI t = Txt("Label", bg.transform, label, fontSize, TextAlignmentOptions.Center);
        Stretch(t.rectTransform);
        return b;
    }
}
#endif
