#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Interfaz creada por código: HUD, pausa, diálogos, tienda, recuerdo del castillo y barra del jefe.</summary>
public static partial class ICBuild
{
    private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

    private static TextMeshProUGUI HudText(Transform parent, string objName, string text, Vector2 anchor,
                                           Vector2 pos, float width, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = Txt(objName, parent, text, size, align);
        Pos(t.rectTransform, anchor, pos, new Vector2(width, size + 10f));
        return t;
    }

    // ============================================================ HUD
    private static Canvas BuildHud(GameObject player, bool withFloorInfo, out PauseMenu pause)
    {
        Canvas canvas = MakeCanvas("HUD");
        Transform root = canvas.transform;
        Health health = player.GetComponent<Health>();

        // Corazones
        RectTransform hearts = Rt("Corazones", root);
        Pos(hearts, TL, new Vector2(32f, -28f), new Vector2(560f, 64f));
        HorizontalLayoutGroup hl = hearts.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 6f;
        hl.childAlignment = TextAnchor.UpperLeft;
        hl.childControlWidth = false;
        hl.childControlHeight = false;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        // Corazón de pixel art (16x16) a 64 px = x4 exacto en 1080p: cada pixel queda cuadrado y nítido
        Sprite heartFull = PixelSprite(UiDir + "/Corazon_Lleno.png");
        Sprite heartEmpty = PixelSprite(UiDir + "/Corazon_Vacio.png");
        bool pixelHearts = heartFull != null && heartEmpty != null;

        Image heart = Img("PlantillaCorazon", hearts, pixelHearts ? Color.white : new Color(0.9f, 0.1f, 0.15f));
        if (pixelHearts)
        {
            heart.sprite = heartFull;
            heart.preserveAspect = true;
            hl.spacing = 4f; // 1 pixel del dibujo
        }
        heart.rectTransform.sizeDelta = pixelHearts ? new Vector2(64f, 64f) : new Vector2(58f, 58f);
        heart.gameObject.SetActive(false);

        // Maná
        Image manaBg = Img("ManaFondo", root, new Color(0f, 0f, 0f, 0.6f));
        Pos(manaBg.rectTransform, TL, new Vector2(32f, -104f), new Vector2(420f, 30f));
        Image manaFill = Img("ManaRelleno", manaBg.transform, new Color(0.25f, 0.5f, 1f));
        Stretch(manaFill.rectTransform, 3f, 3f, 3f, 3f);
        manaFill.type = Image.Type.Filled;
        manaFill.fillMethod = Image.FillMethod.Horizontal;
        manaFill.fillOrigin = 0;
        manaFill.fillAmount = 1f;
        TextMeshProUGUI manaText = HudText(root, "ManaTexto", "Maná: 100/100", TL, new Vector2(466f, -101f), 420f, 30f, TextAlignmentOptions.Left);

        // Columna izquierda
        TextMeshProUGUI weapon = HudText(root, "Arma", "Arma: ninguna", TL, new Vector2(32f, -148f), 900f, 32f, TextAlignmentOptions.Left);
        TextMeshProUGUI potions = HudText(root, "Pociones", "Pociones: 0 (R)", TL, new Vector2(32f, -188f), 900f, 32f, TextAlignmentOptions.Left);
        TextMeshProUGUI armor = HudText(root, "Armadura", "Armadura: 0", TL, new Vector2(32f, -228f), 900f, 32f, TextAlignmentOptions.Left);
        TextMeshProUGUI abilities = HudText(root, "Habilidades", "Movilidad: ninguna", TL, new Vector2(32f, -268f), 1100f, 32f, TextAlignmentOptions.Left);

        // Columna derecha
        TextMeshProUGUI attempt = HudText(root, "Intento", "Intento: 1", TR, new Vector2(-32f, -28f), 700f, 38f, TextAlignmentOptions.Right);
        TextMeshProUGUI score = HudText(root, "Puntaje", "Puntaje: 0", TR, new Vector2(-32f, -74f), 700f, 38f, TextAlignmentOptions.Right);
        TextMeshProUGUI coins = HudText(root, "Monedas", "Monedas: 0", TR, new Vector2(-32f, -120f), 700f, 38f, TextAlignmentOptions.Right);
        TextMeshProUGUI xp = HudText(root, "XP", "XP: 0", TR, new Vector2(-32f, -166f), 700f, 38f, TextAlignmentOptions.Right);

        // Aviso
        TextMeshProUGUI message = HudText(root, "Aviso", "", BC, new Vector2(0f, 160f), 1700f, 46f, TextAlignmentOptions.Center);
        message.color = Gold;
        message.gameObject.SetActive(false);

        // Pantalla de caída
        Image death = Img("PanelCaida", root, new Color(0f, 0f, 0f, 0.75f));
        Stretch(death.rectTransform);
        TextMeshProUGUI deathText = Txt("Texto", death.transform, "Has caído...", 72f, TextAlignmentOptions.Center, new Color(0.9f, 0.2f, 0.2f));
        Stretch(deathText.rectTransform);
        death.gameObject.SetActive(false);

        HudController hud = canvas.gameObject.AddComponent<HudController>();
        Set(hud, "playerHealth", health);
        Set(hud, "playerLife", player.GetComponent<PlayerLife>());
        Set(hud, "playerCombat", player.GetComponent<PlayerCombat>());
        Set(hud, "heartsContainer", hearts);
        Set(hud, "heartTemplate", heart);
        if (pixelHearts)
        {
            Set(hud, "fullSprite", heartFull);
            Set(hud, "emptySprite", heartEmpty);
        }
        Set(hud, "attemptText", attempt);
        Set(hud, "scoreText", score);
        Set(hud, "coinsText", coins);
        Set(hud, "xpText", xp);
        Set(hud, "weaponText", weapon);
        Set(hud, "messageText", message);
        Set(hud, "deathPanel", death.gameObject);

        StatusHud status = canvas.gameObject.AddComponent<StatusHud>();
        Set(status, "playerHealth", health);
        Set(status, "playerMana", player.GetComponent<PlayerMana>());
        Set(status, "potionsText", potions);
        Set(status, "armorText", armor);
        Set(status, "abilitiesText", abilities);
        Set(status, "manaFill", manaFill);
        Set(status, "manaText", manaText);

        if (withFloorInfo)
        {
            TextMeshProUGUI floorText = HudText(root, "Piso", "Piso", TR, new Vector2(-32f, -212f), 1100f, 38f, TextAlignmentOptions.Right);
            TextMeshProUGUI enemies = HudText(root, "Enemigos", "Enemigos: 0/0", TR, new Vector2(-32f, -258f), 700f, 38f, TextAlignmentOptions.Right);
            FloorHud fh = canvas.gameObject.AddComponent<FloorHud>();
            Set(fh, "floorText", floorText);
            Set(fh, "enemiesText", enemies);
        }

        pause = BuildPause(root);
        return canvas;
    }

