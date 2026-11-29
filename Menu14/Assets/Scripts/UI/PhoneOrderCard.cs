using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tarjeta grande de la página Pedidos del móvil. Enseña lo que tienes que hacer ahora:
///  - En camino: cliente, destino, cuenta atrás y una barra con lo entero que va el pedido.
///  - Recoger: el pedido aceptado que te espera en el estante.
///  - Libre / Fin: qué hacer cuando no llevas nada.
/// Los avisos (caídas, policía...) no salen aquí: ya salen por pantalla.
/// </summary>
public class PhoneOrderCard : MonoBehaviour
{
    [Header("Etiqueta de estado")]
    [SerializeField] private Image statusChip;
    [SerializeField] private TMP_Text statusLabel;

    [Header("Textos")]
    [Tooltip("El cliente")]
    [SerializeField] private TMP_Text titleLabel;
    [Tooltip("Destino · +120 €")]
    [SerializeField] private TMP_Text detailLabel;
    [Tooltip("Opcional: icono que va delante del destino")]
    [SerializeField] private GameObject detailIcon;
    [Tooltip("Instrucciones cuando no hay cuenta atrás")]
    [SerializeField] private TMP_Text hintLabel;

    [Header("Cuenta atrás (solo con un pedido encima)")]
    [SerializeField] private GameObject timerGroup;
    [SerializeField] private TMP_Text timerLabel;
    [SerializeField] private DeliveryTimer timer;
    [Tooltip("Por debajo de estos segundos, la cuenta atrás se pinta en rojo")]
    [SerializeField] private float warningTime = 20f;

    [Header("Estado del pedido")]
    [SerializeField] private RectTransform integrityFill;
    [SerializeField] private Image integrityFillImage;
    [SerializeField] private TMP_Text integrityLabel;

    private void Start()
    {
        if (timer == null) timer = FindFirstObjectByType<DeliveryTimer>();
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.HasActiveOrder)
        {
            ShowDelivering(gm);
        }
        else if (gm.HasAcceptedOrder)
        {
            DeliveryRequest order = gm.AcceptedOrder;
            ShowMessage("Recoger", PhoneTheme.Blue, PhoneTheme.BlueText,
                        $"Pedido de {order.customerName}", Detail(order),
                        "Recógelo en el estante del Dragón Negro");
        }
        else if (gm.NightTimeUp)
        {
            ShowMessage("Fin", PhoneTheme.TextMuted, PhoneTheme.Text,
                        "Se acabó la noche", null, "Ahora toca hacer cuentas");
        }
        else
        {
            ShowMessage("Libre", PhoneTheme.TextMuted, PhoneTheme.Text, "Sin pedido", null,
                        gm.NightInterestPaid
                            ? "Acepta otro encargo o termina la noche en el PC"
                            : "Acepta un encargo en el PC del Dragón Negro");
        }
    }

    private void ShowDelivering(GameManager gm)
    {
        DeliveryRequest order = gm.ActiveOrder;
        SetStatus("En camino", PhoneTheme.Amber, PhoneTheme.AmberText);
        SetText(titleLabel, order.customerName);
        SetDetail(Detail(order));
        SetActive(timerGroup, true);
        if (hintLabel != null) hintLabel.gameObject.SetActive(false);

        if (timerLabel != null)
        {
            bool running = timer != null && timer.IsRunning;
            timerLabel.text = running ? PhoneTheme.FormatTime(timer.TimeLeft) : "--:--";
            timerLabel.color = running && timer.TimeLeft <= warningTime ? PhoneTheme.Red : PhoneTheme.Text;
        }

        float integrity = gm.OrderIntegrity;
        PhoneTheme.SetFill(integrityFill, integrity);
        if (integrityFillImage != null)
            integrityFillImage.color = integrity > 0.6f ? PhoneTheme.Green : integrity > 0.3f ? PhoneTheme.Amber : PhoneTheme.Red;
        SetText(integrityLabel, $"{Mathf.RoundToInt(integrity * 100f)} %");
    }

    private void ShowMessage(string status, Color statusColor, Color statusText, string title, string detail, string hint)
    {
        SetStatus(status, statusColor, statusText);
        SetText(titleLabel, title);
        SetDetail(detail);
        SetActive(timerGroup, false);
        if (hintLabel != null)
        {
            hintLabel.gameObject.SetActive(true);
            hintLabel.text = hint;
        }
    }

    // "Calle del Olmo · +120 €"
    private static string Detail(DeliveryRequest order) =>
        string.IsNullOrEmpty(order.destinationName) ? $"+{order.reward} €" : $"{order.destinationName} · +{order.reward} €";

    private void SetStatus(string text, Color color, Color textColor)
    {
        if (statusChip != null) statusChip.color = PhoneTheme.WithAlpha(color, 0.2f);
        if (statusLabel != null)
        {
            statusLabel.text = text;
            statusLabel.color = textColor;
        }
    }

    private void SetDetail(string text)
    {
        bool show = !string.IsNullOrEmpty(text);
        if (detailLabel != null)
        {
            detailLabel.gameObject.SetActive(show);
            detailLabel.text = show ? text : "";
        }
        SetActive(detailIcon, show);
    }

    private static void SetText(TMP_Text label, string text)
    {
        if (label != null) label.text = text;
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active) target.SetActive(active);
    }
}
