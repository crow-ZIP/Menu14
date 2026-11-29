using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cabecera del móvil: título de la página, "Noche 2 · 3 entregas" y la píldora con el tiempo que le queda a la noche.
/// La píldora se pone roja cuando se acaba la noche.
/// </summary>
public class PhoneHeaderUI : MonoBehaviour
{
    [Header("Título")]
    [SerializeField] private TMP_Text title;
    [Tooltip("Para saber en qué pestaña estás")]
    [SerializeField] private PhoneTabs tabs;
    [Tooltip("Un título por pestaña, en el mismo orden que las páginas de PhoneTabs")]
    [SerializeField] private string[] pageTitles = { "Dragón Negro", "Mapa" };

    [Header("Noche")]
    [SerializeField] private TMP_Text subtitle;
    [SerializeField] private TMP_Text nightTime;
    [SerializeField] private Image nightPill;
    [SerializeField] private Graphic nightIcon;
    [Tooltip("Por debajo de estos segundos de noche, la píldora se pone roja")]
    [SerializeField] private float warningTime = 30f;

    private void Update()
    {
        if (title != null && tabs != null && pageTitles != null && tabs.Current < pageTitles.Length)
            title.text = pageTitles[tabs.Current];

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        int delivered = gm.DeliveredCount;
        if (subtitle != null)
            subtitle.text = $"Noche {gm.CurrentNight.nightNumber} · {delivered} {(delivered == 1 ? "entrega" : "entregas")}";

        bool warning = gm.NightRunning && gm.NightTimeLeft <= warningTime;
        Color textColor = warning ? PhoneTheme.RedText : PhoneTheme.Text;
        if (nightTime != null)
        {
            nightTime.text = PhoneTheme.FormatTime(gm.NightTimeLeft);
            nightTime.color = textColor;
        }
        if (nightIcon != null) nightIcon.color = textColor;
        if (nightPill != null) nightPill.color = warning ? PhoneTheme.WithAlpha(PhoneTheme.Red, 0.18f) : PhoneTheme.Card;
    }
}
