using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Una fila de la pantalla de pedidos del restaurante: el texto del encargo y su botón Aceptar.
/// La crea OrderScreenUI copiando la fila plantilla.
/// </summary>
public class OrderRowUI : MonoBehaviour
{
    public TMP_Text label;
    public Button acceptButton;

    [Header("Tarjeta")]
    public Image icon;
    public TMP_Text ticketLabel;
    public Image drugTag;
    public TMP_Text drugLabel;
    public TMP_Text coverLabel;
    public TMP_Text blurbLabel;
    public TMP_Text customerLabel;
    public TMP_Text routeLabel;
    public TMP_Text rewardLabel;
}
