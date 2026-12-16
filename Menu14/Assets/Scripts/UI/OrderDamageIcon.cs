using UnityEngine;
using UnityEngine.UI;

public class OrderDamageIcon : MonoBehaviour
{
    [SerializeField] private Image icon;
    [Tooltip("De entero a destrozado: 100 %, 75 %, 50 % y 25 %. Con el encargo al 0 % el icono desaparece")]
    [SerializeField] private Sprite[] states;
    [Tooltip("Cuánto crece el icono al cambiar de estado")]
    [SerializeField] private float popScale = 1.3f;
    [Tooltip("Segundos que tarda en volver a su tamaño")]
    [SerializeField] private float popTime = 0.3f;

    private int shownState = -1;
    private DeliveryRequest shownOrder;
    private float popTimer;

    private void Awake()
    {
        if (icon == null) icon = GetComponent<Image>();
        icon.enabled = false;
    }

    private Sprite SpriteFor(DeliveryRequest order, int state)
    {
        Sprite custom = order != null && order.drug != null ? order.drug.Icon(state) : null;
        return custom != null ? custom : states[state];
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        int state = -1;
        if (gm != null && gm.HasActiveOrder && gm.OrderIntegrity > 0.001f && states != null && states.Length > 0)
            state = Mathf.Clamp(Mathf.RoundToInt((1f - gm.OrderIntegrity) * states.Length), 0, states.Length - 1);

        DeliveryRequest order = gm != null ? gm.ActiveOrder : null;
        if (state != shownState || order != shownOrder)
        {
            shownOrder = order;
            if (state > shownState && shownState >= 0) popTimer = popTime;
            shownState = state;
            icon.enabled = state >= 0;
            if (state >= 0) icon.sprite = SpriteFor(order, state);
        }

        if (popTimer > 0f) popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
        float t = popTime > 0f ? popTimer / popTime : 0f;
        icon.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, t * t);
    }
}
