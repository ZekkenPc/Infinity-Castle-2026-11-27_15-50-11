#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crea los ScriptableObjects (armas, enemigos, tienda, Vampiro) y todos los prefabs
/// con figuras simples (cápsulas, cubos, esferas). Sin assets externos.
/// </summary>
public static partial class ICBuild
{
    // ------------------------------------------------------------ datos
    private static WeaponData wDaga, wEspada, wPesada, wArco;
    private static EnemyData enemyData;
    private static DropTable dropTable;
    private static VampireData vampireData;
    private static ShopItemData[] shopItems;

    // ------------------------------------------------------------ prefabs
    private static Projectile projArrow, projFire, projBlood;
    private static Pickup pkCoin, pkXp, pkWeapon, pkArrows;
    private static GameObject playerPrefab;
    private static readonly Dictionary<string, GameObject> enemyPrefabs = new Dictionary<string, GameObject>();

    // ============================================================ DATOS
    private static WeaponData MakeWeapon(string file, string weaponName, WeaponType type, int damage,
                                         float cooldown, float range, float height, float duration, float speed)
    {
        WeaponData w = GetOrCreate<WeaponData>(DataDir + "/Weapons", "Weapon_" + file);
        Set(w, "weaponName", weaponName);
        Set(w, "type", type);
        Set(w, "damage", damage);
        Set(w, "cooldown", cooldown);
        Set(w, "range", range);
        Set(w, "height", height);
        Set(w, "attackDuration", duration);
        Set(w, "projectileSpeed", speed);
        EditorUtility.SetDirty(w);
        return w;
    }

    private static ShopItemData MakeShopItem(string file, string itemName, string description, ShopItemType type,
                                             int price, WeaponData weapon, int amount, int minFloor)
    {
        ShopItemData s = GetOrCreate<ShopItemData>(DataDir + "/Shop", "Shop_" + file);
        Set(s, "itemName", itemName);
        Set(s, "description", description);
        Set(s, "type", type);
        Set(s, "price", price);
        Set(s, "weapon", weapon);
        Set(s, "amount", amount);
        Set(s, "minFloorReached", minFloor);
        EditorUtility.SetDirty(s);
        return s;
    }

    private static void BuildData()
    {
        wDaga = MakeWeapon("Daga", "Daga", WeaponType.Melee, 8, 0.25f, 0.8f, 1.4f, 0.10f, 0f);
        wEspada = MakeWeapon("Espada", "Espada", WeaponType.Melee, 12, 0.45f, 1.3f, 1.4f, 0.12f, 0f);
        wPesada = MakeWeapon("EspadaPesada", "Espada pesada", WeaponType.Melee, 25, 0.9f, 1.8f, 1.6f, 0.15f, 0f);
        wArco = MakeWeapon("Arco", "Arco", WeaponType.Bow, 10, 0.6f, 0f, 0f, 0f, 16f);

        // Todos los enemigos comparten las mismas estadísticas (valores por defecto de EnemyData)
        enemyData = GetOrCreate<EnemyData>(DataDir, "EnemyData_Base");
        EditorUtility.SetDirty(enemyData);

        dropTable = GetOrCreate<DropTable>(DataDir, "Drops_Base");
        Set(dropTable, "coinMin", 1);
        Set(dropTable, "coinMax", 5);
        Set(dropTable, "xpAmount", 15);
        Set(dropTable, "weaponDropChance", 0.15f);
        Set(dropTable, "possibleWeapons", new object[] { wDaga, wEspada, wPesada });
        Set(dropTable, "arrowDropChance", 0.3f);
        Set(dropTable, "arrowAmount", 3);
        EditorUtility.SetDirty(dropTable);

        vampireData = GetOrCreate<VampireData>(DataDir, "VampireData");
        EditorUtility.SetDirty(vampireData);

        shopItems = new[]
        {
            MakeShopItem("Daga", "Daga", "Ataque rápido y corto. Siempre gratis.", ShopItemType.Weapon, 0, wDaga, 1, 0),
            MakeShopItem("Espada", "Espada", "Alcance medio, daño medio.", ShopItemType.Weapon, 20, wEspada, 1, 1),
            MakeShopItem("EspadaPesada", "Espada pesada", "Lenta, pero golpea muy fuerte.", ShopItemType.Weapon, 35, wPesada, 1, 1),
            MakeShopItem("Pocion", "Poción", "Cura 2 corazones. Se usa con R.", ShopItemType.Potion, 8, null, 1, 1),
            MakeShopItem("Armadura", "Armadura básica", "+2 corazones de armadura.", ShopItemType.Armor, 25, null, 2, 1),
            MakeShopItem("Arco", "Arco", "Dispara flechas a distancia.", ShopItemType.Weapon, 30, wArco, 1, 2),
            MakeShopItem("Flechas", "10 flechas", "Munición para el arco.", ShopItemType.Arrows, 10, null, 10, 2),
        };

        CreateCastleData.Create(); // textos educativos de los 3 castillos
        AssetDatabase.SaveAssets();
    }

