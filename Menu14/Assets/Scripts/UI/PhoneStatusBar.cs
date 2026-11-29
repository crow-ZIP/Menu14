using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de estado del móvil: la hora y la batería.
/// La hora es la del juego: la noche va de startHour a endHour, repartida en lo que dura la noche.
/// La batería se gasta a la vez que la noche, así de un vistazo sabes cuánto te queda.
/// </summary>
public class PhoneStatusBar : MonoBehaviour
{
    [SerializeField] private TMP_Text clockLabel;
    [Tooltip("Relleno de la batería: un hijo que se estira de izquierda a derecha")]
    [SerializeField] private RectTransform batteryFill;
    [SerializeField] private Image batteryFillImage;

    [Tooltip("Hora a la que empieza la noche (23 = 23:00)")]
    [SerializeField] private float startHour = 23f;
    [Tooltip("Hora a la que acaba la noche (6 = 6:00 de la mañana)")]
    [SerializeField] private float endHour = 6f;
    [Tooltip("Batería que queda al acabar la noche (0 a 1)")]
    [SerializeField, Range(0f, 1f)] private float batteryAtEnd = 0.1f;
    [Tooltip("Por debajo de esto la batería se pinta en rojo")]
    [SerializeField, Range(0f, 1f)] private float lowBattery = 0.2f;

    private void Update()
    {
        GameManager gm = GameManager.Instance;

        // 0 = empieza la noche, 1 = se acaba
        float progress = 0f;
        if (gm != null && gm.NightRunning && gm.CurrentNight.duration > 0f)
            progress = Mathf.Clamp01(1f - gm.NightTimeLeft / gm.CurrentNight.duration);

        float nightHours = endHour < startHour ? endHour + 24f - startHour : endHour - startHour;
        float now = (startHour + nightHours * progress) % 24f;
        int hours = Mathf.FloorToInt(now);
        int minutes = Mathf.FloorToInt((now - hours) * 60f);
        if (clockLabel != null) clockLabel.text = $"{hours:00}:{minutes:00}";

        float battery = Mathf.Lerp(1f, batteryAtEnd, progress);
        PhoneTheme.SetFill(batteryFill, battery);
        if (batteryFillImage != null) batteryFillImage.color = battery <= lowBattery ? PhoneTheme.Red : PhoneTheme.Text;
    }
}
