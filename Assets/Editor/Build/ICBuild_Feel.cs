#if UNITY_EDITOR
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Game feel y pulido (criterios DE y AU de la lista de cotejo):
/// - Post-procesado global (Bloom + Vignette).
/// - Partículas: golpe, muerte, polvo y brillo (VfxLibrary, un ScriptableObject en Resources).
/// - Cinemachine: cámara que sigue al jugador con Confiner 2D, cámara de enfoque con transición y camera shake.
/// - NavMeshPlus: NavMesh 2D en la sala del Vampiro para los murciélagos de la segunda pelea.
/// - Optimización: la decoración fija se marca como Static (static batching).
/// </summary>
public static partial class ICBuild
{
    private const string FeelDir = Root + "/Art/VFX";
    private const string VfxPrefabDir = PrefabDir + "/VFX";
    private const string ResourcesDir = Root + "/Resources";

    /// <summary>La cámara de la última escena construida (para conectarla con el BossFightManager).</summary>
    private static CameraDirector lastDirector;

    // ============================================================ POST-PROCESADO

    private static VolumeProfile postProfile;

    /// <summary>Activa el post-procesado en la cámara y agrega un Global Volume con Bloom y Vignette.</summary>
    private static void AddPostProcessing(Camera cam)
    {
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        if (data != null) data.renderPostProcessing = true;

        GameObject go = new GameObject("PostProcesado");
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = PostProfile();
    }

    private static VolumeProfile PostProfile()
    {
        if (postProfile != null) return postProfile;

        EnsureFolder(FeelDir);
        string path = FeelDir + "/PostProcesado.asset";
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
        }

