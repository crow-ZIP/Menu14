using UnityEngine;

[CreateAssetMenu(fileName = "DeliveryConfig", menuName = "Game/Delivery Config")]
public class DeliveryConfig : ScriptableObject
{
    [Header("Pantalla de encargos")]
    [Tooltip("Ofertas que se ven a la vez en la pantalla del PC")]
    [Min(1)] public int offersOnScreen = 3;

    [Header("Pago")]
    [Tooltip("Lo que paga un encargo aunque esté al lado del restaurante (antes del multiplicador de la noche)")]
    public int baseReward = 40;
    [Tooltip("€ extra por cada metro de recorrido desde el restaurante")]
    public float rewardPerMeter = 0.8f;
    [Tooltip("El pago se redondea a múltiplos de esto")]
    [Min(1)] public int rewardRounding = 5;

    [Header("Tiempo de cada encargo")]
    [Tooltip("Segundos que tiene cualquier encargo, esté donde esté")]
    public float baseTime = 30f;
    [Tooltip("Segundos extra por cada metro de recorrido desde el restaurante")]
    public float secondsPerMeter = 0.5f;
    [Tooltip("El tiempo se redondea a múltiplos de esto")]
    [Min(1)] public int timeRounding = 5;

    [Header("A pie con el encargo")]
    [Tooltip("Segundos de margen andando con el encargo antes de que salga el aviso. Hasta entonces no cuenta nada")]
    [Min(0f)] public float onFootWarningDelay = 3f;
    [Tooltip("Segundos andando con el encargo fuera de las zonas seguras, después del margen, para que suba la sospecha")]
    [Min(1f)] public float onFootInterval = 10f;
    [Tooltip("Sospecha que sube cada vez que se cumple ese tiempo")]
    public int onFootSuspicion = 10;
    [Tooltip("Radio (m) alrededor del cliente en el que puedes bajarte del patinete sin que cuente")]
    public float customerSafeRadius = 6f;

    [Header("Fin de la noche")]
    [Tooltip("Segundos entre que acaba la noche y sale el resumen")]
    public float nightEndDelay = 2f;

    [Header("Mercancía")]
    [Tooltip("Lo que puede llevar un encargo. Se elige una al azar para cada uno")]
    public DrugType[] drugs;

    [Header("Clientes")]
    public string[] customerNames =
    {
        "Ana", "Luis", "Marta", "Pepe", "Lucía", "Toni", "Carmen", "Vicent", "Amparo", "Rubén",
        "Nuria", "Paco", "Rosa", "Iván", "Elena", "Jordi", "Sara", "Quique", "Laura", "Manolo",
    };
}
