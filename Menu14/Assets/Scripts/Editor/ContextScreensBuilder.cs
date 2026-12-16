using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Monta en la escena Persistent (ábrela antes): menú Tools > Interfaz > Montar tutorial y controles.
///  - El tutorial del principio de la partida (objeto Tutorial dentro de CanvasGlobal, con TutorialUI).
///  - El botón Controles en la ventana de pausa y la ventana VentanaControles.
/// Copia los botones de la pausa para que todo tenga el mismo aspecto.
/// Se puede volver a lanzar: lo que crea lo rehace desde cero. Después, guarda la escena.
/// Las medidas están en unidades del Canvas (1920x1080).
/// </summary>
public static class ContextScreensBuilder
{
    private const string SpriteFolder = "Assets/Sprites/UI/";
    private const string FontPath = "Assets/Fonts/Nunito-SemiBold SDF.asset";

    // Los mismos colores que la ventana de pausa
    private static readonly Color Dim = new Color(0.02f, 0.03f, 0.06f, 0.7f);
    private static readonly Color LightDim = new Color(0.02f, 0.03f, 0.06f, 0.35f);
    private static readonly Color WindowColor = new Color(0.1f, 0.13f, 0.2f, 0.97f);
    private static readonly Color Amber = new Color(1f, 0.784f, 0.341f, 1f);
    private static readonly Color Muted = new Color(0.68f, 0.73f, 0.82f, 1f);
    private static readonly Color KeyColor = new Color(0.2f, 0.25f, 0.35f, 1f);
    private static readonly Color DotOff = new Color(1f, 1f, 1f, 0.25f);
    private const string AmberHex = "#FFC857";

    // Filas de la ventana de controles: acción, teclado, mando
    private static readonly string[,] ControlRows =
    {
        { "Moverse / conducir", "W A S D", "Stick izq." },
        { "Mirar", "Ratón", "Stick der." },
        { "Interactuar", "E", "Y" },
        { "Abrir el móvil", "Tab", "Select" },
        { "Pestañas del móvil", "Q", "Cruceta" },
        { "Pausa", "Esc", "Start" },
    };

    private static Sprite panelSprite, buttonSprite, iconNext, iconBack, iconPlay, iconControls, iconMoon, iconPackage,
                          iconPolice, iconScooter, iconBrokenPackage;
    private static TMP_FontAsset font;
    private static int uiLayer;

    [MenuItem("Tools/Interfaz/Montar tutorial y controles")]
    private static void Build()
    {
        panelSprite = LoadSprite("Panel.png");
        buttonSprite = LoadSprite("Boton.png");
        iconNext = LoadSprite("Icono_Siguiente.png");
        iconBack = LoadSprite("Icono_Volver.png");
        iconPlay = LoadSprite("Icono_Jugar.png");
        iconControls = LoadSprite("Icono_Controles.png");
        iconMoon = LoadSprite("Resumen/Luna.png");
        iconPackage = LoadSprite("Pedido/Paquete_100.png");
        iconPolice = LoadSprite("Resumen/Insignia_Policia.png");
        iconScooter = LoadSprite("Logo_Patinete.png");
        iconBrokenPackage = LoadSprite("Pedido/Paquete_50.png");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = TMP_Settings.defaultFontAsset;

        PauseMenu pause = Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (pause == null)
        {
            Debug.LogError("ContextScreensBuilder: no encuentro el PauseMenu. Abre la escena Persistent y vuelve a probar.");
            return;
        }

        Transform canvas = pause.transform;
        uiLayer = canvas.gameObject.layer;
        Transform pausePanel = FindDeep(canvas, "PanelPausa");
        Transform window = pausePanel != null ? FindDeep(pausePanel, "Ventana") : null;
        Transform resume = window != null ? FindDeep(window, "BotonContinuar") : null;
        Transform quit = window != null ? FindDeep(window, "BotonSalir") : null;
        if (window == null || resume == null || quit == null)
        {
            Debug.LogError("ContextScreensBuilder: no encuentro PanelPausa/Ventana con BotonContinuar y BotonSalir");
            return;
        }

        BuildPauseControls(pause, pausePanel, window, resume, quit);
        BuildTutorial(canvas, resume);

        EditorSceneManager.MarkSceneDirty(pause.gameObject.scene);
        Debug.Log("ContextScreensBuilder: tutorial y controles montados. Guarda la escena Persistent.");
    }

