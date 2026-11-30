using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Usar poción: tecla R o botón derecho del gamepad. Cura corazones.</summary>
[RequireComponent(typeof(Health), typeof(PlayerController))]
public class PlayerPotions : MonoBehaviour
{
    [SerializeField] private int healAmount = 2;

    private Health health;
    private PlayerController controller;
    private InputAction useAction;

    private void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();

        useAction = new InputAction("UsePotion", InputActionType.Button);
        useAction.AddBinding("<Keyboard>/r");
        useAction.AddBinding("<Gamepad>/buttonEast");
    }

    private void OnEnable() => useAction.Enable();
    private void OnDisable() => useAction.Disable();

    private void Update()
    {
        if (!controller.ControlEnabled || health.IsDead) return;
        if (!useAction.WasPressedThisFrame()) return;

        GameManager gm = GameManager.Instance;

        if (gm.Potions <= 0)
        {
            gm.ShowMessage("No tienes pociones.");
            return;
        }
        if (health.Current >= health.Max)
        {
            gm.ShowMessage("Ya tienes la vida completa.");
            return;
        }

        gm.UsePotion();
        health.Heal(healAmount);
        gm.ShowMessage("Poción usada.");
    }
}
