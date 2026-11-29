using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Las dos tarjetas pequeñas de la página Pedidos: los intereses de la noche (con barra)
/// y la sospecha (con una rayita por punto). Sustituye a MoneyHUD y SuspicionHUD en el móvil.
/// </summary>
public class PhoneStatsUI : MonoBehaviour
{
    [Header("Intereses de la noche")]
    [SerializeField] private TMP_Text interestValue;
    [SerializeField] private RectTransform interestFill;
    [SerializeField] private Image interestFillImage;

    [Header("Sospecha")]
    [SerializeField] private TMP_Text suspicionValue;
    [Tooltip("Una rayita de ejemplo dentro de un Horizontal Layout Group. Se copia una por cada punto de sospecha")]
    [SerializeField] private Image suspicionPip;
    [Tooltip("Si la sospecha máxima es muy alta, no se pintan más rayitas que estas")]
    [SerializeField] private int maxPips = 10;

    private readonly List<Image> pips = new List<Image>();

    private IEnumerator Start()
    {
        // Igual que los otros HUD: esperar a que exista el GameManager
        while (GameManager.Instance == null) yield return null;

        BuildPips(GameManager.Instance.MaxSuspicion);
        GameManager.Instance.OnMoneyChanged += RefreshMoney;
        GameManager.Instance.OnSuspicionChanged += RefreshSuspicion;
        RefreshMoney();
        RefreshSuspicion(GameManager.Instance.Suspicion);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnMoneyChanged -= RefreshMoney;
        GameManager.Instance.OnSuspicionChanged -= RefreshSuspicion;
    }

    private void RefreshMoney()
    {
        GameManager gm = GameManager.Instance;
        int money = gm.NightMoney;
        int goal = gm.NightGoal;
        bool paid = gm.NightInterestPaid;

        if (interestValue != null)
        {
            interestValue.text = ValueText(money, $" / {goal} €");
            interestValue.color = paid ? PhoneTheme.GreenText : PhoneTheme.Text;
        }
        PhoneTheme.SetFill(interestFill, goal > 0 ? (float)money / goal : 1f);
        if (interestFillImage != null) interestFillImage.color = paid ? PhoneTheme.Green : PhoneTheme.Amber;
    }

    private void RefreshSuspicion(int value)
    {
        int max = GameManager.Instance.MaxSuspicion;
        if (suspicionValue != null) suspicionValue.text = ValueText(value, $" / {max}");

        // Si hay más puntos que rayitas, cada rayita vale varios puntos
        float perPip = pips.Count > 0 && max > 0 ? (float)max / pips.Count : 1f;
        for (int i = 0; i < pips.Count; i++)
            pips[i].color = value >= (i + 1) * perPip - 0.01f ? PhoneTheme.Red : PhoneTheme.Track;
    }

    private void BuildPips(int max)
    {
        if (suspicionPip == null) return;

        int count = Mathf.Clamp(max, 1, Mathf.Max(1, maxPips));
        pips.Add(suspicionPip);
        for (int i = 1; i < count; i++)
            pips.Add(Instantiate(suspicionPip, suspicionPip.transform.parent));
    }

    // "320" en grande y " / 500 €" más pequeño y gris
    private static string ValueText(int value, string rest) =>
        $"{value}<size=65%><color=#{PhoneTheme.ToHex(PhoneTheme.TextMuted)}>{rest}</color></size>";
}
