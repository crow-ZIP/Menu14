using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Efecto de los botones de menú: el botón seleccionado crece un poco.
/// Pasar el ratón por encima también lo selecciona, para que ratón y teclado (Enter) vayan a la par.
/// Usa tiempo sin escalar, así también funciona en el menú de pausa.
/// </summary>
public class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private float selectedScale = 1.08f;
    [SerializeField] private float speed = 12f;

    [Header("Contorno con mando")]
    [Tooltip("Contorno que late alrededor del botón con el foco, solo si se está jugando con mando")]
    [SerializeField] private Color outlineColor = new Color(1f, 0.784f, 0.341f, 1f);
    [SerializeField] private float outlinePadding = 7f;
    [SerializeField] private float pulseSpeed = 5f;

    // Lo activa DefaultSelection cuando una pantalla selecciona sola su botón principal: ahí no debe sonar
    public static bool SilentSelect;

    private bool selected;
    private Image outline;
    private static Sprite outlineSprite;

    private void Awake()
    {
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(() => AudioManager.Play(Sfx.Click));
    }

    private void OnDisable()
    {
        selected = false;
        transform.localScale = Vector3.one;
        if (outline != null) outline.enabled = false;
    }

    private void Update()
    {
        float target = selected ? selectedScale : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
        UpdateOutline();
    }

    private void UpdateOutline()
    {
        bool show = selected && InputHint.UsingGamepad;
        if (show && outline == null) outline = CreateOutline();
        if (outline == null) return;

        outline.enabled = show;
        if (!show) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        Color c = outlineColor;
        c.a *= Mathf.Lerp(0.45f, 1f, pulse);
        outline.color = c;
        float grow = Mathf.Lerp(0f, 3f, pulse);
        outline.rectTransform.offsetMin = -Vector2.one * (outlinePadding + grow);
        outline.rectTransform.offsetMax = Vector2.one * (outlinePadding + grow);
    }

    private Image CreateOutline()
    {
        var go = new GameObject("ContornoFoco", typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        if (GetComponent<LayoutGroup>() != null) go.AddComponent<LayoutElement>().ignoreLayout = true;
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        Image image = go.AddComponent<Image>();
        image.sprite = OutlineSprite();
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return image;
    }

    // Un aro redondeado blanco de 9-slice, dibujado una sola vez
    private static Sprite OutlineSprite()
    {
        if (outlineSprite != null) return outlineSprite;
        const int size = 64;
        const float radius = 22f, thickness = 4.5f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f) - Mathf.Clamp01(radius - thickness - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        outlineSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                      SpriteMeshType.FullRect, new Vector4(26f, 26f, 26f, 26f));
        return outlineSprite;
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        if (!SilentSelect) AudioManager.Play(Sfx.Select);
    }
    public void OnDeselect(BaseEventData eventData) => selected = false;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
