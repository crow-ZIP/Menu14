using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Cada explicación del tutorial y cuándo sale.</summary>
public enum TutorialTopic
{
    Intro,    // al empezar la primera noche
    Police,   // la primera vez que te pilla la policía
    Crash,    // la primera vez que te caes del patinete
    PatrolCars, // la primera noche con coches patrulla
    OnFoot,
}

public enum TutorialShape
{
    Plain,
    Coin,
    Alert,
    Badge,
}

/// <summary>
/// Pantallas de contexto que explican cómo se juega. Cada tema (TutorialTopic) tiene sus pantallas,
/// que salen una detrás de otra: el botón pasa a la siguiente y en la última cierra el tutorial.
/// Cada tema sale una sola vez por partida. Mientras está abierto el juego está en pausa.
/// Vive en la escena Persistent, en CanvasGlobal. Lo monta Tools > Interfaz > Montar tutorial y controles.
///
/// En los textos se pueden usar: {deuda} = deuda total, {noches} = número de noches,
/// {intereses} = intereses de la noche actual, {sospecha} = sospecha máxima.
/// </summary>
public class TutorialUI : MonoBehaviour
{
    [System.Serializable]
    public class Page
    {
        public string title;
        [TextArea(2, 5)] public string body;
        [Tooltip("Icono de la página. Si no hay, se enseña el símbolo")]
        public Sprite icon;
        [Tooltip("Texto grande que hace de icono cuando no hay sprite (por ejemplo €)")]
        public string symbol;
        [Tooltip("Imagen del juego que sale encima del título. Si hay, sustituye al icono")]
        public Sprite picture;
        [Tooltip("Parte de la interfaz que se resalta, por nombre: Phone/Sospecha, IconoEncargo... Si se ve, la ventana se pone a su lado")]
        public string focus;
        [Tooltip("Forma que asoma por arriba de la ventana para dar énfasis: moneda (dinero), alerta (peligro) o escudo (policía)")]
        public TutorialShape shape;
    }

    [System.Serializable]
    public class Sequence
    {
        public TutorialTopic topic;
        [Tooltip("Segundos de juego que espera tras el suceso antes de salir (para que se vea qué ha pasado)")]
        public float delay;
        public Page[] pages;
    }

