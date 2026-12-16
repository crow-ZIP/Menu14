using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class OrderScreenBuilder
{
    const string PrefabPath = "Assets/Prefabs/PC_Pedidos.prefab";
    const string SpriteFolder = "Assets/Sprites/UI/";
    const string FontPath = "Assets/Fonts/Nunito-SemiBold SDF.asset";

    static readonly Color ScreenColor = new Color(0.06f, 0.08f, 0.13f, 1f);
    static readonly Color HeaderColor = new Color(0.1f, 0.13f, 0.2f, 1f);
    static readonly Color CardColor = new Color(0.11f, 0.145f, 0.22f, 1f);
    static readonly Color ChipColor = new Color(0.16f, 0.2f, 0.3f, 1f);
    static readonly Color Amber = new Color(1f, 0.784f, 0.341f, 1f);
    static readonly Color Muted = new Color(0.68f, 0.73f, 0.82f, 1f);
    static readonly Color Green = new Color(0.25f, 0.6f, 0.35f, 1f);
    static readonly Color Red = new Color(0.84f, 0.2f, 0.17f, 1f);
    static readonly Color DarkRed = new Color(0.55f, 0.08f, 0.07f, 1f);

    static Sprite panel, button, circle, defaultIcon;
    static TMP_FontAsset font;
    static int layer;

    [MenuItem("Tools/Interfaz/Montar pantalla de pedidos")]
    static void Build()
    {
        panel = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Panel.png");
        button = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Boton.png");
        circle = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Tutorial/Emblema_Moneda.png");
        defaultIcon = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Pedido/Paquete_100.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            OrderScreenUI ui = root.GetComponent<OrderScreenUI>();
            Transform screen = Find(root.transform, "Pantalla");
            Transform monitor = Find(root.transform, "Monitor");
            if (ui == null || screen == null || monitor == null)
            {
                Debug.LogError("OrderScreenBuilder: no encuentro OrderScreenUI, Monitor o Pantalla en PC_Pedidos");
                return;
            }
            layer = screen.gameObject.layer;
            BuildScreen(ui, (RectTransform)monitor, (RectTransform)screen);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("OrderScreenBuilder: pantalla de pedidos montada en " + PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void BuildScreen(OrderScreenUI ui, RectTransform monitor, RectTransform screen)
    {
        monitor.sizeDelta = new Vector2(1340f, 840f);
        Image monitorImage = monitor.GetComponent<Image>();
        monitorImage.sprite = panel;
        monitorImage.type = Image.Type.Sliced;
        monitorImage.color = new Color(0.05f, 0.05f, 0.06f, 1f);

        for (int i = screen.childCount - 1; i >= 0; i--) Object.DestroyImmediate(screen.GetChild(i).gameObject);
        screen.offsetMin = new Vector2(22f, 22f);
        screen.offsetMax = new Vector2(-22f, -22f);
        Image screenImage = screen.GetComponent<Image>();
        screenImage.sprite = panel;
        screenImage.type = Image.Type.Sliced;
        screenImage.pixelsPerUnitMultiplier = 2f;
        screenImage.color = ScreenColor;

        // ---- Cabecera ----
        RectTransform header = Rect("Cabecera", screen);
        Anchor(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
        header.sizeDelta = new Vector2(0f, 104f);
        header.anchoredPosition = Vector2.zero;
        Image headerImage = Img(header, HeaderColor, panel);
        headerImage.pixelsPerUnitMultiplier = 2f;

        RectTransform stripe = Rect("Franja", header);
        Anchor(stripe, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
        stripe.sizeDelta = new Vector2(0f, 4f);
        Img(stripe, Amber, null);

        RectTransform logo = Rect("Logo", header);
        Anchor(logo, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f));
        logo.anchoredPosition = new Vector2(62f, 2f);
        logo.sizeDelta = new Vector2(50f, 50f);
        logo.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Img(logo, Red, null);
        RectTransform logoInner = Rect("Centro", logo);
        Center(logoInner, Vector2.zero, new Vector2(22f, 22f));
        Img(logoInner, DarkRed, null);

        TMP_Text brand = Text(Rect("Marca", header), "DRAGÓN NEGRO", 40f, Amber, TextAlignmentOptions.BottomLeft, true);
        Place((RectTransform)brand.transform, new Vector2(0f, 1f), new Vector2(108f, -12f), new Vector2(520f, 50f));
        brand.characterSpacing = 6f;
        ((RectTransform)brand.transform).pivot = new Vector2(0f, 1f);
        TMP_Text subtitle = Text(Rect("Titulo", header), "Pedidos especiales · menú 14", 20f, Muted, TextAlignmentOptions.TopLeft, false);
        Place((RectTransform)subtitle.transform, new Vector2(0f, 1f), new Vector2(110f, -62f), new Vector2(420f, 30f));
        ((RectTransform)subtitle.transform).pivot = new Vector2(0f, 1f);

        TMP_Text night = Chip(header, "ChipNoche", new Vector2(-700f, 0f), 150f);
        TMP_Text delivered = Chip(header, "ChipEntregados", new Vector2(-495f, 0f), 210f);
        TMP_Text interest = Chip(header, "ChipIntereses", new Vector2(-230f, 0f), 270f);

        Button close = NewButton(header, "BotonCerrar", "X", Red, 30f);
        RectTransform closeRect = (RectTransform)close.transform;
        Anchor(closeRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
        closeRect.anchoredPosition = new Vector2(-22f, 0f);
        closeRect.sizeDelta = new Vector2(58f, 58f);

        // ---- Aviso ----
        RectTransform noticeBar = Rect("BarraAviso", screen);
        Anchor(noticeBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        noticeBar.anchoredPosition = new Vector2(0f, -122f);
        noticeBar.sizeDelta = new Vector2(760f, 46f);
        Img(noticeBar, ChipColor, button);
        TMP_Text notice = Text(Rect("Aviso", noticeBar), "Elige un encargo para aceptarlo", 22f, Color.white, TextAlignmentOptions.Center, false);
        Fill((RectTransform)notice.transform);

        // ---- Tarjetas ----
        RectTransform rows = Rect("Filas", screen);
        Anchor(rows, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
        rows.offsetMin = new Vector2(30f, 96f);
        rows.offsetMax = new Vector2(-30f, -186f);
        var layout = rows.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 26f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        OrderRowUI template = BuildCard(rows);

        // ---- Pie ----
        TMP_Text footer = Text(Rect("Pie", screen), "E / Esc · Cerrar", 22f, Muted, TextAlignmentOptions.MidlineLeft, false);
        Place((RectTransform)footer.transform, new Vector2(0f, 0f), new Vector2(34f, 30f), new Vector2(400f, 40f));
        ((RectTransform)footer.transform).pivot = new Vector2(0f, 0f);

        Button endNight = NewButton(screen, "BotonTerminarNoche", "Terminar noche", Green, 26f);
        RectTransform endRect = (RectTransform)endNight.transform;
        Anchor(endRect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));
        endRect.anchoredPosition = new Vector2(-30f, 24f);
        endRect.sizeDelta = new Vector2(270f, 58f);

        var so = new SerializedObject(ui);
        so.FindProperty("title").objectReferenceValue = subtitle;
        so.FindProperty("notice").objectReferenceValue = notice;
        so.FindProperty("rowsParent").objectReferenceValue = rows;
        so.FindProperty("rowTemplate").objectReferenceValue = template;
        so.FindProperty("closeButton").objectReferenceValue = close;
        so.FindProperty("endNightButton").objectReferenceValue = endNight;
        so.FindProperty("nightChip").objectReferenceValue = night;
        so.FindProperty("deliveredChip").objectReferenceValue = delivered;
        so.FindProperty("interestChip").objectReferenceValue = interest;
        so.FindProperty("defaultIcon").objectReferenceValue = defaultIcon;
        so.FindProperty("footer").objectReferenceValue = footer;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static OrderRowUI BuildCard(RectTransform parent)
    {
        const float W = 372f, H = 512f;
        RectTransform card = Rect("FilaEncargo", parent);
        Center(card, Vector2.zero, new Vector2(W, H));
        Img(card, CardColor, panel);
        OrderRowUI row = card.gameObject.AddComponent<OrderRowUI>();

        RectTransform ticketBar = Rect("Ticket", card);
        Place(ticketBar, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(W, 44f));
        ticketBar.pivot = new Vector2(0f, 1f);
        row.ticketLabel = Text(Rect("Numero", ticketBar), "MENÚ 14 · Nº 417", 17f, Muted, TextAlignmentOptions.MidlineLeft, true);
        Place((RectTransform)row.ticketLabel.transform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(220f, 30f));
        ((RectTransform)row.ticketLabel.transform).pivot = new Vector2(0f, 0.5f);
        row.ticketLabel.characterSpacing = 3f;

        RectTransform tag = Rect("Etiqueta", ticketBar);
        Anchor(tag, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
        tag.anchoredPosition = new Vector2(-16f, -4f);
        tag.sizeDelta = new Vector2(132f, 32f);
        row.drugTag = Img(tag, new Color(0.36f, 0.67f, 0.24f), button);
        row.drugLabel = Text(Rect("Texto", tag), "María", 19f, new Color(0.08f, 0.09f, 0.12f), TextAlignmentOptions.Center, true);
        Fill((RectTransform)row.drugLabel.transform);

        RectTransform halo = Rect("Halo", card);
        Place(halo, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(152f, 152f));
        Img(halo, new Color(0.16f, 0.21f, 0.31f, 1f), circle);
        row.icon = Img(Rect("Icono", halo), Color.white, defaultIcon);
        Center((RectTransform)row.icon.transform, new Vector2(0f, 4f), new Vector2(160f, 160f));
        row.icon.preserveAspect = true;

        row.coverLabel = Text(Rect("Tapadera", card), "Rollito de primavera", 27f, Amber, TextAlignmentOptions.Center, true);
        Place((RectTransform)row.coverLabel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(W - 36f, 36f));
        row.coverLabel.enableAutoSizing = true;
        row.coverLabel.fontSizeMin = 20f;
        row.coverLabel.fontSizeMax = 27f;

        row.blurbLabel = Text(Rect("Chiste", card), "", 18f, new Color(0.86f, 0.89f, 0.95f), TextAlignmentOptions.Top, false);
        Place((RectTransform)row.blurbLabel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -248f), new Vector2(W - 44f, 72f));
        row.blurbLabel.fontStyle = FontStyles.Italic;
        row.blurbLabel.textWrappingMode = TextWrappingModes.Normal;
        row.blurbLabel.enableAutoSizing = true;
        row.blurbLabel.fontSizeMin = 14f;
        row.blurbLabel.fontSizeMax = 18f;

        for (int i = 0; i < 15; i++)
        {
            RectTransform dash = Rect($"Raya{i + 1}", card);
            Place(dash, new Vector2(0.5f, 1f), new Vector2(-W * 0.5f + 32f + i * 22.5f, -330f), new Vector2(12f, 2f));
            Img(dash, new Color(Muted.r, Muted.g, Muted.b, 0.35f), null);
        }

        row.customerLabel = Text(Rect("Cliente", card), "Para Ana", 21f, Color.white, TextAlignmentOptions.TopLeft, false);
        Place((RectTransform)row.customerLabel.transform, new Vector2(0f, 1f), new Vector2(22f, -342f), new Vector2(W - 44f, 52f));
        ((RectTransform)row.customerLabel.transform).pivot = new Vector2(0f, 1f);
        row.customerLabel.lineSpacing = -10f;

        row.routeLabel = Text(Rect("Ruta", card), "116 m · 0:50 de margen", 17f, Muted, TextAlignmentOptions.TopLeft, false);
        Place((RectTransform)row.routeLabel.transform, new Vector2(0f, 1f), new Vector2(22f, -398f), new Vector2(W - 44f, 24f));
        ((RectTransform)row.routeLabel.transform).pivot = new Vector2(0f, 1f);

        row.rewardLabel = Text(Rect("Paga", card), "130 €", 38f, Amber, TextAlignmentOptions.MidlineLeft, true);
        Place((RectTransform)row.rewardLabel.transform, new Vector2(0f, 0f), new Vector2(22f, 18f), new Vector2(150f, 54f));
        ((RectTransform)row.rewardLabel.transform).pivot = new Vector2(0f, 0f);

        row.acceptButton = NewButton(card, "BotonAceptar", "Aceptar", Green, 24f);
        RectTransform accept = (RectTransform)row.acceptButton.transform;
        Anchor(accept, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f));
        accept.anchoredPosition = new Vector2(-18f, 18f);
        accept.sizeDelta = new Vector2(168f, 54f);

        card.gameObject.SetActive(false);
        return row;
    }

    // ---------------- Piezas ----------------

    static TMP_Text Chip(RectTransform header, string name, Vector2 position, float width)
    {
        RectTransform chip = Rect(name, header);
        Anchor(chip, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f));
        chip.anchoredPosition = position;
        chip.sizeDelta = new Vector2(width, 44f);
        Img(chip, ChipColor, button);
        TMP_Text label = Text(Rect("Texto", chip), "", 20f, Color.white, TextAlignmentOptions.Center, true);
        Fill((RectTransform)label.transform);
        return label;
    }

    static Button NewButton(Transform parent, string name, string text, Color color, float size)
    {
        RectTransform rect = Rect(name, parent);
        Image image = Img(rect, color, button);
        image.raycastTarget = true;
        Button b = rect.gameObject.AddComponent<Button>();
        b.targetGraphic = image;
        ColorBlock colors = b.colors;
        colors.disabledColor = new Color(0.784f, 0.784f, 0.784f, 0.5f);
        b.colors = colors;
        rect.gameObject.AddComponent<MenuButton>();
        TMP_Text label = Text(Rect("Texto", rect), text, size, Color.white, TextAlignmentOptions.Center, true);
        Fill((RectTransform)label.transform);
        ((RectTransform)label.transform).anchoredPosition = new Vector2(0f, 2f);
        return b;
    }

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

    static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, anchor.y);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Center(RectTransform rect, Vector2 position, Vector2 size) => Place(rect, new Vector2(0.5f, 0.5f), position, size);

    static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static Transform Find(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = Find(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
