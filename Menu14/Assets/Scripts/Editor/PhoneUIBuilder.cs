using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Monta el móvil nuevo (tono lima) dentro del prefab HUD: menú Tools > Móvil > Montar interfaz nueva.
///  - Borra las páginas viejas (Pantalla con las barras y Pestañas de texto).
///  - Conserva la página del mapa (PantallaMapa) con su PhoneMapUI, su imagen y sus iconos.
///  - Crea la carcasa, la barra de estado, la cabecera, la página Pedidos y la barra de pestañas, y lo conecta todo.
/// Se puede volver a lanzar las veces que quieras: lo que crea lo rehace desde cero.
/// Las medidas están en unidades del Canvas (1920x1080).
/// </summary>
public static class PhoneUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/HUD.prefab";
    private const string SpriteFolder = "Assets/Sprites/UI/Movil/";
    private const string FontPath = "Assets/Fonts/Nunito-SemiBold SDF.asset";

    private const float PhoneWidth = 330f;
    private const float PhoneHeight = 660f;
    private const float Bezel = 10f;
    private const float SpriteCorner = 32f;   // el borde de 9-slice de Movil_Redondeado.png

    private static Sprite rounded, iconOrders, iconMap, iconPin, iconMoon, iconSwap;
    private static TMP_FontAsset font;
    private static int uiLayer;

    [MenuItem("Tools/Móvil/Montar interfaz nueva")]
    private static void Build()
    {
        rounded = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Movil_Redondeado.png");
        iconOrders = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Icono_Pedidos.png");
        iconMap = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Icono_Mapa.png");
        iconPin = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Icono_Pin.png");
        iconMoon = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Icono_Luna.png");
        iconSwap = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "Icono_Cambiar.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;

        if (rounded == null)
        {
            Debug.LogError($"PhoneUIBuilder: no encuentro {SpriteFolder}Movil_Redondeado.png (¿está importado como Sprite?)");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if (BuildPhone(root))
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("PhoneUIBuilder: móvil montado en " + PrefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool BuildPhone(GameObject root)
    {
        Transform phone = root.transform.Find("Phone");
        if (phone == null) { Debug.LogError("PhoneUIBuilder: el HUD no tiene un hijo llamado Phone"); return false; }
        uiLayer = phone.gameObject.layer;

        Transform mapPage = FindDeep(phone, "PantallaMapa");
        RawImage mapImage = mapPage != null ? FindDeep(mapPage, "Mapa")?.GetComponent<RawImage>() : null;
        if (mapPage == null || mapImage == null)
        {
            Debug.LogError("PhoneUIBuilder: no encuentro PantallaMapa con su RawImage Mapa dentro del Phone");
            return false;
        }

        // ---- 1. Limpiar lo viejo (y lo que hubiera creado una pasada anterior) ----
        mapPage.SetParent(phone, false);
        mapImage.transform.SetParent(mapPage, false);
        DestroyChild(phone, "Pantalla");
        DestroyChild(phone, "Pestañas");
        DestroyChild(phone, "PantallaMovil");
        for (int i = mapPage.childCount - 1; i >= 0; i--)
            if (mapPage.GetChild(i) != mapImage.transform) Object.DestroyImmediate(mapPage.GetChild(i).gameObject);
        RemoveLayoutComponents(mapPage.gameObject);
        RemoveLayoutComponents(mapImage.gameObject);
        Kill(mapPage.GetComponent<Image>());

        // MoneyHUD y SuspicionHUD solo pintaban las barras viejas del móvil: ahora lo hace PhoneStatsUI
        Kill(root.GetComponent<MoneyHUD>());
        Kill(root.GetComponent<SuspicionHUD>());
        OrderHUD orderHud = root.GetComponent<OrderHUD>();
        if (orderHud != null) SetRef(orderHud, "label", null);   // OrderHUD sigue escribiendo en la pantalla principal
        DeliveryTimer timer = root.GetComponent<DeliveryTimer>();

        // ---- 2. Carcasa y pantalla ----
        var phoneRect = (RectTransform)phone;
        phoneRect.sizeDelta = new Vector2(PhoneWidth, PhoneHeight);
        Image body = phone.GetComponent<Image>();
        if (body == null) body = phone.gameObject.AddComponent<Image>();
        Round(body, PhoneTheme.Frame, 40f);
        body.raycastTarget = false;

        RectTransform screen = NewRect("PantallaMovil", phone);
        Fill(screen, Bezel, Bezel, Bezel, Bezel);
        NewImage(screen, PhoneTheme.Screen, 31f);

        // ---- 3. Barra de estado: solo la hora ----
        RectTransform status = NewRect("BarraEstado", screen);
        TopStretch(status, 0f, 40f, 28f, 28f);
        TMP_Text clock = NewText(NewRect("Hora", status), "23:00", 17f, PhoneTheme.Text, TextAlignmentOptions.MidlineLeft, true);
        Fill((RectTransform)clock.transform, 0f, 0f, 0f, 0f);

        var statusBar = status.gameObject.AddComponent<PhoneStatusBar>();
        SetRef(statusBar, "clockLabel", clock);

        // ---- 4. Cabecera: título, noche y entregas, tiempo de la noche ----
        RectTransform header = NewRect("Cabecera", screen);
        TopStretch(header, 44f, 62f, 20f, 16f);
        TMP_Text title = NewText(NewRect("Titulo", header), "Dragón Negro", 26f, PhoneTheme.Text, TextAlignmentOptions.TopLeft, true);
        TopStretch((RectTransform)title.transform, 0f, 36f, 0f, 104f);
        Ellipsis(title);
        TMP_Text subtitle = NewText(NewRect("Subtitulo", header), "Noche 1 · 0 entregas", 16f, PhoneTheme.TextMuted, TextAlignmentOptions.TopLeft, false);
        TopStretch((RectTransform)subtitle.transform, 36f, 24f, 0f, 104f);
        Ellipsis(subtitle);

        RectTransform pill = NewRect("PildoraNoche", header);
        Place(pill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(98f, 38f));
        Image pillImage = NewImage(pill, PhoneTheme.Card, 19f);
        Image moon = NewIcon(pill, "Luna", iconMoon, PhoneTheme.Text, 18f);
        Place((RectTransform)moon.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(18f, 18f));
        TMP_Text nightTime = NewText(NewRect("Tiempo", pill), "5:00", 19f, PhoneTheme.Text, TextAlignmentOptions.MidlineLeft, true);
        Fill((RectTransform)nightTime.transform, 40f, 0f, 6f, 0f);

        // ---- 5. Zona de páginas ----
        RectTransform pages = NewRect("Paginas", screen);
        Fill(pages, 14f, 116f, 14f, 76f);

        // 5a. Página Pedidos
        RectTransform ordersPage = NewRect("PaginaPedidos", pages);
        Fill(ordersPage, 0f, 0f, 0f, 0f);
        PhoneOrderCard orderCard = BuildOrderCard(ordersPage, timer);
        PhoneStatsUI stats = BuildStats(ordersPage);

        // 5b. Página Mapa (la de siempre, con otra cara)
        mapPage.SetParent(pages, false);
        var mapPageRect = (RectTransform)mapPage;
        Fill(mapPageRect, 0f, 0f, 0f, 0f);
        mapPageRect.localScale = Vector3.one;
        BuildMapPage(mapPage, mapImage, timer);

        // ---- 6. Pestañas de abajo ----
        RectTransform tabBar = NewRect("Pestañas", screen);
        Place(tabBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(0f, 60f));
        BuildTab(tabBar, "TabPedidos", "Pedidos", iconOrders, 0f, 0.5f, out TMP_Text ordersLabel, out Image ordersIcon);
        BuildTab(tabBar, "TabMapa", "Mapa", iconMap, 0.5f, 1f, out TMP_Text mapLabel, out Image mapIcon);

        // La tecla para cambiar de página, entre los dos iconos: una tecla dibujada con la Q y una flecha doble debajo
        RectTransform key = NewRect("TeclaQ", tabBar);
        Place(key, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(24f, 22f));
        NewImage(key, PhoneTheme.TabInactive, 5f);                       // borde de la tecla
        RectTransform keyFill = NewRect("Fondo", key);
        Fill(keyFill, 1.5f, 1.5f, 1.5f, 1.5f);
        NewImage(keyFill, PhoneTheme.Card, 3.5f);                          // cara de la tecla
        TMP_Text keyLetter = NewText(NewRect("Letra", key), "Q", 13f, PhoneTheme.Text, TextAlignmentOptions.Center, true);
        Fill((RectTransform)keyLetter.transform, 0f, 0f, 0f, 0f);
        Image swapIcon = NewIcon(tabBar, "FlechaCambiar", iconSwap, PhoneTheme.TabInactive, 16f);
        Place((RectTransform)swapIcon.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -31f), new Vector2(16f, 16f));

        // ---- 7. Conectar los scripts del Phone ----
        PhoneTabs tabs = phone.GetComponent<PhoneTabs>();
        if (tabs == null) tabs = phone.gameObject.AddComponent<PhoneTabs>();
        SetRefs(tabs, "pages", ordersPage.gameObject, mapPage.gameObject);
        SetRefs(tabs, "tabLabels", ordersLabel, mapLabel);
        SetRefs(tabs, "tabIcons", ordersIcon, mapIcon);
        SetColor(tabs, "activeColor", PhoneTheme.Text);
        SetColor(tabs, "inactiveColor", PhoneTheme.TabInactive);

        var headerUI = header.gameObject.AddComponent<PhoneHeaderUI>();
        SetRef(headerUI, "title", title);
        SetRef(headerUI, "tabs", tabs);
        SetRef(headerUI, "subtitle", subtitle);
        SetRef(headerUI, "nightTime", nightTime);
        SetRef(headerUI, "nightPill", pillImage);
        SetRef(headerUI, "nightIcon", moon);

        ordersPage.gameObject.SetActive(true);
        mapPage.gameObject.SetActive(false);
        return orderCard != null && stats != null;
    }

    // ---------------- Página Pedidos ----------------

    private static PhoneOrderCard BuildOrderCard(RectTransform page, DeliveryTimer timer)
    {
        RectTransform card = NewRect("TarjetaPedido", page);
        TopStretch(card, 0f, 290f, 0f, 0f);
        NewImage(card, PhoneTheme.Card, 20f);

        RectTransform chip = NewRect("Estado", card);
        TopLeft(chip, 18f, 18f, 124f, 32f);
        Image chipImage = NewImage(chip, PhoneTheme.WithAlpha(PhoneTheme.Amber, 0.2f), 16f);
        TMP_Text chipLabel = NewText(NewRect("Texto", chip), "En camino", 16f, PhoneTheme.AmberText, TextAlignmentOptions.Center, true);
        Fill((RectTransform)chipLabel.transform, 0f, 0f, 0f, 0f);

        TMP_Text name = NewText(NewRect("Cliente", card), "Cliente", 26f, PhoneTheme.Text, TextAlignmentOptions.TopLeft, true);
        TopStretch((RectTransform)name.transform, 62f, 36f, 20f, 20f);
        Ellipsis(name);
        TMP_Text detail = NewText(NewRect("Destino", card), "Calle · +100 €", 17f, PhoneTheme.TextMuted, TextAlignmentOptions.TopLeft, false);
        TopStretch((RectTransform)detail.transform, 98f, 26f, 20f, 20f);
        Ellipsis(detail);

        // Cuenta atrás + barra con lo entero que va el pedido
        RectTransform timerGroup = NewRect("Cuenta", card);
        TopStretch(timerGroup, 134f, 140f, 0f, 0f);
        TMP_Text timerLabel = NewText(NewRect("Tiempo", timerGroup), "1:42", 66f, PhoneTheme.Text, TextAlignmentOptions.TopLeft, true);
        TopStretch((RectTransform)timerLabel.transform, 0f, 92f, 18f, 18f);
        RectTransform track = NewRect("BarraEstado", timerGroup);
        TopStretch(track, 104f, 10f, 20f, 20f);
        NewImage(track, PhoneTheme.Track, 5f);
        RectTransform integrityFill = NewRect("Relleno", track);
        Image integrityImage = NewImage(integrityFill, PhoneTheme.Green, 5f);
        PhoneTheme.SetFill(integrityFill, 0.8f);

        // Instrucciones (cuando no hay cuenta atrás)
        TMP_Text hint = NewText(NewRect("Instrucciones", card), "", 18f, PhoneTheme.TextMuted, TextAlignmentOptions.TopLeft, false);
        TopStretch((RectTransform)hint.transform, 140f, 130f, 20f, 20f);
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.gameObject.SetActive(false);

        var orderCard = card.gameObject.AddComponent<PhoneOrderCard>();
        SetRef(orderCard, "statusChip", chipImage);
        SetRef(orderCard, "statusLabel", chipLabel);
        SetRef(orderCard, "titleLabel", name);
        SetRef(orderCard, "detailLabel", detail);
        SetRef(orderCard, "hintLabel", hint);
        SetRef(orderCard, "timerGroup", timerGroup.gameObject);
        SetRef(orderCard, "timerLabel", timerLabel);
        SetRef(orderCard, "timer", timer);
        SetRef(orderCard, "integrityFill", integrityFill);
        SetRef(orderCard, "integrityFillImage", integrityImage);
        return orderCard;
    }

    private static PhoneStatsUI BuildStats(RectTransform page)
    {
        RectTransform row = NewRect("Datos", page);
        TopStretch(row, 304f, 124f, 0f, 0f);

        // Intereses
        RectTransform money = NewRect("Intereses", row);
        Place(money, Vector2.zero, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        money.offsetMin = Vector2.zero;
        money.offsetMax = new Vector2(-6f, 0f);
        NewImage(money, PhoneTheme.Card, 20f);
        TileTitle(money, "Intereses");
        TMP_Text moneyValue = TileValue(money, "0 / 500 €");
        RectTransform moneyTrack = NewRect("Barra", money);
        TopStretch(moneyTrack, 94f, 10f, 16f, 16f);
        NewImage(moneyTrack, PhoneTheme.Track, 5f);
        RectTransform moneyFill = NewRect("Relleno", moneyTrack);
        Image moneyFillImage = NewImage(moneyFill, PhoneTheme.Amber, 5f);
        PhoneTheme.SetFill(moneyFill, 0.5f);

        // Sospecha
        RectTransform suspicion = NewRect("Sospecha", row);
        Place(suspicion, new Vector2(0.5f, 0f), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        suspicion.offsetMin = new Vector2(6f, 0f);
        suspicion.offsetMax = Vector2.zero;
        NewImage(suspicion, PhoneTheme.Card, 20f);
        TileTitle(suspicion, "Sospecha");
        TMP_Text suspicionValue = TileValue(suspicion, "0 / 5");
        RectTransform pipRow = NewRect("Rayitas", suspicion);
        TopStretch(pipRow, 94f, 10f, 16f, 16f);
        var layout = pipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 5f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        RectTransform pip = NewRect("Rayita", pipRow);
        Image pipImage = NewImage(pip, PhoneTheme.Track, 5f);

        var stats = row.gameObject.AddComponent<PhoneStatsUI>();
        SetRef(stats, "interestValue", moneyValue);
        SetRef(stats, "interestFill", moneyFill);
        SetRef(stats, "interestFillImage", moneyFillImage);
        SetRef(stats, "suspicionValue", suspicionValue);
        SetRef(stats, "suspicionPip", pipImage);
        return stats;
    }

    private static void TileTitle(RectTransform tile, string text)
    {
        TMP_Text label = NewText(NewRect("Titulo", tile), text, 16f, PhoneTheme.TextMuted, TextAlignmentOptions.TopLeft, false);
        TopStretch((RectTransform)label.transform, 14f, 22f, 16f, 10f);
    }

    private static TMP_Text TileValue(RectTransform tile, string text)
    {
        TMP_Text value = NewText(NewRect("Valor", tile), text, 28f, PhoneTheme.Text, TextAlignmentOptions.TopLeft, true);
        value.enableAutoSizing = true;
        value.fontSizeMin = 14f;
        value.fontSizeMax = 28f;
        TopStretch((RectTransform)value.transform, 38f, 42f, 16f, 8f);
        return value;
    }

    // ---------------- Página Mapa ----------------

    private static void BuildMapPage(Transform mapPage, RawImage mapImage, DeliveryTimer timer)
    {
        RectTransform frame = NewRect("MarcoMapa", mapPage);
        TopStretch(frame, 0f, 350f, 0f, 0f);
        NewImage(frame, PhoneTheme.Frame, 20f);
        frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        frame.SetAsFirstSibling();

        mapImage.transform.SetParent(frame, false);
        var mapRect = mapImage.rectTransform;
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        Fill(mapRect, 0f, 0f, 0f, 0f);
        mapImage.color = Color.white;
        mapImage.raycastTarget = false;

        // El icono del destino pasa a ser una chincheta roja (el del jugador se queda como estaba)
        Transform targetIcon = FindDeep(mapImage.transform, "IconoDestino");
        if (targetIcon != null && iconPin != null)
        {
            Image pinImage = targetIcon.GetComponent<Image>();
            if (pinImage != null)
            {
                pinImage.sprite = iconPin;
                pinImage.type = Image.Type.Simple;
                pinImage.preserveAspect = true;
                pinImage.color = PhoneTheme.Red;
            }
            ((RectTransform)targetIcon).sizeDelta = new Vector2(30f, 30f);
        }

        RectTransform card = NewRect("TarjetaDestino", mapPage);
        TopStretch(card, 362f, 84f, 0f, 0f);
        NewImage(card, PhoneTheme.Card, 20f);

        TMP_Text place = NewText(NewRect("Lugar", card), "Dragón Negro", 20f, PhoneTheme.Text, TextAlignmentOptions.TopLeft, true);
        TopStretch((RectTransform)place.transform, 14f, 30f, 20f, 92f);
        Ellipsis(place);
        TMP_Text detail = NewText(NewRect("Detalle", card), "", 16f, PhoneTheme.TextMuted, TextAlignmentOptions.TopLeft, false);
        TopStretch((RectTransform)detail.transform, 44f, 24f, 20f, 92f);
        Ellipsis(detail);
        TMP_Text time = NewText(NewRect("Tiempo", card), "", 28f, PhoneTheme.Text, TextAlignmentOptions.MidlineRight, true);
        Place((RectTransform)time.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(80f, 40f));

        PhoneMapUI mapUI = mapPage.GetComponent<PhoneMapUI>();
        if (mapUI == null) { Debug.LogWarning("PhoneUIBuilder: PantallaMapa no tiene PhoneMapUI"); return; }
        SetRef(mapUI, "mapImage", mapImage);
        SetRef(mapUI, "infoLabel", place);
        SetRef(mapUI, "infoSubLabel", detail);
        SetRef(mapUI, "infoTimeLabel", time);
        SetRef(mapUI, "timer", timer);
    }

    // ---------------- Pestañas ----------------

    private static void BuildTab(RectTransform bar, string objectName, string text, Sprite icon, float xMin, float xMax,
                                 out TMP_Text label, out Image iconImage)
    {
        RectTransform tab = NewRect(objectName, bar);
        Place(tab, new Vector2(xMin, 0f), new Vector2(xMax, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        tab.offsetMin = Vector2.zero;
        tab.offsetMax = Vector2.zero;

        iconImage = NewIcon(tab, "Icono", icon, PhoneTheme.TabInactive, 28f);
        Place((RectTransform)iconImage.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(28f, 28f));

        label = NewText(NewRect("Texto", tab), text, 15f, PhoneTheme.TabInactive, TextAlignmentOptions.Top, false);
        TopStretch((RectTransform)label.transform, 34f, 22f, 0f, 0f);
    }

    // ---------------- Utilidades ----------------

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = uiLayer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Image con esquinas redondas (radius en unidades del Canvas). radius 0 = rectángulo normal.
    private static Image NewImage(RectTransform rect, Color color, float radius)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        if (radius > 0f) Round(image, color, radius);
        else image.color = color;
        return image;
    }

    private static void Round(Image image, Color color, float radius)
    {
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        image.pixelsPerUnitMultiplier = SpriteCorner / radius;
        image.color = color;
    }

    private static Image NewIcon(Transform parent, string name, Sprite sprite, Color color, float size)
    {
        RectTransform rect = NewRect(name, parent);
        rect.sizeDelta = new Vector2(size, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text NewText(RectTransform rect, string text, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // Ocupa todo el padre menos los márgenes
    private static void Fill(RectTransform rect, float left, float top, float right, float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // Franja de alto fijo pegada arriba, a "top" del borde de arriba del padre
    private static void TopStretch(RectTransform rect, float top, float height, float left, float right)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void TopLeft(RectTransform rect, float x, float y, float width, float height) =>
        Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child != parent && child.name == name) return child;
        return null;
    }

    private static void DestroyChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static void RemoveLayoutComponents(GameObject go)
    {
        foreach (var c in go.GetComponents<LayoutGroup>()) Kill(c);
        foreach (var c in go.GetComponents<ContentSizeFitter>()) Kill(c);
        foreach (var c in go.GetComponents<AspectRatioFitter>()) Kill(c);
        foreach (var c in go.GetComponents<LayoutElement>()) Kill(c);
    }

    private static void Kill(Object target)
    {
        if (target != null) Object.DestroyImmediate(target);
    }

    // Textos que pueden ser largos: si no caben, acaban en "..."
    private static void Ellipsis(TMP_Text label) => label.overflowMode = TextOverflowModes.Ellipsis;

    private static void SetRef(Component target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) { Debug.LogError($"PhoneUIBuilder: {target.GetType().Name} no tiene el campo {field}"); return; }
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRefs(Component target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) { Debug.LogError($"PhoneUIBuilder: {target.GetType().Name} no tiene el campo {field}"); return; }
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetColor(Component target, string field, Color value)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) { Debug.LogError($"PhoneUIBuilder: {target.GetType().Name} no tiene el campo {field}"); return; }
        property.colorValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
