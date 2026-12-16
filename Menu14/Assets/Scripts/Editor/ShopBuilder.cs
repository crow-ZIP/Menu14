using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ShopBuilder
{
    const string SpriteFolder = "Assets/Sprites/UI/";
    const string AwningPath = "Assets/Sprites/UI/Tienda/Toldo.png";
    const string TagPath = "Assets/Sprites/UI/Tienda/Etiqueta.png";
    const string FontPath = "Assets/Fonts/Nunito-SemiBold SDF.asset";

    static readonly Color Amber = new Color(1f, 0.784f, 0.341f, 1f);
    static readonly Color Muted = new Color(0.68f, 0.73f, 0.82f, 1f);
    static readonly Color CardColor = new Color(0.16f, 0.2f, 0.3f, 1f);
    static readonly Color Ink = new Color(0.12f, 0.09f, 0.07f, 1f);
    static readonly Color AwningRed = new Color(0.78f, 0.2f, 0.17f, 1f);
    static readonly Color AwningLight = new Color(0.98f, 0.86f, 0.55f, 1f);

    static Sprite panel, button, circle, awningSprite, tagSprite;
    static TMP_FontAsset font;
    static int layer;

    [MenuItem("Tools/Interfaz/Montar tienda del resumen")]
    static void Build()
    {
        ShopUI shop = UnityEngine.Object.FindFirstObjectByType<ShopUI>(FindObjectsInactive.Include);
        if (shop == null)
        {
            Debug.LogError("ShopBuilder: abre la escena NightSummary y vuelve a probar");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(AwningPath));
        awningSprite = MakeSprite(AwningPath, 512, 120, DrawAwning, Vector4.zero);
        tagSprite = MakeSprite(TagPath, 160, 64, DrawTag, new Vector4(40f, 20f, 20f, 20f));
        panel = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Panel.png");
        button = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Boton.png");
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Tutorial/Emblema_Moneda.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        layer = shop.gameObject.layer;

        BuildShop(shop);
        EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
        Debug.Log("ShopBuilder: tienda montada. Guarda la escena NightSummary.");
    }

    static void BuildShop(ShopUI shop)
    {
        var window = (RectTransform)shop.transform;
        for (int i = window.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(window.GetChild(i).gameObject);

        RectTransform awning = Rect("Toldo", window);
        Place(awning, new Vector2(0.5f, 1f), new Vector2(0f, 46f), new Vector2(384f, 90f));
        awning.pivot = new Vector2(0.5f, 1f);
        Image awningImage = Img(awning, Color.white, awningSprite);
        awningImage.preserveAspect = false;

        TMP_Text title = Text(Rect("TituloTienda", window), "TIENDA", 34f, Amber, TextAlignmentOptions.Center, true);
        Place((RectTransform)title.transform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(300f, 42f));
        title.characterSpacing = 10f;
        TMP_Text hint = Text(Rect("Aviso", window), "Una por noche. Se paga de la deuda pagada", 15f, Muted, TextAlignmentOptions.Center, false);
        Place((RectTransform)hint.transform, new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(310f, 24f));
        hint.enableAutoSizing = true;
        hint.fontSizeMin = 11f;
        hint.fontSizeMax = 15f;

        NightItem[] items = { NightItem.Helmet, NightItem.Mask, NightItem.Suspension };
        string[] names = { "ObjetoCasco", "ObjetoMascara", "ObjetoSuspensiones" };
        var cards = new ShopUI.Card[items.Length];
        for (int i = 0; i < items.Length; i++)
            cards[i] = BuildCard(window, names[i], items[i], -134f - i * 138f);

        var so = new SerializedObject(shop);
        SerializedProperty cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; i++)
        {
            SerializedProperty p = cardsProp.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("item").enumValueIndex = (int)cards[i].item;
            p.FindPropertyRelative("button").objectReferenceValue = cards[i].button;
            p.FindPropertyRelative("background").objectReferenceValue = cards[i].background;
            p.FindPropertyRelative("icon").objectReferenceValue = cards[i].icon;
            p.FindPropertyRelative("title").objectReferenceValue = cards[i].title;
            p.FindPropertyRelative("description").objectReferenceValue = cards[i].description;
            p.FindPropertyRelative("price").objectReferenceValue = cards[i].price;
            p.FindPropertyRelative("priceTag").objectReferenceValue = cards[i].priceTag;
            p.FindPropertyRelative("stamp").objectReferenceValue = cards[i].stamp;
            p.FindPropertyRelative("stampBackground").objectReferenceValue = cards[i].stampBackground;
            p.FindPropertyRelative("stampLabel").objectReferenceValue = cards[i].stampLabel;
        }
        so.FindProperty("hint").objectReferenceValue = hint;
        so.FindProperty("awning").objectReferenceValue = awning;
        so.FindProperty("normalColor").colorValue = CardColor;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static ShopUI.Card BuildCard(RectTransform window, string name, NightItem item, float y)
    {
        var card = new ShopUI.Card { item = item };
        RectTransform rect = Rect(name, window);
        Place(rect, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(312f, 124f));
        rect.pivot = new Vector2(0.5f, 1f);
        card.background = Img(rect, CardColor, button);
        card.background.raycastTarget = true;
        card.button = rect.gameObject.AddComponent<Button>();
        card.button.targetGraphic = card.background;
        rect.gameObject.AddComponent<MenuButton>();

        RectTransform halo = Rect("Halo", rect);
        Place(halo, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(92f, 92f));
        Img(halo, new Color(0.1f, 0.13f, 0.2f, 1f), circle);
        card.icon = Img(Rect("Icono", halo), Color.white, null);
        Place((RectTransform)card.icon.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
        card.icon.preserveAspect = true;

        card.title = Text(Rect("Nombre", rect), "Objeto", 22f, Color.white, TextAlignmentOptions.MidlineLeft, true);
        PlaceLeft((RectTransform)card.title.transform, new Vector2(114f, 26f), new Vector2(104f, 30f));
        card.title.enableAutoSizing = true;
        card.title.fontSizeMin = 16f;
        card.title.fontSizeMax = 22f;
        card.description = Text(Rect("Descripcion", rect), "", 15f, new Color(0.86f, 0.89f, 0.95f), TextAlignmentOptions.TopLeft, false);
        PlaceLeft((RectTransform)card.description.transform, new Vector2(114f, -14f), new Vector2(186f, 46f));
        card.description.textWrappingMode = TextWrappingModes.Normal;
        card.description.enableAutoSizing = true;
        card.description.fontSizeMin = 12f;
        card.description.fontSizeMax = 15f;

        RectTransform tag = Rect("Etiqueta", rect);
        Place(tag, new Vector2(1f, 1f), new Vector2(-48f, -20f), new Vector2(92f, 36f));
        tag.localRotation = Quaternion.Euler(0f, 0f, -8f);
        card.priceTag = Img(tag, Amber, tagSprite);
        card.price = Text(Rect("Precio", tag), "150 €", 18f, Ink, TextAlignmentOptions.Center, true);
        Fill((RectTransform)card.price.transform, Vector2.zero);
        ((RectTransform)card.price.transform).offsetMin = new Vector2(16f, 0f);

        RectTransform stamp = Rect("Sello", rect);
        Place(stamp, new Vector2(0.5f, 0.5f), new Vector2(24f, -6f), new Vector2(220f, 36f));
        stamp.localRotation = Quaternion.Euler(0f, 0f, -9f);
        card.stampBackground = Img(stamp, new Color(0.25f, 0.6f, 0.35f), button);
        card.stampLabel = Text(Rect("Texto", stamp), "EN LA MOCHILA", 17f, Color.white, TextAlignmentOptions.Center, true);
        Fill((RectTransform)card.stampLabel.transform, Vector2.zero);
        card.stampLabel.characterSpacing = 3f;
        card.stamp = stamp.gameObject;
        stamp.gameObject.SetActive(false);
        return card;
    }

    // ---------------- Sprites ----------------

    static float DrawAwning(float x, float y, int w, int h, out Color color)
    {
        const int stripes = 8;
        float stripeW = w / (float)stripes;
        float rod = 14f;
        float body = h - 34f;
        int index = Mathf.Min(stripes - 1, (int)(x / stripeW));
        float cx = (index + 0.5f) * stripeW;
        float r = stripeW * 0.5f;

        bool inRod = y < rod;
        bool inBody = y >= rod && y < body;
        float dy = y - body;
        bool inScallop = y >= body && (x - cx) * (x - cx) + dy * dy <= r * r;

        color = inRod ? Ink : (index % 2 == 0 ? AwningRed : AwningLight);
        if (inRod) return 1f;
        if (inBody || inScallop)
        {
            float edge = inScallop ? r - Mathf.Sqrt((x - cx) * (x - cx) + dy * dy) : 99f;
            if (edge < 4f) color = Ink;
            else if (y < rod + 10f) color *= new Color(0.85f, 0.85f, 0.85f, 1f);
            return 1f;
        }
        return 0f;
    }

    static float DrawTag(float x, float y, int w, int h, out Color color)
    {
        color = Color.white;
        float point = 28f;
        float halfH = h * 0.5f;
        float cy = Mathf.Abs(y - halfH);
        if (x < point && cy > (x / point) * halfH) return 0f;
        float hx = x - 18f, hy = y - halfH;
        if (hx * hx + hy * hy < 36f) return 0f;
        float r = 10f;
        float rx = Mathf.Max(0f, x - (w - r)), ry = Mathf.Max(0f, cy - (halfH - r));
        if (rx * rx + ry * ry > r * r) return 0f;
        return 1f;
    }

    delegate float Painter(float x, float y, int w, int h, out Color color);

    static Sprite MakeSprite(string path, int w, int h, Painter paint, Vector4 border)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        const int ss = 3;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color sum = Color.clear;
                float cover = 0f;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float a = paint(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss, w, h, out Color c);
                        sum += c * a;
                        cover += a;
                    }
                Color pixel = cover > 0f ? sum / cover : Color.clear;
                pixel.a = cover / (ss * ss);
                tex.SetPixel(x, h - 1 - y, pixel);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------------- Piezas ----------------

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image Img(RectTransform rect, Color color, Sprite sprite)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Text(RectTransform rect, string text, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void PlaceLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Fill(RectTransform rect, Vector2 inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = inset;
        rect.offsetMax = -inset;
    }
}
