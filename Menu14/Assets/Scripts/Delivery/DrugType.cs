using UnityEngine;

[CreateAssetMenu(fileName = "Droga", menuName = "Game/Drug Type")]
public class DrugType : ScriptableObject
{
    [Tooltip("Cómo la llaman en la calle")]
    public string streetName = "María";
    [Tooltip("El plato de la carta que hace de tapadera")]
    public string coverName = "Rollito de primavera";
    [Tooltip("Color de la etiqueta en la pantalla de pedidos")]
    public Color tagColor = new Color(0.45f, 0.78f, 0.35f);

    [Tooltip("Icono del encargo de entero a destrozado: 100 %, 75 %, 50 % y 25 %")]
    public Sprite[] icons = new Sprite[4];

    [Tooltip("Frases para la pantalla de pedidos. Cada encargo saca una al azar")]
    [TextArea(2, 4)] public string[] blurbs;

    public Sprite Icon(int state)
    {
        if (icons == null || icons.Length == 0) return null;
        return icons[Mathf.Clamp(state, 0, icons.Length - 1)];
    }

    public string RandomBlurb() => blurbs != null && blurbs.Length > 0 ? blurbs[Random.Range(0, blurbs.Length)] : "";
}
