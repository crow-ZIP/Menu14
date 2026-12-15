using UnityEngine;
using UnityEngine.UI;

// Icono del objeto comprado para esta noche, debajo del reloj. Sin objeto, no se ve.
public class NightItemIcon : MonoBehaviour
{
    [SerializeField] private Image icon;

    private NightItem shownItem = NightItem.None;

    private void Awake()
    {
        if (icon == null) icon = GetComponent<Image>();
        icon.enabled = false;
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        NightItem item = gm != null ? gm.OwnedItem : NightItem.None;
        if (item == shownItem) return;

        shownItem = item;
        ShopConfig.Entry entry = gm != null && gm.Shop != null ? gm.Shop.Get(item) : null;
        icon.enabled = entry != null && entry.icon != null;
        if (icon.enabled) icon.sprite = entry.icon;
    }
}
