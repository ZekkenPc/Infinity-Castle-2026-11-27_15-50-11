using UnityEngine;

/// <summary>
/// Configura qué capas chocan entre sí al iniciar el juego (no depende de la matriz del proyecto).
/// Ground choca con todos; Jugador, enemigos y objetos se atraviesan entre ellos.
/// </summary>
public static class PhysicsSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Setup()
    {
        int ground = LayerMask.NameToLayer("Ground");
        int player = LayerMask.NameToLayer("Player");
        int enemy = LayerMask.NameToLayer("Enemy");
        int pickup = LayerMask.NameToLayer("Pickup");
        if (ground < 0 || player < 0 || enemy < 0 || pickup < 0) return;

        Physics2D.IgnoreLayerCollision(ground, ground, true);
        Physics2D.IgnoreLayerCollision(player, ground, false);
        Physics2D.IgnoreLayerCollision(enemy, ground, false);
        Physics2D.IgnoreLayerCollision(pickup, ground, false);

        Physics2D.IgnoreLayerCollision(player, enemy, true);
        Physics2D.IgnoreLayerCollision(enemy, enemy, true);
        Physics2D.IgnoreLayerCollision(player, pickup, true);
        Physics2D.IgnoreLayerCollision(enemy, pickup, true);
        Physics2D.IgnoreLayerCollision(pickup, pickup, true);
    }
}