    [Tooltip("Panel con la interfaz del tutorial (hijo de este objeto)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform window;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text bodyLabel;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text symbolLabel;
    [Tooltip("Puntos que indican en qué pantalla estás")]
    [SerializeField] private Image[] dots;
    [SerializeField] private Color dotOn = new Color(1f, 0.784f, 0.341f, 1f);
    [SerializeField] private Color dotOff = new Color(1f, 1f, 1f, 0.25f);

    [Header("Botón")]
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Image nextIcon;
    [SerializeField] private string nextText = "Siguiente";
    [SerializeField] private string lastText = "¡A repartir!";
    [SerializeField] private Sprite nextSprite;
    [SerializeField] private Sprite lastSprite;

    [Header("Fondo y resaltado")]
    [Tooltip("Ocupa toda la pantalla: la captura del juego, difuminada")]
    [SerializeField] private RawImage backdrop;
    [SerializeField] private int blurSteps = 4;
    [Tooltip("La parte de la interfaz resaltada, sin difuminar")]
    [SerializeField] private RectTransform spotlight;
    [SerializeField] private RawImage spotlightImage;
    [SerializeField] private Image spotlightFrame;
    [SerializeField] private float spotlightPadding = 12f;
    [Tooltip("Lo resaltado se ve un poco más grande que en el juego")]
    [SerializeField] private float spotlightScale = 1.25f;
    [Tooltip("Pico de la ventana que apunta a lo resaltado")]
    [SerializeField] private RectTransform pointer;
    [SerializeField] private float focusGap = 56f;
    [SerializeField] private float screenMargin = 40f;

    [Header("Emblema")]
    [SerializeField] private RectTransform emblem;
    [SerializeField] private Image emblemShape;
    [SerializeField] private Image emblemIcon;
    [SerializeField] private TMP_Text emblemSymbol;
    [SerializeField] private Sprite coinShape;
    [SerializeField] private Sprite alertShape;
    [SerializeField] private Sprite badgeShape;
    [SerializeField] private VerticalLayoutGroup windowLayout;
    [SerializeField] private int plainTopPadding = 48;
    [SerializeField] private int emblemTopPadding = 82;

    [Header("Imagen del juego")]
    [SerializeField] private GameObject pictureFrame;
    [SerializeField] private Image pictureImage;

    [Header("Explicaciones")]
    [SerializeField] private Sequence[] sequences;

    public static bool IsOpen { get; private set; }
    // Fotograma en el que se cerró: ese fotograma Esc no abre la pausa
    public static int LastClosedFrame { get; private set; } = -1;
    // Avisa cuando se cierra una explicación (con el tema que era). Lo usa MoveControlsHint tras la Intro.
    public static event System.Action<TutorialTopic> Closed;
    // true desde que empieza la primera noche hasta que se pasan todas las pantallas de la Intro
    public static bool IntroPending { get; private set; }
    // Mientras sea true la cámara del jugador no se mueve (lo mira PlayerLook)
    public static bool HoldsCamera => IsOpen || IntroPending;

    private Page[] pages;
    private TutorialTopic currentTopic;
    private int pageIndex;
    private float popTime;
    private readonly HashSet<TutorialTopic> shown = new HashSet<TutorialTopic>();     // ya vistos en esta partida
    private readonly HashSet<TutorialTopic> pending = new HashSet<TutorialTopic>();   // esperando para salir
    private InputActionMap playerMap;
    private InputAction cancelAction;
    private CursorLockMode savedLockState;
    private bool savedCursorVisible;

    private Texture2D screenshot;
    private RenderTexture blurred;
    private Rect[] focusRects;
    private PhoneUI phone;
    private PhoneTabs phoneTabs;
    private bool phoneWasOpen;
    private int phoneTab;
    private bool phoneChanged;
    private float onFootInterval;
    private int onFootSuspicion;

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable()
    {
        ScooterCrash.Crashed += HandleCrash;
        OnFootSuspicion.StartedCounting += HandleOnFoot;
    }

    private void OnDisable()
    {
        ScooterCrash.Crashed -= HandleCrash;
        OnFootSuspicion.StartedCounting -= HandleOnFoot;
    }

    private void Start()
    {
        playerMap = InputSystem.actions.FindActionMap("Player");
        cancelAction = InputSystem.actions.FindAction("UI/Cancel");

        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnNightStarted += HandleNightStarted;
        gm.OnPlayerCaught += HandlePlayerCaught;

        // Si se dio a Play desde City, la noche ya ha empezado antes de llegar aquí
        if (gm.NightRunning) HandleNightStarted();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnNightStarted -= HandleNightStarted;
            GameManager.Instance.OnPlayerCaught -= HandlePlayerCaught;
        }
        IsOpen = false;
        IntroPending = false;
        ReleaseCapture();
    }

    // ---- Disparadores ----
    private void HandleNightStarted()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.CurrentNightIndex == 0)
        {
            shown.Clear();   // primera noche = partida nueva: todo vuelve a salir una vez
            if (Request(TutorialTopic.Intro)) IntroPending = true;
        }