    private static PauseMenu BuildPause(Transform canvasRoot)
    {
        RectTransform holder = Rt("Pausa", canvasRoot);
        Stretch(holder);
        PauseMenu pause = holder.gameObject.AddComponent<PauseMenu>();

        Image panel = Img("Panel", holder, new Color(0f, 0f, 0f, 0.82f), true);
        Stretch(panel.rectTransform);

        TextMeshProUGUI title = Txt("Titulo", panel.transform, "PAUSA", 80f, TextAlignmentOptions.Center, Gold);
        Pos(title.rectTransform, MC, new Vector2(0f, 250f), new Vector2(800f, 110f));

        Button resume = Btn("Reanudar", panel.transform, "Reanudar");
        Pos((RectTransform)resume.transform, MC, new Vector2(0f, 110f), new Vector2(520f, 72f));
        Button menu = Btn("MenuPrincipal", panel.transform, "Menú principal");
        Pos((RectTransform)menu.transform, MC, new Vector2(0f, 20f), new Vector2(520f, 72f));
        Button quit = Btn("Salir", panel.transform, "Salir del juego");
        Pos((RectTransform)quit.transform, MC, new Vector2(0f, -70f), new Vector2(520f, 72f));

        TextMeshProUGUI help = Txt("Controles", panel.transform,
            "A/D mover · Espacio saltar · J o clic atacar · L o clic derecho hechizo\nShift o K dash · R poción · F hablar · Esc pausa",
            26f, TextAlignmentOptions.Center, new Color(0.8f, 0.8f, 0.85f));
        Pos(help.rectTransform, MC, new Vector2(0f, -210f), new Vector2(1400f, 100f));

        Set(pause, "panel", panel.gameObject);
        Set(pause, "resumeButton", resume);
        Set(pause, "menuButton", menu);
        Set(pause, "quitButton", quit);
        Set(pause, "menuSceneName", "MainMenu");
        return pause;
    }

