#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Personajes 3D animados (exportados de Tripo): jugador, enemigos y el Vampiro.
/// Si existe Assets/_Project/Models/&lt;Nombre&gt;/&lt;Nombre&gt;.fbx, el constructor lo coloca dentro de "Visual"
/// en lugar de las figuras simples, crea su material (con &lt;Nombre&gt;_BaseColor.jpg) y su Animator Controller.
/// Si el archivo no existe, ese personaje sigue usando las figuras simples.
/// </summary>
public static partial class ICBuild
{
    private const string ModelsDir = Root + "/Models";
    private const string AnimDir = Root + "/Animations";
    private const string PlayerModelPath = ModelsDir + "/Player/Player.fbx";
    private const string PlayerAnimDir = AnimDir + "/Player";

    // Los modelos humanoides miran a +Z; girado 90° mira a +X (derecha), que es "mirar a la derecha"
    private const float ModelYaw = 90f;

    /// <summary>
    /// Tamaño de los personajes respecto a su collider (1.5 = 50 % más grandes). Solo cambia lo que se ve:
    /// los colliders siguen igual para que los saltos y los pisos (calculados al centímetro) no cambien.
    /// Los pies siguen apoyados en la base del collider.
    /// </summary>
    private const float CharacterVisualScale = 1.5f;

    private static string ModelPath(string name) => $"{ModelsDir}/{name}/{name}.fbx";

    /// <summary>Jugador: alto 1.8 como su CapsuleCollider2D (centrado en la raíz).</summary>
    private static bool TryAddPlayerModel(Transform visual) =>
        TryAddModel(visual, "Player", 1.8f, -0.9f, true) != null;

    /// <summary>
    /// Coloca el modelo animado &lt;name&gt; dentro de <paramref name="visual"/>, escalado a <paramref name="height"/>
    /// con los pies en <paramref name="feetY"/>. Devuelve su Animator, o null si no hay modelo.
    /// </summary>
    private static Animator TryAddModel(Transform visual, string name, float height, float feetY, bool isPlayer = false)
    {
        string path = ModelPath(name);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return null;

        EnsureModelImported(path, name);
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            Debug.LogWarning($"Infinity Castle: el avatar Humanoid de {name}.fbx no es válido. " +
                             "Revisa la pestaña Rig del FBX (Configure...).");

        // Contenedor girado: "Visual" sigue rotando 0/180° para mirar a la derecha/izquierda
        GameObject holder = new GameObject("Modelo");
        holder.transform.SetParent(visual, false);
        holder.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        model.transform.SetParent(holder.transform, false);
        FitModel(model, height * CharacterVisualScale, feetY);

        // El cuerpo (primer renderer) es el que los scripts tiñen al avisar o recibir daño
        Material mat = ModelMaterial(name);
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = isPlayer ? BuildPlayerAnimatorController() : BuildCreatureAnimatorController(name);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // Comprobación final: hacia dónde mira el modelo YA ANIMADO, y se corrige para que mire a la derecha
        CorrectFacing(name, holder.transform, model, animator, path, height * CharacterVisualScale, feetY);

        // Y durante el juego: cada animación de Tripo trae las caderas giradas distinto, así que se
        // corrige en tiempo real para que siempre mire a su lado (no a la pared del fondo)
        FacingStabilizer stabilizer = holder.AddComponent<FacingStabilizer>();
        Set(stabilizer, "animator", animator);
        return animator;
    }

    /// <summary>
    /// Pone al modelo en la pose de su animación Idle (en el editor), mide hacia dónde quedó mirando
    /// (perpendicular a la línea entre las caderas) y gira el contenedor para que mire a +X (la derecha).
    /// Así no depende de cómo vengan giradas las caderas en cada animación de Tripo.
    /// </summary>
    private static void CorrectFacing(string name, Transform holder, GameObject model, Animator animator,
                                      string path, float height, float feetY)
    {
        if (animator.avatar == null || !animator.avatar.isHuman) return;

        Dictionary<string, AnimationClip> clips = LoadClips(path);
        AnimationClip pose = clips.TryGetValue("Idle", out AnimationClip c) ? c :
                             clips.TryGetValue("Walk", out c) ? c : clips.Values.FirstOrDefault();
        if (pose == null) return;

        Vector3 forward = Vector3.zero;
        bool started = false;
        try
        {
            AnimationMode.StartAnimationMode();
            started = true;
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(model, pose, 0f);
            AnimationMode.EndSampling();

            Transform l = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Transform r = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Transform ls = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform rs = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Vector3 right = Vector3.zero;
            if (l != null && r != null) right += r.position - l.position;
            if (ls != null && rs != null) right += rs.position - ls.position;
            right.y = 0f;
            if (right.sqrMagnitude > 1e-6f) forward = Vector3.Cross(right.normalized, Vector3.up);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Infinity Castle: no se pudo medir la orientación de {name}: {e.Message}");
        }
        finally
        {
            if (started) AnimationMode.StopAnimationMode(); // regresa la pose original
        }

        if (forward.sqrMagnitude < 1e-6f) return;

        float fix = Vector3.SignedAngle(forward, Vector3.right, Vector3.up);
        if (Mathf.Abs(fix) < 5f)
        {
            Debug.Log($"Infinity Castle: {name} mira a la derecha (desvío {fix:F0}°).");
            return;
        }

        holder.Rotate(0f, fix, 0f, Space.World);
        FitModel(model, height, feetY); // recentra después del giro
        Debug.Log($"Infinity Castle: {name} miraba {fix:F0}° fuera de la derecha; corregido.");
    }

