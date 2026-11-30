#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Construye las 8 escenas del juego y las registra en Build Settings.</summary>
public static partial class ICBuild
{
    // ============================================================ MENÚ PRINCIPAL DE CONSTRUCCIÓN
    [MenuItem("Infinity Castle/CONSTRUIR TODO el proyecto (escenas, prefabs y datos)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Infinity Castle", "Sal del modo Play antes de construir.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Infinity Castle",
                "Se van a crear/reemplazar las escenas MainMenu, Tutorial, Lobby, Floor1, Floor2, Floor3, VampireRoom y EndBeta, " +
                "además de los prefabs y datos.\n\n¿Continuar?", "Construir", "Cancelar"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            EditorUtility.DisplayProgressBar("Infinity Castle", "Capas y datos...", 0.05f);
            whiteSprite = null;
            noFriction = null;
            EnsureLayers();
            DeleteObsoleteAssets();
            BuildData();

            EditorUtility.DisplayProgressBar("Infinity Castle", "Prefabs...", 0.2f);
            BuildProjectiles();
            BuildPickups();
            BuildPlayer();
            BuildEnemies();
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayProgressBar("Infinity Castle", "Menú y tutorial...", 0.4f);
            BuildMainMenu();
            BuildTutorial();
            BuildLobby();

            EditorUtility.DisplayProgressBar("Infinity Castle", "Pisos...", 0.6f);
            BuildFloor(1, "Floor1", "Floor2", "Castle_Neuschwanstein", "Castillo de Neuschwanstein",
                       new Color(0.45f, 0.62f, 0.85f), new Color(0.62f, 0.64f, 0.7f), new Color(0.85f, 0.8f, 0.6f),
                       new[] { "Enano_Guardian", "Valquiria", "Enano_Guardian", "Dragon_Fafnir" });
            BuildFloor(2, "Floor2", "Floor3", "Castle_Edimburgo", "Castillo de Edimburgo",
                       new Color(0.22f, 0.27f, 0.3f), new Color(0.38f, 0.42f, 0.44f), new Color(0.55f, 0.62f, 0.6f),
                       new[] { "Gaitero_Fantasma", "Bruja", "Perro_Fantasma", "Gaitero_Fantasma", "Bruja" });
            BuildFloor(3, "Floor3", "VampireRoom", "Castle_Bran", "Castillo de Bran",
                       new Color(0.14f, 0.08f, 0.18f), new Color(0.3f, 0.22f, 0.3f), new Color(0.55f, 0.3f, 0.35f),
                       new[] { "Strigoi", "Iele", "Strigoi", "Iele", "Strigoi", "Iele" });

            EditorUtility.DisplayProgressBar("Infinity Castle", "Vampiro y final...", 0.85f);
            BuildVampireRoom();
            BuildEndBeta();

            SetBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");
            Debug.Log("Infinity Castle: proyecto construido. Abre MainMenu y presiona Play.");
            EditorUtility.DisplayDialog("Infinity Castle", "¡Listo! Se abrió la escena MainMenu.\nPresiona Play para jugar.", "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("Infinity Castle/Abrir escena MainMenu")]
    public static void OpenMainMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");
    }

    private static void SetBuildSettings()
    {
        string[] order = { "MainMenu", "Tutorial", "Lobby", "Floor1", "Floor2", "Floor3", "VampireRoom", "EndBeta" };
        EditorBuildSettingsScene[] list = new EditorBuildSettingsScene[order.Length];
        for (int i = 0; i < order.Length; i++)
            list[i] = new EditorBuildSettingsScene(SceneDir + "/" + order[i] + ".unity", true);
        EditorBuildSettings.scenes = list;
    }

    // ============================================================ UTILIDADES DE ESCENA
    private static void SaveScene(string sceneName)
    {
        EnsureFolder(SceneDir);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SceneDir + "/" + sceneName + ".unity");
    }

    private static Camera SetupScene(Color background, float cameraSize)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = cameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 60f;
        camGo.AddComponent<AudioListener>();

        GameObject lightGo = new GameObject("Directional Light");
        lightGo.transform.rotation = Quaternion.Euler(35f, -25f, 0f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        return cam;
    }

    private static void Follow(Camera cam, Transform target, Vector2 min, Vector2 max)
    {
        CameraFollow2D follow = cam.gameObject.AddComponent<CameraFollow2D>();
        Set(follow, "target", target);
        Set(follow, "useBounds", true);
        Set(follow, "minBounds", min);
        Set(follow, "maxBounds", max);
    }

    private static GameObject Inst(GameObject prefab, Vector3 position)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = position;
        return go;
    }