    // ============================================================ DIÁLOGO
    private static DialogBox BuildDialog(Transform canvasRoot)
    {
        RectTransform holder = Rt("Dialogo", canvasRoot);
        Stretch(holder);
        DialogBox dialog = holder.gameObject.AddComponent<DialogBox>();

        Image panel = Img("Panel", holder, new Color(0.05f, 0.05f, 0.1f, 0.93f), true);
        Pos(panel.rectTransform, BC, new Vector2(0f, 40f), new Vector2(1500f, 250f));

        TextMeshProUGUI speaker = Txt("Quien", panel.transform, "", 36f, TextAlignmentOptions.Left, Gold);
        Pos(speaker.rectTransform, TL, new Vector2(30f, -16f), new Vector2(800f, 48f));

        TextMeshProUGUI line = Txt("Texto", panel.transform, "", 32f, TextAlignmentOptions.TopLeft);
        Pos(line.rectTransform, TL, new Vector2(30f, -68f), new Vector2(1440f, 140f));

        TextMeshProUGUI hint = Txt("Ayuda", panel.transform, "F, Enter o clic para continuar", 22f,
                                   TextAlignmentOptions.Right, new Color(0.7f, 0.7f, 0.75f));
        Pos(hint.rectTransform, BR, new Vector2(-24f, 10f), new Vector2(600f, 30f));

        Set(dialog, "panel", panel.gameObject);
        Set(dialog, "speakerText", speaker);
        Set(dialog, "lineText", line);
        return dialog;
    }

    // ============================================================ NARRACIÓN (al entrar a un castillo)
    /// <summary>Caja pequeña abajo al centro: nombre del protagonista y una frase. No bloquea el juego.</summary>
    private static NarrationBox BuildNarration(Transform canvasRoot)
    {
        RectTransform holder = Rt("Narracion", canvasRoot);
        Stretch(holder);
        NarrationBox box = holder.gameObject.AddComponent<NarrationBox>();

        Image panel = Img("Panel", holder, new Color(0.03f, 0.03f, 0.07f, 0.82f));
        Pos(panel.rectTransform, BC, new Vector2(0f, 36f), new Vector2(1000f, 118f));
        CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        TextMeshProUGUI speaker = Txt("Quien", panel.transform, "", 26f, TextAlignmentOptions.Left, Gold);
        Pos(speaker.rectTransform, TL, new Vector2(22f, -10f), new Vector2(600f, 34f));

        TextMeshProUGUI line = Txt("Texto", panel.transform, "", 25f, TextAlignmentOptions.TopLeft);
        Pos(line.rectTransform, TL, new Vector2(22f, -44f), new Vector2(956f, 66f));
        line.enableAutoSizing = true;
        line.fontSizeMin = 18f;
        line.fontSizeMax = 25f;

        Set(box, "panel", panel.gameObject);
        Set(box, "speakerText", speaker);
        Set(box, "lineText", line);
        Set(box, "group", group);
        return box;
    }

    // ============================================================ TIENDA
    private static ShopUI BuildShop(Transform canvasRoot, GameObject player)
    {
        RectTransform holder = Rt("Tienda", canvasRoot);
        Stretch(holder);
        ShopUI shop = holder.gameObject.AddComponent<ShopUI>();

        Image panel = Img("Panel", holder, new Color(0.06f, 0.05f, 0.09f, 0.96f), true);
        Pos(panel.rectTransform, MC, Vector2.zero, new Vector2(780f, 980f));

        TextMeshProUGUI title = Txt("Titulo", panel.transform, "TIENDA DE LA TABERNERA", 38f, TextAlignmentOptions.Center, Gold);
        Pos(title.rectTransform, TC, new Vector2(0f, -16f), new Vector2(740f, 50f));

        TextMeshProUGUI balance = Txt("Saldo", panel.transform, "Monedas: 0    XP: 0", 28f, TextAlignmentOptions.Center);
        Pos(balance.rectTransform, TC, new Vector2(0f, -70f), new Vector2(740f, 38f));

        RectTransform list = Rt("Lista", panel.transform);
        Pos(list, TC, new Vector2(0f, -120f), new Vector2(720f, 840f));
        VerticalLayoutGroup vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 6f;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        Button template = Btn("PlantillaBoton", panel.transform, "Botón", 28f);
        LayoutElement le = template.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 50f;
        le.minHeight = 50f;
        template.gameObject.SetActive(false);

        TextMeshProUGUI header = Txt("PlantillaTitulo", panel.transform, "Sección", 30f, TextAlignmentOptions.Left, Gold);
        LayoutElement le2 = header.gameObject.AddComponent<LayoutElement>();
        le2.preferredHeight = 44f;
        le2.minHeight = 44f;
        header.gameObject.SetActive(false);

        Set(shop, "items", shopItems);
        Set(shop, "panel", panel.gameObject);
        Set(shop, "listContainer", list);
        Set(shop, "buttonTemplate", template);
        Set(shop, "headerTemplate", header);
        Set(shop, "balanceText", balance);
        Set(shop, "playerCombat", player.GetComponent<PlayerCombat>());
        Set(shop, "playerHealth", player.GetComponent<Health>());

        UnityEditor.SerializedObject so = new UnityEditor.SerializedObject(shop);
        UnityEditor.SerializedProperty offers = so.FindProperty("abilityOffers");
        offers.arraySize = 3;
        SetOffer(offers, 0, Ability.Dash, "Dash", 100);
        SetOffer(offers, 1, Ability.DoubleJump, "Doble salto", 100);
        SetOffer(offers, 2, Ability.WallGrab, "Agarre de pared", 100);
        so.ApplyModifiedPropertiesWithoutUndo();
        return shop;
    }

