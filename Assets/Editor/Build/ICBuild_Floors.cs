#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Pisos 1, 2 y 3: torres verticales con escalones de 2.4 (el salto llega a 3.3), plataformas anchas,
/// mucho aire arriba de cada una, rampas de cruce, columnas azules y los mismos enemigos de cada castillo.
/// Todo se puede completar SOLO con saltos normales (sin salto de pared).
/// </summary>
public static partial class ICBuild
{
    private class FloorSpec
    {
        public float xMin, xMax, ceil, startX, doorX, doorY;
        public System.Action build;
    }

    private static Material kStone, kAccent, kPillar;
    private static int foeCount;
    private static readonly List<GameObject> floorFoes = new List<GameObject>();

    /// <summary>Cuántos enemigos por piso sueltan una poción segura.</summary>
    private const int PotionCarriersPerFloor = 2;

    // ------------------------------------------------------------ piezas
    /// <summary>Piso/plataforma delgada. y = altura de la superficie.</summary>
    private static void Plat(string n, float x1, float x2, float y)
    {
        Block(n, new Vector2((x1 + x2) / 2f, y - 0.25f), new Vector2(x2 - x1, 0.5f), kAccent);
    }

    /// <summary>Pilar / bloque sólido de yBottom a yTop (se puede pisar encima y agarrarse con salto de pared).</summary>
    private static void Pillar(string n, float x1, float x2, float yBottom, float yTop)
    {
        Block(n, new Vector2((x1 + x2) / 2f, (yBottom + yTop) / 2f), new Vector2(x2 - x1, yTop - yBottom), kPillar);
    }

