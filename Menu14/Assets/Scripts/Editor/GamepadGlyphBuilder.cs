using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

public static class GamepadGlyphBuilder
{
    const string Folder = "Assets/Sprites/UI/Mando/";
    const string SheetPath = Folder + "BotonesMando.png";
    const string AssetPath = Folder + "BotonesMando.asset";
    const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    const int Cell = 64;
    const int Columns = 8;

    static readonly Color Body = Hex("23252E");
    static readonly Color Rim = Hex("5A5F72");
    static readonly Color Light = Hex("F2F3F7");
    static readonly Color Cross = Hex("7CB2E8");
    static readonly Color CircleColor = Hex("FF6B6B");
    static readonly Color Triangle = Hex("3FD8A0");
    static readonly Color Square = Hex("F07CD6");

    static readonly string[] Names =
    {
        "cruz", "circulo", "triangulo", "cuadrado", "L1", "R1", "L2", "R2",
        "L3", "R3", "stick_izq", "stick_der", "cruceta", "cruceta_arriba", "cruceta_abajo", "cruceta_izq",
        "cruceta_der", "options", "share",
    };

    [MenuItem("Tools/Interfaz/Generar símbolos del mando")]
    static void Build()
    {
        Directory.CreateDirectory(Folder);
        int rows = Mathf.CeilToInt(Names.Length / (float)Columns);
        int width = Columns * Cell, height = rows * Cell;
        var pixels = new Color[width * height];

        for (int i = 0; i < Names.Length; i++)
        {
            var cell = new Cell64();
            Draw(cell, Names[i]);
            int cx = (i % Columns) * Cell;
            int cy = height - (i / Columns + 1) * Cell;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                    pixels[(cy + (Cell - 1 - y)) * width + cx + x] = cell.px[y * Cell + x];
        }

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(SheetPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(SheetPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath);

        TMP_SpriteAsset asset = BuildSpriteAsset(sheet, height);
        SetAsDefault(asset);
        Debug.Log($"GamepadGlyphBuilder: {Names.Length} símbolos en {AssetPath}");
    }

    static TMP_SpriteAsset BuildSpriteAsset(Texture2D sheet, int sheetHeight)
    {
        AssetDatabase.DeleteAsset(AssetPath);
        var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
        asset.spriteSheet = sheet;
        for (int i = 0; i < Names.Length; i++)
        {
            int x = (i % Columns) * Cell;
            int y = sheetHeight - (i / Columns + 1) * Cell;
            var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(Cell, Cell, 0f, Cell * 0.8f, Cell), new GlyphRect(x, y, Cell, Cell), 1f, 0);
            asset.spriteGlyphTable.Add(glyph);
            asset.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFE, glyph) { name = Names[i] });
        }

        var material = new Material(Shader.Find("TextMeshPro/Sprite")) { name = "BotonesMando Material" };
        material.mainTexture = sheet;
        asset.material = material;
        AssetDatabase.CreateAsset(asset, AssetPath);
        AssetDatabase.AddObjectToAsset(material, asset);
        asset.material = material;
        var so = new SerializedObject(asset);
        so.FindProperty("m_Version").stringValue = "1.1.0";
        so.ApplyModifiedPropertiesWithoutUndo();
        asset.UpdateLookupTables();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static void SetAsDefault(TMP_SpriteAsset asset)
    {
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
        if (settings == null) return;
        var so = new SerializedObject(settings);
        SerializedProperty current = so.FindProperty("m_defaultSpriteAsset");
        var previous = current.objectReferenceValue as TMP_SpriteAsset;
        if (previous != null && previous != asset)
        {
            asset.fallbackSpriteAssets = new List<TMP_SpriteAsset> { previous };
            EditorUtility.SetDirty(asset);
        }
        current.objectReferenceValue = asset;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    // ---------------- Dibujos ----------------

    static void Draw(Cell64 c, string name)
    {
        Vector2 mid = new Vector2(32f, 32f);
        switch (name)
        {
            case "cruz":
                FaceButton(c);
                c.Fill(Sdf.Capsule(mid + new Vector2(-10f, -10f), mid + new Vector2(10f, 10f), 3.2f), Cross);
                c.Fill(Sdf.Capsule(mid + new Vector2(-10f, 10f), mid + new Vector2(10f, -10f), 3.2f), Cross);
                break;
            case "circulo":
                FaceButton(c);
                c.Fill(Sdf.Ring(mid, 11.5f, 3.4f), CircleColor);
                break;
            case "triangulo":
                FaceButton(c);
                Vector2 top = mid + new Vector2(0f, -13f), left = mid + new Vector2(-12.5f, 9f), right = mid + new Vector2(12.5f, 9f);
                c.Fill(Sdf.Capsule(top, left, 3f), Triangle);
                c.Fill(Sdf.Capsule(left, right, 3f), Triangle);
                c.Fill(Sdf.Capsule(right, top, 3f), Triangle);
                break;
            case "cuadrado":
                FaceButton(c);
                c.Fill(Sdf.Ring(Sdf.Box(mid, new Vector2(10.5f, 10.5f), 1.5f), 3.2f), Square);
                break;
            case "L1": case "R1":
                Pill(c, new Vector2(27f, 16f), 8f);
                c.Text(name, mid, Light);
                break;
            case "L2": case "R2":
                c.Fill(Sdf.Box(mid + new Vector2(0f, 2f), new Vector2(24f, 26f), 11f), Rim);
                c.Fill(Sdf.Box(mid + new Vector2(0f, 2f), new Vector2(21f, 23f), 9f), Body);
                c.Text(name, mid + new Vector2(0f, 3f), Light);
                break;
            case "L3": case "R3":
                Stick(c);
                c.Text(name, mid, Light);
                break;
            case "stick_izq": case "stick_der":
                Stick(c);
                c.Text(name == "stick_izq" ? "L" : "R", mid, Light);
                break;
            case "cruceta": case "cruceta_arriba": case "cruceta_abajo": case "cruceta_izq": case "cruceta_der":
                DPad(c, name);
                break;
            case "options":
                Pill(c, new Vector2(22f, 15f), 7f);
                for (int i = -1; i <= 1; i++)
                    c.Fill(Sdf.Capsule(mid + new Vector2(-9f, i * 6f), mid + new Vector2(9f, i * 6f), 1.6f), Light);
                break;
            case "share":
                Pill(c, new Vector2(22f, 15f), 7f);
                c.Text("S", mid, Light);
                break;
        }
    }

    static void FaceButton(Cell64 c)
    {
        Vector2 mid = new Vector2(32f, 32f);
        c.Fill(Sdf.Circle(mid, 30f), Rim);
        c.Fill(Sdf.Circle(mid, 27f), Body);
    }

    static void Stick(Cell64 c)
    {
        Vector2 mid = new Vector2(32f, 32f);
        c.Fill(Sdf.Circle(mid, 30f), Rim);
        c.Fill(Sdf.Circle(mid, 27f), Body);
        c.Fill(Sdf.Circle(mid, 19f), Hex("3A3E4C"));
    }

    static void Pill(Cell64 c, Vector2 half, float radius)
    {
        Vector2 mid = new Vector2(32f, 32f);
        c.Fill(Sdf.Box(mid, half + Vector2.one * 3f, radius + 3f), Rim);
        c.Fill(Sdf.Box(mid, half, radius), Body);
    }

    static void DPad(Cell64 c, string name)
    {
        Vector2 mid = new Vector2(32f, 32f);
        c.Fill(Sdf.Union(Sdf.Box(mid, new Vector2(12f, 30f), 4f), Sdf.Box(mid, new Vector2(30f, 12f), 4f)), Rim);
        c.Fill(Sdf.Union(Sdf.Box(mid, new Vector2(9f, 27f), 3f), Sdf.Box(mid, new Vector2(27f, 9f), 3f)), Body);

        var arms = new List<Vector2>();
        if (name == "cruceta" || name == "cruceta_arriba") arms.Add(new Vector2(0f, -1f));
        if (name == "cruceta" || name == "cruceta_abajo") arms.Add(new Vector2(0f, 1f));
        if (name == "cruceta" || name == "cruceta_izq") arms.Add(new Vector2(-1f, 0f));
        if (name == "cruceta" || name == "cruceta_der") arms.Add(new Vector2(1f, 0f));
        foreach (Vector2 d in arms)
        {
            Vector2 center = mid + d * 17f;
            Vector2 half = d.x != 0f ? new Vector2(9f, 8f) : new Vector2(8f, 9f);
            c.Fill(Sdf.Box(center, half, 2.5f), Light);
        }
    }

    // ---------------- Lienzo ----------------

    class Cell64
    {
        public readonly Color[] px = new Color[Cell * Cell];

        public void Fill(Func<Vector2, float> sdf, Color color)
        {
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    float a = Mathf.Clamp01(0.5f - sdf(new Vector2(x + 0.5f, y + 0.5f))) * color.a;
                    if (a <= 0f) continue;
                    int i = y * Cell + x;
                    px[i] = Over(new Color(color.r, color.g, color.b, a), px[i]);
                }
        }

        public void Text(string text, Vector2 center, Color color)
        {
            const float dot = 3.2f;
            float charW = 5f * dot, gap = dot;
            float total = text.Length * charW + (text.Length - 1) * gap;
            float x0 = center.x - total * 0.5f, y0 = center.y - 3.5f * dot;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out string[] rows)) continue;
                for (int r = 0; r < rows.Length; r++)
                    for (int k = 0; k < rows[r].Length; k++)
                    {
                        if (rows[r][k] != '1') continue;
                        Vector2 p = new Vector2(x0 + i * (charW + gap) + k * dot + dot * 0.5f, y0 + r * dot + dot * 0.5f);
                        Fill(Sdf.Box(p, Vector2.one * dot * 0.55f, 0.4f), color);
                    }
            }
        }
    }

    static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
    {
        { 'L', new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" } },
        { 'R', new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" } },
        { 'S', new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" } },
        { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
        { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
        { '3', new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" } },
    };

    static class Sdf
    {
        public static Func<Vector2, float> Circle(Vector2 c, float r) => p => (p - c).magnitude - r;

        public static Func<Vector2, float> Ring(Vector2 c, float r, float halfWidth) => p => Mathf.Abs((p - c).magnitude - r) - halfWidth;

        public static Func<Vector2, float> Ring(Func<Vector2, float> shape, float halfWidth) => p => Mathf.Abs(shape(p)) - halfWidth;

        public static Func<Vector2, float> Capsule(Vector2 a, Vector2 b, float r) => p =>
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * h).magnitude - r;
        };

        public static Func<Vector2, float> Box(Vector2 c, Vector2 half, float radius) => p =>
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * radius;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        };

        public static Func<Vector2, float> Union(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Min(a(p), b(p));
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