    private static void SetOffer(UnityEditor.SerializedProperty offers, int i, Ability ability, string display, int cost)
    {
        UnityEditor.SerializedProperty p = offers.GetArrayElementAtIndex(i);
        Rel(p, "ability", ability);
        Rel(p, "displayName", display);
        Rel(p, "xpCost", cost);
    }

    // ============================================================ RECUERDO DEL CASTILLO
    private static CastleMemoryPanel BuildCastlePanel(Transform canvasRoot)
    {
        RectTransform holder = Rt("RecuerdoCastillo", canvasRoot);
        Stretch(holder);
        CastleMemoryPanel cmp = holder.gameObject.AddComponent<CastleMemoryPanel>();

        Image panel = Img("Panel", holder, new Color(0.04f, 0.04f, 0.08f, 0.97f), true);
        Pos(panel.rectTransform, MC, Vector2.zero, new Vector2(1600f, 1020f));

        VerticalLayoutGroup vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(50, 50, 30, 30);
        vl.spacing = 14f;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;

        TextMeshProUGUI title = Txt("Titulo", panel.transform, "Recuerdo del castillo", 44f, TextAlignmentOptions.Center, Gold);
        TextMeshProUGUI quote = Txt("Cita", panel.transform, "", 30f, TextAlignmentOptions.Center, new Color(0.75f, 0.85f, 1f));
        TextMeshProUGUI history = Txt("Historia", panel.transform, "", 24f, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI legend = Txt("Leyenda", panel.transform, "", 24f, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI enemies = Txt("Criaturas", panel.transform, "", 24f, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI sources = Txt("Fuentes", panel.transform, "", 18f, TextAlignmentOptions.TopLeft, new Color(0.7f, 0.7f, 0.75f));

        Button close = Btn("Cerrar", panel.transform, "Continuar (F)", 30f);
        LayoutElement le = close.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 64f;
        le.minHeight = 64f;

        Set(cmp, "panel", panel.gameObject);
        Set(cmp, "titleText", title);
        Set(cmp, "quoteText", quote);
        Set(cmp, "historyText", history);
        Set(cmp, "legendText", legend);
        Set(cmp, "enemiesText", enemies);
        Set(cmp, "sourcesText", sources);
        Set(cmp, "closeButton", close);
        return cmp;
    }

    // ============================================================ JEFE
    private static BossHealthBar BuildBossBar(Transform canvasRoot)
    {
        RectTransform holder = Rt("BarraJefe", canvasRoot);
        Stretch(holder);
        BossHealthBar bar = holder.gameObject.AddComponent<BossHealthBar>();

        Image panel = Img("Panel", holder, new Color(0f, 0f, 0f, 0.6f));
        Pos(panel.rectTransform, TC, new Vector2(0f, -20f), new Vector2(920f, 80f));

        TextMeshProUGUI nameText = Txt("Nombre", panel.transform, "El Vampiro", 32f, TextAlignmentOptions.Center, Gold);
        Pos(nameText.rectTransform, TC, new Vector2(0f, -4f), new Vector2(900f, 38f));

        Image back = Img("Fondo", panel.transform, new Color(0.2f, 0.05f, 0.05f, 1f));
        Pos(back.rectTransform, BC, new Vector2(0f, 8f), new Vector2(880f, 26f));

        Image fill = Img("Relleno", back.transform, new Color(0.8f, 0.1f, 0.15f, 1f));
        Stretch(fill.rectTransform, 2f, 2f, 2f, 2f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;

        Set(bar, "panel", panel.gameObject);
        Set(bar, "fillImage", fill);
        Set(bar, "nameText", nameText);
        return bar;
    }

    private static Image BuildFade()
    {
        Canvas canvas = MakeCanvas("Fundido", 100);
        Image fade = Img("Negro", canvas.transform, new Color(0f, 0f, 0f, 0f), false);
        Stretch(fade.rectTransform);
        return fade;
    }
}
#endif