    // ============================================================ PROYECTILES
    private static Projectile MakeProjectile(string file, PrimitiveType shape, Vector3 scale, Color color,
                                             float radius, float lifetime, bool spin, bool align)
    {
        GameObject root = new GameObject(file);
        GameObject vis = Prim(shape, "Visual", root.transform, Vector3.zero, scale, Mat(file, color));

        Projectile p = root.AddComponent<Projectile>();
        Set(p, "radius", radius);
        Set(p, "lifetime", lifetime);
        Set(p, "alignToDirection", align);
        Set(p, "spinSpeed", 360f);
        if (spin) Set(p, "visual", vis.transform);

        EnsureFolder(PrefabDir + "/Projectiles");
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Projectiles/" + file + ".prefab");
        Object.DestroyImmediate(root);
        return saved.GetComponent<Projectile>();
    }

    private static void BuildProjectiles()
    {
        projArrow = MakeProjectile("Proj_Flecha", PrimitiveType.Cube, new Vector3(0.7f, 0.08f, 0.08f),
                                   new Color(0.85f, 0.75f, 0.5f), 0.2f, 3f, false, true);
        projFire = MakeProjectile("Proj_BolaDeFuego", PrimitiveType.Sphere, new Vector3(0.7f, 0.7f, 0.7f),
                                  new Color(1f, 0.45f, 0.05f), 0.4f, 3f, true, false);
        projBlood = MakeProjectile("Proj_OrbeDeSangre", PrimitiveType.Sphere, new Vector3(0.55f, 0.55f, 0.55f),
                                   new Color(0.6f, 0.05f, 0.35f), 0.3f, 4f, true, false);
    }

    // ============================================================ DROPS
    private static Pickup MakePickup(string file, PickupType type, int amount, PrimitiveType shape,
                                     Vector3 scale, Vector3 euler, Color color)
    {
        GameObject root = new GameObject(file);
        root.layer = LPickup;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2.5f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D cc = root.AddComponent<CircleCollider2D>();
        cc.radius = 0.25f;

        GameObject vis = Prim(shape, "Visual", root.transform, Vector3.zero, scale, Mat(file, color));
        vis.transform.localRotation = Quaternion.Euler(euler);

        Pickup p = root.AddComponent<Pickup>();
        Set(p, "type", type);
        Set(p, "amount", amount);
        Set(p, "playerLayer", MaskPlayer);
        Set(p, "visual", vis.transform);

        EnsureFolder(PrefabDir + "/Items");
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Items/" + file + ".prefab");
        Object.DestroyImmediate(root);
        return saved.GetComponent<Pickup>();
    }

    private static void BuildPickups()
    {
        pkCoin = MakePickup("Pickup_Moneda", PickupType.Coin, 1, PrimitiveType.Cylinder,
                            new Vector3(0.4f, 0.04f, 0.4f), new Vector3(90f, 0f, 0f), new Color(1f, 0.82f, 0.1f));
        pkXp = MakePickup("Pickup_XP", PickupType.Xp, 15, PrimitiveType.Sphere,
                          new Vector3(0.35f, 0.35f, 0.35f), Vector3.zero, new Color(0.3f, 0.6f, 1f));
        pkWeapon = MakePickup("Pickup_Arma", PickupType.Weapon, 1, PrimitiveType.Cube,
                              new Vector3(0.15f, 0.8f, 0.15f), new Vector3(0f, 0f, 35f), new Color(0.85f, 0.85f, 0.95f));
        pkArrows = MakePickup("Pickup_Flechas", PickupType.Arrows, 3, PrimitiveType.Cube,
                              new Vector3(0.6f, 0.08f, 0.08f), new Vector3(0f, 0f, 20f), new Color(0.85f, 0.75f, 0.5f));
    }

    // ============================================================ JUGADOR
    private static void BuildPlayer()
    {
        GameObject root = new GameObject("Player");
        root.layer = LPlayer;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.8f, 1.8f);
        col.sharedMaterial = NoFriction();

