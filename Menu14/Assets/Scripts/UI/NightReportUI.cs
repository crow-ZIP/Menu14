using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NightReportUI : MonoBehaviour
{
    [Header("Semana")]
    [SerializeField] private RectTransform weekRow;
    [Tooltip("Una noche de ejemplo, desactivada, con un hijo Icono (Image) y otro Dia (texto)")]
    [SerializeField] private GameObject nightTemplate;
    [SerializeField] private string[] dayNames = { "Mar", "Mié", "Jue", "Vie", "Sáb" };
    [SerializeField] private Color doneColor = new Color(1f, 0.78f, 0.34f);
    [SerializeField] private Color futureColor = new Color(1f, 1f, 1f, 0.22f);

    [Header("Caja de la noche")]
    [SerializeField] private TMP_Text cashHeadline;
    [SerializeField] private TMP_Text cashTotal;
    [SerializeField] private SegmentBar cashBar;
    [SerializeField] private TMP_Text interestLabel;
    [SerializeField] private GameObject bailLegend;
    [SerializeField] private TMP_Text bailLabel;
    [SerializeField] private TMP_Text surplusLabel;

    [Header("Deuda")]
    [SerializeField] private TMP_Text debtValue;
    [SerializeField] private TMP_Text debtHint;
    [SerializeField] private SegmentBar debtBar;
    [SerializeField] private TMP_Text debtNewLabel;
    [Tooltip("Leyenda de las noches anteriores: se oculta si aún no hay ninguna")]
    [SerializeField] private GameObject pastLegend;
    [Tooltip("Lo que pide la noche siguiente: intereses y máximo de encargos")]
    [SerializeField] private TMP_Text nextNightLabel;

    [Header("Encargos")]
    [SerializeField] private TMP_Text ordersHeadline;
    [SerializeField] private RectTransform ordersGrid;
    [Tooltip("Un encargo de ejemplo, desactivado, con los hijos Icono, Insignia (Image) y Valor (texto)")]
    [SerializeField] private GameObject orderTemplate;
    [Tooltip("Bolsa al 100 %, 75 %, 50 % y 25 %")]
    [SerializeField] private Sprite[] packageStates;
    [SerializeField] private Sprite policeBadge;
    [SerializeField] private Sprite timeBadge;
    [SerializeField] private Sprite brokenBadge;
    [SerializeField] private TMP_Text noOrdersLabel;

    [Header("Sospecha")]
    [SerializeField] private SegmentBar suspicionBar;
    [SerializeField] private TMP_Text suspicionValue;

    [Header("Colores")]
    [SerializeField] private Color interestColor = new Color(0.88f, 0.64f, 0.12f);
    [SerializeField] private Color bailColor = new Color(0.84f, 0.23f, 0.19f);
    [SerializeField] private Color surplusColor = new Color(0.36f, 0.75f, 0.36f);
    [SerializeField] private Color pastDebtColor = new Color(0.24f, 0.5f, 0.27f);
    [SerializeField] private Color suspicionColor = new Color(0.65f, 0.17f, 0.14f);
    [SerializeField] private Color newSuspicionColor = new Color(0.95f, 0.3f, 0.24f);
    [SerializeField] private Color lostTextColor = new Color(1f, 0.45f, 0.4f);

    [Header("Animación")]
    [Tooltip("Segundos entre la aparición de un encargo y el siguiente")]
    [SerializeField] private float orderStep = 0.08f;

    private GameManager shownManager;

    private IEnumerator Start()
    {
        if (nightTemplate != null) nightTemplate.SetActive(false);
        if (orderTemplate != null) orderTemplate.SetActive(false);
        while (GameManager.Instance == null) yield return null;

        GameManager gm = GameManager.Instance;
        GameManager.NightResult night = gm.LastNightResult;
        if (night == null) yield break;

        ShowWeek(gm, night);
        ShowCash(night);
        ShowDebt(gm, night, 0.9f);
        ShowSuspicion(gm, night);
        shownManager = gm;
        gm.OnMoneyChanged += RefreshDebt;   // comprar en la tienda baja la deuda pagada
        yield return ShowOrders(night);
    }

    private void OnDestroy()
    {
        if (shownManager != null) shownManager.OnMoneyChanged -= RefreshDebt;
    }

    private void RefreshDebt() => ShowDebt(shownManager, shownManager.LastNightResult, 0f);

    private void ShowWeek(GameManager gm, GameManager.NightResult night)
    {
        if (weekRow == null || nightTemplate == null) return;
        for (int i = 0; i < gm.NightCount; i++)
        {
            GameObject item = Instantiate(nightTemplate, weekRow);
            item.SetActive(true);
            int number = i + 1;
            bool done = number <= night.nightNumber;
            Image icon = item.transform.Find("Icono").GetComponent<Image>();
            icon.color = done ? doneColor : futureColor;
            TMP_Text day = item.transform.Find("Dia").GetComponent<TMP_Text>();
            day.text = i < dayNames.Length ? dayNames[i] : number.ToString();
            day.color = done ? Color.white : futureColor;
            if (number == night.nightNumber) StartCoroutine(Pop(item.transform, 0.3f, 1.35f));
        }
    }

    private void ShowCash(GameManager.NightResult night)
    {
        int collected = night.Collected;
        SetText(cashHeadline, $"+{night.surplus} € a la deuda");
        SetText(cashTotal, $"Cobrado {collected} €");
        SetText(interestLabel, $"Intereses {night.interest} €");
        SetText(surplusLabel, $"A la deuda {night.surplus} €");
        if (bailLegend != null) bailLegend.SetActive(night.bail > 0);
        SetText(bailLabel, $"Fianzas {night.bail} €");

        if (cashBar != null)
            cashBar.Show(new float[] { night.interest, night.bail, night.surplus },
                         new[] { interestColor, bailColor, surplusColor },
                         Mathf.Max(collected, night.interest + night.bail + night.surplus), 0.2f);
    }

    private void ShowDebt(GameManager gm, GameManager.NightResult night, float barDelay)
    {
        int goal = gm.TotalMoneyGoal;
        int paid = gm.TotalMoney;
        int spent = gm.ItemCost;                                // lo gastado ahora en la tienda
        int before = paid + spent - night.surplus;
        int tonight = Mathf.Max(0, night.surplus - spent);      // se gasta primero lo de esta noche
        int nightsLeft = gm.NightCount - night.nightNumber;

        SetText(debtValue, $"{paid} <size=60%><color=#FFFFFFAA>/ {goal} €</color></size>");
        SetText(debtHint, $"Faltan {Mathf.Max(0, goal - paid)} € · {nightsLeft} {(nightsLeft == 1 ? "noche" : "noches")}");
        SetText(debtNewLabel, spent > 0 ? $"Esta noche +{night.surplus} € (-{spent} €)" : $"Esta noche +{night.surplus} €");
        if (pastLegend != null) pastLegend.SetActive(before > 0);
        if (debtBar != null)
            debtBar.Show(new float[] { paid - tonight, tonight }, new[] { pastDebtColor, surplusColor }, goal, barDelay);

        if (nextNightLabel != null)
        {
            bool hasNext = nightsLeft > 0;
            nextNightLabel.gameObject.SetActive(hasNext);
            if (hasNext)
            {
                NightConfig next = gm.CurrentNight;
                int index = next.nightNumber - 1;
                string day = index >= 0 && index < dayNames.Length ? dayNames[index] : next.nightNumber.ToString();
                nextNightLabel.text = $"<color=#{ColorUtility.ToHtmlStringRGB(doneColor)}>MAÑANA ({day.ToUpper()})</color>   " +
                                      $"intereses {next.moneyGoal} € · hasta {next.maxDeliveries} encargos";
            }
        }
    }

    private void ShowSuspicion(GameManager gm, GameManager.NightResult night)
    {
        int rise = Mathf.Max(0, night.suspicionEnd - night.suspicionStart);
        string change = rise > 0 ? $"  <color=#{ColorUtility.ToHtmlStringRGB(newSuspicionColor)}>+{rise} esta noche</color>" : "  sin cambios esta noche";
        SetText(suspicionValue, $"{night.suspicionEnd} / {gm.MaxSuspicion}{change}");
        if (suspicionBar != null)
            suspicionBar.Show(new float[] { night.suspicionEnd - rise, rise }, new[] { suspicionColor, newSuspicionColor }, gm.MaxSuspicion, 1.4f);
    }

    private IEnumerator ShowOrders(GameManager.NightResult night)
    {
        int delivered = 0, lost = 0;
        foreach (GameManager.OrderResult o in night.orders)
            if (o.outcome == GameManager.OrderOutcome.Delivered) delivered++; else lost++;
        SetText(ordersHeadline, $"{delivered} {(delivered == 1 ? "entregado" : "entregados")} · {lost} {(lost == 1 ? "perdido" : "perdidos")}");
        if (noOrdersLabel != null) noOrdersLabel.gameObject.SetActive(night.orders.Count == 0);
        if (ordersGrid == null || orderTemplate == null) yield break;

        yield return new WaitForSecondsRealtime(0.4f);
        foreach (GameManager.OrderResult o in night.orders)
        {
            GameObject item = Instantiate(orderTemplate, ordersGrid);
            item.SetActive(true);
            FillOrder(item.transform, o);
            StartCoroutine(Pop(item.transform, 0f, 1.25f));
            yield return new WaitForSecondsRealtime(orderStep);
        }
    }

    private void FillOrder(Transform item, GameManager.OrderResult o)
    {
        Image icon = item.Find("Icono").GetComponent<Image>();
        Image badge = item.Find("Insignia").GetComponent<Image>();
        TMP_Text value = item.Find("Valor").GetComponent<TMP_Text>();
        bool delivered = o.outcome == GameManager.OrderOutcome.Delivered;

        int state = delivered || o.outcome == GameManager.OrderOutcome.Broken
            ? Mathf.Clamp(Mathf.RoundToInt((1f - o.integrity) * packageStates.Length), 0, packageStates.Length - 1)
            : 0;
        if (o.outcome == GameManager.OrderOutcome.Broken) state = packageStates.Length - 1;
        icon.sprite = packageStates[state];
        icon.color = delivered ? Color.white : new Color(1f, 1f, 1f, 0.35f);

        Sprite badgeSprite = o.outcome switch
        {
            GameManager.OrderOutcome.Police => policeBadge,
            GameManager.OrderOutcome.Expired => timeBadge,
            GameManager.OrderOutcome.Broken => brokenBadge,
            _ => null,
        };
        badge.gameObject.SetActive(badgeSprite != null);
        badge.sprite = badgeSprite;

        value.text = delivered ? $"+{o.reward} €" : o.outcome switch
        {
            GameManager.OrderOutcome.Police => "Policía",
            GameManager.OrderOutcome.Expired => "Tarde",
            _ => "Roto",
        };
        value.color = delivered ? Color.white : lostTextColor;
    }

    private static IEnumerator Pop(Transform target, float wait, float scale)
    {
        if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
        const float time = 0.3f;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / time;
            target.localScale = Vector3.one * Mathf.Lerp(1f, scale, k * k);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private static void SetText(TMP_Text label, string text)
    {
        if (label != null) label.text = text;
    }
}