        if (!p.TryGet(out Bloom bloom))
        {
            bloom = p.Add<Bloom>(true);
            AssetDatabase.AddObjectToAsset(bloom, p);
        }
        bloom.active = true;
        bloom.threshold.Override(0.9f);  // solo brilla lo muy claro: ventanas, luna, tajos, chispas
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.65f);

        if (!p.TryGet(out Vignette vignette))
        {
            vignette = p.Add<Vignette>(true);
            AssetDatabase.AddObjectToAsset(vignette, p);
        }
        vignette.active = true;
        vignette.intensity.Override(0.32f); // bordes oscuros: ambiente de castillo
        vignette.smoothness.Override(0.45f);

        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return postProfile = p;
    }

    // ============================================================ PARTÍCULAS

    /// <summary>Crea los prefabs de partículas y la VfxLibrary en Resources (se llama antes de los prefabs).</summary>
    private static void BuildVfx()
    {
        EnsureFolder(VfxPrefabDir);
        EnsureFolder(ResourcesDir);
        Material mat = ParticleMaterial();

        VfxLibrary lib = GetOrCreate<VfxLibrary>(ResourcesDir, "VfxLibrary");
        lib.hit = MakeParticles("VFX_Golpe", mat, new Color(1f, 0.95f, 0.75f), new Color(1f, 0.6f, 0.25f), 14,
                                new Vector2(4f, 7.5f), new Vector2(0.15f, 0.3f), new Vector2(0.06f, 0.14f), 0f, 0.2f,
                                ParticleSystemShapeType.Sphere, 0.15f, 0f, Vector3.zero);
        lib.death = MakeParticles("VFX_Muerte", mat, new Color(0.55f, 0.5f, 0.62f), new Color(0.25f, 0.22f, 0.3f), 26,
                                  new Vector2(0.8f, 2.6f), new Vector2(0.5f, 0.9f), new Vector2(0.25f, 0.55f), -0.15f, 1.8f,
                                  ParticleSystemShapeType.Sphere, 0.45f, 0f, Vector3.zero);
        lib.dust = MakeParticles("VFX_Polvo", mat, new Color(0.75f, 0.7f, 0.62f), new Color(0.55f, 0.5f, 0.45f), 10,
                                 new Vector2(0.8f, 2f), new Vector2(0.3f, 0.5f), new Vector2(0.12f, 0.28f), 0.3f, 1.6f,
                                 ParticleSystemShapeType.Cone, 0.3f, 80f, new Vector3(-90f, 0f, 0f));
        lib.sparkle = MakeParticles("VFX_Brillo", mat, new Color(1f, 1f, 0.85f), new Color(1f, 0.85f, 0.4f), 16,
                                    new Vector2(1.5f, 3.2f), new Vector2(0.35f, 0.6f), new Vector2(0.05f, 0.11f), -0.2f, 0.3f,
                                    ParticleSystemShapeType.Sphere, 0.2f, 0f, Vector3.zero);
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
    }

    private static ParticleSystem MakeParticles(string file, Material mat, Color c1, Color c2, int count,
                                                Vector2 speed, Vector2 life, Vector2 size, float gravity, float endSize,
                                                ParticleSystemShapeType shape, float radius, float angle, Vector3 shapeRotation)
    {
        GameObject go = new GameObject(file);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.6f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy; // se borra solo al terminar
        main.maxParticles = 64;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = shape;
        sh.radius = radius;
        if (shape == ParticleSystemShapeType.Cone) sh.angle = angle;
        sh.rotation = shapeRotation;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;

        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, endSize));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = 40;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, $"{VfxPrefabDir}/{file}.prefab");
        Object.DestroyImmediate(go);
        return saved.GetComponent<ParticleSystem>();
    }

    /// <summary>Material transparente con un punto suave (se genera la textura la primera vez).</summary>
    private static Material ParticleMaterial()
    {
        EnsureFolder(FeelDir);
        string texPath = FeelDir + "/Particula.png";
        if (!File.Exists(texPath))
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }

        string matPath = FeelDir + "/Mat_Particula.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ============================================================ CINEMACHINE

    /// <summary>
    /// Cámaras de Cinemachine: una sigue al jugador limitada al piso (Confiner 2D sobre un PolygonCollider2D
    /// con los bordes del piso), otra enfoca objetivos con transición, y un Impulse Source para sacudir la cámara.
    /// </summary>
    private static CameraDirector CinemachineRig(Camera cam, Transform target, Vector2 min, Vector2 max)
    {
        CinemachineBrain brain = cam.gameObject.AddComponent<CinemachineBrain>();
        Set(brain, "DefaultBlend.Time", 0.9f); // duración de la transición entre cámaras

        GameObject bounds = new GameObject("LimitesCamara");
        bounds.layer = 2; // Ignore Raycast: no interfiere con la física del juego
        PolygonCollider2D poly = bounds.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        poly.points = new[]
        {
            new Vector2(min.x, min.y), new Vector2(max.x, min.y),
            new Vector2(max.x, max.y), new Vector2(min.x, max.y),
        };

        CinemachineCamera follow = MakeVcam("CamaraJugador", target, cam, poly);
        CinemachineCamera focus = MakeVcam("CamaraEnfoque", target, cam, poly);
        Set(focus.GetComponent<CinemachinePositionComposer>(), "Damping", new Vector3(1.2f, 1.2f, 0f));
        focus.gameObject.SetActive(false);

        GameObject dirGo = new GameObject("Camaras");
        CameraDirector director = dirGo.AddComponent<CameraDirector>();
        CinemachineImpulseSource impulse = dirGo.AddComponent<CinemachineImpulseSource>();
        Set(impulse, "ImpulseDefinition.ImpulseShape", 2);      // Bump: golpe corto
        Set(impulse, "ImpulseDefinition.ImpulseDuration", 0.18f);
        Set(director, "followCamera", follow);
        Set(director, "focusCamera", focus);
        Set(director, "impulse", impulse);
        return lastDirector = director;
    }

    private static CinemachineCamera MakeVcam(string objName, Transform target, Camera cam, PolygonCollider2D bounds)
    {
        GameObject go = new GameObject(objName);
        go.transform.position = new Vector3(target.position.x, target.position.y, -10f);
        CinemachineCamera vc = go.AddComponent<CinemachineCamera>();
        vc.Follow = target;
        Set(vc, "Lens.OrthographicSize", cam.orthographicSize);

        CinemachinePositionComposer composer = go.AddComponent<CinemachinePositionComposer>();
        Set(composer, "CameraDistance", 10f);
        Set(composer, "TargetOffset", new Vector3(0f, 1.5f, 0f)); // un poco arriba del jugador
        Set(composer, "Damping", new Vector3(0.5f, 0.7f, 0f));

        CinemachineConfiner2D confiner = go.AddComponent<CinemachineConfiner2D>();
        Set(confiner, "BoundingShape2D", bounds);

        go.AddComponent<CinemachineImpulseListener>(); // recibe las sacudidas
        return vc;
    }

    // ============================================================ NAVMESH 2D Y MURCIÉLAGOS

    // NavMeshPlus se usa por reflexión: si el paquete (que se descarga de GitHub) no se instaló,
    // el proyecto compila igual y los murciélagos vuelan en línea recta.
    private const string NmpModifier = "NavMeshPlus.Components.NavMeshModifier";
    private const string NmpSurface = "NavMeshPlus.Components.NavMeshSurface";
    private const string NmpCollect2d = "NavMeshPlus.Extensions.CollectSources2d";

    private static System.Type FindType(string fullName)
    {
        foreach (System.Reflection.Assembly asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }

    private static void SetMember(Component c, string member, object value)
    {
        System.Type t = c.GetType();
        System.Reflection.PropertyInfo prop = t.GetProperty(member);
        if (prop != null && prop.CanWrite)
        {
            object v = prop.PropertyType.IsEnum ? System.Enum.ToObject(prop.PropertyType, value) : value;
            prop.SetValue(c, v);
            return;
        }
        System.Reflection.FieldInfo field = t.GetField(member);
        if (field != null)
        {
            object v = field.FieldType.IsEnum ? System.Enum.ToObject(field.FieldType, value) : value;
            field.SetValue(c, v);
            return;
        }
        Debug.LogError($"Infinity Castle: {t.Name} no tiene '{member}'.");
    }

    private static bool NavMeshPlusInstalled()
    {
        bool ok = FindType(NmpSurface) != null && FindType(NmpModifier) != null && FindType(NmpCollect2d) != null;
        if (!ok)
            Debug.LogWarning("Infinity Castle: NavMeshPlus no está instalado (Window > Package Manager). " +
                             "Los murciélagos volarán en línea recta, sin NavMesh.");
        return ok;
    }

    /// <summary>Marca un bloque como obstáculo de la NavMesh 2D (área Not Walkable).</summary>
    private static void NavObstacle(params GameObject[] blocks)
    {
        System.Type modifier = FindType(NmpModifier);
        if (modifier == null) return;
        foreach (GameObject b in blocks)
        {
            if (b == null) continue;
            Component m = b.AddComponent(modifier);
            SetMember(m, "overrideArea", true);
            SetMember(m, "area", 1); // Not Walkable
        }
    }

    /// <summary>
    /// NavMesh 2D de la sala: superficie rotada al plano XY, zona de vuelo caminable y horneado al iniciar.
    /// </summary>
    private static void BuildFlyingNavMesh(Vector2 center, Vector2 size)
    {
        if (!NavMeshPlusInstalled()) return;

        GameObject navGo = new GameObject("NavMesh2D");
        navGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // NavMeshPlus: superficie mirando a la cámara 2D
        Component surface = navGo.AddComponent(FindType(NmpSurface));
        SetMember(surface, "collectObjects", 0); // All
        SetMember(surface, "useGeometry", NavMeshCollectGeometry.PhysicsColliders);
        SetMember(surface, "defaultArea", 0);
        navGo.AddComponent(FindType(NmpCollect2d));
        navGo.AddComponent<NavMeshBakeOnStart>();

        GameObject zone = new GameObject("ZonaDeVuelo");
        zone.layer = 2; // Ignore Raycast
        zone.transform.position = new Vector3(center.x, center.y, 0f);
        BoxCollider2D box = zone.AddComponent<BoxCollider2D>();
        box.isTrigger = true; // solo define el área de la NavMesh
        box.size = size;
        zone.AddComponent(FindType(NmpModifier)); // caminable (área por defecto)
        Debug.Log("Infinity Castle: NavMesh 2D de la sala del Vampiro creada (se hornea al iniciar la escena).");
    }

    private const string BlueFlameSpritePath = Root + "/Art/VFX/FuegoAzul.png";

    /// <summary>Llama azul estilo fuego fatuo: sprite que parpadea, brasas que dejan estela y una luz azul.</summary>
    private static Transform BuildBlueFlame(Transform parent)
    {
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(parent, false);

        // Sprite de la llama (384 px de alto a 256 px por unidad = 1.5 unidades, centrado)
        TextureImporter ti = AssetImporter.GetAtPath(BlueFlameSpritePath) as TextureImporter;
        if (ti != null && (ti.textureType != TextureImporterType.Sprite || !Mathf.Approximately(ti.spritePixelsPerUnit, 256f)))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 256f;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        GameObject flame = new GameObject("Llama");
        flame.transform.SetParent(visual.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.15f, -0.3f); // la bola de la llama queda sobre el collider
        SpriteRenderer sr = flame.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlueFlameSpritePath);
        sr.sortingOrder = 30;

        // Brasas azules que suben y quedan atrás al moverse (espacio del mundo)
        GameObject embers = new GameObject("Brasas");
        embers.transform.SetParent(visual.transform, false);
        embers.transform.localPosition = new Vector3(0f, 0f, -0.2f);
        ParticleSystem ps = embers.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 1f), new Color(0.35f, 0.7f, 1f));
        main.gravityModifier = -0.35f; // suben como el fuego
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 24f;
        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.25f;
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 1f, 1f), 0f), new GradientColorKey(new Color(0.2f, 0.5f, 1f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        ParticleSystemRenderer pr = embers.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = ParticleMaterial();
        pr.sortingOrder = 31;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();

        // Luz azul que ilumina lo que tiene cerca
        GameObject lightGo = new GameObject("LuzAzul");
        lightGo.transform.SetParent(visual.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.2f, -0.8f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.4f, 0.72f, 1f);
        l.intensity = 2.5f;
        l.range = 3.5f;

        return visual.transform;
    }

    /// <summary>Fuego azul (fuego fatuo) con NavMeshAgent; empieza desactivado.</summary>
    private static GameObject MakeBat(string objName, Vector3 position)
    {
        GameObject bat = new GameObject(objName);
        bat.layer = LEnemy;
        bat.transform.position = position;

        Rigidbody2D rb = bat.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // lo mueve el NavMeshAgent, no la gravedad
        CircleCollider2D col = bat.AddComponent<CircleCollider2D>();
        col.isTrigger = true; // recibe los golpes del jugador sin chocar con nada
        col.radius = 0.45f;

        Transform visual = BuildBlueFlame(bat.transform);

        Health h = bat.AddComponent<Health>();
        Set(h, "maxHealth", 20);
        Set(h, "invulnerabilityTime", 0.15f);

        NavMeshAgent agent = bat.AddComponent<NavMeshAgent>();
        agent.speed = 4.2f;
        agent.acceleration = 14f;
        agent.angularSpeed = 0f;
        agent.stoppingDistance = 0.1f;
        agent.autoBraking = false;
        agent.radius = 0.35f;
        agent.height = 0.5f;
        agent.baseOffset = 0f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        BatController bc = bat.AddComponent<BatController>();
        Set(bc, "playerLayer", MaskPlayer);
        Set(bc, "visual", visual);

        ScoreOnDeath score = bat.AddComponent<ScoreOnDeath>();
        Set(score, "points", 150);

        bat.AddComponent<ImpactFeedback>();
        bat.SetActive(false); // aparece en la segunda pelea (BossFightManager)
        return bat;
    }

    // ============================================================ OPTIMIZACIÓN

    /// <summary>Static batching: la decoración que nunca se mueve se combina en menos llamadas de dibujo.</summary>
    private static void MarkStatic(GameObject root)
    {
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }
}
#endif
