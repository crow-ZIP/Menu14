using System.Collections;
using UnityEngine;

public class MapPrewarm : MonoBehaviour
{
    [Tooltip("La página del mapa del móvil. Si se deja vacío, se busca entre los hijos")]
    [SerializeField] private PhoneMapUI map;
    [Tooltip("Centro del barrio")]
    [SerializeField] private Vector3 cityCenter = new Vector3(0f, 0f, 4f);
    [Tooltip("Metros del centro al borde: tiene que caber todo el barrio")]
    [SerializeField] private float cityHalfSize = 100f;
    [Tooltip("Fotogramas que espera a que aparezcan los coches, la policía y los obstáculos de la noche")]
    [SerializeField] private int waitFrames = 2;

    private IEnumerator Start()
    {
        if (map == null) map = GetComponentInChildren<PhoneMapUI>(true);
        if (map == null) yield break;
        for (int i = 0; i < waitFrames; i++) yield return null;
        map.Prewarm(cityCenter, cityHalfSize);
    }
}
