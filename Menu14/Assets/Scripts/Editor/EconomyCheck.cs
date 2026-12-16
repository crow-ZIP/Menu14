using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EconomyCheck
{
    const string PersistentPath = "Assets/Scenes/Persistent.unity";
    const string CityPath = "Assets/Scenes/City.unity";

    [MenuItem("Menú 14/Comprobar economía de las noches")]
    static void Run()
    {
        string report = BuildReport(out bool ok);
        if (ok) Debug.Log(report);
        else Debug.LogWarning(report);
        EditorUtility.DisplayDialog("Economía de las noches", report, "Vale");
    }

    public static string BuildReport(out bool ok)
    {
        ok = false;
        var opened = new List<Scene>();
        try
        {
            GameManager gm = Find<GameManager>(PersistentPath, opened);
            OrderPickup pickup = Find<OrderPickup>(CityPath, opened);
            if (gm == null || pickup == null)
                return "No encuentro el GameManager (Persistent) o el estante de recogida (City).";

            var so = new SerializedObject(gm);
            var config = (DeliveryConfig)so.FindProperty("deliveryConfig").objectReferenceValue;
            int debt = so.FindProperty("totalMoneyGoal").intValue;
            var nightsProp = so.FindProperty("nights");
            var nights = new List<NightConfig>();
            for (int i = 0; i < nightsProp.arraySize; i++)
                nights.Add((NightConfig)nightsProp.GetArrayElementAtIndex(i).objectReferenceValue);

            List<float> distances = Object.FindObjectsByType<DeliveryPoint>(FindObjectsSortMode.None)
                .Select(p => OrderGenerator.RouteDistance(pickup.transform.position, p.transform.position))
                .OrderByDescending(d => d).ToList();
            float averageDistance = distances.Average();

            var report = new StringBuilder();
            report.AppendLine($"Deuda: {debt} €. {distances.Count} puntos de entrega, entre {distances.Last():0} y {distances.First():0} m.");
            report.AppendLine("Máximo = los encargos más lejanos, todos intactos. Media = encargos a distancia media.");
            report.AppendLine();

            var shop = (ShopConfig)so.FindProperty("shopConfig").objectReferenceValue;
            int price = CheapestPrice(shop);

            int maxTotal = 0, averageTotal = 0, maxBeforeLast = 0;
            int buyMaxTotal = 0, buyAverageTotal = 0, buyMaxBeforeLast = 0;
            for (int i = 0; i < nights.Count; i++)
            {
                NightConfig night = nights[i];
                int deliveries = Mathf.Min(night.maxDeliveries, distances.Count);
                int best = Best(config, night, distances, deliveries);
                int average = deliveries * OrderGenerator.Reward(config, night, averageDistance);
                int maxSurplus = Mathf.Max(0, best - night.moneyGoal);
                int averageSurplus = Mathf.Max(0, average - night.moneyGoal);
                maxTotal += maxSurplus;
                averageTotal += averageSurplus;
                if (i < nights.Count - 1) maxBeforeLast = maxTotal;

                bool canBuy = i > 0 && price > 0;
                float bonus = canBuy ? night.rewardBonusWithItem : 0f;
                int buyBest = Best(config, night, distances, deliveries, bonus);
                int buyAverage = deliveries * OrderGenerator.Reward(config, night, averageDistance, bonus);
                int cost = canBuy ? price : 0;
                buyMaxTotal += Mathf.Max(0, buyBest - night.moneyGoal) - cost;
                buyAverageTotal += Mathf.Max(0, buyAverage - night.moneyGoal) - cost;
                if (i < nights.Count - 1) buyMaxBeforeLast = buyMaxTotal;

                report.AppendLine($"Noche {night.nightNumber}: x{night.rewardMultiplier:0.##}, {deliveries} encargos, " +
                                  $"{OrderGenerator.Reward(config, night, distances.Last())}-{OrderGenerator.Reward(config, night, distances.First())} € cada uno, " +
                                  $"intereses {night.moneyGoal} €. A la deuda: máx. {maxSurplus} €, media {averageSurplus} €. " +
                                  $"Acumulado: máx. {maxTotal} €, media {averageTotal} €.");
                if (canBuy)
                    report.AppendLine($"   Comprando ({price} €): encargos +{night.rewardBonusWithItem:P0}. " +
                                      $"Acumulado: máx. {buyMaxTotal} €, media {buyAverageTotal} €.");
            }

            bool earlyWinImpossible = maxBeforeLast < debt && buyMaxBeforeLast < debt;
            bool reachableAtEnd = averageTotal >= debt && buyAverageTotal >= debt;
            report.AppendLine();
            report.AppendLine(earlyWinImpossible
                ? $"OK: antes de la última noche se puede pagar como mucho {maxBeforeLast} € sin comprar y {buyMaxBeforeLast} € comprando todas las noches, de {debt} €."
                : $"ERROR: se puede pagar la deuda antes de la última noche (sin comprar {maxBeforeLast} €, comprando {buyMaxBeforeLast} €, de {debt} €).");
            report.AppendLine(reachableAtEnd
                ? $"OK: jugando a distancia media se llega a {averageTotal} € sin comprar y a {buyAverageTotal} € comprando todas las noches."
                : $"AVISO: jugando a distancia media se llega a {averageTotal} € sin comprar y a {buyAverageTotal} € comprando, de {debt} €.");
            report.AppendLine($"Comprar todas las noches cambia el final, a distancia media, en {buyAverageTotal - averageTotal:+#;-#;0} €.");

            ok = earlyWinImpossible && reachableAtEnd;
            return report.ToString();
        }
        finally
        {
            foreach (Scene scene in opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static int Best(DeliveryConfig config, NightConfig night, List<float> distances, int deliveries, float bonus = 0f) =>
        distances.Take(deliveries).Sum(d => OrderGenerator.Reward(config, night, d, bonus));

    static int CheapestPrice(ShopConfig shop)
    {
        if (shop == null || shop.items == null || shop.items.Length == 0) return 0;
        return shop.items.Min(e => e.price);
    }

    static T Find<T>(string scenePath, List<Scene> opened) where T : Object
    {
        T found = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (found != null) return found;
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        opened.Add(scene);
        return Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }
}
