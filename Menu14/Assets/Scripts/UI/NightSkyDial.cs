using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NightSkyDial : MonoBehaviour
{
    [Tooltip("El disco del cielo, con la luna y el sol. Gira sobre su centro")]
    [SerializeField] private RectTransform sky;
    [Tooltip("Giro del disco al empezar la noche: la luna sale por la izquierda")]
    [SerializeField] private float startAngle = 60f;
    [Tooltip("Giro del disco al acabarse el tiempo: la luna se pone y el sol asoma por encima de los tejados")]
    [SerializeField] private float endAngle = -86f;

    [Header("Aro (tiempo que queda)")]
    [Tooltip("Imagen en modo Filled / Radial 360: se va vaciando a medida que pasa la noche")]
    [SerializeField] private Image ring;
    [SerializeField] private Color ringColor = new Color(0.88f, 0.69f, 0.29f);
    [SerializeField] private Color warningColor = new Color(0.84f, 0.23f, 0.19f);
    [Tooltip("Por debajo de estos segundos de noche, el aro se pone del color de aviso")]
    [SerializeField] private float warningTime = 30f;

    [Header("Tiempo en números")]
    [SerializeField] private TMP_Text timeLabel;
    [SerializeField] private Color timeColor = Color.white;

    private int shownSeconds = -1;

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        float progress = 0f;
        float timeLeft = float.MaxValue;
        if (gm != null && gm.NightRunning && gm.CurrentNight.duration > 0f)
        {
            timeLeft = gm.NightTimeLeft;
            progress = 1f - Mathf.Clamp01(timeLeft / gm.CurrentNight.duration);
        }

        if (sky != null) sky.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, endAngle, progress));
        if (ring != null)
        {
            ring.fillAmount = 1f - progress;
            ring.color = timeLeft <= warningTime ? warningColor : ringColor;
        }
        UpdateTimeLabel(gm != null && gm.NightRunning ? timeLeft : 0f);
    }

    private void UpdateTimeLabel(float timeLeft)
    {
        if (timeLabel == null) return;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
        if (seconds == shownSeconds) return;
        shownSeconds = seconds;
        timeLabel.text = $"{seconds / 60}:{seconds % 60:00}";
        timeLabel.color = timeLeft <= warningTime ? warningColor : timeColor;
    }
}
