#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Modelo 3D animado del jugador (exportado de Tripo).
/// Si existe Assets/_Project/Models/Player/Player.fbx, el constructor lo coloca dentro de "Visual"
/// en lugar de las cápsulas, crea su material y su Animator Controller.
/// Si el archivo no existe, el jugador vuelve a usar las figuras simples.
/// </summary>
public static partial class ICBuild
{
    private const string PlayerModelDir = Root + "/Models/Player";
    private const string PlayerModelPath = PlayerModelDir + "/Player.fbx";
    private const string PlayerTexturePath = PlayerModelDir + "/Player_BaseColor.jpg";
    private const string PlayerAnimDir = Root + "/Animations/Player";

    // Debe coincidir con el CapsuleCollider2D del jugador (alto 1.8, centrado en la raíz)
    private const float PlayerModelHeight = 1.8f;
    private const float PlayerFeetY = -0.9f;
    // Los modelos humanoides miran a +Z; girado 90° mira a +X (derecha), que es "FacingRight"
    private const float PlayerModelYaw = 90f;

    /// <summary>Coloca el modelo animado dentro de <paramref name="visual"/>. Devuelve false si no hay modelo.</summary>
    private static bool TryAddPlayerModel(Transform visual)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath);
        if (fbx == null) return false;

        EnsurePlayerModelImported();
        fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath);

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(PlayerModelPath).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            Debug.LogWarning("Infinity Castle: el avatar Humanoid de Player.fbx no es válido. " +
                             "Revisa la pestaña Rig del FBX (Configure...).");

        // Contenedor girado: "Visual" sigue rotando 0/180° para mirar a la derecha/izquierda
        GameObject holder = new GameObject("Modelo");
        holder.transform.SetParent(visual, false);
        holder.transform.localRotation = Quaternion.Euler(0f, PlayerModelYaw, 0f);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        model.transform.SetParent(holder.transform, false);
        FitModel(model, PlayerModelHeight, PlayerFeetY);

        Material mat = PlayerMaterial();
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = BuildPlayerAnimatorController();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return true;
    }

    /// <summary>Si el FBX se importó antes de que existiera PlayerModelImporter, lo reimporta con la configuración correcta.</summary>
    private static void EnsurePlayerModelImported()
    {
        ModelImporter importer = AssetImporter.GetAtPath(PlayerModelPath) as ModelImporter;
        if (importer == null) return;

        bool hasClips = importer.clipAnimations != null && importer.clipAnimations.Length > 0;
        bool upToDate = importer.userData == PlayerModelImporter.ImporterVersion;
        if (importer.animationType != ModelImporterAnimationType.Human || !hasClips || !upToDate)
            AssetDatabase.ImportAsset(PlayerModelPath, ImportAssetOptions.ForceUpdate);
    }

    /// <summary>Escala el modelo a la altura indicada y apoya los pies en <paramref name="feetY"/>, centrado en X/Z.</summary>
    private static void FitModel(GameObject model, float height, float feetY)
    {
        Bounds b = RendererBounds(model);
        if (b.size.y > 0.0001f) model.transform.localScale *= height / b.size.y;

        b = RendererBounds(model);
        Transform parent = model.transform.parent;
        Vector3 bottom = new Vector3(b.center.x, b.min.y, b.center.z);
        Vector3 target = parent.position + new Vector3(0f, feetY, 0f);
        model.transform.position += target - bottom;
    }

    /// <summary>
    /// Caja real de la malla en espacio mundial. En los SkinnedMeshRenderer se "hornea" la pose actual
    /// y se miden los vértices: su .bounds en el editor es aproximado y dejaba el modelo hundido.
    /// </summary>
    private static Bounds RendererBounds(GameObject go)
    {
        bool any = false;
        Bounds b = new Bounds(go.transform.position, Vector3.zero);

        void Add(Vector3 p)
        {
            if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
            else b.Encapsulate(p);
        }

        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            foreach (Vector3 v in baked.vertices) Add(m.MultiplyPoint3x4(v));
            Object.DestroyImmediate(baked);
        }

        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh != null)
                foreach (Vector3 v in mf.sharedMesh.vertices) Add(mf.transform.TransformPoint(v));

        return b;
    }

    private static Material PlayerMaterial()
    {
        string path = PlayerModelDir + "/Mat_Player.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PlayerTexturePath);
        if (tex != null)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        m.color = Color.white;
        // Colores planos como el diseño (sin brillo plástico)
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ============================================================ ANIMATOR

    private static AnimatorController BuildPlayerAnimatorController()
    {
        Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(PlayerModelPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .GroupBy(c => c.name)
            .ToDictionary(g => g.Key, g => g.First());

        AnimationClip Clip(string n) => clips.TryGetValue(n, out AnimationClip c) ? c : null;
        AnimationClip idle = Clip("Idle"), walk = Clip("Walk"), run = Clip("Run"), jump = Clip("Jump");
        AnimationClip attack = Clip("Attack"), hit = Clip("Hit"), death = Clip("Death");
        if (idle == null) idle = walk ?? run;

        string missing = string.Join(", ", new[] { "Idle", "Walk", "Run", "Jump", "Attack", "Hit", "Death" }
            .Where(n => Clip(n) == null));
        if (missing.Length > 0)
            Debug.LogWarning("Infinity Castle: Player.fbx no trae estas animaciones: " + missing +
                             ". Se usan las que haya disponibles.");

        EnsureFolder(PlayerAnimDir);
        string path = PlayerAnimDir + "/Player.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Lying", AnimatorControllerParameterType.Bool);

        // ---------------- Capa base: moverse, saltar, morir
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        // Speed = velocidad real en m/s (el jugador corre a 7). timeScale acelera los pasos para que no "patine".
        var children = new List<ChildMotion>();
        if (idle != null) children.Add(new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f });
        if (walk != null) children.Add(new ChildMotion { motion = walk, threshold = 1.5f, timeScale = 1.4f });
        if (run != null) children.Add(new ChildMotion { motion = run, threshold = 6f, timeScale = 1.6f });
        tree.children = children.ToArray();
        sm.defaultState = loco;

        AnimatorState air = sm.AddState("Air");
        air.motion = jump != null ? jump : idle;
        air.speed = 1.3f;

        AnimatorStateTransition toAir = loco.AddTransition(air);
        toAir.hasExitTime = false;
        toAir.duration = 0.1f;
        toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");

        AnimatorStateTransition toGround = air.AddTransition(loco);
        toGround.hasExitTime = false;
        toGround.duration = 0.1f;
        toGround.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

        AnimatorState dead = sm.AddState("Death");
        dead.motion = death != null ? death : hit;

        AnimatorStateTransition toDead = sm.AddAnyStateTransition(dead);
        toDead.hasExitTime = false;
        toDead.duration = 0.1f;
        toDead.canTransitionToSelf = false;
        toDead.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

        AnimatorStateTransition revive = dead.AddTransition(loco);
        revive.hasExitTime = false;
        revive.duration = 0.1f;
        revive.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

        // Tumbado (inicio del tutorial): pose final de la muerte, congelada. PlayerAnimator entra con Play().
        AnimatorState lying = sm.AddState("Tendido");
        lying.motion = dead.motion;
        lying.speed = 0f;

        AnimatorStateTransition standUp = lying.AddTransition(loco);
        standUp.hasExitTime = false;
        standUp.duration = 0.5f; // se levanta mezclando suavemente hacia la pose de pie
        standUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "Lying");

        // ---------------- Capa superior: atacar y recibir golpe sin dejar de correr
        ctrl.AddLayer("Ataque");
        AnimatorControllerLayer[] layers = ctrl.layers;
        layers[1].defaultWeight = 1f;
        layers[1].avatarMask = UpperBodyMask();
        ctrl.layers = layers;

        AnimatorStateMachine upper = ctrl.layers[1].stateMachine;
        AnimatorState empty = upper.AddState("Vacio");
        upper.defaultState = empty;

        // El golpe dura ~1.6 s en el clip; a 2.4x queda en ~0.65 s, parecido al cooldown de las armas
        AddUpperAction(upper, empty, "Attack", attack, 2.4f);
        AddUpperAction(upper, empty, "Hit", hit, 1.5f);

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static void AddUpperAction(AnimatorStateMachine sm, AnimatorState empty, string trigger,
                                       AnimationClip clip, float speed)
    {
        if (clip == null) return;

        AnimatorState state = sm.AddState(trigger);
        state.motion = clip;
        state.speed = speed;

        AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
        enter.hasExitTime = false;
        enter.duration = 0.05f;
        enter.canTransitionToSelf = true; // atacar seguido reinicia el golpe
        enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);

        AnimatorStateTransition exit = state.AddTransition(empty);
        exit.hasExitTime = true;
        exit.exitTime = 0.9f;
        exit.duration = 0.15f;
    }

    private static AvatarMask UpperBodyMask()
    {
        string path = PlayerAnimDir + "/Mask_ParteSuperior.mask";
        AssetDatabase.DeleteAsset(path);

        var mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            var part = (AvatarMaskBodyPart)i;
            bool upperBody = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                             part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                             part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                             part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
            mask.SetHumanoidBodyPartActive(part, upperBody);
        }
        AssetDatabase.CreateAsset(mask, path);
        return mask;
    }
}
#endif