        if (FirstNightWithPatrolCars(gm)) Request(TutorialTopic.PatrolCars);
    }

    private static bool FirstNightWithPatrolCars(GameManager gm)
    {
        if (gm.CurrentNight.patrolCarCount <= 0) return false;
        return gm.CurrentNightIndex == 0 || gm.GetNight(gm.CurrentNightIndex - 1).patrolCarCount <= 0;
    }

    private void HandlePlayerCaught() => Request(TutorialTopic.Police);
    private void HandleCrash(CrashCause cause) => Request(TutorialTopic.Crash);

    private void HandleOnFoot(float interval, int suspicion)
    {
        onFootInterval = interval;
        onFootSuspicion = suspicion;
        Request(TutorialTopic.OnFoot);
    }

    /// <summary>Enseña las pantallas de un tema si aún no han salido en esta partida. Devuelve si va a salir.</summary>
    public bool Request(TutorialTopic topic)
    {
        Sequence sequence = Find(topic);
        if (sequence == null || sequence.pages == null || sequence.pages.Length == 0) return false;
        if (shown.Contains(topic) || !pending.Add(topic)) return false;
        StartCoroutine(OpenWhenReady(sequence));
        return true;
    }

    private Sequence Find(TutorialTopic topic)
    {
        if (sequences == null) return null;
        foreach (Sequence s in sequences)
            if (s != null && s.topic == topic) return s;
        return null;
    }

    private IEnumerator OpenWhenReady(Sequence sequence)
    {
        // Al menos un fotograma: la escena termina de arrancar (el jugador bloquea el ratón al activarse)
        yield return null;
        if (sequence.delay > 0f) yield return new WaitForSeconds(sequence.delay);

        // Espera a que no haya otra cosa en pantalla (otra explicación, la pausa, el PC...)
        while (IsOpen || PauseMenu.IsPaused || OrderTerminal.AnyOpen || Busy()) yield return null;

        pending.Remove(sequence.topic);

        // Si mientras tanto se acabó la partida o la noche, no sale (y podrá salir la próxima vez)
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsGameOver || SceneManager.GetActiveScene().name != GameManager.CityScene)
        {
            if (sequence.topic == TutorialTopic.Intro) IntroPending = false;
            yield break;
        }
        shown.Add(sequence.topic);
        currentTopic = sequence.topic;
        yield return Open(sequence.pages);
    }

    private static bool Busy()
    {
        GameManager gm = GameManager.Instance;
        return gm != null && gm.IsLoading;
    }

    // ---- Abrir / cerrar ----
    private IEnumerator Open(Page[] sequencePages)
    {
        if (IsOpen) yield break;
        IsOpen = true;
        pages = sequencePages;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (playerMap != null) playerMap.Disable();

        savedLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        RectTransform[] targets = FindFocusTargets(pages);
        yield return null;
        yield return new WaitForEndOfFrame();
        if (!IsOpen) yield break;
        CaptureScreen(targets);

        if (panel != null) panel.SetActive(true);
        ShowPage(0);
    }

    private RectTransform[] FindFocusTargets(Page[] sequencePages)
    {
        var targets = new RectTransform[sequencePages.Length];
        for (int i = 0; i < sequencePages.Length; i++)
        {
            targets[i] = FindByPath(sequencePages[i].focus);
            if (targets[i] == null) continue;

            PhoneUI owner = targets[i].GetComponentInParent<PhoneUI>(true);
            if (owner != null) ShowInPhone(owner, targets[i]);
        }
        return targets;
    }

    private void ShowInPhone(PhoneUI owner, Transform target)
    {
        if (!phoneChanged)
        {
            phone = owner;
            phoneTabs = owner.GetComponent<PhoneTabs>();
            phoneWasOpen = owner.IsOpen;
            phoneTab = phoneTabs != null ? phoneTabs.Current : 0;
            phoneChanged = true;
        }
        owner.SetOpen(true, instant: true);
        if (phoneTabs != null) phoneTabs.ShowPageContaining(target);
    }

    private void RestorePhone()
    {
        if (!phoneChanged) return;
        phoneChanged = false;
        if (phone == null) return;
        if (phoneTabs != null) phoneTabs.Show(phoneTab);
        phone.SetOpen(phoneWasOpen, instant: true);
    }

    private static RectTransform FindByPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        string[] names = path.Split('/');

        foreach (RectTransform start in FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (start.name != names[0]) continue;
            Transform current = start;
            for (int i = 1; i < names.Length && current != null; i++) current = FindDeep(current, names[i]);
            if (current != null) return (RectTransform)current;
        }
        return null;
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private void CaptureScreen(RectTransform[] targets)
    {
        ReleaseCapture();
        screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        blurred = Blur(screenshot, blurSteps);

        if (backdrop != null)
        {
            backdrop.texture = blurred;
            backdrop.gameObject.SetActive(true);
        }
        if (spotlightImage != null) spotlightImage.texture = screenshot;

        focusRects = new Rect[targets.Length];
        for (int i = 0; i < targets.Length; i++)
            focusRects[i] = IsShown(targets[i]) ? ScreenRect(targets[i]) : Rect.zero;
    }

    private static bool IsShown(RectTransform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        Graphic graphic = target.GetComponent<Graphic>();
        if (graphic != null && (!graphic.enabled || graphic.color.a < 0.05f)) return false;
        CanvasGroup group = target.GetComponentInParent<CanvasGroup>();
        return group == null || group.alpha > 0.05f;
    }

    private static Rect ScreenRect(RectTransform target)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static RenderTexture Blur(Texture source, int steps)
    {
        int width = source.width;
        int height = source.height;
        RenderTexture current = null;
        for (int i = 0; i < steps; i++)
        {
            width = Mathf.Max(8, width / 2);
            height = Mathf.Max(8, height / 2);
            RenderTexture next = RenderTexture.GetTemporary(width, height, 0);
            next.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current != null ? current : source, next);
            if (current != null) RenderTexture.ReleaseTemporary(current);
            current = next;
        }
        for (int i = 0; i < 2; i++)
        {
            RenderTexture next = RenderTexture.GetTemporary(width * 2, height * 2, 0);
            next.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, next);
            RenderTexture.ReleaseTemporary(current);
            current = next;
            width *= 2;
            height *= 2;
        }

        var result = new RenderTexture(width, height, 0) { filterMode = FilterMode.Bilinear };
        Graphics.Blit(current, result);
        RenderTexture.ReleaseTemporary(current);
        return result;
    }

    private void ReleaseCapture()
    {
        if (backdrop != null) backdrop.texture = null;
        if (spotlightImage != null) spotlightImage.texture = null;
        if (screenshot != null) Destroy(screenshot);
        if (blurred != null)
        {
            blurred.Release();
            Destroy(blurred);
        }
        screenshot = null;
        blurred = null;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        LastClosedFrame = Time.frameCount;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (playerMap != null) playerMap.Enable();

        Cursor.lockState = savedLockState;
        Cursor.visible = savedCursorVisible;

        if (panel != null) panel.SetActive(false);
        ReleaseCapture();
        RestorePhone();
        if (currentTopic == TutorialTopic.Intro) IntroPending = false;
        Closed?.Invoke(currentTopic);
    }

    private void Next()
    {
        if (pages != null && pageIndex < pages.Length - 1) ShowPage(pageIndex + 1);
        else Close();
    }

    private void ShowPage(int index)
    {
        pageIndex = Mathf.Clamp(index, 0, pages.Length - 1);
        Page page = pages[pageIndex];
        bool last = pageIndex == pages.Length - 1;

        if (titleLabel != null) titleLabel.text = page.title;
        if (bodyLabel != null) bodyLabel.text = FillValues(page.body);

        Rect focus = focusRects != null && pageIndex < focusRects.Length ? focusRects[pageIndex] : Rect.zero;
        bool hasFocus = focus.width > 0f;
        bool hasPicture = page.picture != null && !hasFocus;
        bool hasEmblem = page.shape != TutorialShape.Plain && emblem != null;
        bool hasIcon = page.icon != null && !hasPicture && !hasFocus && !hasEmblem;
        if (pictureFrame != null) pictureFrame.SetActive(hasPicture);
        if (pictureImage != null) pictureImage.sprite = page.picture;
        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(hasIcon);
            iconImage.sprite = page.icon;
        }
        if (symbolLabel != null)
        {
            symbolLabel.gameObject.SetActive(!hasIcon && !hasPicture && !hasFocus && !hasEmblem && !string.IsNullOrEmpty(page.symbol));
            symbolLabel.text = page.symbol;
        }

        // Los puntos solo tienen sentido con más de una pantalla
        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == null) continue;
            dots[i].gameObject.SetActive(pages.Length > 1 && i < pages.Length);
            dots[i].color = i == pageIndex ? dotOn : dotOff;
        }

        if (nextLabel != null) nextLabel.text = last ? lastText : nextText;
        if (nextIcon != null && (last ? lastSprite : nextSprite) != null) nextIcon.sprite = last ? lastSprite : nextSprite;

        ShowEmblem(page, hasEmblem);
        PlaceWindow(focus, hasFocus);
        popTime = 0f;
    }

    private void ShowEmblem(Page page, bool show)
    {
        if (windowLayout != null) windowLayout.padding.top = show ? emblemTopPadding : plainTopPadding;
        if (emblem == null) return;
        emblem.gameObject.SetActive(show);
        if (!show) return;

        if (emblemShape != null)
            emblemShape.sprite = page.shape == TutorialShape.Coin ? coinShape : page.shape == TutorialShape.Alert ? alertShape : badgeShape;
        bool hasIcon = page.icon != null;
        if (emblemIcon != null)
        {
            emblemIcon.gameObject.SetActive(hasIcon);
            emblemIcon.sprite = page.icon;
        }
        if (emblemSymbol != null)
        {
            emblemSymbol.gameObject.SetActive(!hasIcon);
            emblemSymbol.text = string.IsNullOrEmpty(page.symbol) ? "!" : page.symbol;
        }
    }

    private void PlaceWindow(Rect focus, bool hasFocus)
    {
        if (spotlight != null) spotlight.gameObject.SetActive(hasFocus);
        if (pointer != null) pointer.gameObject.SetActive(hasFocus);
        if (window == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        if (!hasFocus)
        {
            window.anchoredPosition = Vector2.zero;
            return;
        }

        var area = (RectTransform)window.parent;
        float padPixels = spotlightPadding * ScaleFactor();
        float edge = padPixels + 10f * ScaleFactor();
        Rect shot = Rect.MinMaxRect(Mathf.Max(focus.xMin - padPixels, edge), Mathf.Max(focus.yMin - padPixels, edge),
                                    Mathf.Min(focus.xMax + padPixels, Screen.width - edge), Mathf.Min(focus.yMax + padPixels, Screen.height - edge));
        Vector2 min = ToLocal(area, shot.min);
        Vector2 max = ToLocal(area, shot.max);
        Vector2 center = (min + max) * 0.5f;
        Vector2 half = (max - min) * 0.5f * spotlightScale;
        min = center - half;
        max = center + half;
        Rect bounds = area.rect;
        Vector2 push = new Vector2(Mathf.Max(0f, bounds.xMin + 14f - min.x) - Mathf.Max(0f, max.x - (bounds.xMax - 14f)),
                                   Mathf.Max(0f, bounds.yMin + 14f - min.y) - Mathf.Max(0f, max.y - (bounds.yMax - 14f)));
        min += push;
        max += push;

        if (spotlight != null)
        {
            spotlight.anchoredPosition = (min + max) * 0.5f;
            spotlight.sizeDelta = max - min;
        }
        if (spotlightImage != null && screenshot != null)
            spotlightImage.uvRect = new Rect(shot.x / screenshot.width, shot.y / screenshot.height,
                                             shot.width / screenshot.width, shot.height / screenshot.height);

        Vector2 size = window.rect.size;
        bool toLeft = (min.x + max.x) * 0.5f > bounds.center.x;
        float x = toLeft ? min.x - focusGap - size.x * 0.5f : max.x + focusGap + size.x * 0.5f;
        float y = Mathf.Clamp((min.y + max.y) * 0.5f, bounds.yMin + screenMargin + size.y * 0.5f, bounds.yMax - screenMargin - size.y * 0.5f);
        x = Mathf.Clamp(x, bounds.xMin + screenMargin + size.x * 0.5f, bounds.xMax - screenMargin - size.x * 0.5f);
        window.anchoredPosition = new Vector2(x, y);

        if (pointer != null)
        {
            float side = toLeft ? x + size.x * 0.5f : x - size.x * 0.5f;
            float pointerY = Mathf.Clamp((min.y + max.y) * 0.5f, y - size.y * 0.5f + 40f, y + size.y * 0.5f - 40f);
            pointer.anchoredPosition = new Vector2(side, pointerY);
            pointer.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    private float ScaleFactor()
    {
        Canvas canvas = window.GetComponentInParent<Canvas>();
        return canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
    }

    private static Vector2 ToLocal(RectTransform area, Vector2 screenPoint)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, null, out Vector2 local);
        return local;
    }

    private string FillValues(string text)
    {
        GameManager gm = GameManager.Instance;
        if (string.IsNullOrEmpty(text) || gm == null) return text;
        return text.Replace("{deuda}", gm.TotalMoneyGoal.ToString())
                   .Replace("{noches}", gm.NightCount.ToString())
                   .Replace("{intereses}", gm.NightGoal.ToString())
                   .Replace("{sospecha}", gm.MaxSuspicion.ToString())
                   .Replace("{apie_segundos}", Mathf.RoundToInt(onFootInterval).ToString())
                   .Replace("{apie_sospecha}", onFootSuspicion.ToString());
    }

    // Pequeño "pop" de la ventana al cambiar de pantalla (tiempo sin escalar: el juego está en pausa)
    private void Update()
    {
        if (!IsOpen || window == null) return;
        if (panel != null && panel.activeSelf && cancelAction != null && cancelAction.WasPressedThisFrame())
        {
            Close();
            return;
        }
        popTime += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(popTime / 0.18f);
        float s = Mathf.Lerp(0.94f, 1f, 1f - (1f - t) * (1f - t));
        window.localScale = new Vector3(s, s, 1f);

        if (spotlightFrame != null && spotlightFrame.gameObject.activeInHierarchy)
        {
            Color c = spotlightFrame.color;
            c.a = Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
            spotlightFrame.color = c;
        }
    }
}
