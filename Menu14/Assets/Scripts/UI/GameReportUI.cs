using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameReportUI : MonoBehaviour
{
    [Header("La semana (una columna por noche)")]
    [SerializeField] private RectTransform chartRow;
    [Tooltip("Una columna de ejemplo, desactivada, con los hijos Valor (texto), Barra/Relleno (Image), Icono (Image) y Dia (texto)")]
    [SerializeField] private GameObject columnTemplate;
    [SerializeField] private string[] dayNames = { "Mar", "Mié", "Jue", "Vie", "Sáb" };
    [Tooltip("Segundos que tarda cada columna en crecer")]
    [SerializeField] private float growTime = 0.6f;

    [Header("Deuda")]
    [SerializeField] private TMP_Text debtValue;
    [SerializeField] private SegmentBar debtBar;

    [Header("Datos")]
    [SerializeField] private TMP_Text deliveredValue;
    [SerializeField] private TMP_Text lostValue;
    [SerializeField] private TMP_Text earnedValue;
    [SerializeField] private TMP_Text suspicionValue;
    [SerializeField] private SegmentBar suspicionBar;

    [Header("Colores")]
    [SerializeField] private Color debtColor = new Color(0.36f, 0.75f, 0.36f);
    [SerializeField] private Color debtAltColor = new Color(0.27f, 0.6f, 0.3f);
    [SerializeField] private Color failedColor = new Color(0.84f, 0.23f, 0.19f);
    [SerializeField] private Color moonColor = new Color(1f, 0.78f, 0.34f);
    [SerializeField] private Color unplayedColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color suspicionColor = new Color(0.84f, 0.23f, 0.19f);

    private void OnEnable()
    {
        StopAllCoroutines();
        if (columnTemplate != null) columnTemplate.SetActive(false);
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.LastResult == GameManager.GameResult.None) return;
        StartCoroutine(Show(gm));
    }

    private IEnumerator Show(GameManager gm)
    {
        IReadOnlyList<GameManager.NightResult> history = gm.NightHistory;

        int delivered = 0, lost = 0, earned = 0;
        foreach (GameManager.NightResult n in history)
        {
            earned += n.Collected;
            foreach (GameManager.OrderResult o in n.orders)
                if (o.outcome == GameManager.OrderOutcome.Delivered) delivered++; else lost++;
        }
        SetText(deliveredValue, delivered.ToString());
        SetText(lostValue, lost.ToString());
        SetText(earnedValue, $"{earned} €");
        SetText(suspicionValue, $"{gm.Suspicion} <size=60%><color=#FFFFFFAA>/ {gm.MaxSuspicion}</color></size>");
        if (suspicionBar != null)
            suspicionBar.Show(new float[] { gm.Suspicion }, new[] { suspicionColor }, gm.MaxSuspicion, 0.6f);

        SetText(debtValue, $"{gm.TotalMoney} <size=60%><color=#FFFFFFAA>/ {gm.TotalMoneyGoal} €</color></size>");
        if (debtBar != null)
        {
            var values = new List<float>();
            var colors = new List<Color>();
            foreach (GameManager.NightResult n in history)
            {
                if (!n.completed || n.surplus <= 0) continue;
                values.Add(n.surplus);
                colors.Add(values.Count % 2 == 1 ? debtColor : debtAltColor);
            }
            // Lo gastado en la tienda se descuenta de las últimas noches, para que la barra cuadre con la deuda pagada
            float spent = -gm.TotalMoney;
            foreach (float v in values) spent += v;
            for (int i = values.Count - 1; i >= 0 && spent > 0f; i--)
            {
                float cut = Mathf.Min(values[i], spent);
                values[i] -= cut;
                spent -= cut;
            }
            if (values.Count == 0) { values.Add(0f); colors.Add(debtColor); }
            debtBar.Show(values, colors, gm.TotalMoneyGoal, 0.3f);
        }

        yield return BuildChart(gm, history);
    }

    private IEnumerator BuildChart(GameManager gm, IReadOnlyList<GameManager.NightResult> history)
    {
        if (chartRow == null || columnTemplate == null) yield break;
        for (int i = chartRow.childCount - 1; i >= 0; i--)
        {
            Transform child = chartRow.GetChild(i);
            if (child.gameObject != columnTemplate) Destroy(child.gameObject);
        }

        float top = 1f;
        foreach (GameManager.NightResult n in history)
            top = Mathf.Max(top, n.completed ? n.surplus : n.earned);

        var fills = new List<RectTransform>();
        var heights = new List<float>();
        for (int i = 0; i < gm.NightCount; i++)
        {
            GameObject column = Instantiate(columnTemplate, chartRow);
            column.SetActive(true);
            GameManager.NightResult n = i < history.Count ? history[i] : null;

            TMP_Text value = column.transform.Find("Valor").GetComponent<TMP_Text>();
            Image fill = column.transform.Find("Barra/Relleno").GetComponent<Image>();
            Image moon = column.transform.Find("Icono").GetComponent<Image>();
            TMP_Text day = column.transform.Find("Dia").GetComponent<TMP_Text>();
            day.text = i < dayNames.Length ? dayNames[i] : (i + 1).ToString();

            if (n == null)
            {
                value.text = "";
                fill.gameObject.SetActive(false);
                moon.color = unplayedColor;
                day.color = unplayedColor;
                continue;
            }

            moon.color = n.completed ? moonColor : failedColor;
            day.color = Color.white;
            fill.color = n.completed ? debtColor : failedColor;
            value.text = n.completed ? $"+{n.surplus}" : $"{n.earned}/{n.interest}";
            value.color = n.completed ? Color.white : failedColor;
            fills.Add(fill.rectTransform);
            heights.Add(Mathf.Clamp01((n.completed ? n.surplus : n.earned) / top));
            fill.rectTransform.anchorMax = new Vector2(1f, 0f);
        }

        yield return new WaitForSecondsRealtime(0.3f);
        for (float t = 0f; t < growTime; t += Time.unscaledDeltaTime)
        {
            float k = t / growTime;
            k = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < fills.Count; i++) fills[i].anchorMax = new Vector2(1f, heights[i] * k);
            yield return null;
        }
        for (int i = 0; i < fills.Count; i++) fills[i].anchorMax = new Vector2(1f, heights[i]);
    }

    private static void SetText(TMP_Text label, string text)
    {
        if (label != null) label.text = text;
    }
}
