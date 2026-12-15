using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tienda del resumen entre noches (escena NightSummary). Se puede llevar un solo objeto para la noche siguiente.
/// Pulsar otro objeto lo cambia, y pulsar el comprado lo devuelve. Precios y textos: Data/ShopConfig.
/// </summary>
public class ShopUI : MonoBehaviour
{
    [System.Serializable]
    public class Card
    {
        public NightItem item;
        public Button button;
        public Image background;
        public Image icon;
        public TMP_Text title;
        public TMP_Text description;
        public TMP_Text price;
    }

    [SerializeField] private Card[] cards;
    [SerializeField] private TMP_Text hint;

    [Header("Colores")]
    [SerializeField] private Color normalColor = new Color(0.2f, 0.25f, 0.35f);
    [SerializeField] private Color ownedColor = new Color(0.25f, 0.6f, 0.35f);
    [SerializeField] private Color priceColor = new Color(1f, 0.784f, 0.341f);
    [SerializeField] private Color tooExpensiveColor = new Color(1f, 0.45f, 0.4f);
    [Tooltip("Transparencia del icono y los textos cuando no te llega el dinero")]
    [SerializeField] [Range(0f, 1f)] private float disabledAlpha = 0.4f;

    private GameManager gm;

    private IEnumerator Start()
    {
        while (GameManager.Instance == null) yield return null;
        gm = GameManager.Instance;
        if (gm.Shop == null)
        {
            Debug.LogWarning("GameManager sin ShopConfig: la tienda no se muestra");
            gameObject.SetActive(false);
            yield break;
        }

        foreach (Card card in cards)
        {
            ShopConfig.Entry entry = gm.Shop.Get(card.item);
            card.button.gameObject.SetActive(entry != null);
            if (entry == null) continue;
            card.icon.sprite = entry.icon;
            card.title.text = entry.displayName;
            card.description.text = entry.description;
            card.button.onClick.AddListener(() => Toggle(card.item));
        }

        gm.OnMoneyChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (gm != null) gm.OnMoneyChanged -= Refresh;
    }

    private void Toggle(NightItem item)
    {
        if (gm.HasItem(item)) gm.ReturnItem();
        else gm.BuyItem(item);
    }

    private void Refresh()
    {
        foreach (Card card in cards)
        {
            ShopConfig.Entry entry = gm.Shop.Get(card.item);
            if (entry == null) continue;

            bool owned = gm.HasItem(card.item);
            bool available = owned || gm.CanBuyItem(card.item);
            float alpha = available ? 1f : disabledAlpha;

            card.button.interactable = available;
            card.background.color = owned ? ownedColor : normalColor;
            card.icon.color = new Color(1f, 1f, 1f, alpha);
            card.title.alpha = alpha;
            card.description.alpha = alpha;
            card.price.text = owned ? "Comprado" : $"{entry.price} €";
            card.price.color = owned ? Color.white : available ? priceColor : tooExpensiveColor;
        }

        if (hint != null)
            hint.text = gm.OwnedItem == NightItem.None ? "Elige uno. Se resta de la deuda pagada" : "Púlsalo otra vez para devolverlo";
    }
}