    private static GameObject SpawnPlayer(Vector3 position, string respawnScene, bool countsAsAttempt, Transform respawnPoint = null)
    {
        GameObject p = Inst(playerPrefab, position);
        PlayerLife life = p.GetComponent<PlayerLife>();
        Set(life, "respawnSceneName", respawnScene);
        Set(life, "countsAsAttempt", countsAsAttempt);
        if (respawnPoint != null) Set(life, "respawnPoint", respawnPoint);
        return p;
    }

    private static ExitDoor MakeDoor(Vector3 position, string nextScene)
    {
        GameObject root = new GameObject("ExitDoor");
        root.transform.position = position;

        GameObject frame = Prim(PrimitiveType.Cube, "Marco", root.transform, new Vector3(0f, 0.1f, 0.15f),
                                new Vector3(1.8f, 2.7f, 0.3f), Mat("PuertaMarco", new Color(0.25f, 0.18f, 0.1f)));
        GameObject visual = Prim(PrimitiveType.Cube, "Visual", root.transform, Vector3.zero,
                                 new Vector3(1.4f, 2.4f, 0.4f), Mat("Puerta", new Color(0.8f, 0.15f, 0.15f)));

        ExitDoor door = root.AddComponent<ExitDoor>();
        Set(door, "nextSceneName", nextScene);
        Set(door, "playerLayer", MaskPlayer);
        Set(door, "doorRenderer", visual.GetComponent<Renderer>());
        return door;
    }

    private static TextMeshPro WorldText(string objName, Vector3 position, string text, float size, Color color)
    {
        GameObject go = new GameObject(objName);
        go.transform.position = position;
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.rectTransform.sizeDelta = new Vector2(8f, 2f);
        return t;
    }