    /// <summary>Rampa: la superficie va del punto (x1,y1) al (x2,y2) con x1 &lt; x2.</summary>
    private static void Ramp(string n, float x1, float y1, float x2, float y2)
    {
        Vector2 a = new Vector2(x1, y1);
        Vector2 b = new Vector2(x2, y2);
        Vector2 d = b - a;
        float length = d.magnitude + 0.5f; // se alarga un poco para que empalme bien
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        Vector2 normal = new Vector2(-d.y, d.x).normalized;
        Vector2 center = (a + b) / 2f - normal * 0.25f;

        GameObject go = Block(n, center, new Vector2(length, 0.5f), kAccent);
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>Coloca un enemigo parado sobre una superficie (ySurface).</summary>
    private static void Foe(string prefabName, float x, float ySurface)
    {
        float half = 0.9f;
        foreach (EnemyDef d in EnemyDefs())
            if (d.file == prefabName) half = d.colSize.y / 2f;

        foeCount++;
        GameObject e = Inst(enemyPrefabs[prefabName], new Vector3(x, ySurface + half + 0.05f, 0f));
        e.name = prefabName + "_" + foeCount;
        floorFoes.Add(e);
    }

    /// <summary>
    /// Marca enemigos repartidos por la torre (a 1/3 y a 3/4 del recorrido) para que suelten una poción.
    /// Los enemigos se colocan de abajo hacia arriba, así que el índice sigue el avance del jugador.
    /// </summary>
    private static void MarkPotionCarriers()
    {
        if (floorFoes.Count == 0) return;
        var picks = new HashSet<int>();
        float[] spots = { 0.33f, 0.75f };
        for (int i = 0; i < PotionCarriersPerFloor && i < spots.Length; i++)
            picks.Add(Mathf.Clamp(Mathf.RoundToInt(spots[i] * (floorFoes.Count - 1)), 0, floorFoes.Count - 1));

        foreach (int i in picks)
        {
            EnemyDrops drops = floorFoes[i].GetComponent<EnemyDrops>();
            if (drops != null) Set(drops, "dropsPotion", true);
            floorFoes[i].name += "_Pocion";
        }
    }

    // ============================================================ PISO1
    private static void Layout_Piso1()
    {
        Plat("T1", 1.25f, 15f, 2.4f);
        Plat("T2", -15f, -1.25f, 4.8f);
        Plat("T3", 1.25f, 15f, 7.2f);
        Plat("T4", -15f, -1.25f, 9.6f);
        Plat("T5", 3.5f, 15f, 12f);
        Plat("T6", -15f, 1f, 14.4f);
        Plat("T7", 3.5f, 15f, 16.8f);
        Plat("T8", -15f, 1f, 19.2f);
        Plat("T9", 5f, 15f, 21.6f);
        Plat("T10", -15f, 2.5f, 24f);
        Plat("T11", 5f, 15f, 26.4f);
        Plat("T12", -15f, 2.5f, 28.8f);
        Plat("T13", 5f, 15f, 31.2f);
        Plat("T14", -15f, 2.5f, 33.6f);
        Plat("T15", 5f, 15f, 36f);
        Pillar("ColIzq1", -15f, -13.4f, 0f, 9.1f);
        Pillar("ColDer1", 13.4f, 15f, 0f, 16.3f);
        Pillar("ColIzq2", -15f, -13.4f, 0f, 23.5f);
        Pillar("ColDer2", 13.4f, 15f, 0f, 30.7f);
        Pillar("ColIzq3", -15f, -13.4f, 0f, 33.1f);
        Ramp("RampaSuelo", -3f, 0f, 1.25f, 2.4f);
        Ramp("RampaCruce1", -1.25f, 9.6f, 3.5f, 12f);
        Ramp("RampaCruce2", 1f, 19.2f, 5f, 21.6f);
        Foe("Enano_Guardian", -7f, 0f);
        Foe("Enano_Guardian", -4.6f, 0f);
        Foe("Enano_Guardian", -9f, 4.8f);
        Foe("Enano_Guardian", 9f, 7.2f);
        Foe("Enano_Guardian", 9f, 12f);
        Foe("Enano_Guardian", -8f, 14.4f);
        Foe("Enano_Guardian", 9f, 16.8f);
        Foe("Enano_Guardian", 10f, 21.6f);
        Foe("Enano_Guardian", 10f, 26.4f);
        Foe("Enano_Guardian", -9f, 28.8f);
        Foe("Enano_Guardian", -9f, 33.6f);
    }

    private static FloorSpec Spec_Piso1()
    {
        return new FloorSpec
        {
            xMin = -15f, xMax = 15f, ceil = 40.5f,
            startX = -11.5f, doorX = 10f, doorY = 36f,
            build = Layout_Piso1
        };
    }

    // ============================================================ PISO2
    private static void Layout_Piso2()
    {
        Plat("T1", -4f, 4f, 2.4f);
        Plat("T2", 6.5f, 15f, 4.8f);
        Plat("T3", -4f, 4f, 7.2f);
        Plat("T4", -15f, -6.5f, 9.6f);
        Plat("T5", -4f, 4f, 12f);
        Plat("T6", 8.5f, 15f, 14.4f);
        Plat("T7", -4f, 6f, 16.8f);
        Plat("T8", -15f, -6.5f, 19.2f);
        Plat("T9", -4f, 4f, 21.6f);
        Plat("T10", 6.5f, 15f, 24f);
        Plat("T11", -4f, 4f, 26.4f);
        Plat("T12", -15f, -6.5f, 28.8f);
        Plat("T13", -4f, 4f, 31.2f);
        Plat("T14", 6.5f, 15f, 33.6f);
        Plat("T15", -4f, 4f, 36f);
        Plat("T16", -15f, -6.5f, 38.4f);
        Pillar("ColIzq1", -15f, -13.4f, 0f, 9.1f);
        Pillar("ColDer1", 13.4f, 15f, 0f, 4.3f);
        Pillar("ColIzq2", -15f, -13.4f, 0f, 18.7f);
        Pillar("ColDer2", 13.4f, 15f, 0f, 13.9f);
        Pillar("ColIzq3", -15f, -13.4f, 0f, 28.3f);
        Pillar("ColDer3", 13.4f, 15f, 0f, 23.5f);
        Pillar("ColIzq4", -15f, -13.4f, 0f, 37.9f);
        Pillar("ColDer4", 13.4f, 15f, 0f, 33.1f);
        Ramp("RampaSuelo", -9f, 0f, -4f, 2.4f);
        Ramp("RampaCruce", 4f, 12f, 8.5f, 14.4f);
        Foe("Bruja", 6f, 0f);
        Foe("Bruja", 11f, 0f);
        Foe("Bruja", 10f, 4.8f);
        Foe("Bruja", 0f, 7.2f);
        Foe("Bruja", -10f, 9.6f);
        Foe("Bruja", 0f, 12f);
        Foe("Bruja", 11.5f, 14.4f);
        Foe("Bruja", 1f, 16.8f);
        Foe("Bruja", -10f, 19.2f);
        Foe("Bruja", 10f, 24f);
        Foe("Bruja", 0f, 26.4f);
        Foe("Bruja", -10f, 28.8f);
        Foe("Bruja", 10f, 33.6f);
    }

    private static FloorSpec Spec_Piso2()
    {
        return new FloorSpec
        {
            xMin = -15f, xMax = 15f, ceil = 42.9f,
            startX = -12.5f, doorX = -10.5f, doorY = 38.4f,
            build = Layout_Piso2
        };
    }

    // ============================================================ PISO3
    // Mezcla de los dos primeros pisos (Castillo de Bran, 34 m de ancho):
    //  - Suelo: el suelo elevado de Bran a la derecha, con rampa.
    //  - Parte baja (3.9 a 15.9): estilo piso 2, columna central que alterna con plataformas laterales.
    //  - Enlace (18.3 a 20.7): rampa que cruza hacia la derecha.
    //  - Parte alta (23.1 a 39.9): zigzag del piso 1, con un tramo central del piso 2 antes de la puerta.
    // Reglas (las mismas de los otros pisos): cada nivel sube 2.4 m, los bordes quedan a 2.5 m
    // (el salto llega a 3.3) y una plataforma justo encima de otra está al menos 4.8 m más arriba.
    private static void Layout_Piso3()
    {
        // Suelo elevado y rampa
        Pillar("Suelo2", 6.5f, 17f, 0f, 1.5f);
        Ramp("RampaSuelo", 2f, 0f, 6.5f, 1.5f);

        // Parte baja: estilo piso 2 (centro / lado / centro / otro lado)
        Plat("T1", -4f, 4f, 3.9f);        // desde el suelo elevado (borde 6.5)
        Plat("T2", -17f, -6.5f, 6.3f);
        Plat("T3", -4f, 4f, 8.7f);
        Plat("T4", 6.5f, 17f, 11.1f);
        Plat("T5", -4f, 4f, 13.5f);
        Plat("T6", -17f, -6.5f, 15.9f);

        // Enlace: plataforma central corta y rampa hacia la derecha
        Plat("T7", -4f, 1f, 18.3f);
        Ramp("RampaCruce", 1f, 18.3f, 5f, 20.7f);
        Plat("T8", 5f, 17f, 20.7f);

        // Parte alta: zigzag del piso 1...
        Plat("T9", -17f, 2.5f, 23.1f);
        Plat("T10", 5f, 17f, 25.5f);
        Plat("T11", -17f, 2.5f, 27.9f);
        Plat("T12", 5f, 17f, 30.3f);
        // ...con un tramo central del piso 2 antes de la puerta
        Plat("T13", -3f, 2.5f, 32.7f);
        Plat("T14", -17f, -5.5f, 35.1f);
        Plat("T15", -3f, 2.5f, 37.5f);
        Plat("T16", 5f, 17f, 39.9f);      // puerta

        // Columnas laterales: tramos que no se encimen (arrancan sobre una plataforma de su lado
        // y terminan justo debajo de la siguiente)
        Pillar("ColIzq1", -17f, -14.8f, 0f, 5.8f);
        Pillar("ColDer1", 14.8f, 17f, 1.5f, 10.6f);
        Pillar("ColIzq2", -17f, -14.8f, 6.3f, 15.4f);
        Pillar("ColDer2", 14.8f, 17f, 11.1f, 20.2f);
        Pillar("ColIzq3", -17f, -14.8f, 27.9f, 34.6f);
        Pillar("ColDer3", 14.8f, 17f, 30.3f, 39.4f);

        // 16 Strigoi, de abajo hacia arriba (ninguno sobre rampas)
        Foe("Strigoi", -8f, 0f);
        Foe("Strigoi", -12f, 0f);
        Foe("Strigoi", 10f, 1.5f);
        Foe("Strigoi", 13.5f, 1.5f);
        Foe("Strigoi", 0f, 3.9f);
        Foe("Strigoi", -11f, 6.3f);
        Foe("Strigoi", 0f, 8.7f);
        Foe("Strigoi", 11f, 11.1f);
        Foe("Strigoi", -1f, 13.5f);
        Foe("Strigoi", -11f, 15.9f);
        Foe("Strigoi", 11f, 20.7f);
        Foe("Strigoi", -8f, 23.1f);
        Foe("Strigoi", 11f, 25.5f);
        Foe("Strigoi", -9f, 27.9f);
        Foe("Strigoi", 10f, 30.3f);
        Foe("Strigoi", -11f, 35.1f);
    }

    private static FloorSpec Spec_Piso3()
    {
        return new FloorSpec
        {
            xMin = -17f, xMax = 17f, ceil = 44.4f,
            startX = -12.5f, doorX = 10.5f, doorY = 39.9f,
            build = Layout_Piso3
        };
    }

    // ============================================================ CONSTRUCTOR DE PISO
    private static void BuildFloor(int floor, string sceneName, string nextScene, string castleFile, string castleFallback,
                                   Color background, Color stoneColor, Color accentColor, FloorSpec spec)
    {
        Camera cam = SetupScene(background, 8.5f); // vista amplia para torres altas

        kStone = Mat("Piso" + floor + "_Piedra", stoneColor);
        kAccent = Mat("Piso" + floor + "_Plataforma", accentColor);
        kPillar = Mat("Piso" + floor + "_Pilar", Color.Lerp(stoneColor, new Color(0.45f, 0.6f, 0.85f), 0.55f));
        Material back = Mat("Piso" + floor + "_Fondo", new Color(background.r * 0.55f, background.g * 0.55f, background.b * 0.55f));
        foeCount = 0;
        floorFoes.Clear();

        float width = spec.xMax - spec.xMin;
        float mid = (spec.xMin + spec.xMax) / 2f;
        float h = spec.ceil;

        // Piedra medieval (textura repetida según el tamaño) con el color de este piso
        stoneMode = true;
        WallBlock("Suelo", new Vector2(mid, -0.5f), new Vector2(width + 2f, 1f), kStone);
        WallBlock("MuroIzq", new Vector2(spec.xMin - 0.5f, h / 2f), new Vector2(1f, h + 2f), kStone);
        WallBlock("MuroDer", new Vector2(spec.xMax + 0.5f, h / 2f), new Vector2(1f, h + 2f), kStone);
        WallBlock("Techo", new Vector2(mid, h + 0.5f), new Vector2(width + 2f, 1f), kStone);
        Decor(PrimitiveType.Cube, "Fondo", new Vector3(mid, h / 2f, 4f), new Vector3(width + 2f, h + 2f, 0.5f), back);
        for (float x = spec.xMin + 3f; x < spec.xMax; x += 8f)
            BackgroundColumn("ColumnaFondo", x, 0f, h, 2.8f, 0.8f, kStone);

        spec.build();
        stoneMode = false;
        MarkPotionCarriers();

        ExitDoor door = MakeDoor(new Vector3(spec.doorX, spec.doorY + 1.25f, 0f), nextScene);

        GameObject player = SpawnPlayer(new Vector3(spec.startX, 0.95f, 0f), "Lobby", true);
        Follow(cam, player.transform, new Vector2(spec.xMin - 1f, -1f), new Vector2(spec.xMax + 1f, h + 1f));

        PauseMenu pause;
        Canvas hud = BuildHud(player, true, out pause);
        CastleMemoryPanel memory = BuildCastlePanel(hud.transform);
        NarrationBox narration = BuildNarration(hud.transform);
        Set(pause, "castlePanel", memory);

        GameObject fmGo = new GameObject("FloorManager");
        FloorManager fm = fmGo.AddComponent<FloorManager>();
        Set(fm, "floorNumber", floor);
        Set(fm, "castle", AssetDatabase.LoadAssetAtPath<CastleData>(DataDir + "/Castles/" + castleFile + ".asset"));
        Set(fm, "castleName", castleFallback);
        Set(fm, "memoryPanel", memory);
        Set(fm, "narration", narration);
        Set(fm, "player", player.GetComponent<PlayerController>());
        Set(fm, "exitDoor", door);
        Set(fm, "clearBonusScore", 200);

        SaveScene(sceneName);
    }

    private static void BuildAllFloors()
    {
        BuildFloor(1, "Floor1", "Floor2", "Castle_Neuschwanstein", "Castillo de Neuschwanstein",
                   new Color(0.45f, 0.62f, 0.85f), new Color(0.62f, 0.64f, 0.7f), new Color(0.85f, 0.8f, 0.6f), Spec_Piso1());
        BuildFloor(2, "Floor2", "Floor3", "Castle_Edimburgo", "Castillo de Edimburgo",
                   new Color(0.22f, 0.27f, 0.3f), new Color(0.38f, 0.42f, 0.44f), new Color(0.55f, 0.62f, 0.6f), Spec_Piso2());
        BuildFloor(3, "Floor3", "VampireRoom", "Castle_Bran", "Castillo de Bran",
                   new Color(0.14f, 0.08f, 0.18f), new Color(0.3f, 0.22f, 0.3f), new Color(0.55f, 0.3f, 0.35f), Spec_Piso3());
    }

    /// <summary>Reconstruye solo Floor1, Floor2 y Floor3 sin tocar las demás escenas.</summary>
    [MenuItem("Infinity Castle/Reconstruir SOLO los pisos 1, 2 y 3")]
    public static void RebuildFloorsOnly()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Infinity Castle", "Sal del modo Play antes de construir.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            EditorUtility.DisplayProgressBar("Infinity Castle", "Preparando datos y prefabs...", 0.2f);
            whiteSprite = null;
            noFriction = null;
            EnsureLayers();
            DeleteObsoleteAssets();
            BuildData();
            BuildProjectiles();
            BuildPickups();
            BuildPlayer();
            BuildEnemies();
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayProgressBar("Infinity Castle", "Construyendo pisos...", 0.7f);
            BuildAllFloors();
            SetBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(SceneDir + "/Floor1.unity");
            Debug.Log("Infinity Castle: pisos 1, 2 y 3 reconstruidos.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
}
#endif
