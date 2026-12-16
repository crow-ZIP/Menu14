using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interfaz del ordenador del restaurante. Muestra las ofertas de encargo de ahora, una por fila,
/// y deja aceptarlas. Ponlo en la raíz del prefab PC_Pedidos y arrastra ese objeto
/// al campo "Orders Screen" del OrderTerminal (PantallaPedidos): él se encarga de abrirlo y cerrarlo.
/// </summary>
public class OrderScreenUI : MonoBehaviour
{
    [Tooltip("Opcional: el OrderTerminal que abre esta pantalla. Si se deja vacío, se busca solo")]
    [SerializeField] private OrderTerminal terminal;

    [SerializeField] private TMP_Text title;
    [Tooltip("Línea debajo del título que explica si se puede aceptar un encargo ahora")]
    [SerializeField] private TMP_Text notice;
    [Tooltip("Donde se crean las filas (con un Vertical Layout Group)")]
    [SerializeField] private Transform rowsParent;
    [Tooltip("Fila de ejemplo, desactivada. Se copia una vez por encargo")]
    [SerializeField] private OrderRowUI rowTemplate;
    [SerializeField] private UnityEngine.UI.Button closeButton;
    [Tooltip("Botón para terminar la noche. Solo se puede pulsar si ya están pagados los intereses o has llegado al máximo de encargos")]
    [SerializeField] private UnityEngine.UI.Button endNightButton;

    [Tooltip("Opcional: el pie con las teclas para cerrar y aceptar")]
    [SerializeField] private TMP_Text footer;

    [Header("Cabecera")]
    [SerializeField] private TMP_Text nightChip;
    [SerializeField] private TMP_Text deliveredChip;
    [SerializeField] private TMP_Text interestChip;

    [Header("Colores")]
    [SerializeField] private Color pendingColor = Color.white;
    [Tooltip("Icono del encargo si no tiene droga asignada")]
    [SerializeField] private Sprite defaultIcon;

    private readonly List<OrderRowUI> rows = new List<OrderRowUI>();

    private void Awake()
    {
        if (terminal == null) terminal = GetComponentInParent<OrderTerminal>();
        if (terminal == null) terminal = FindAnyObjectByType<OrderTerminal>();
        if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (endNightButton != null) endNightButton.onClick.AddListener(EndNight);
    }

    // La pantalla está desactivada casi siempre: se apunta al evento solo mientras se ve.
    private void OnEnable()
    {
        PhoneUI phone = FindAnyObjectByType<PhoneUI>();
        if (phone != null && phone.IsOpen) phone.SetOpen(false);

        if (GameManager.Instance == null) return;
        GameManager.Instance.OnOrdersChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnOrdersChanged -= Refresh;
    }

    private void Refresh()
    {
        GameManager gm = GameManager.Instance;
        var orders = gm.Offers;

        if (title != null && nightChip == null)
            title.text = $"Encargos · Noche {gm.CurrentNight.nightNumber} · Entregados {gm.DeliveredCount} / {gm.MaxDeliveries}";
        if (nightChip != null) nightChip.text = $"Noche {gm.CurrentNight.nightNumber}";
        if (deliveredChip != null) deliveredChip.text = $"Entregados <color=#FFC857>{gm.DeliveredCount}</color> / {gm.MaxDeliveries}";
        if (interestChip != null)
            interestChip.text = gm.NightInterestPaid
                ? "Intereses <color=#7BD88F>pagados</color>"
                : $"Intereses <color=#FFC857>{gm.NightMoney}</color> / {gm.NightGoal} €";
        if (notice != null) notice.text = NoticeText(gm);
        if (endNightButton != null) endNightButton.interactable = gm.CanEndNight;

        // Una fila por encargo: se reutilizan las que ya existen y se crean las que falten
        while (rows.Count < orders.Count)
        {
            OrderRowUI row = Instantiate(rowTemplate, rowsParent);
            int index = rows.Count;   // copia para el botón
            row.acceptButton.onClick.AddListener(() => Accept(index));
            rows.Add(row);
        }

        for (int i = 0; i < rows.Count; i++)
        {
            bool used = i < orders.Count;
            rows[i].gameObject.SetActive(used);
            if (!used) continue;

            Fill(rows[i], orders[i]);

            rows[i].acceptButton.gameObject.SetActive(true);
            rows[i].acceptButton.interactable = gm.CanAcceptOrder;
        }

        if (footer != null)
            footer.text = InputHint.UsingGamepad
                ? $"<size=140%>{InputHint.Glyph("circulo")}</size> Cerrar    <size=140%>{InputHint.Glyph("cruz")}</size> Aceptar"
                : "E / Esc · Cerrar";
        SelectForGamepad();
    }