    // ============================================================ MENÚ PRINCIPAL
    private static void BuildMainMenu()
    {
        SetupScene(new Color(0.05f, 0.04f, 0.1f), 5f);

        // Castillo de bloques (decoración 3D)
        Material stone = Mat("MenuPiedra", new Color(0.28f, 0.27f, 0.36f));
        Material roof = Mat("MenuTecho", new Color(0.5f, 0.15f, 0.2f));
        Material windowMat = Mat("MenuVentana", new Color(1f, 0.85f, 0.4f));
        float cx = -3.5f;
        Decor(PrimitiveType.Cube, "Base", new Vector3(cx, -2.5f, 2f), new Vector3(10f, 2f, 2f), stone);
        Decor(PrimitiveType.Cube, "TorreIzq", new Vector3(cx - 4f, -0.5f, 2f), new Vector3(1.6f, 5f, 1.6f), stone);
        Decor(PrimitiveType.Cube, "TorreDer", new Vector3(cx + 4f, -0.5f, 2f), new Vector3(1.6f, 5f, 1.6f), stone);
        Decor(PrimitiveType.Cube, "TorreCentro", new Vector3(cx, 0.5f, 2.5f), new Vector3(2.2f, 5f, 1.8f), stone);
        Decor(PrimitiveType.Cube, "TechoIzq", new Vector3(cx - 4f, 2.5f, 2f), new Vector3(1.3f, 1.3f, 1.3f), roof)
            .transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        Decor(PrimitiveType.Cube, "TechoDer", new Vector3(cx + 4f, 2.5f, 2f), new Vector3(1.3f, 1.3f, 1.3f), roof)
            .transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        Decor(PrimitiveType.Cube, "TechoCentro", new Vector3(cx, 3.6f, 2.5f), new Vector3(1.6f, 1.6f, 1.6f), roof)
            .transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        for (int i = 0; i < 5; i++)
            Decor(PrimitiveType.Cube, "Ventana" + i, new Vector3(cx - 3f + i * 1.5f, -2.3f, 0.9f), new Vector3(0.3f, 0.5f, 0.1f), windowMat);
        Decor(PrimitiveType.Cube, "VentanaTorre", new Vector3(cx, 1.2f, 1.5f), new Vector3(0.4f, 0.8f, 0.1f), windowMat);
        Decor(PrimitiveType.Sphere, "Luna", new Vector3(2.5f, 3.2f, 6f), new Vector3(1.6f, 1.6f, 1.6f), Mat("MenuLuna", new Color(0.95f, 0.95f, 0.85f)));

        Canvas canvas = MakeCanvas("MenuUI");
        Transform root = canvas.transform;

        TextMeshProUGUI title = Txt("Titulo", root, "INFINITY CASTLE", 120f, TextAlignmentOptions.Center, Gold);
        Pos(title.rectTransform, TC, new Vector2(0f, -50f), new Vector2(1800f, 150f));
        TextMeshProUGUI sub = Txt("Subtitulo", root, "Roguelite de castillos y leyendas", 38f, TextAlignmentOptions.Center, new Color(0.8f, 0.8f, 0.9f));
        Pos(sub.rectTransform, TC, new Vector2(0f, -200f), new Vector2(1400f, 50f));

        Button cont = Btn("Continuar", root, "Continuar");
        Pos((RectTransform)cont.transform, MC, new Vector2(560f, 110f), new Vector2(460f, 72f));
        Button newGame = Btn("NuevaPartida", root, "Nueva partida");
        Pos((RectTransform)newGame.transform, MC, new Vector2(560f, 20f), new Vector2(460f, 72f));
        Button credits = Btn("Creditos", root, "Créditos");
        Pos((RectTransform)credits.transform, MC, new Vector2(560f, -70f), new Vector2(460f, 72f));
        Button quit = Btn("Salir", root, "Salir");
        Pos((RectTransform)quit.transform, MC, new Vector2(560f, -160f), new Vector2(460f, 72f));

        TextMeshProUGUI version = Txt("Version", root, "Beta", 26f, TextAlignmentOptions.Right, new Color(0.7f, 0.7f, 0.8f));
        Pos(version.rectTransform, BR, new Vector2(-20f, 14f), new Vector2(300f, 34f));

        // Créditos
        Image creditsPanel = Img("PanelCreditos", root, new Color(0f, 0f, 0f, 0.92f), true);
        Stretch(creditsPanel.rectTransform);
        TextMeshProUGUI creditsText = Txt("Texto", creditsPanel.transform,
            "<size=64><color=#FFD966>INFINITY CASTLE</color></size>\n\n" +
            "Roguelite de acción con pisos verticales\ninspirado en castillos reales y su mitología.\n\n" +
            "Castillos: Neuschwanstein (Alemania), Edimburgo (Escocia) y Bran (Rumania).\n\n" +
            "Proyecto escolar, versión beta.\nHecho con Unity.",
            34f, TextAlignmentOptions.Center);
        Pos(creditsText.rectTransform, MC, new Vector2(0f, 80f), new Vector2(1500f, 700f));
        Button closeCredits = Btn("CerrarCreditos", creditsPanel.transform, "Volver");
        Pos((RectTransform)closeCredits.transform, BC, new Vector2(0f, 90f), new Vector2(420f, 72f));
        creditsPanel.gameObject.SetActive(false);

        MainMenu menu = canvas.gameObject.AddComponent<MainMenu>();
        Set(menu, "continueButton", cont);
        Set(menu, "newGameButton", newGame);
        Set(menu, "creditsButton", credits);
        Set(menu, "quitButton", quit);
        Set(menu, "creditsPanel", creditsPanel.gameObject);
        Set(menu, "closeCreditsButton", closeCredits);
        Set(menu, "tutorialScene", "Tutorial");
        Set(menu, "lobbyScene", "Lobby");
        Set(menu, "versionText", version);

        SaveScene("MainMenu");
    }

    // ============================================================ TUTORIAL (PISO -1)
    private static void AddStep(SerializedProperty steps, int i, string stepName, string instruction,
                                     TutorialCondition condition, float value, bool lockControl, bool standUp,
                                     float pauseAfter, GameObject[] onStart, GameObject[] onComplete, string memory)
    {
        SerializedProperty s = steps.GetArrayElementAtIndex(i);
        Rel(s, "name", stepName);
        Rel(s, "instruction", instruction);
        Rel(s, "condition", condition);
        Rel(s, "value", value);
        Rel(s, "lockControl", lockControl);
        Rel(s, "standUpOnComplete", standUp);
        Rel(s, "pauseAfter", pauseAfter);
        if (onStart != null) Rel(s, "activateOnStart", onStart);
        if (onComplete != null) Rel(s, "activateOnComplete", onComplete);
        Rel(s, "memoryOnComplete", memory ?? "");
    }