        // Visual: contenedor que gira al cambiar de dirección (la "espada" apunta al frente)
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);

        // Modelo 3D animado (Models/Player/Player.fbx); si no existe, figuras simples
        bool hasModel = TryAddPlayerModel(visual.transform);
        if (!hasModel)
        {
            Prim(PrimitiveType.Capsule, "Cuerpo", visual.transform, Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f),
                 Mat("Jugador", new Color(0.25f, 0.45f, 0.85f)));
            Prim(PrimitiveType.Cube, "Brazo", visual.transform, new Vector3(0.45f, 0.1f, 0f), new Vector3(0.5f, 0.14f, 0.14f),
                 Mat("JugadorBrazo", new Color(0.95f, 0.8f, 0.6f)));
            Prim(PrimitiveType.Sphere, "Cabeza", visual.transform, new Vector3(0.12f, 0.62f, 0f), new Vector3(0.45f, 0.45f, 0.45f),
                 Mat("JugadorCabeza", new Color(0.95f, 0.8f, 0.6f)));
        }

        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(root.transform, false);
        groundCheck.transform.localPosition = new Vector3(0f, -0.95f, 0f);

        GameObject attackVisual = Prim(PrimitiveType.Cube, "AttackVisual", root.transform, Vector3.zero, Vector3.one,
                                       Mat("AtaqueJugador", new Color(1f, 1f, 0.6f)));
        attackVisual.SetActive(false);

        Health health = root.AddComponent<Health>();
        Set(health, "maxHealth", 5);
        Set(health, "invulnerabilityTime", 1f);

        PlayerController pc = root.AddComponent<PlayerController>();
        Set(pc, "groundCheck", groundCheck.transform);
        Set(pc, "groundLayer", MaskGround);
        Set(pc, "visual", visual.transform);

        PlayerLife life = root.AddComponent<PlayerLife>();
        Set(life, "visual", visual.transform);

        PlayerCombat combat = root.AddComponent<PlayerCombat>();
        Set(combat, "enemyLayers", MaskEnemy);
        Set(combat, "groundLayer", MaskGround);
        Set(combat, "attackVisual", attackVisual);
        Set(combat, "arrowPrefab", projArrow);

        root.AddComponent<PlayerMana>();

        PlayerSpells spells = root.AddComponent<PlayerSpells>();
        Set(spells, "fireballPrefab", projFire);
        Set(spells, "enemyLayers", MaskEnemy);
        Set(spells, "groundLayer", MaskGround);

        root.AddComponent<PlayerPotions>();

        if (hasModel) root.AddComponent<PlayerAnimator>();

        EnsureFolder(PrefabDir + "/Player");
        playerPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Player/Player.prefab");
        Object.DestroyImmediate(root);
    }

    // ============================================================ ENEMIGOS
    private struct EnemyDef
    {
        public string file, display, castle;
        public PrimitiveType shape;
        public Vector3 bodyScale;
        public Vector2 colSize;
        public Color color;
        public bool box, horizontal;

        public EnemyDef(string file, string display, string castle, PrimitiveType shape, Vector3 bodyScale,
                        Vector2 colSize, Color color, bool box = false, bool horizontal = false)
        {
            this.file = file; this.display = display; this.castle = castle; this.shape = shape;
            this.bodyScale = bodyScale; this.colSize = colSize; this.color = color;
            this.box = box; this.horizontal = horizontal;
        }
    }

    private const string CNeu = "Castillo de Neuschwanstein (Alemania)";
    private const string CEdi = "Castillo de Edimburgo (Escocia)";
    private const string CBran = "Castillo de Bran (Rumania)";

    private static EnemyDef[] EnemyDefs()
    {
        return new[]
        {
            new EnemyDef("Enano_Guardian", "Enano guardián", CNeu, PrimitiveType.Capsule, new Vector3(1.0f, 0.6f, 1.0f),
                         new Vector2(1.0f, 1.2f), new Color(0.55f, 0.35f, 0.15f)),
            new EnemyDef("Valquiria", "Valquiria", CNeu, PrimitiveType.Capsule, new Vector3(0.6f, 0.95f, 0.6f),
                         new Vector2(0.6f, 1.9f), new Color(0.60f, 0.75f, 0.95f)),
            new EnemyDef("Dragon_Fafnir", "Dragón (Fafnir)", CNeu, PrimitiveType.Cube, new Vector3(1.8f, 1.4f, 1.0f),
                         new Vector2(1.8f, 1.4f), new Color(0.20f, 0.60f, 0.25f), true),

            new EnemyDef("Gaitero_Fantasma", "Gaitero fantasma", CEdi, PrimitiveType.Sphere, new Vector3(1.4f, 1.4f, 1.4f),
                         new Vector2(1.4f, 1.4f), new Color(0.80f, 0.85f, 0.90f)),
            new EnemyDef("Bruja", "Bruja", CEdi, PrimitiveType.Cylinder, new Vector3(0.8f, 0.9f, 0.8f),
                         new Vector2(0.8f, 1.8f), new Color(0.50f, 0.20f, 0.60f)),
            new EnemyDef("Perro_Fantasma", "Perro fantasma", CEdi, PrimitiveType.Capsule, new Vector3(0.6f, 0.7f, 0.6f),
                         new Vector2(1.4f, 0.6f), new Color(0.60f, 0.70f, 0.75f), false, true),

            new EnemyDef("Strigoi", "Strigoi", CBran, PrimitiveType.Capsule, new Vector3(0.8f, 0.9f, 0.8f),
                         new Vector2(0.8f, 1.8f), new Color(0.50f, 0.10f, 0.10f)),
            new EnemyDef("Iele", "Iele", CBran, PrimitiveType.Cylinder, new Vector3(0.6f, 0.95f, 0.6f),
                         new Vector2(0.6f, 1.9f), new Color(0.90f, 0.55f, 0.80f)),
        };
    }

    private static void BuildEnemies()
    {
        EnsureFolder(PrefabDir + "/Enemies");
        enemyPrefabs.Clear();

        foreach (EnemyDef d in EnemyDefs())
        {
            GameObject root = new GameObject(d.file);
            root.layer = LEnemy;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (d.box)
            {
                BoxCollider2D bc = root.AddComponent<BoxCollider2D>();
                bc.size = d.colSize;
                bc.sharedMaterial = NoFriction();
            }
            else
            {
                CapsuleCollider2D cc = root.AddComponent<CapsuleCollider2D>();
                cc.size = d.colSize;
                cc.direction = d.horizontal ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
                cc.sharedMaterial = NoFriction();
            }

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            // El cuerpo debe ser el primer renderer del visual (el script cambia su color)
            GameObject body = Prim(d.shape, "Cuerpo", visual.transform, Vector3.zero, d.bodyScale, Mat("Enemigo_" + d.file, d.color));
            if (d.horizontal) body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Hocico: indica hacia dónde mira
            Prim(PrimitiveType.Cube, "Hocico", visual.transform,
                 new Vector3(d.colSize.x * 0.5f, d.colSize.y * 0.1f, 0f), new Vector3(0.3f, 0.14f, 0.14f),
                 Mat("EnemigoHocico", new Color(1f, 0.95f, 0.7f)));

            GameObject attackVisual = Prim(PrimitiveType.Cube, "AttackVisual", root.transform, Vector3.zero, Vector3.one,
                                           Mat("AtaqueEnemigo", new Color(1f, 0.45f, 0.1f)));
            attackVisual.SetActive(false);

            root.AddComponent<Health>();

            EnemyController ec = root.AddComponent<EnemyController>();
            Set(ec, "displayName", d.display);
            Set(ec, "castleName", d.castle);
            Set(ec, "data", enemyData);
            Set(ec, "visual", visual.transform);
            Set(ec, "attackVisual", attackVisual);
            Set(ec, "groundLayer", MaskGround);
            Set(ec, "playerLayer", MaskPlayer);

            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            Set(drops, "table", dropTable);
            Set(drops, "coinPrefab", pkCoin);
            Set(drops, "xpPrefab", pkXp);
            Set(drops, "weaponPrefab", pkWeapon);
            Set(drops, "arrowPrefab", pkArrows);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Enemies/" + d.file + ".prefab");
            Object.DestroyImmediate(root);
            enemyPrefabs[d.file] = saved;
        }
    }

    // ============================================================ LIMPIEZA
    private static void DeleteObsoleteAssets()
    {
        string[] obsolete =
        {
            Root + "/Prefabs/Enemies/Enemy_base.prefab",
            Root + "/Prefabs/Enemies/Enemy_Base.prefab",
            Root + "/Prefabs/Rooms/ExitDoor.prefab",
            Root + "/UI/Canvas.prefab"
        };
        foreach (string path in obsolete)
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
    }
}
#endif
