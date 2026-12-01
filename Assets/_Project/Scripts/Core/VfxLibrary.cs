using UnityEngine;

/// <summary>
/// Biblioteca de efectos de partículas (ScriptableObject): golpe, muerte, polvo y brillo.
/// Los scripts piden un efecto por su tipo y no dependen de objetos de la escena.
/// El constructor la crea en Assets/_Project/Resources/VfxLibrary.asset.
/// </summary>
[CreateAssetMenu(fileName = "VfxLibrary", menuName = "Infinity Castle/Biblioteca de efectos")]
public class VfxLibrary : ScriptableObject
{
    [Tooltip("Chispas al recibir un golpe")]
    public ParticleSystem hit;
    [Tooltip("Humo al morir")]
    public ParticleSystem death;
    [Tooltip("Polvo al saltar y aterrizar")]
    public ParticleSystem dust;
    [Tooltip("Brillo al recoger un objeto")]
    public ParticleSystem sparkle;

    private static VfxLibrary cached;
    private static bool loaded;

    public static VfxLibrary Instance
    {
        get
        {
            if (!loaded)
            {
                cached = Resources.Load<VfxLibrary>("VfxLibrary");
                loaded = true;
            }
            return cached;
        }
    }

    public static void Hit(Vector3 position) => Play(Instance != null ? Instance.hit : null, position);
    public static void Death(Vector3 position) => Play(Instance != null ? Instance.death : null, position);
    public static void Dust(Vector3 position) => Play(Instance != null ? Instance.dust : null, position);
    public static void Sparkle(Vector3 position, Color color) => Play(Instance != null ? Instance.sparkle : null, position, color);

    /// <summary>Crea el efecto en la posición; se destruye solo al terminar (Stop Action = Destroy).</summary>
    public static void Play(ParticleSystem prefab, Vector3 position, Color? tint = null)
    {
        if (prefab == null) return;
        ParticleSystem ps = Object.Instantiate(prefab, position, Quaternion.identity);
        if (tint.HasValue)
        {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = tint.Value;
        }
        ps.Play();
    }
}
