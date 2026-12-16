using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DrugIconBuilder
{
    const string BaseFolder = "Assets/Sprites/UI/Pedido/";
    const string IconFolder = "Assets/Sprites/UI/Pedido/Drogas/";
    const string DataFolder = "Assets/Data/Drogas/";
    const string ConfigPath = "Assets/Data/DeliveryConfig.asset";
    const int Size = 256;
    const float Line = 5f;

    static readonly string[] States = { "100", "75", "50", "25" };
    static readonly Color Ink = Hex("1E1712");

    class Drug
    {
        public string id, street, cover;
        public Color tag;
        public string[] blurbs;
        public Action<Layer, float, Vector2> peek;
        public Action<Layer, Vector2, float> piece;
    }

    [MenuItem("Tools/Interfaz/Generar iconos y datos de las drogas")]
    static void Build()
    {
        Directory.CreateDirectory(IconFolder);
        Directory.CreateDirectory(DataFolder);

        var assets = new List<DrugType>();
        foreach (Drug drug in Drugs())
        {
            var sprites = new Sprite[States.Length];
            for (int s = 0; s < States.Length; s++)
                sprites[s] = WriteIcon(drug, s);
            assets.Add(SaveData(drug, sprites));
        }

        var config = AssetDatabase.LoadAssetAtPath<DeliveryConfig>(ConfigPath);
        if (config != null)
        {
            config.drugs = assets.ToArray();
            EditorUtility.SetDirty(config);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"DrugIconBuilder: {assets.Count} drogas con sus iconos en {IconFolder}");
    }

    static Drug[] Drugs() => new[]
    {
        new Drug
        {
            id = "Maria", street = "María", cover = "Rollito de primavera", tag = Hex("5DAA3C"),
            blurbs = new[]
            {
                "Hierba de la que se huele desde el portal. Va enrollada como un rollito, pero de primavera tiene poco.",
                "«Es para la espalda», dice el cliente. Lleva tres años con la espalda fatal.",
                "Ni se te ocurra abrirlo en el ascensor: el del quinto ya sospecha.",
                "El cliente pide «lo de siempre». No sabes qué es lo de siempre, pero huele a esto.",
                "El portero del edificio ya ha preguntado dos veces si se está quemando algo.",
                "Para unos estudiantes de Bellas Artes. Dicen que les ayuda con «la inspiración».",
                "El cliente pregunta si es ecológica. Es tan natural que se nota desde la esquina.",
            },
            peek = PeekLeaves, piece = LeafPiece,
        },
        new Drug
        {
            id = "Chocolate", street = "Chocolate", cover = "Turrón de la casa", tag = Hex("8A5A34"),
            blurbs = new[]
            {
                "Una tableta de costo que no vas a ver en el súper. El cliente jura que es para hacer bizcochos.",
                "Chocolate sin leche y sin cacao. Si te paran, es turrón. En diciembre cuela.",
                "Llegó en barco desde muy lejos y nadie preguntó nada. Tú tampoco preguntes.",
                "La abuela del tercero pidió turrón del de verdad. Reza para que no se crucen los tickets.",
                "Viene envuelto en papel de plata y con más cinta que un regalo de Reyes.",
                "El cliente quiere factura «por si acaso». No hay factura. Y no hay caso.",
                "Pesa como un ladrillo y huele a todo menos a almendra.",
            },
            peek = PeekTablet, piece = ChocolatePiece,
        },
        new Drug
        {
            id = "Perico", street = "Perico", cover = "Tres delicias extra de sal", tag = Hex("DCE6F2"),
            blurbs = new[]
            {
                "Perico «del bueno», según el Paisa. El Paisa también dice que es un empresario honrado.",
                "Para un señor de corbata que «solo lo toma los findes». Hoy es martes.",
                "Si estornudas encima, ya puedes ir haciendo las maletas.",
                "Para un influencer de finanzas que dice haber «encontrado su energía». Se la llevas tú.",
                "Lleva más cinta que un paquete de Correos. Y más prisa.",
                "El cliente vive en un ático con vistas al puerto. Paga tarde, pero paga.",
                "Si alguien pregunta, es sal para el arroz. Mucha sal. Mucho arroz.",
            },
            peek = PeekBaggie, piece = PowderPiece,
        },
        new Drug
        {
            id = "Pastis", street = "Pastis", cover = "Galletas de la suerte", tag = Hex("D45BC4"),
            blurbs = new[]
            {
                "Pastillas de colores para la fiesta de un tal Kevin. La galleta de la suerte dice: «hoy no conduzcas».",
                "Vienen con caritas sonrientes. Tú no vas a sonreír si te pillan con ellas.",
                "El cliente pregunta si son veganas. No lo sabes y no quieres saberlo.",
                "Para la despedida de soltero de un tal Borja. Borja no se acordará de nada; tú, de todo.",
                "Cada pastilla lleva un delfín dibujado. El Paisa dice que es «la marca de la casa».",
                "Las ha pedido el DJ de una discoteca «para el público». El público no sabe nada.",
                "Van en una lata de caramelos de menta. Los caramelos se los comió el Paisa.",
            },
            peek = PeekPills, piece = PillPiece,
        },
    };

    // ---------------- Composición ----------------

    static Sprite WriteIcon(Drug drug, int state)
    {
        var baseTex = LoadReadable(BaseFolder + $"Paquete_{States[state]}.png");
        var back = new Layer();
        var front = new Layer();

        float peekAmount = state switch { 0 => 1f, 1 => 0.9f, 2 => 0.6f, _ => 0f };
        Vector2 peekAt = state switch { 0 => new Vector2(118f, 66f), 1 => new Vector2(112f, 72f), _ => new Vector2(118f, 82f) };
        if (peekAmount > 0f) drug.peek(back, peekAmount, peekAt);

        foreach ((Vector2 at, float scale) in Spill(state))
            drug.piece(front, at, scale);

        var result = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = (Size - 1 - y) * Size + x;
                Color c = back.px[y * Size + x];
                c = Over(baseTex.GetPixel(x, Size - 1 - y), c);
                c = Over(front.px[y * Size + x], c);
                pixels[i] = c;
            }
        }
        result.SetPixels(pixels);
        result.Apply();

        string path = IconFolder + $"{drug.id}_{States[state]}.png";
        File.WriteAllBytes(path, result.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(result);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static IEnumerable<(Vector2, float)> Spill(int state) => state switch
    {
        1 => new[] { (new Vector2(76f, 214f), 0.8f) },
        2 => new[] { (new Vector2(92f, 188f), 0.85f), (new Vector2(66f, 224f), 0.9f), (new Vector2(112f, 230f), 0.75f) },
        3 => new[] { (new Vector2(96f, 182f), 0.9f), (new Vector2(62f, 214f), 1f), (new Vector2(100f, 228f), 0.9f),
                     (new Vector2(140f, 234f), 0.8f), (new Vector2(176f, 228f), 0.7f), (new Vector2(44f, 238f), 0.7f) },
        _ => new (Vector2, float)[0],
    };

    static Texture2D LoadReadable(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(bytes);
        return tex;
    }

    static DrugType SaveData(Drug drug, Sprite[] sprites)
    {
        string path = DataFolder + $"Droga_{drug.id}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<DrugType>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<DrugType>();

        asset.icons = sprites;
        if (isNew)
        {
            asset.streetName = drug.street;
            asset.coverName = drug.cover;
            asset.tagColor = drug.tag;
            asset.blurbs = drug.blurbs;
            AssetDatabase.CreateAsset(asset, path);
        }
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // ---------------- Dibujos ----------------

    static void PeekLeaves(Layer l, float amount, Vector2 at)
    {
        Leaf(l, at + new Vector2(-20f, 14f), -20f, 0.78f * amount);
        Leaf(l, at + new Vector2(22f, 12f), 24f, 0.66f * amount);
    }

    static void LeafPiece(Layer l, Vector2 at, float scale)
    {
        Leaf(l, at + new Vector2(0f, 10f * scale), 60f, 0.55f * scale);
        Color bud = Hex("4E9A33");
        l.Draw(Sdf.Circle(at + new Vector2(-10f, 4f) * scale, 7f * scale), bud);
        l.Draw(Sdf.Circle(at + new Vector2(2f, -2f) * scale, 6f * scale), Hex("67B444"));
    }

    static void Leaf(Layer l, Vector2 origin, float tilt, float scale)
    {
        float[] angles = { -72f, -46f, -22f, 0f, 22f, 46f, 72f };
        float[] lengths = { 26f, 40f, 54f, 64f, 54f, 40f, 26f };
        Color fill = Hex("5DAA3C");
        l.Draw(Sdf.Capsule(origin, origin + Dir(tilt + 180f) * 16f * scale, 3f * scale), Hex("3E7F2A"), Ink, 3f);
        for (int i = 0; i < angles.Length; i++)
        {
            Vector2 d = Dir(tilt + angles[i]);
            float len = lengths[i] * scale;
            l.Draw(Sdf.Ellipse(origin + d * len * 0.5f, new Vector2(Mathf.Max(4f, 9f * scale), len * 0.5f), tilt + angles[i]), fill, Ink, 3.5f);
        }
    }

    static void PeekTablet(Layer l, float amount, Vector2 at)
    {
        Tablet(l, at + new Vector2(0f, -8f * amount), -10f, amount);
    }

    static void ChocolatePiece(Layer l, Vector2 at, float scale)
    {
        Tablet(l, at, 25f, 0.45f * scale);
    }

    static void Tablet(Layer l, Vector2 center, float angle, float scale)
    {
        Vector2 half = new Vector2(38f, 24f) * scale;
        l.Draw(Sdf.Box(center, half, angle, 5f * scale), Hex("6B4226"));
        for (int gx = 0; gx < 3; gx++)
            for (int gy = 0; gy < 2; gy++)
            {
                Vector2 local = new Vector2((gx - 1) * 24f, (gy - 0.5f) * 22f) * scale;
                l.Draw(Sdf.Box(center + Rotate(local, angle), new Vector2(9f, 8f) * scale, angle, 2.5f * scale),
                       Hex("80522F"), Hex("553219"), 2f);
            }
    }

    static void PeekBaggie(Layer l, float amount, Vector2 at)
    {
        Baggie(l, at + new Vector2(0f, -10f * amount), 8f, amount);
    }

    static void PowderPiece(Layer l, Vector2 at, float scale)
    {
        Color powder = Hex("F2F6FA");
        Color shade = Hex("C9D3DE");
        l.Draw(Sdf.Ellipse(at + new Vector2(0f, 6f) * scale, new Vector2(24f, 9f) * scale, 0f), shade, Ink, Line * 0.8f);
        l.Draw(Sdf.Circle(at + new Vector2(-9f, 1f) * scale, 9f * scale), powder, Ink, Line * 0.8f);
        l.Draw(Sdf.Circle(at + new Vector2(6f, -2f) * scale, 11f * scale), powder, Ink, Line * 0.8f);
        l.Draw(Sdf.Circle(at + new Vector2(17f, 4f) * scale, 6f * scale), powder, Ink, Line * 0.8f);
    }

    static void Baggie(Layer l, Vector2 center, float angle, float scale)
    {
        Vector2 half = new Vector2(26f, 32f) * scale;
        l.Draw(Sdf.Box(center, half, angle, 4f * scale), Hex("E9EEF4"));
        l.Draw(Sdf.Box(center + Rotate(new Vector2(0f, 8f) * scale, angle), new Vector2(19f, 18f) * scale, angle, 6f * scale), Hex("FFFFFF"), Hex("C9D3DE"), 2f);
        l.Draw(Sdf.Box(center + Rotate(new Vector2(0f, -22f) * scale, angle), new Vector2(26f, 3f) * scale, angle, 1.5f * scale), Hex("D63B30"), Hex("8E2018"), 1.5f);
    }

    static void PeekPills(Layer l, float amount, Vector2 at)
    {
        Capsule(l, at + new Vector2(-26f, -10f), 35f, amount, Hex("F26CA7"), Hex("FFFFFF"));
        Capsule(l, at + new Vector2(2f, -20f), -15f, amount, Hex("4FC3E8"), Hex("FFE066"));
        Capsule(l, at + new Vector2(28f, -8f), 65f, amount * 0.9f, Hex("FFB347"), Hex("FFFFFF"));
    }

    static void PillPiece(Layer l, Vector2 at, float scale)
    {
        Color[] colors = { Hex("F26CA7"), Hex("4FC3E8"), Hex("FFE066"), Hex("9BE07A") };
        int pick = Mathf.Abs(Mathf.RoundToInt(at.x * 7f + at.y * 3f)) % colors.Length;
        l.Draw(Sdf.Circle(at, 11f * scale), colors[pick]);
        l.Draw(Sdf.Capsule(at + new Vector2(-5f, 0f) * scale, at + new Vector2(5f, 0f) * scale, 1.2f * scale), Ink * new Color(1f, 1f, 1f, 0.6f), Ink, 0f);
        Capsule(l, at + new Vector2(16f, 6f) * scale, 30f, 0.6f * scale, colors[(pick + 1) % colors.Length], Hex("FFFFFF"));
    }

    static void Capsule(Layer l, Vector2 center, float angle, float scale, Color a, Color b)
    {
        Vector2 d = Dir(angle) * 16f * scale;
        float r = 10f * scale;
        l.Draw(Sdf.Capsule(center - d, center + d, r), b);
        l.Draw(Sdf.Intersect(Sdf.Capsule(center - d, center + d, r), Sdf.HalfPlane(center, Dir(angle))), a, Ink, 0f);
        l.Draw(Sdf.Capsule(center - d, center + d, r), new Color(0f, 0f, 0f, 0f), Ink, Line * 0.8f);
    }

    // ---------------- Utilidades ----------------

    class Layer
    {
        public readonly Color[] px = new Color[Size * Size];

        public void Draw(Func<Vector2, float> sdf, Color fill) => Draw(sdf, fill, Ink, Line);

        public void Draw(Func<Vector2, float> sdf, Color fill, Color outline, float width)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                    if (d > width + 1f) continue;
                    int i = y * Size + x;
                    if (width > 0f)
                    {
                        float a = Mathf.Clamp01(width + 0.5f - d);
                        if (fill.a <= 0f) a *= Mathf.Clamp01(d + 0.5f);
                        if (a > 0f) px[i] = Over(new Color(outline.r, outline.g, outline.b, outline.a * a), px[i]);
                    }
                    float f = Mathf.Clamp01(0.5f - d) * fill.a;
                    if (f > 0f) px[i] = Over(new Color(fill.r, fill.g, fill.b, f), px[i]);
                }
            }
        }
    }

    static class Sdf
    {
        public static Func<Vector2, float> Circle(Vector2 c, float r) => p => (p - c).magnitude - r;

        public static Func<Vector2, float> Capsule(Vector2 a, Vector2 b, float r) => p =>
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, ba.sqrMagnitude));
            return (pa - ba * h).magnitude - r;
        };

        public static Func<Vector2, float> Box(Vector2 c, Vector2 half, float angle, float radius) => p =>
        {
            Vector2 q = Rotate(p - c, -angle);
            q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - half + Vector2.one * radius;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        };

        public static Func<Vector2, float> Ellipse(Vector2 c, Vector2 radii, float angle) => p =>
        {
            Vector2 q = Rotate(p - c, -angle);
            float k = new Vector2(q.x / radii.x, q.y / radii.y).magnitude;
            return (k - 1f) * Mathf.Min(radii.x, radii.y);
        };

        public static Func<Vector2, float> HalfPlane(Vector2 point, Vector2 normal) => p => -Vector2.Dot(p - point, normal);

        public static Func<Vector2, float> Intersect(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));
    }

    static Vector2 Dir(float degreesFromUp)
    {
        float r = degreesFromUp * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(r), -Mathf.Cos(r));
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    static Color Over(Color top, Color bottom)
    {
        float a = top.a + bottom.a * (1f - top.a);
        if (a <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color c = (top * top.a + bottom * bottom.a * (1f - top.a)) / a;
        c.a = a;
        return c;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
