using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        [Tooltip("Opcional: la etiqueta de precio que hay detrás del texto")]
        public Image priceTag;
        [Tooltip("Opcional: sello que sale encima (comprado, usado anoche)")]
        public GameObject stamp;
        public Image stampBackground;
        public TMP_Text stampLabel;
    }

    [SerializeField] private Card[] cards;
    [SerializeField] private TMP_Text hint;
    [Tooltip("Opcional: el toldo, que se balancea un poco")]
    [SerializeField] private RectTransform awning;
    [SerializeField] private float awningSway = 1.2f;

    [Header("Colores")]
    [SerializeField] private Color normalColor = new Color(0.2f, 0.25f, 0.35f);
    [SerializeField] private Color ownedColor = new Color(0.25f, 0.6f, 0.35f);
    [SerializeField] private Color priceColor = new Color(1f, 0.784f, 0.341f);
    [SerializeField] private Color tooExpensiveColor = new Color(1f, 0.45f, 0.4f);
    [Tooltip("Transparencia del icono y los textos cuando no te llega el dinero")]
    [SerializeField] [Range(0f, 1f)] private float disabledAlpha = 0.4f;
    [SerializeField] private Color ownedStampColor = new Color(0.25f, 0.6f, 0.35f);
    [SerializeField] private Color usedStampColor = new Color(0.7f, 0.22f, 0.19f);

    private GameManager gm;
    private GameObject lastSelected;
    private Color hintColor;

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

        if (hint != null) hintColor = hint.color;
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
            bool usedLastNight = gm.UsedLastNight(card.item);
            bool available = owned || gm.CanBuyItem(card.item);
            float alpha = available ? 1f : disabledAlpha;

            // Siempre interactuable: un botón desactivado no recibe el foco del mando. BuyItem ya comprueba si se puede comprar
            card.button.interactable = true;
            card.background.color = owned ? ownedColor : normalColor;
            card.icon.color = new Color(1f, 1f, 1f, alpha);
            card.title.alpha = alpha;
            card.description.alpha = alpha;

            if (card.priceTag != null)
            {
                card.priceTag.gameObject.SetActive(!owned);
                card.priceTag.color = available ? priceColor : tooExpensiveColor * new Color(1f, 1f, 1f, alpha);
                card.price.text = $"{entry.price} €";
            }
            else
            {
                card.price.text = owned ? "Comprado" : $"{entry.price} €";
                card.price.color = owned ? Color.white : available ? priceColor : tooExpensiveColor;
            }

            if (card.stamp != null)
            {
                card.stamp.SetActive(owned || usedLastNight);
                if (card.stampLabel != null) card.stampLabel.text = owned ? "EN LA MOCHILA" : "LA USASTE ANOCHE";
                if (card.stampBackground != null) card.stampBackground.color = owned ? ownedStampColor : usedStampColor;
            }
        }

        RefreshHint();
    }

    // El aviso explica la tarjeta que tiene el foco (mando, teclado o ratón): por qué no se puede comprar o cómo devolverla
    private void RefreshHint()
    {
        if (hint == null) return;

        hint.color = hintColor;
        hint.text = gm.OwnedItem == NightItem.None ? "Una por noche. Se paga de la deuda pagada" : "Púlsala otra vez para devolverla";

        Card card = FocusedCard();
        ShopConfig.Entry entry = card != null ? gm.Shop.Get(card.item) : null;
        if (entry == null || gm.HasItem(card.item)) return;

        if (gm.CanBuyItem(card.item))
        {
            if (gm.OwnedItem != NightItem.None) hint.text = "Púlsala para cambiarla por la que llevas";
            return;
        }

        hint.color = tooExpensiveColor;
        hint.text = gm.UsedLastNight(card.item)
            ? "No se puede repetir dos noches seguidas"
            : $"Te faltan {entry.price - gm.TotalMoney - gm.ItemCost} € de deuda pagada";
    }

    private Card FocusedCard()
    {
        foreach (Card card in cards)
            if (lastSelected != null && card.button.gameObject == lastSelected) return card;
        return null;
    }

    private void Update()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (gm != null && selected != lastSelected)
        {
            lastSelected = selected;
            RefreshHint();
        }

        if (awning != null)
            awning.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.6f) * awningSway);
    }
}
