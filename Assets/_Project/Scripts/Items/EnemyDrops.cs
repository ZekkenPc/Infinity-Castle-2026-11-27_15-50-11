using UnityEngine;

/// <summary>
/// Suelta monedas, XP, (a veces) un arma y, si está marcado, una poción cuando el enemigo muere.
/// Se agrega al prefab Enemy_Base y las variantes lo heredan.
/// </summary>
[RequireComponent(typeof(Health))]
public class EnemyDrops : MonoBehaviour
{
    [SerializeField] private DropTable table;
    [SerializeField] private Pickup coinPrefab;
    [SerializeField] private Pickup xpPrefab;
    [SerializeField] private Pickup weaponPrefab;
    [SerializeField] private Pickup arrowPrefab;
    [SerializeField] private Pickup potionPrefab;
    [Tooltip("Este enemigo siempre suelta una poción (se marcan 2 por piso)")]
    [SerializeField] private bool dropsPotion;

    private Health health;

    private void Awake() => health = GetComponent<Health>();
    private void OnEnable() => health.OnDied += Drop;
    private void OnDisable() => health.OnDied -= Drop;

    private void Drop()
    {
        if (table == null) return;

        int coins = Random.Range(table.coinMin, table.coinMax + 1);
        if (coins > 0 && coinPrefab != null)
            Spawn(coinPrefab).SetAmount(coins);

        if (table.xpAmount > 0 && xpPrefab != null)
            Spawn(xpPrefab).SetAmount(table.xpAmount);

        bool hasWeapons = table.possibleWeapons != null && table.possibleWeapons.Length > 0;
        if (hasWeapons && weaponPrefab != null && Random.value < table.weaponDropChance)
        {
            WeaponData chosen = table.possibleWeapons[Random.Range(0, table.possibleWeapons.Length)];
            Spawn(weaponPrefab).SetWeapon(chosen);
        }

        if (dropsPotion && potionPrefab != null)
            Spawn(potionPrefab).SetAmount(1);

        // Las flechas solo caen si el jugador lleva un arco
        WeaponData equipped = GameManager.Instance.EquippedWeapon;
        bool hasBow = equipped != null && equipped.type == WeaponType.Bow;
        if (hasBow && arrowPrefab != null && Random.value < table.arrowDropChance)
            Spawn(arrowPrefab).SetAmount(table.arrowAmount);
    }

    private Pickup Spawn(Pickup prefab)
    {
        Vector3 pos = transform.position + Vector3.up * 0.5f;
        Pickup p = Instantiate(prefab, pos, Quaternion.identity);
        p.Pop(new Vector2(Random.Range(-3f, 3f), Random.Range(4f, 7f)));
        return p;
    }
}
