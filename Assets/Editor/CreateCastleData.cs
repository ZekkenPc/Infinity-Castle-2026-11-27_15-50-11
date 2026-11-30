#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crea (o actualiza) los 3 assets CastleData con los textos educativos de la beta.
/// Menú: Infinity Castle > Crear datos de castillos.
/// Los textos deben validarse con un especialista antes de la versión final (actividad A04).
/// </summary>
public static class CreateCastleData
{
    private const string Folder = "Assets/_Project/Data/Castles";

    [MenuItem("Infinity Castle/Crear datos de castillos")]
    public static void Create()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();

        Make("Castle_Neuschwanstein",
            "Castillo de Neuschwanstein", "Alemania (Baviera)",
            "Neuschwanstein... el castillo de cuento del rey Luis II. Aquí recuerdo enanos guardianes, valquirias y al dragón Fafnir.",
            "Lo mandó construir el rey Luis II de Baviera a partir de 1869, cerca de Füssen, y nunca se terminó. No es un castillo medieval, sino una fantasía romántica del siglo XIX inspirada en las óperas de Richard Wagner, y sus salas están decoradas con murales de sagas germánicas y nórdicas. Wagner nunca llegó a visitarlo, y el castillo recibió el nombre de Neuschwanstein después de la muerte del rey.",
            "Las sagas que inspiraron a Wagner hablan del dragón Fafnir, que guarda un tesoro maldito, de enanos celosos de sus riquezas y de valquirias que elegían a los guerreros caídos. Estas criaturas pertenecen a la mitología germánica y nórdica; no son parte de la historia del edificio.",
            new[] { "Enano guardián", "Valquiria", "Dragón (Fafnir)" },
            "Administración de Palacios de Baviera (schloesser.bayern.de); National Geographic; History Hit. Consultadas en noviembre de 2026.");

        Make("Castle_Edimburgo",
            "Castillo de Edimburgo", "Escocia (Reino Unido)",
            "Edimburgo... la fortaleza sobre la roca. Aquí recuerdo gaiteros fantasma, brujas y perros espectrales.",
            "Se alza sobre Castle Rock, en el centro de la ciudad de Edimburgo, y fue fortaleza y sede de reyes. Es uno de los castillos más asediados de Gran Bretaña. Durante los siglos XVI y XVII Escocia persiguió la brujería: cientos de personas, sobre todo mujeres, fueron acusadas, encarceladas y ejecutadas en la explanada de Castlehill, frente al castillo.",
            "Se cuenta que un gaitero entró a los túneles bajo el castillo y desapareció, y que aún se oye su música bajo la Royal Mile. Otro relato habla de un tambor sin cabeza visto en 1650, poco antes del ataque de Cromwell, y se considera un presagio de peligro. También se habla de perros fantasmales cerca del cementerio de mascotas de los soldados. Ninguna de estas apariciones está comprobada.",
            new[] { "Gaitero fantasma", "Bruja", "Perro fantasma" },
            "The Scotsman (Edinburgh News); Mercat Tours; Wilderness Scotland. Consultadas en noviembre de 2026.");

        Make("Castle_Bran",
            "Castillo de Bran", "Rumania (Transilvania)",
            "Bran... el llamado «castillo de Drácula». Aquí recuerdo strigoi, iele y a un vampiro.",
            "Es una fortaleza medieval en el condado de Brașov, en Transilvania. Se le conoce como «el castillo de Drácula», pero Vlad III el Empalador, que inspiró en parte al personaje, nunca lo gobernó: a lo sumo pasó cerca o, según algunas fuentes, estuvo preso allí poco tiempo. Además, Bram Stoker jamás visitó Rumania y la descripción del castillo en su novela no coincide con Bran. Su fama de «castillo de Drácula» se debe en buena parte al turismo.",
            "En el folclore rumano, los strigoi son almas atormentadas que salen de sus tumbas de noche para alimentarse de sangre o energía vital, y son un origen real de los mitos vampíricos de la región. Las iele son criaturas femeninas, parecidas a ninfas o hadas, que bailan de noche en los bosques de los Cárpatos y hechizan a quien las observa. El Vampiro de este juego mezcla esas creencias con el Drácula inventado por Stoker.",
            new[] { "Strigoi", "Iele", "El Vampiro (jefe)" },
            "National Geographic; Britannica (Bran Castle); Wikipedia (Bran Castle). Consultadas en noviembre de 2026.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Infinity Castle: datos de castillos creados en " + Folder);
    }

    private static void Make(string fileName, string castleName, string country, string quote,
                             string history, string legend, string[] enemies, string sources)
    {
        string path = $"{Folder}/{fileName}.asset";

        CastleData data = AssetDatabase.LoadAssetAtPath<CastleData>(path);
        bool isNew = data == null;
        if (isNew) data = ScriptableObject.CreateInstance<CastleData>();

        data.castleName = castleName;
        data.country = country;
        data.explorerQuote = quote;
        data.history = history;
        data.legend = legend;
        data.enemyNames = enemies;
        data.sources = sources;

        if (isNew) AssetDatabase.CreateAsset(data, path);
        else EditorUtility.SetDirty(data);
    }
}
#endif