    /// <summary>
    /// Aplica la configuración de CharacterModelImporter y la GUARDA en el .meta (SaveAndReimport).
    /// No depende de que Unity reimporte solo el FBX cuando cambia el importador.
    /// </summary>
    private static void EnsureModelImported(string path, string name)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;

        ModelImporterClipAnimation[] wanted = CharacterModelImporter.BuildClips(importer, name);
        bool rigOk = importer.animationType == ModelImporterAnimationType.Human &&
                     importer.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel;
        bool clipsOk = wanted == null || CharacterModelImporter.SameClips(importer.clipAnimations, wanted);
        if (rigOk && clipsOk) return;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        if (wanted != null) importer.clipAnimations = wanted;
        importer.userData = CharacterModelImporter.ImporterVersion;
        importer.SaveAndReimport();
        Debug.Log($"Infinity Castle: {name}.fbx actualizado ({CharacterModelImporter.ImporterVersion}).");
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

    private static Material ModelMaterial(string name)
    {
        string dir = $"{ModelsDir}/{name}";
        string path = $"{dir}/Mat_{name}.mat";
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
        // Colores planos como el diseño (sin brillo plástico)
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Dictionary<string, AnimationClip> LoadClips(string modelPath) =>
        AssetDatabase.LoadAllAssetsAtPath(modelPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .GroupBy(c => c.name)
            .ToDictionary(g => g.Key, g => g.First());

    // ============================================================ ANIMATOR

    private static AnimatorController BuildPlayerAnimatorController()
    {
        Dictionary<string, AnimationClip> clips = LoadClips(PlayerModelPath);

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
        ctrl.AddParameter("AirTime", AnimatorControllerParameterType.Float);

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
        // El tiempo del salto lo controla PlayerAnimator (AirTime, 0 a 0.5): solo la primera mitad del clip
        air.timeParameterActive = true;
        air.timeParameter = "AirTime";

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

    // ============================================================ ANIMATOR DE ENEMIGOS Y VAMPIRO

    /// <summary>
    /// Enemigos y Vampiro: Idle/Walk según la velocidad, Attack (trigger, cuerpo completo: se detienen al atacar)
    /// y Death. Parámetros: Speed (float), Attack (trigger), Dead (bool). Lo maneja CreatureAnimator.
    /// </summary>
    private static AnimatorController BuildCreatureAnimatorController(string name)
    {
        Dictionary<string, AnimationClip> clips = LoadClips(ModelPath(name));
        AnimationClip Clip(string n) => clips.TryGetValue(n, out AnimationClip c) ? c : null;
        AnimationClip idle = Clip("Idle"), walk = Clip("Walk"), attack = Clip("Attack"), death = Clip("Death");
        if (idle == null) idle = walk;

        string missing = string.Join(", ", new[] { "Idle", "Walk", "Attack", "Death" }.Where(n => Clip(n) == null));
        if (missing.Length > 0)
            Debug.Log($"Infinity Castle: {name}.fbx no trae: {missing}. Se usan las que haya.");

        string dir = $"{AnimDir}/{name}";
        EnsureFolder(AnimDir);
        EnsureFolder(dir);
        string path = $"{dir}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState loco;
        if (walk != null && idle != walk)
        {
            loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.children = new[]
            {
                new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
                // Los enemigos caminan a 2.5–5 m/s; acelerar los pasos evita que "patinen"
                new ChildMotion { motion = walk, threshold = 1.5f, timeScale = 1.5f },
            };
        }
        else
        {
            loco = sm.AddState("Idle");
            loco.motion = idle; // el Vampiro no camina: se desliza con los brazos cruzados
        }
        sm.defaultState = loco;

        if (attack != null)
        {
            AnimatorState atk = sm.AddState("Attack");
            atk.motion = attack;
            // El clip dura ~1.6–2.3 s; a 2.5x el golpe cae justo al terminar el aviso (windup)
            atk.speed = 2.5f;

            AnimatorStateTransition enter = sm.AddAnyStateTransition(atk);
            enter.hasExitTime = false;
            enter.duration = 0.05f;
            enter.canTransitionToSelf = true;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            enter.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");

            AnimatorStateTransition back = atk.AddTransition(loco);
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.duration = 0.15f;
        }

        AnimatorState dead = sm.AddState("Death");
        dead.motion = death != null ? death : idle;
        dead.speed = 1.6f; // cae en ~1.6 s (antes de que el enemigo desaparezca)

        AnimatorStateTransition toDead = sm.AddAnyStateTransition(dead);
        toDead.hasExitTime = false;
        toDead.duration = 0.1f;
        toDead.canTransitionToSelf = false;
        toDead.AddCondition(AnimatorConditionMode.If, 0f, "Dead");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }
}
#endif