    // ------------------------------------------------------------------------------------------
    // Pausa: botón Controles + ventana de controles
    // ------------------------------------------------------------------------------------------
    private static void BuildPauseControls(PauseMenu pause, Transform pausePanel, Transform window,
                                           Transform resume, Transform quit)
    {
        DestroyChild(window, "BotonControles");
        DestroyChild(pausePanel, "VentanaControles");

        // Ventana un poco más alta para que quepa el tercer botón
        ((RectTransform)window).sizeDelta = new Vector2(760f, 610f);
        SetY(window, "Titulo", 210f);
        SetY(window, "Aviso", 115f);
        SetY(window, "BotonContinuar", 5f);
        SetY(window, "BotonSalir", -195f);

        Button controlsButton = CopyButton(quit, window, "BotonControles", "Controles", iconControls);
        ((RectTransform)controlsButton.transform).anchoredPosition = new Vector2(0f, -95f);
        controlsButton.transform.SetSiblingIndex(resume.GetSiblingIndex() + 1);

        // Cada ventana elige su propio botón al abrirse: DefaultSelection pasa del panel a la ventana
        DefaultSelection oldSelection = pausePanel.GetComponent<DefaultSelection>();
        if (oldSelection != null) Object.DestroyImmediate(oldSelection);
        SetDefaultSelection(window.gameObject, resume.GetComponent<Button>());

        // ---- Ventana de controles ----
        RectTransform controls = NewRect("VentanaControles", pausePanel);
        Place(controls, new Vector2(0f, 0f), new Vector2(860f, 700f));
        NewPanelImage(controls, WindowColor, panelSprite);

        TMP_Text title = NewText(NewRect("Titulo", controls), "Controles", 64f, Amber, TextAlignmentOptions.Center, true);
        Place((RectTransform)title.transform, new Vector2(0f, 275f), new Vector2(700f, 90f));

        TMP_Text keyboardHeader = NewText(NewRect("CabeceraTeclado", controls), "Teclado", 24f, Muted, TextAlignmentOptions.Center, true);
        Place((RectTransform)keyboardHeader.transform, new Vector2(90f, 205f), new Vector2(200f, 36f));
        TMP_Text padHeader = NewText(NewRect("CabeceraMando", controls), "Mando", 24f, Muted, TextAlignmentOptions.Center, true);
        Place((RectTransform)padHeader.transform, new Vector2(290f, 205f), new Vector2(180f, 36f));

        RectTransform list = NewRect("Lista", controls);
        Place(list, Vector2.zero, new Vector2(860f, 700f));
        for (int i = 0; i < ControlRows.GetLength(0); i++)
            BuildControlRow(list, i, ControlRows[i, 0], ControlRows[i, 1], ControlRows[i, 2], 150f - i * 62f);

        Button back = CopyButton(resume, controls, "BotonVolver", "Volver", iconBack);
        ((RectTransform)back.transform).anchoredPosition = new Vector2(0f, -265f);
        SetDefaultSelection(controls.gameObject, back);

        controls.gameObject.SetActive(false);

        SetRef(pause, "mainWindow", window.gameObject);
        SetRef(pause, "controlsWindow", controls.gameObject);
        SetRef(pause, "controlsButton", controlsButton);
        SetRef(pause, "controlsBackButton", back);
    }

