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

    [Header("Explicaciones")]
    [SerializeField] private Sequence[] sequences;

    public static bool IsOpen { get; private set; }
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
    private CursorLockMode savedLockState;
    private bool savedCursorVisible;

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() => ScooterCrash.Crashed += HandleCrash;
    private void OnDisable() => ScooterCrash.Crashed -= HandleCrash;

    private void Start()
    {
        playerMap = InputSystem.actions.FindActionMap("Player");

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
        Open(sequence.pages);
    }

    private static bool Busy()
    {
        GameManager gm = GameManager.Instance;
        return gm != null && gm.IsLoading;
    }

    // ---- Abrir / cerrar ----
    private void Open(Page[] sequencePages)
    {
        if (IsOpen) return;
        IsOpen = true;
        pages = sequencePages;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (playerMap != null) playerMap.Disable();

        savedLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (panel != null) panel.SetActive(true);
        ShowPage(0);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (playerMap != null) playerMap.Enable();

        Cursor.lockState = savedLockState;
        Cursor.visible = savedCursorVisible;

        if (panel != null) panel.SetActive(false);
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

        bool hasIcon = page.icon != null;
        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(hasIcon);
            iconImage.sprite = page.icon;
        }
        if (symbolLabel != null)
        {
            symbolLabel.gameObject.SetActive(!hasIcon && !string.IsNullOrEmpty(page.symbol));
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

        popTime = 0f;
    }

    private string FillValues(string text)
    {
        GameManager gm = GameManager.Instance;
        if (string.IsNullOrEmpty(text) || gm == null) return text;
        return text.Replace("{deuda}", gm.TotalMoneyGoal.ToString())
                   .Replace("{noches}", gm.NightCount.ToString())
                   .Replace("{intereses}", gm.NightGoal.ToString())
                   .Replace("{sospecha}", gm.MaxSuspicion.ToString());
    }

    // Pequeño "pop" de la ventana al cambiar de pantalla (tiempo sin escalar: el juego está en pausa)
    private void Update()
    {
        if (!IsOpen || window == null) return;
        popTime += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(popTime / 0.18f);
        float s = Mathf.Lerp(0.94f, 1f, 1f - (1f - t) * (1f - t));
        window.localScale = new Vector3(s, s, 1f);
    }
}
