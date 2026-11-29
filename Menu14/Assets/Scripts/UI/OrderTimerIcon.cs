using UnityEngine;
using UnityEngine.UI;

public class OrderTimerIcon : MonoBehaviour
{
    [Tooltip("Lo que se enciende y se apaga: el cronómetro entero")]
    [SerializeField] private GameObject content;
    [Tooltip("Imagen en modo Filled / Radial 360: se vacía a medida que se acaba el tiempo del encargo")]
    [SerializeField] private Image fill;
    [SerializeField] private DeliveryTimer timer;
    [SerializeField] private Color fillColor = new Color(0.88f, 0.69f, 0.29f);
    [SerializeField] private Color warningColor = new Color(0.84f, 0.23f, 0.19f);
    [Tooltip("Por debajo de estos segundos, el cronómetro se pone del color de aviso")]
    [SerializeField] private float warningTime = 20f;

    private void Start()
    {
        if (timer == null) timer = FindFirstObjectByType<DeliveryTimer>();
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        bool show = gm != null && gm.HasActiveOrder && gm.OrderIntegrity > 0.001f
                    && timer != null && timer.IsRunning && gm.ActiveOrder.timeLimit > 0f;
        if (content != null && content.activeSelf != show) content.SetActive(show);
        if (!show || fill == null) return;

        fill.fillAmount = Mathf.Clamp01(timer.TimeLeft / gm.ActiveOrder.timeLimit);
        fill.color = timer.TimeLeft <= warningTime ? warningColor : fillColor;
    }
}