    private static void BuildControlRow(RectTransform list, int index, string action, string key, string pad, float y)
    {
        RectTransform row = NewRect($"Fila{index + 1}", list);
        Place(row, new Vector2(0f, y), new Vector2(760f, 56f));

        TMP_Text label = NewText(NewRect("Accion", row), action, 28f, Color.white, TextAlignmentOptions.MidlineLeft, false);
        Place((RectTransform)label.transform, new Vector2(-185f, 0f), new Vector2(370f, 56f));

        BuildKeyChip(row, "Tecla", key, new Vector2(90f, 0f), 200f);
        BuildKeyChip(row, "BotonMando", pad, new Vector2(290f, 0f), 180f);
    }

    private static void BuildKeyChip(RectTransform row, string name, string text, Vector2 position, float width)
    {
        RectTransform chip = NewRect(name, row);
        Place(chip, position, new Vector2(width, 48f));
        NewPanelImage(chip, KeyColor, buttonSprite).raycastTarget = false;

        TMP_Text label = NewText(NewRect("Texto", chip), text, 24f, Color.white, TextAlignmentOptions.Center, true);
        Fill((RectTransform)label.transform);
    }

    // ------------------------------------------------------------------------------------------
    // Tutorial
    // ------------------------------------------------------------------------------------------
    private static void BuildTutorial(Transform canvas, Transform buttonTemplate)
    {
        DestroyChild(canvas, "Tutorial");

        RectTransform root = NewRect("Tutorial", canvas);
        Fill(root);
        root.SetAsLastSibling();

        // Fondo suave: se sigue viendo la ciudad detrás, pero no se puede hacer clic en nada más
        RectTransform panel = NewRect("PanelTutorial", root);
        Fill(panel);
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = LightDim;

        RectTransform window = NewRect("VentanaTutorial", panel);
        Place(window, Vector2.zero, new Vector2(900f, 600f));
        NewPanelImage(window, WindowColor, panelSprite);

        Image icon = NewRect("Icono", window).gameObject.AddComponent<Image>();
        Place((RectTransform)icon.transform, new Vector2(0f, 190f), new Vector2(110f, 110f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        TMP_Text symbol = NewText(NewRect("Simbolo", window), "€", 110f, Amber, TextAlignmentOptions.Center, true);
        Place((RectTransform)symbol.transform, new Vector2(0f, 190f), new Vector2(160f, 130f));

        TMP_Text title = NewText(NewRect("Titulo", window), "Título", 56f, Amber, TextAlignmentOptions.Center, true);
        Place((RectTransform)title.transform, new Vector2(0f, 92f), new Vector2(800f, 76f));

        TMP_Text body = NewText(NewRect("Texto", window), "Texto", 30f, Color.white, TextAlignmentOptions.Center, false);
        Place((RectTransform)body.transform, new Vector2(0f, -38f), new Vector2(780f, 180f));
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = 4f;

        RectTransform dotsRow = NewRect("Puntos", window);
        Place(dotsRow, new Vector2(0f, -148f), new Vector2(200f, 20f));
        var dots = new Image[3];
        for (int i = 0; i < dots.Length; i++)
        {
            RectTransform dot = NewRect($"Punto{i + 1}", dotsRow);
            Place(dot, new Vector2((i - 1) * 34f, 0f), new Vector2(18f, 18f));
            dots[i] = NewPanelImage(dot, i == 0 ? Amber : DotOff, panelSprite);
            dots[i].raycastTarget = false;
        }

        // Botón solo con icono: flecha (o "jugar" en la última pantalla), sin texto
        Button next = CopyButton(buttonTemplate, window, "BotonSiguiente", "", iconNext);
        var nextRect = (RectTransform)next.transform;
        nextRect.sizeDelta = new Vector2(160f, 72f);
        nextRect.anchoredPosition = new Vector2(0f, -228f);
        Transform nextIcon = next.transform.Find("Icono");
        Transform nextText = next.transform.Find("Texto");
        if (nextText != null) Object.DestroyImmediate(nextText.gameObject);
        if (nextIcon != null)
        {
            var iconRect = (RectTransform)nextIcon;
            iconRect.anchoredPosition = new Vector2(0f, 3f);
            iconRect.sizeDelta = new Vector2(44f, 44f);
        }

        SetDefaultSelection(panel.gameObject, next);
        panel.gameObject.SetActive(false);

        // ---- Componente y textos ----
        TutorialUI tutorial = root.gameObject.AddComponent<TutorialUI>();
        SetRef(tutorial, "panel", panel.gameObject);
        SetRef(tutorial, "window", window);
        SetRef(tutorial, "titleLabel", title);
        SetRef(tutorial, "bodyLabel", body);
        SetRef(tutorial, "iconImage", icon);
        SetRef(tutorial, "symbolLabel", symbol);
        SetRef(tutorial, "nextButton", next);
        SetRef(tutorial, "nextIcon", nextIcon != null ? nextIcon.GetComponent<Image>() : null);
        SetRef(tutorial, "nextSprite", iconNext);
        SetRef(tutorial, "lastSprite", iconPlay);

        var so = new SerializedObject(tutorial);
        SerializedProperty dotsProp = so.FindProperty("dots");
        dotsProp.arraySize = dots.Length;
        for (int i = 0; i < dots.Length; i++) dotsProp.GetArrayElementAtIndex(i).objectReferenceValue = dots[i];
        so.FindProperty("dotOn").colorValue = Amber;
        so.FindProperty("dotOff").colorValue = DotOff;

        SerializedProperty sequences = so.FindProperty("sequences");
        sequences.arraySize = 4;

        // Al empezar la primera noche
        SerializedProperty intro = Sequence(sequences.GetArrayElementAtIndex(0), TutorialTopic.Intro, 0f, 3);
        SetPage(intro.GetArrayElementAtIndex(0), "Los pedidos", iconPackage, "",
            "Acepta pedidos en el PC del restaurante, recógelos del estante y entrégalos a tiempo.\n" +
            $"Cada entrega <color={AmberHex}>te paga</color>. Reparte todo lo que puedas... que la cuota de autónomo no se paga sola.");
        SetPage(intro.GetArrayElementAtIndex(1), "Los intereses", iconMoon, "",
            $"Cada noche tienes que ganar al menos los intereses de la deuda: <color={AmberHex}>{{intereses}} €</color> esta noche.\n" +
            "Si no llegas, el Paisa te cruje. Y el Paisa no entiende de excusas.");
        SetPage(intro.GetArrayElementAtIndex(2), "La deuda", null, "€",
            $"Lo que te sobra cada noche va a la deuda con el Paisa: <color={AmberHex}>{{deuda}} €</color> en total.\n" +
            "Págala entera antes de la última noche y serás libre.");

        // La primera vez que te pilla la policía
        SerializedProperty police = Sequence(sequences.GetArrayElementAtIndex(1), TutorialTopic.Police, 1f, 2);
        SetPage(police.GetArrayElementAtIndex(0), "¡Te han pillado!", iconPolice, "",
            "Si llevas un pedido y un policía te ve durante unos segundos, te pilla.\n" +
            $"Te quita el pedido y te sube la <color={AmberHex}>sospecha</color>.");
        SetPage(police.GetArrayElementAtIndex(1), "La sospecha", null, "!",
            "Si la sospecha llega al máximo, la policía te cierra el local y pierdes.\n" +
            "Alguien tiene que cumplir los objetivos del mes.");

        // La primera vez que te caes del patinete
        SerializedProperty crash = Sequence(sequences.GetArrayElementAtIndex(2), TutorialTopic.Crash, 1.5f, 2);
        SetPage(crash.GetArrayElementAtIndex(0), "¡Al suelo!", iconScooter, "",
            $"Te caes si chocas con un <color={AmberHex}>bordillo</color> de frente, pasas rápido por un <color={AmberHex}>bache</color> " +
            $"o te estampas contra un <color={AmberHex}>objeto o un coche</color>.\n" +
            "El patinete no tiene seguro. Tú tampoco.");
        SetPage(crash.GetArrayElementAtIndex(1), "El pedido", iconBrokenPackage, "",
            $"Si llevas un pedido, cada caída lo estropea y <color={AmberHex}>te pagan menos</color> por él.\n" +
            "Si se rompe del todo, lo pierdes.");

        // La primera noche con coches patrulla (sale después de la cinemática de esa noche)
        SerializedProperty patrol = Sequence(sequences.GetArrayElementAtIndex(3), TutorialTopic.PatrolCars, 0.5f, 2);
        SetPage(patrol.GetArrayElementAtIndex(0), "Coches patrulla", iconPolice, "",
            $"Desde esta noche, la policía también patrulla el barrio <color={AmberHex}>en coche</color>. Circulan con el tráfico, con las luces azules encendidas.\n" +
            "Nunca sabes por qué calle van a aparecer.");
        SetPage(patrol.GetArrayElementAtIndex(1), "Que no te huelan", null, "!",
            $"Si pasas cerca de un coche patrulla con un pedido encima, <color={AmberHex}>lo detectan</color>: pierdes el encargo y te sube la <color={AmberHex}>sospecha</color>.\n" +
            "Dales espacio: lo ven todo a su alrededor, también por el retrovisor.");

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty Sequence(SerializedProperty sequence, TutorialTopic topic, float delay, int pageCount)
    {
        sequence.FindPropertyRelative("topic").enumValueIndex = (int)topic;
        sequence.FindPropertyRelative("delay").floatValue = delay;
        SerializedProperty pages = sequence.FindPropertyRelative("pages");
        pages.arraySize = pageCount;
        return pages;
    }

    private static void SetPage(SerializedProperty page, string title, Sprite icon, string symbol, string body)
    {
        page.FindPropertyRelative("title").stringValue = title;
        page.FindPropertyRelative("body").stringValue = body;
        page.FindPropertyRelative("icon").objectReferenceValue = icon;
        page.FindPropertyRelative("symbol").stringValue = symbol;
    }

    // ------------------------------------------------------------------------------------------
    // Utilidades
    // ------------------------------------------------------------------------------------------
    private static Sprite LoadSprite(string file)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + file);
        if (sprite == null) Debug.LogWarning($"ContextScreensBuilder: no encuentro el sprite {SpriteFolder}{file}");
        return sprite;
    }

    // Copia un botón de la pausa (mismo sprite, color, tamaño y MenuButton) y le cambia texto e icono
    private static Button CopyButton(Transform template, Transform parent, string name, string text, Sprite icon)
    {
        GameObject copy = Object.Instantiate(template.gameObject, parent, false);
        copy.name = name;
        copy.SetActive(true);
        copy.transform.localScale = Vector3.one;

        Transform label = copy.transform.Find("Texto");
        if (label != null) label.GetComponent<TMP_Text>().text = text;

        Transform iconTransform = copy.transform.Find("Icono");
        if (iconTransform != null && icon != null) iconTransform.GetComponent<Image>().sprite = icon;

        return copy.GetComponent<Button>();
    }

    private static void SetDefaultSelection(GameObject target, Selectable first)
    {
        DefaultSelection selection = target.GetComponent<DefaultSelection>();
        if (selection == null) selection = target.AddComponent<DefaultSelection>();
        SetRef(selection, "firstSelected", first);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = uiLayer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image NewPanelImage(RectTransform rect, Color color, Sprite sprite)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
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

    // Centrado en el padre, en la posición y con el tamaño dados
    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void SetY(Transform parent, string child, float y)
    {
        Transform t = parent.Find(child);
        if (t == null) return;
        var rect = (RectTransform)t;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static void DestroyChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static void SetRef(Component target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) { Debug.LogError($"ContextScreensBuilder: {target.GetType().Name} no tiene el campo {field}"); return; }
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