    private void SelectForGamepad()
    {
        EventSystem events = EventSystem.current;
        if (events == null || !InputHint.UsingGamepad) return;

        GameObject selected = events.currentSelectedGameObject;
        if (selected != null && selected.activeInHierarchy && selected.transform.IsChildOf(transform)
            && selected.TryGetComponent(out Selectable current) && current.IsInteractable()) return;

        foreach (OrderRowUI row in rows)
        {
            if (!row.gameObject.activeSelf || !row.acceptButton.IsInteractable()) continue;
            events.SetSelectedGameObject(row.acceptButton.gameObject);
            return;
        }
        if (endNightButton != null && endNightButton.IsInteractable()) events.SetSelectedGameObject(endNightButton.gameObject);
        else if (closeButton != null) events.SetSelectedGameObject(closeButton.gameObject);
    }

    private void Fill(OrderRowUI row, DeliveryRequest order)
    {
        if (row.label != null)
        {
            row.label.text = $"<b>{order.customerName}</b> · {order.reward} €\n" +
                             $"<size=70%>{Mathf.RoundToInt(order.distance)} m · {FormatTime(order.timeLimit)} para entregarlo</size>";
            row.label.color = pendingColor;
        }

        DrugType drug = order.drug;
        Sprite icon = drug != null ? drug.Icon(0) : null;
        if (row.icon != null) row.icon.sprite = icon != null ? icon : defaultIcon;
        if (row.ticketLabel != null) row.ticketLabel.text = $"MENÚ 14 · Nº {TicketNumber(order)}";
        if (row.drugTag != null)
        {
            row.drugTag.gameObject.SetActive(drug != null);
            if (drug != null) row.drugTag.color = drug.tagColor;
        }
        if (row.drugLabel != null && drug != null) row.drugLabel.text = drug.streetName;
        if (row.coverLabel != null) row.coverLabel.text = drug != null ? drug.coverName : "Menú 14";
        if (row.blurbLabel != null) row.blurbLabel.text = string.IsNullOrEmpty(order.blurb) ? "" : order.blurb;
        if (row.customerLabel != null)
        {
            bool namedPlace = !string.IsNullOrEmpty(order.destinationName) && !order.destinationName.StartsWith("Entrega de");
            row.customerLabel.text = namedPlace
                ? $"Para <b>{order.customerName}</b>\n<size=85%><color=#AEB9D1>{order.destinationName}</color></size>"
                : $"Para <b>{order.customerName}</b>";
        }
        if (row.routeLabel != null) row.routeLabel.text = $"{Mathf.RoundToInt(order.distance)} m  ·  {FormatTime(order.timeLimit)} de margen";
        if (row.rewardLabel != null) row.rewardLabel.text = $"{order.reward} €";
    }

    private static int TicketNumber(DeliveryRequest order)
    {
        int hash = 17;
        foreach (char c in order.customerName + order.destinationId) hash = hash * 31 + c;
        return 100 + Mathf.Abs(hash % 900);
    }

    private void Accept(int index)
    {
        if (GameManager.Instance != null && GameManager.Instance.AcceptOrder(index))
        {
            AudioManager.Play(Sfx.OrderAccepted);
            Notifications.Show("Encargo aceptado: recógelo en el estante");
            Close();
        }
    }

    private void EndNight()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.CanEndNight) return;

        Close();             // devuelve el control al jugador antes de cambiar de escena
        gm.CompleteNight();
    }

    private void Close()
    {
        if (terminal != null) terminal.Close();
        else gameObject.SetActive(false);
    }

    private static string NoticeText(GameManager gm)
    {
        if (gm.NightTimeUp) return "Se ha acabado la noche";
        if (gm.HasActiveOrder) return "Ya llevas un encargo: entrégalo antes de aceptar otro";
        if (gm.HasAcceptedOrder) return "Tienes un encargo aceptado: recógelo en el estante";
        if (gm.NoOrdersLeft) return "Has hecho todos los encargos de esta noche: ya puedes terminarla";
        if (gm.NightInterestPaid) return "Intereses pagados: elige un encargo o termina la noche";
        return "Elige un encargo para aceptarlo";
    }

    private static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(seconds);
        return $"{s / 60}:{s % 60:00}";
    }
}
