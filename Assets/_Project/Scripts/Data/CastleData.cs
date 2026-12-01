using UnityEngine;

/// <summary>
/// Información educativa de un castillo (ScriptableObject).
/// Separa «Historia» (lo documentado) de «Leyenda» (lo popular).
/// Se crean con el menú Infinity Castle > Crear datos de castillos.
/// </summary>
[CreateAssetMenu(fileName = "NewCastle", menuName = "Infinity Castle/Castle Data")]
public class CastleData : ScriptableObject
{
    public string castleName = "Castillo";
    public string country = "País";

    [Tooltip("Lo que dice el explorador al recordar el castillo")]
    [TextArea(2, 4)] public string explorerQuote;

    [Tooltip("Frases cortas que dice el protagonista al entrar por primera vez (abajo, sin pausar)")]
    [TextArea(1, 3)] public string[] arrivalLines;

    [TextArea(4, 10)] public string history;
    [TextArea(4, 10)] public string legend;

    [Tooltip("Enemigos de este castillo (para mostrarlos al recordar)")]
    public string[] enemyNames;

    [TextArea(2, 4)] public string sources;
}
