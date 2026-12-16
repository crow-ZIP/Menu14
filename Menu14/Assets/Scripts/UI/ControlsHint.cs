using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base de los avisos de controles que salen en pantalla (MoveControlsHint, PhoneControlsHint):
/// teclas dibujadas con el mismo estilo que la tecla Q del móvil, textos con contorno y sin fondo.
/// Se ven durante "duration" segundos desde que aparecen y luego se desvanecen.
/// Solo se ve uno a la vez: si sale otro mientras hay uno en pantalla, espera a que termine.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public abstract class ControlsHint : MonoBehaviour
{
    [Tooltip("Segundos que se ve desde que aparece (con el juego en pausa no corre)")]
    [SerializeField] protected float duration = 7f;
    [Tooltip("Segundos que tarda en aparecer y en desaparecer")]
    [SerializeField] protected float fadeTime = 0.4f;

    [Header("Teclas")]
    [Tooltip("Sprite redondeado de 9-slice (Movil_Redondeado)")]
    [SerializeField] protected Sprite keySprite;
    [SerializeField] protected TMP_FontAsset font;
    [SerializeField] protected float keySize = 56f;
    [SerializeField] protected float spacing = 8f;
    [SerializeField] protected float fontSize = 28f;
    [Tooltip("Grosor del borde de cada tecla")]
    [SerializeField] protected float border = 3f;
    [SerializeField] protected float cornerRadius = 12f;
    [SerializeField] protected Color borderColor = PhoneTheme.TabInactive;
    [SerializeField] protected Color faceColor = PhoneTheme.Card;
    [SerializeField] protected Color letterColor = PhoneTheme.Text;

    [Header("Texto")]
    [SerializeField] protected float labelSize = 26f;
    [SerializeField] protected Color labelColor = PhoneTheme.Card;
    [Tooltip("Contorno oscuro para que el texto se lea encima de la ciudad (0 = sin contorno)")]
    [SerializeField, Range(0f, 0.5f)] protected float labelOutline = 0.25f;
    [SerializeField] protected Color labelOutlineColor = PhoneTheme.Text;

    [Header("Fondo")]
    [Tooltip("Caja oscura detrás de las teclas, como la de los avisos y el tutorial (alfa 0 = sin caja)")]
    [SerializeField] protected Color panelColor = new Color(0.07f, 0.09f, 0.15f, 0.85f);
    [SerializeField] protected Vector2 panelPadding = new Vector2(24f, 20f);
    [SerializeField] protected float panelRadius = 20f;

    private const float SpriteCorner = 32f;   // el borde de 9-slice de Movil_Redondeado.png
    private static ControlsHint visible;      // el que está en pantalla ahora

    private CanvasGroup group;
    private Coroutine routine;

    protected virtual void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        Rebuild();
        InputHint.DeviceChanged += HandleDeviceChanged;
    }

    private bool builtForGamepad;

    private void Rebuild()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        builtForGamepad = InputHint.UsingGamepad;
        Build();
        BuildPanel();
    }

    private void HandleDeviceChanged()
    {
        if (group != null && group.alpha > 0f) Rebuild();
    }

    private void BuildPanel()
    {
        if (panelColor.a <= 0f) return;
        RectTransform panel = NewRect("Caja", transform);
        panel.SetAsFirstSibling();
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.offsetMin = -panelPadding;
        panel.offsetMax = panelPadding;
        Rounded(panel.gameObject.AddComponent<Image>(), panelColor, panelRadius);
    }

    protected virtual void OnDestroy()
    {
        InputHint.DeviceChanged -= HandleDeviceChanged;
        if (visible == this) visible = null;
    }

    /// <summary>Crea las teclas y los textos (se llama una vez al empezar).</summary>
    protected abstract void Build();

    /// <summary>Enseña el aviso durante "duration" segundos.</summary>
    public void Show()
    {
        if (builtForGamepad != InputHint.UsingGamepad) Rebuild();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine());
    }

    public void HideNow()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        group.alpha = 0f;
        if (visible == this) visible = null;
    }

    private IEnumerator ShowRoutine()
    {
        // Si hay otro aviso en pantalla, espera su turno
        while (visible != null && visible != this) yield return null;
        visible = this;

        yield return Fade(1f);
        for (float t = 0f; t < duration; t += Time.deltaTime) yield return null;
        yield return Fade(0f);
        routine = null;
        if (visible == this) visible = null;
    }

    private IEnumerator Fade(float target)
    {
        float speed = fadeTime > 0f ? 1f / fadeTime : 1000f;
        while (!Mathf.Approximately(group.alpha, target))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.deltaTime);
            yield return null;
        }
    }

    // ---------------- Filas: teclas a la izquierda y su texto a la derecha ----------------

    protected struct Row
    {
        public string text;
        public string[] keys;
        public Row(string text, params string[] keys) { this.text = text; this.keys = keys; }
    }

    /// <summary>
    /// Monta filas de "teclas + texto", una debajo de otra. Las teclas de cada fila van centradas
    /// en una columna del ancho de la fila más ancha, y los textos alineados a la derecha de esa columna.
    /// </summary>
    protected void BuildRows(float labelGap, params Row[] rows)
    {
        var widths = new float[rows.Length][];
        float column = 0f, labelsWidth = 0f;
        for (int r = 0; r < rows.Length; r++)
        {
            widths[r] = new float[rows[r].keys.Length];
            float rowWidth = 0f;
            for (int k = 0; k < rows[r].keys.Length; k++)
            {
                widths[r][k] = KeyWidth(rows[r].keys[k]);
                rowWidth += widths[r][k] + (k > 0 ? spacing : 0f);
            }
            column = Mathf.Max(column, rowWidth);
            labelsWidth = Mathf.Max(labelsWidth, LabelWidth(rows[r].text));
        }

        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(column + labelGap + labelsWidth, rows.Length * keySize + (rows.Length - 1) * spacing);

        for (int r = 0; r < rows.Length; r++)
        {
            float y = -r * (keySize + spacing);
            float rowWidth = 0f;
            foreach (float w in widths[r]) rowWidth += w;
            rowWidth += spacing * (widths[r].Length - 1);

            float x = (column - rowWidth) * 0.5f;
            for (int k = 0; k < rows[r].keys.Length; k++)
            {
                MakeKey(rows[r].keys[k], new Vector2(x, y), widths[r][k]);
                x += widths[r][k] + spacing;
            }

            TMP_Text label = MakeLabel(rows[r].text, TextAlignmentOptions.MidlineLeft);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0f, 1f);
            labelRect.offsetMin = new Vector2(column + labelGap, y - keySize);
            labelRect.offsetMax = new Vector2(0f, y);
        }
    }

    // ---------------- Piezas ----------------

    /// <summary>Ancho que tendrá una tecla con ese texto (las de varias letras, como Tab, son más anchas).</summary>
    protected float KeyWidth(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length == 1 || IsGlyph(text)) return keySize;
        TMP_Text probe = NewLabel("Medida", transform, text, fontSize, FontStyles.Bold, letterColor, 0f);
        float width = probe.GetPreferredValues(text).x + keySize * 0.6f;
        Destroy(probe.gameObject);
        return Mathf.Max(keySize, width);
    }

    /// <summary>Crea una tecla con su esquina superior izquierda en "topLeft" (relativa a la esquina superior izquierda de este objeto).</summary>
    protected RectTransform MakeKey(string text, Vector2 topLeft, float width)
    {
        RectTransform key = NewRect("Tecla", transform);
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(0f, 1f);
        key.anchoredPosition = topLeft;
        key.sizeDelta = new Vector2(width, keySize);

        if (IsGlyph(text))
        {
            TMP_Text glyph = NewLabel("Simbolo", key, text, keySize * 0.95f, FontStyles.Normal, Color.white, 0f);
            Fill((RectTransform)glyph.transform, 0f);
            glyph.alignment = TextAlignmentOptions.Center;
            return key;
        }

        Rounded(key.gameObject.AddComponent<Image>(), borderColor, cornerRadius);

        RectTransform face = NewRect("Fondo", key);
        Fill(face, border);
        Rounded(face.gameObject.AddComponent<Image>(), faceColor, cornerRadius - border);

        TMP_Text letter = NewLabel("Letra", key, text, fontSize, FontStyles.Bold, letterColor, 0f);
        Fill((RectTransform)letter.transform, 0f);
        letter.alignment = TextAlignmentOptions.Center;
        return key;
    }

    /// <summary>Texto con el estilo de los avisos (claro, en negrita y con contorno).</summary>
    protected TMP_Text MakeLabel(string text, TextAlignmentOptions alignment)
    {
        TMP_Text label = NewLabel("Texto", transform, text, labelSize, FontStyles.Bold, labelColor, labelOutline);
        label.alignment = alignment;
        return label;
    }

    /// <summary>Ancho que ocupa un texto con el estilo de los avisos.</summary>
    protected float LabelWidth(string text)
    {
        TMP_Text probe = NewLabel("Medida", transform, text, labelSize, FontStyles.Bold, labelColor, 0f);
        float width = probe.GetPreferredValues(text).x;
        Destroy(probe.gameObject);
        return width;
    }

    private TMP_Text NewLabel(string name, Transform parent, string text, float size, FontStyles style, Color color, float outline)
    {
        var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        if (outline > 0f)
        {
            label.outlineWidth = outline;
            label.outlineColor = labelOutlineColor;
        }
        return label;
    }

    private void Rounded(Image image, Color color, float radius)
    {
        image.sprite = keySprite;
        image.type = keySprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = SpriteCorner / Mathf.Max(1f, radius);
        image.color = color;
        image.raycastTarget = false;
    }

    protected static bool IsGlyph(string text) => text != null && text.StartsWith("<sprite");

    protected static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    protected static void Fill(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
