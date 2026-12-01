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
            "Estas torres blancas... las he visto antes. No en un libro: desde abajo, con frío en las manos y alguien llamándome por un nombre que ya no recuerdo.",
            "Recuerdo que lo mandó construir el rey Luis II de Baviera a partir de 1869, cerca de Füssen. Y recuerdo algo que me hizo reír: no es un castillo medieval. Es un sueño del siglo XIX, inspirado en las óperas de Richard Wagner; por eso sus salas están cubiertas de murales de sagas germánicas y nórdicas. Wagner nunca llegó a visitarlo, el castillo nunca se terminó, y el nombre de Neuschwanstein se lo pusieron después de la muerte del rey. Un castillo de cuento... que nadie llegó a vivir.",
            "Las sagas que inspiraron a Wagner hablan del dragón Fafnir, que duerme sobre un tesoro maldito; de enanos que harían cualquier cosa por su oro, y de valquirias que bajaban al campo de batalla a elegir a los guerreros caídos. Sé que son mitología germánica y nórdica, no la historia de este edificio. Entonces, ¿por qué los enanos me cierran el paso? ¿Y por qué la mujer de la taberna me mira como si ya me hubiera elegido?",
            new[] { "Enano guardián", "Valquiria", "Dragón (Fafnir)" },
            "Administración de Palacios de Baviera (schloesser.bayern.de); National Geographic; History Hit. Consultadas en noviembre de 2026.");

        Make("Castle_Edimburgo",
            "Castillo de Edimburgo", "Escocia (Reino Unido)",
            "Huele a piedra mojada y a humo de turba. Conozco esta roca... y tengo la extraña sensación de que ella también me conoce a mí.",
            "Se alza sobre Castle Rock, en el corazón de Edimburgo. Fue fortaleza y sede de reyes, y es uno de los castillos más asediados de Gran Bretaña. Pero lo que no consigo quitarme de la cabeza es otra cosa: durante los siglos XVI y XVII Escocia persiguió la brujería, y cientos de personas, sobre todo mujeres, fueron acusadas, encarceladas y ejecutadas en la explanada de Castlehill, justo frente a estas puertas. Ninguna muralla resistió tanto como ese miedo.",
            "Me contaron que un gaitero bajó a los túneles bajo el castillo para ver adónde llevaban, tocando para que lo siguieran desde arriba, y que su música se apagó a mitad de la Royal Mile. Dicen que todavía se oye bajo la calle. También hablan de un tambor sin cabeza visto en 1650, poco antes del ataque de Cromwell, que se toma como presagio de peligro, y de perros fantasmales cerca del cementerio de mascotas de los soldados. Nada de eso está comprobado. Lo sé. Pero entonces, ¿qué son esas brujas que me esperan en cada piso?",
            new[] { "Gaitero fantasma", "Bruja", "Perro fantasma" },
            "The Scotsman (Edinburgh News); Mercat Tours; Wilderness Scotland. Consultadas en noviembre de 2026.");

        Make("Castle_Bran",
            "Castillo de Bran", "Rumania (Transilvania)",
            "Todos lo llaman el castillo de Drácula. Yo recuerdo otra cosa... y esa otra cosa me da más miedo.",
            "Es una fortaleza medieval en el condado de Brașov, en Transilvania. La gente lo llama «el castillo de Drácula», pero recuerdo bien la verdad: Vlad III el Empalador, que inspiró en parte al personaje, nunca lo gobernó; a lo sumo pasó cerca o, según algunas fuentes, estuvo preso allí poco tiempo. Bram Stoker jamás visitó Rumania, y el castillo de su novela no se parece a este. Su fama se la dio, sobre todo, el turismo.",
            "Aquí nadie necesitaba inventar a Drácula. En el folclore rumano, los strigoi son almas atormentadas que salen de sus tumbas de noche para alimentarse de sangre o de energía vital, y son un origen real de los mitos vampíricos de la región. En los bosques de los Cárpatos bailan las iele, criaturas parecidas a hadas que hechizan a quien se queda mirando. El Vampiro que me espera arriba mezcla esas creencias con el Drácula de Stoker... y con algo más, algo mío, que todavía no logro recordar.",
            new[] { "Strigoi", "Iele", "El Vampiro (jefe)" },
            "National Geographic; Britannica (Bran Castle); Wikipedia (Bran Castle). Consultadas en noviembre de 2026.");

        // Lo que dice el protagonista al entrar por primera vez (abajo, sin pausar el juego)
        SetArrival("Castle_Neuschwanstein",
            "Torres blancas, como de cuento... Las he visto antes. Desde abajo, con frío en las manos.",
            "Un rey mandó levantarlas para vivir dentro de una ópera. Nunca llegó a verlas terminadas.",
            "Y aun así, aquí hay enanos guardando un oro que no es suyo. ¿Qué tesoro protegen de mí?");

        SetArrival("Castle_Edimburgo",
            "Piedra mojada y humo... Esta roca la conozco. Y creo que ella me conoce a mí.",
            "Frente a estas puertas acusaron de brujería a cientos de personas. Ninguna era bruja.",
            "Entonces, ¿por qué ahora son las brujas las que me esperan a mí?");

        SetArrival("Castle_Bran",
            "Le llaman el castillo de Drácula. Mentira: Drácula nunca vivió aquí.",
            "Pero los strigoi sí son de esta tierra. Almas que no encuentran descanso... como yo.",
            "Arriba me espera alguien. Recuerdo su voz. Lo que todavía no recuerdo es la mía.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Infinity Castle: datos de castillos creados en " + Folder);
    }

    /// <summary>Frases de llegada del protagonista (CastleData.arrivalLines).</summary>
    private static void SetArrival(string fileName, params string[] lines)
    {
        CastleData data = AssetDatabase.LoadAssetAtPath<CastleData>($"{Folder}/{fileName}.asset");
        if (data == null) return;
        data.arrivalLines = lines;
        EditorUtility.SetDirty(data);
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
