using UnityEngine;

// Objetos que se compran entre noches. Solo se puede llevar uno y dura la noche siguiente.
public enum NightItem { None, Helmet, Mask, Suspension }

[CreateAssetMenu(fileName = "ShopConfig", menuName = "Game/Shop Config")]
public class ShopConfig : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public NightItem item;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("Se resta de la deuda ya pagada")]
        [Min(0)] public int price = 150;
    }

    public Entry[] items;

    [Header("Máscara")]
    [Tooltip("Cuántas veces más tarda un policía en pillarte con la máscara (4 = de 0,5 s a 2 s)")]
    [Min(1f)] public float maskDetectFactor = 4f;

    public Entry Get(NightItem item)
    {
        if (item == NightItem.None || items == null) return null;
        foreach (Entry entry in items)
            if (entry.item == item) return entry;
        return null;
    }
}