    private static void BuildTutorial()
    {
        Camera cam = SetupScene(new Color(0.08f, 0.08f, 0.14f), 6f);

        Material wall = Mat("TutorialMuro", new Color(0.30f, 0.28f, 0.34f));
        Material floor = Mat("TutorialSuelo", new Color(0.22f, 0.20f, 0.25f));
        Material back = Mat("TutorialFondo", new Color(0.12f, 0.11f, 0.17f));

        Block("Suelo", new Vector2(20f, -0.5f), new Vector2(62f, 1f), floor);
        Block("MuroIzq", new Vector2(-10.5f, 6f), new Vector2(1f, 14f), wall);
        Block("MuroDer", new Vector2(50.5f, 6f), new Vector2(1f, 14f), wall);
        Block("Techo", new Vector2(20f, 13.5f), new Vector2(62f, 1f), wall);
        Block("Obstaculo", new Vector2(10f, 0.8f), new Vector2(1.5f, 1.6f), wall);
        Decor(PrimitiveType.Cube, "Fondo", new Vector3(20f, 6f, 4f), new Vector3(62f, 14f, 0.5f), back);
        for (float x = -6f; x < 50f; x += 8f)
            Decor(PrimitiveType.Cylinder, "Columna", new Vector3(x, 4f, 2f), new Vector3(0.9f, 4f, 0.9f), wall);

        GameObject respawn = Marker("PuntoInicio", new Vector3(-6f, 0.9f, 0f));
        GameObject player = SpawnPlayer(new Vector3(-6f, 0.9f, 0f), "", false, respawn.transform);
        Follow(cam, player.transform, new Vector2(-10.5f, -1f), new Vector2(50.5f, 13f));

        // Objetos que van apareciendo conforme el explorador recuerda
        GameObject sword = Inst(pkWeapon.gameObject, new Vector3(18f, 1.5f, 0f));
        sword.name = "Pickup_Espada_Tutorial";
        Set(sword.GetComponent<Pickup>(), "weapon", wEspada);
        sword.SetActive(false);

        GameObject dummy = Inst(enemyPrefabs["Enano_Guardian"], new Vector3(30f, 1.2f, 0f));
        dummy.name = "Enemigo_Practica";
        dummy.SetActive(false);

        ExitDoor door = MakeDoor(new Vector3(44f, 1.25f, 0f), "Lobby");
        door.gameObject.name = "Puerta_Lobby";
        door.gameObject.SetActive(false);

        // Interfaz
        Canvas tutorialUi = MakeCanvas("TutorialUI");
        TextMeshProUGUI instruction = Txt("Instruccion", tutorialUi.transform, "", 44f, TextAlignmentOptions.Center);
        Pos(instruction.rectTransform, TC, new Vector2(0f, -300f), new Vector2(1600f, 140f));
        TextMeshProUGUI memory = Txt("Recuerdo", tutorialUi.transform, "", 38f, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 1f));
        memory.fontStyle = FontStyles.Italic;
        Pos(memory.rectTransform, BC, new Vector2(0f, 230f), new Vector2(1600f, 180f));

        PauseMenu pause;
        BuildHud(player, false, out pause);

        GameObject tmGo = new GameObject("TutorialManager");
        TutorialManager tm = tmGo.AddComponent<TutorialManager>();
        SerializedObject so = new SerializedObject(tm);
        SerializedProperty steps = so.FindProperty("steps");
        steps.arraySize = 7;
        AddStep(steps, 0, "Despertar",
            "Despiertas en el suelo, sin recordar nada...\nPresiona cualquier tecla para levantarte.",
            TutorialCondition.AnyKey, 0f, true, true, 0.6f, null, null, null);
        AddStep(steps, 1, "Moverse",
            "Muévete con A y D (o las flechas).",
            TutorialCondition.MoveDistance, 4f, false, false, 0.6f, null, null, null);
        AddStep(steps, 2, "Saltar",
            "Salta con la barra espaciadora para pasar el obstáculo.",
            TutorialCondition.Jump, 0f, false, false, 1.5f, null, new[] { sword },
            "Recuerdas que existen las armas... Algo brilla más adelante.");
        AddStep(steps, 3, "Recoger arma",
            "Acércate a la espada para recogerla.",
            TutorialCondition.WeaponEquipped, 0f, false, false, 0.8f, null, null, null);
        AddStep(steps, 4, "Atacar",
            "Ataca con clic izquierdo o con J.",
            TutorialCondition.Attack, 0f, false, false, 0.5f, null, null, null);
        AddStep(steps, 5, "Combate",
            "Un enemigo aparece. ¡Derrótalo!",
            TutorialCondition.EnemyKilled, 1f, false, false, 1f, new[] { dummy }, null, null);
        AddStep(steps, 6, "Recordar castillos",
            "Algo más viene a tu memoria...",
            TutorialCondition.Wait, 1.5f, false, false, 2f, null, new[] { door.gameObject },
            "Recuerdas los castillos... y una puerta que lleva a ellos: la taberna.");
        so.ApplyModifiedPropertiesWithoutUndo();

