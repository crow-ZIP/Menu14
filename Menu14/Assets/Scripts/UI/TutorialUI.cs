using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pantallas de contexto que explican cómo se juega. Salen al empezar la primera noche,
/// una detrás de otra: el botón "Siguiente" pasa a la próxima y en la última cierra el tutorial.
/// Mientras está abierto el juego está en pausa (como el menú de pausa).
/// Vive en la escena Persistent, en CanvasGlobal. Lo monta Tools > Interfaz > Montar tutorial y controles.
///
/// En los textos se pueden usar: {deuda} = deuda total, {noches} = número de noches,
/// {intereses} = intereses de la noche actual.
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

    [Header("Pantallas")]
    [SerializeField] private Page[] pages;

    public static bool IsOpen { get; private set; }

    private int pageIndex;
    private float popTime;
    private InputActionMap playerMap;
    private CursorLockMode savedLockState;
    private bool savedCursorVisible;

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(Next);
        if (panel != null) panel.SetActive(false);
    }

    private void Start()
    {
        playerMap = InputSystem.actions.FindActionMap("Player");

        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        gm.OnNightStarted += HandleNightStarted;

        // Si se dio a Play desde City, la noche ya ha empezado antes de llegar aquí
        if (gm.NightRunning) HandleNightStarted();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnNightStarted -= HandleNightStarted;
        IsOpen = false;
    }

    private void HandleNightStarted()
    {
        GameManager gm = GameManager.Instance;
        if (IsOpen || gm == null || gm.CurrentNightIndex != 0) return;
        if (pages == null || pages.Length == 0) return;
        StartCoroutine(OpenNextFrame());
    }

    // Un fotograma de margen para que la escena termine de arrancar (el jugador bloquea el ratón al activarse)
    private IEnumerator OpenNextFrame()
    {
        yield return null;
        Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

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
    }

    private void Next()
    {
        if (pageIndex < pages.Length - 1) ShowPage(pageIndex + 1);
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

        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == null) continue;
            dots[i].gameObject.SetActive(i < pages.Length);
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
                   .Replace("{intereses}", gm.NightGoal.ToString());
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
