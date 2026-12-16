using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa. Vive en la escena Persistent (en su propio Canvas), pero solo se puede abrir en City.
/// Esc (o Start en el mando) pausa y reanuda. Mientras está en pausa: el tiempo se para,
/// se desactiva el input de juego (mapa "Player") y se suelta el ratón.
/// El botón Controles cambia la ventana principal por la de controles; Esc o Volver regresan.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Tooltip("Panel con la interfaz de pausa (hijo de este objeto)")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button menuButton;

    [Header("Controles")]
    [Tooltip("Ventana principal de la pausa (se oculta mientras se ven los controles)")]
    [SerializeField] private GameObject mainWindow;
    [Tooltip("Ventana con la lista de controles")]
    [SerializeField] private GameObject controlsWindow;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button controlsBackButton;

    public static bool IsPaused { get; private set; }

    private InputActionMap playerMap;
    private CursorLockMode savedLockState;
    private bool savedCursorVisible;

    private bool ShowingControls => controlsWindow != null && controlsWindow.activeSelf;

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (menuButton != null) menuButton.onClick.AddListener(QuitToMenu);
        if (controlsButton != null) controlsButton.onClick.AddListener(ShowControls);
        if (controlsBackButton != null) controlsBackButton.onClick.AddListener(ShowMain);
        if (controlsWindow != null) controlsWindow.SetActive(false);
        if (panel != null) panel.SetActive(false);
    }

    private void Start()
    {
        playerMap = InputSystem.actions.FindActionMap("Player");
    }

    private void Update()
    {
        bool back = IsPaused && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        if (!PausePressed() && !back) return;

        if (IsPaused)
        {
            if (ShowingControls) ShowMain();   // desde los controles, Esc vuelve a la pausa
            else Resume();
        }
        else if (CanPause()) Pause();
    }

    private static bool PausePressed()
    {
        bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool start = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return esc || start;
    }

    private static bool CanPause()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsLoading || gm.IsGameOver) return false;
        if (SceneManager.GetActiveScene().name != GameManager.CityScene) return false;

        // El tutorial ya tiene el juego en pausa
        if (TutorialUI.IsOpen || TutorialUI.LastClosedFrame == Time.frameCount) return false;
        if (PhoneUI.LastCancelFrame == Time.frameCount) return false;

        // Con la pantalla del PC abierta, Esc la cierra a ella (y no abre la pausa en el mismo fotograma)
        if (OrderTerminal.AnyOpen || OrderTerminal.LastClosedFrame == Time.frameCount) return false;
        return true;
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (playerMap != null) playerMap.Disable();

        savedLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Siempre se abre en la ventana principal
        if (controlsWindow != null) controlsWindow.SetActive(false);
        if (mainWindow != null) mainWindow.SetActive(true);
        if (panel != null) panel.SetActive(true);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;

        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (playerMap != null) playerMap.Enable();

        Cursor.lockState = savedLockState;
        Cursor.visible = savedCursorVisible;

        if (controlsWindow != null) controlsWindow.SetActive(false);
        if (panel != null) panel.SetActive(false);
    }

    private void ShowControls()
    {
        if (controlsWindow == null) return;
        if (mainWindow != null) mainWindow.SetActive(false);
        controlsWindow.SetActive(true);
    }

    private void ShowMain()
    {
        if (controlsWindow != null) controlsWindow.SetActive(false);
        if (mainWindow != null) mainWindow.SetActive(true);

        // Al volver, deja seleccionado el botón Controles (y no Continuar)
        if (controlsButton != null && EventSystem.current != null)
        {
            MenuButton.SilentSelect = true;
            EventSystem.current.SetSelectedGameObject(controlsButton.gameObject);
            MenuButton.SilentSelect = false;
        }
    }

    // Sale al menú principal. La partida en curso se pierde.
    private void QuitToMenu()
    {
        Resume();
        if (GameManager.Instance != null) GameManager.Instance.BackToMenu();
    }
}