        Set(tm, "startLying", true);
        Set(tm, "player", player.GetComponent<PlayerController>());
        Set(tm, "combat", player.GetComponent<PlayerCombat>());
        Set(tm, "playerLayer", MaskPlayer);
        Set(tm, "exitDoor", door);
        Set(tm, "instructionText", instruction);
        Set(tm, "memoryText", memory);

        SaveScene("Tutorial");
    }

    // ============================================================ LOBBY (PISO 0)
    private static void BuildLobby()
    {
        Camera cam = SetupScene(new Color(0.10f, 0.07f, 0.05f), 6f);

        Material wood = Mat("LobbyMadera", new Color(0.42f, 0.26f, 0.13f));
        Material darkWood = Mat("LobbyMaderaOscura", new Color(0.25f, 0.15f, 0.08f));
        Material stone = Mat("LobbyPiedra", new Color(0.3f, 0.28f, 0.27f));
        Material back = Mat("LobbyFondo", new Color(0.28f, 0.17f, 0.09f));

        Block("Suelo", new Vector2(0f, -0.5f), new Vector2(42f, 1f), stone);
        Block("MuroIzq", new Vector2(-20.5f, 6f), new Vector2(1f, 14f), darkWood);
        Block("MuroDer", new Vector2(20.5f, 6f), new Vector2(1f, 14f), darkWood);
        Block("Techo", new Vector2(0f, 12f), new Vector2(42f, 1f), darkWood);
        Decor(PrimitiveType.Cube, "Fondo", new Vector3(0f, 5.5f, 4f), new Vector3(42f, 12f, 0.5f), back);
        for (float x = -16f; x <= 16f; x += 8f)
            Decor(PrimitiveType.Cube, "Viga", new Vector3(x, 5.5f, 3f), new Vector3(0.6f, 12f, 0.6f), darkWood);
        Decor(PrimitiveType.Cube, "VigaTecho", new Vector3(0f, 10.8f, 3f), new Vector3(42f, 0.6f, 0.6f), darkWood);

        // Mesas y barriles
        foreach (float tx in new[] { 4f, 9f })
        {
            Decor(PrimitiveType.Cube, "MesaTapa", new Vector3(tx, 1.0f, 1.5f), new Vector3(2.2f, 0.2f, 1.2f), wood);
            Decor(PrimitiveType.Cube, "MesaPata", new Vector3(tx, 0.5f, 1.5f), new Vector3(0.2f, 1.0f, 0.2f), darkWood);
        }
        for (int i = 0; i < 3; i++)
            Decor(PrimitiveType.Cylinder, "Barril", new Vector3(-17f + i * 1.2f, 0.7f, 2f), new Vector3(1f, 0.7f, 1f), wood);

        // Mostrador y tabernera
        Decor(PrimitiveType.Cube, "Mostrador", new Vector3(-6.5f, 0.6f, 1.2f), new Vector3(5f, 1.2f, 0.8f), wood);
        GameObject npc = new GameObject("Tabernera");
        npc.transform.position = new Vector3(-6.5f, 0.9f, 2.2f);
        Prim(PrimitiveType.Capsule, "Cuerpo", npc.transform, Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f),
             Mat("Tabernera", new Color(0.85f, 0.4f, 0.55f)));
        Prim(PrimitiveType.Sphere, "Cabeza", npc.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.45f, 0.45f, 0.45f),
             Mat("JugadorCabeza", new Color(0.95f, 0.8f, 0.6f)));
        WorldText("Nombre", new Vector3(-6.5f, 3.2f, 0f), "Tabernera", 5f, Gold);
        TextMeshPro prompt = WorldText("Aviso_F", new Vector3(-6.5f, 2.6f, -0.5f), "F: Hablar", 4f, Color.white);

        // Mercancía (aparece tras la primera muerte)
        GameObject goods = new GameObject("Mercancia");
        goods.transform.position = new Vector3(-12f, 0f, 1.5f);
        Prim(PrimitiveType.Cube, "Caja1", goods.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1f, 1f), wood);
        Prim(PrimitiveType.Cube, "Caja2", goods.transform, new Vector3(1.2f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), darkWood);
        Prim(PrimitiveType.Cube, "Caja3", goods.transform, new Vector3(0.5f, 1.3f, 0f), new Vector3(0.7f, 0.7f, 0.7f), wood);
        Prim(PrimitiveType.Cylinder, "Espadas", goods.transform, new Vector3(-1.1f, 0.9f, 0f), new Vector3(0.15f, 0.9f, 0.15f),
             Mat("ArmaBrillo", new Color(0.85f, 0.85f, 0.95f)));
        TextMeshPro shopSign = WorldText("Letrero", new Vector3(-11.5f, 2.6f, 0f), "TIENDA", 5f, Gold);
        shopSign.transform.SetParent(goods.transform, true);

        // Puerta al piso 1
        ExitDoor door = MakeDoor(new Vector3(17f, 1.25f, 0f), "Floor1");
        WorldText("PuertaTexto", new Vector3(17f, 3.1f, 0f), "Castillo", 5f, Gold);

        GameObject player = SpawnPlayer(new Vector3(2f, 0.9f, 0f), "", true);
        Follow(cam, player.transform, new Vector2(-21f, -1f), new Vector2(21f, 12.5f));

        PauseMenu pause;
        Canvas hud = BuildHud(player, false, out pause);
        DialogBox dialog = BuildDialog(hud.transform);
        ShopUI shop = BuildShop(hud.transform, player);
        Set(pause, "shop", shop);

        GameObject mgrGo = new GameObject("LobbyManager");
        LobbyManager lm = mgrGo.AddComponent<LobbyManager>();
        Set(lm, "exitDoor", door);
        Set(lm, "shopDisplay", goods);

        LobbyNpc npcScript = npc.AddComponent<LobbyNpc>();
        Set(npcScript, "player", player.GetComponent<PlayerController>());
        Set(npcScript, "dialog", dialog);
        Set(npcScript, "shop", shop);
        Set(npcScript, "exitDoor", door);
        Set(npcScript, "promptObject", prompt.gameObject);
        Set(npcScript, "playerLayer", MaskPlayer);

        SaveScene("Lobby");
    }

    // ============================================================ PISOS 1 A 3
    private static void BuildFloor(int floor, string sceneName, string nextScene, string castleFile, string castleFallback,
                                   Color background, Color stoneColor, Color accentColor, string[] enemyNames)
    {
        const float W = 24f;
        const int steps = 12;
        const float stepH = 2.6f;
        float H = steps * stepH + 8f;

        Camera cam = SetupScene(background, 7f);

        Material stone = Mat("Piso" + floor + "_Piedra", stoneColor);
        Material accent = Mat("Piso" + floor + "_Plataforma", accentColor);
        Material back = Mat("Piso" + floor + "_Fondo", new Color(background.r * 0.55f, background.g * 0.55f, background.b * 0.55f));

        Block("Suelo", new Vector2(0f, -0.5f), new Vector2(W + 2f, 1f), stone);
        Block("MuroIzq", new Vector2(-W / 2f - 0.5f, H / 2f), new Vector2(1f, H + 2f), stone);
        Block("MuroDer", new Vector2(W / 2f + 0.5f, H / 2f), new Vector2(1f, H + 2f), stone);
        Block("Techo", new Vector2(0f, H + 0.5f), new Vector2(W + 2f, 1f), stone);
        Decor(PrimitiveType.Cube, "Fondo", new Vector3(0f, H / 2f, 4f), new Vector3(W + 2f, H + 2f, 0.5f), back);

        for (float y = 4f; y < H; y += 8f)
        {
            Decor(PrimitiveType.Cylinder, "ColumnaIzq", new Vector3(-W / 2f + 1.4f, y, 1.5f), new Vector3(1f, 4f, 1f), stone);
            Decor(PrimitiveType.Cylinder, "ColumnaDer", new Vector3(W / 2f - 1.4f, y, 1.5f), new Vector3(1f, 4f, 1f), stone);
        }

        // Escalera en zigzag: plataformas alternadas izquierda/derecha
        for (int i = 1; i <= steps; i++)
        {
            float y = i * stepH;
            float x = (i % 2 == 1) ? -4.5f : 4.5f;
            Block("Plataforma" + i, new Vector2(x, y - 0.25f), new Vector2(7f, 0.5f), accent);
        }

        // Enemigos repartidos en la subida
        int count = enemyNames.Length;
        for (int e = 0; e < count; e++)
        {
            int idx = 2 + (e * (steps - 3)) / Mathf.Max(1, count - 1);
            float px = (idx % 2 == 1) ? -4.5f : 4.5f;
            float py = idx * stepH;
            GameObject enemy = Inst(enemyPrefabs[enemyNames[e]], new Vector3(px, py + 1.2f, 0f));
            enemy.name = enemyNames[e] + "_" + (e + 1);
        }

        // Puerta hasta arriba (plataforma 12 está a la derecha)
        ExitDoor door = MakeDoor(new Vector3(5.5f, steps * stepH + 1.25f, 0f), nextScene);

        GameObject player = SpawnPlayer(new Vector3(5f, 1.2f, 0f), "Lobby", true);
        Follow(cam, player.transform, new Vector2(-W / 2f - 1f, -1f), new Vector2(W / 2f + 1f, H + 1f));

        PauseMenu pause;
        Canvas hud = BuildHud(player, true, out pause);
        CastleMemoryPanel memory = BuildCastlePanel(hud.transform);
        Set(pause, "castlePanel", memory);

        GameObject fmGo = new GameObject("FloorManager");
        FloorManager fm = fmGo.AddComponent<FloorManager>();
        Set(fm, "floorNumber", floor);
        Set(fm, "castle", AssetDatabase.LoadAssetAtPath<CastleData>(DataDir + "/Castles/" + castleFile + ".asset"));
        Set(fm, "castleName", castleFallback);
        Set(fm, "memoryPanel", memory);
        Set(fm, "player", player.GetComponent<PlayerController>());
        Set(fm, "exitDoor", door);
        Set(fm, "clearBonusScore", 200);

        SaveScene(sceneName);
    }

    // ============================================================ SALA DEL VAMPIRO
    private static void BuildVampireRoom()
    {
        Camera cam = SetupScene(new Color(0.08f, 0.03f, 0.1f), 6.5f);

        Material stone = Mat("VampiroPiedra", new Color(0.26f, 0.2f, 0.28f));
        Material back = Mat("VampiroFondo", new Color(0.1f, 0.05f, 0.13f));
        Material accent = Mat("VampiroPlataforma", new Color(0.45f, 0.25f, 0.32f));

        Block("Suelo", new Vector2(0f, -0.5f), new Vector2(32f, 1f), stone);
        Block("MuroIzq", new Vector2(-15.5f, 7f), new Vector2(1f, 16f), stone);
        Block("MuroDer", new Vector2(15.5f, 7f), new Vector2(1f, 16f), stone);
        Block("Techo", new Vector2(0f, 14.5f), new Vector2(32f, 1f), stone);
        Block("RepisaIzq", new Vector2(-8f, 3.2f), new Vector2(4f, 0.5f), accent);
        Block("RepisaDer", new Vector2(8f, 3.2f), new Vector2(4f, 0.5f), accent);
        Decor(PrimitiveType.Cube, "Fondo", new Vector3(0f, 7f, 4f), new Vector3(32f, 16f, 0.5f), back);
        for (float x = -12f; x <= 12f; x += 6f)
            Decor(PrimitiveType.Cylinder, "Columna", new Vector3(x, 5f, 2f), new Vector3(1.1f, 5f, 1.1f), stone);

        Transform left = Marker("LimiteIzq", new Vector3(-13f, 0f, 0f)).transform;
        Transform right = Marker("LimiteDer", new Vector3(13f, 0f, 0f)).transform;

        // El Vampiro
        GameObject v = new GameObject("Vampiro");
        v.layer = LEnemy;
        v.transform.position = new Vector3(10f, 1.4f, 0f);
        Rigidbody2D rb = v.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        CapsuleCollider2D col = v.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(1.2f, 2.4f);
        col.sharedMaterial = NoFriction();

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(v.transform, false);
        Prim(PrimitiveType.Capsule, "Cuerpo", visual.transform, Vector3.zero, new Vector3(1.2f, 1.2f, 1.2f),
             Mat("Vampiro", new Color(0.25f, 0.1f, 0.3f)));
        Prim(PrimitiveType.Cube, "Capa", visual.transform, new Vector3(-0.55f, 0f, 0.2f), new Vector3(0.25f, 2.2f, 1.0f),
             Mat("VampiroCapa", new Color(0.5f, 0.05f, 0.1f)));
        Prim(PrimitiveType.Cube, "Colmillo", visual.transform, new Vector3(0.65f, 0.5f, 0f), new Vector3(0.4f, 0.18f, 0.18f),
             Mat("VampiroColmillo", new Color(1f, 1f, 0.9f)));

        GameObject attackVisual = Prim(PrimitiveType.Cube, "AttackVisual", v.transform, Vector3.zero, Vector3.one,
                                       Mat("AtaqueEnemigo", new Color(1f, 0.45f, 0.1f)));
        attackVisual.SetActive(false);

        v.AddComponent<Health>();
        VampireController vc = v.AddComponent<VampireController>();
        Set(vc, "data", vampireData);
        Set(vc, "visual", visual.transform);
        Set(vc, "attackVisual", attackVisual);
        Set(vc, "projectilePrefab", projBlood);
        Set(vc, "playerLayer", MaskPlayer);
        Set(vc, "groundLayer", MaskGround);
        Set(vc, "leftLimit", left);
        Set(vc, "rightLimit", right);

        GameObject player = SpawnPlayer(new Vector3(-10f, 1.2f, 0f), "Lobby", true);
        Follow(cam, player.transform, new Vector2(-16f, -1f), new Vector2(16f, 15f));

        PauseMenu pause;
        Canvas hud = BuildHud(player, false, out pause);
        DialogBox dialog = BuildDialog(hud.transform);
        BossHealthBar bar = BuildBossBar(hud.transform);
        Image fade = BuildFade();

        GameObject bmGo = new GameObject("BossFightManager");
        BossFightManager bm = bmGo.AddComponent<BossFightManager>();
        Set(bm, "data", vampireData);
        Set(bm, "vampire", vc);
        Set(bm, "player", player.GetComponent<PlayerController>());
        Set(bm, "dialog", dialog);
        Set(bm, "bossBar", bar);
        Set(bm, "fadeImage", fade);
        Set(bm, "endSceneName", "EndBeta");
        Set(bm, "lobbySceneName", "Lobby");

        SaveScene("VampireRoom");
    }

    // ============================================================ FIN DE LA BETA
    private static void BuildEndBeta()
    {
        SetupScene(new Color(0.04f, 0.03f, 0.08f), 5f);

        Canvas canvas = MakeCanvas("FinUI");
        Transform root = canvas.transform;

        TextMeshProUGUI title = Txt("Titulo", root, "Fin de la beta", 100f, TextAlignmentOptions.Center, Gold);
        Pos(title.rectTransform, TC, new Vector2(0f, -70f), new Vector2(1600f, 130f));

        TextMeshProUGUI message = Txt("Mensaje", root, "", 40f, TextAlignmentOptions.Center);
        Pos(message.rectTransform, TC, new Vector2(0f, -230f), new Vector2(1500f, 200f));

        TextMeshProUGUI stats = Txt("Estadisticas", root, "", 38f, TextAlignmentOptions.Center, new Color(0.85f, 0.9f, 1f));
        Pos(stats.rectTransform, MC, new Vector2(0f, -120f), new Vector2(1200f, 420f));

        Button menu = Btn("VolverMenu", root, "Volver al menú");
        Pos((RectTransform)menu.transform, BC, new Vector2(0f, 90f), new Vector2(520f, 76f));

        EndBetaScreen end = canvas.gameObject.AddComponent<EndBetaScreen>();
        Set(end, "titleText", title);
        Set(end, "messageText", message);
        Set(end, "statsText", stats);
        Set(end, "menuButton", menu);
        Set(end, "menuSceneName", "MainMenu");

        SaveScene("EndBeta");
    }
}
#endif
