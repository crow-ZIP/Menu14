using UnityEngine;

public class DeliveryPoint : MonoBehaviour
{
    public string destinationId = "Entrega1";

    [Tooltip("Nombre que se ve en el móvil: \"Calle del Olmo\", \"Plaza del Mercado\"... Vacío = se usa el Destination Id")]
    public string displayName;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? destinationId : displayName;

    [Tooltip("Opcional: hijo que se enciende cuando este es el destino del pedido actual (sin collider)")]
    public GameObject marker;

    void Update()
    {
        if (marker == null) return;

        var gm = GameManager.Instance;
        bool isTarget = gm != null && gm.HasActiveOrder
                        && gm.ActiveOrder.destinationId == destinationId;

        if (marker.activeSelf != isTarget) marker.SetActive(isTarget);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!PlayerLocator.IsPlayer(other)) return;

        var gm = GameManager.Instance;
        if (gm == null || !gm.HasActiveOrder) return;

        if (gm.ActiveOrder.destinationId == destinationId)
        {
            Debug.Log($"¡Entregado a {gm.ActiveOrder.customerName}!");
            gm.CompleteOrder();
        }
        else
        {
            AudioManager.Play(Sfx.WrongDestination);
            Notifications.Show("Este no es el destino: mira el mapa del móvil", NoticeKind.Warning);
        }
    }
}
