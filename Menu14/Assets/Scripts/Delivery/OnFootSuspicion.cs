using UnityEngine;

public class OnFootSuspicion : MonoBehaviour
{
    [SerializeField] DeliveryConfig config;

    [Header("Zona segura del restaurante")]
    [Tooltip("Puerta del restaurante, en coordenadas del mundo")]
    [SerializeField] Vector3 restaurantDoor = new Vector3(-48f, 0.15f, 38.5f);
    [Tooltip("Radio (m) alrededor de la puerta. No debe llegar al patio de detrás del restaurante")]
    [SerializeField] float restaurantRadius = 8f;
    [Tooltip("El interior del restaurante, en coordenadas del mundo. También cuenta como zona segura")]
    [SerializeField] Bounds restaurantInterior = new Bounds(new Vector3(-48f, 2.4f, 43.5f), new Vector3(11.4f, 5f, 9.4f));

    public static event System.Action<float, int> StartedCounting;

    DeliveryPoint[] deliveryPoints;
    DeliveryRequest warnedOrder;
    float timeOnFoot;   // negativo durante el margen, antes del aviso

    void OnEnable() => ResetTimer();

    void ResetTimer() => timeOnFoot = config != null ? -config.onFootWarningDelay : 0f;

    void Start()
    {
        deliveryPoints = FindObjectsByType<DeliveryPoint>(FindObjectsSortMode.None);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || config == null || gm.IsLoading || gm.IsGameOver) return;

        if (!gm.HasActiveOrder || InSafeZone(transform.position, gm.ActiveOrder))
        {
            ResetTimer();
            return;
        }

        timeOnFoot += Time.deltaTime;
        if (timeOnFoot < 0f) return;   // aún en el margen: ni aviso ni penalización

        if (warnedOrder != gm.ActiveOrder)
        {
            warnedOrder = gm.ActiveOrder;
            Notifications.Show("Andar con el encargo llama la atención: vuelve al patinete", NoticeKind.Warning);
            StartedCounting?.Invoke(config.onFootInterval, config.onFootSuspicion);
        }

        if (timeOnFoot < config.onFootInterval) return;

        timeOnFoot -= config.onFootInterval;
        AudioManager.Play(Sfx.Detected);
        Notifications.Show($"+{config.onFootSuspicion} de sospecha: te han visto a pie con el encargo", NoticeKind.Bad);
        gm.AddSuspicion(config.onFootSuspicion);
    }

    bool InSafeZone(Vector3 position, DeliveryRequest order)
    {
        if (restaurantInterior.Contains(new Vector3(position.x, restaurantInterior.center.y, position.z))) return true;
        if (FlatDistance(position, restaurantDoor) <= restaurantRadius) return true;

        foreach (DeliveryPoint point in deliveryPoints)
            if (point != null && point.destinationId == order.destinationId)
                return FlatDistance(position, point.transform.position) <= config.customerSafeRadius;
        return false;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.4f);
        DrawCircle(restaurantDoor, restaurantRadius);
        Gizmos.DrawWireCube(restaurantInterior.center, restaurantInterior.size);

        if (config == null) return;
        Gizmos.color = new Color(1f, 0.8f, 0.2f);
        foreach (DeliveryPoint point in FindObjectsByType<DeliveryPoint>(FindObjectsSortMode.None))
            DrawCircle(point.transform.position, config.customerSafeRadius);
    }

    static void DrawCircle(Vector3 center, float radius)
    {
        const int Segments = 48;
        Vector3 previous = center + new Vector3(radius, 0.2f, 0f);
        for (int i = 1; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, 0.2f, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
