using UnityEngine;

/// <summary>
/// Colores del móvil (tono lima) y un par de utilidades que usan los scripts del móvil.
/// Si quieres cambiar un color en todo el móvil, cámbialo aquí y vuelve a lanzar
/// Tools > Móvil > Montar interfaz nueva.
/// </summary>
public static class PhoneTheme
{
    public static readonly Color Frame = Hex("05060B");        // carcasa
    public static readonly Color Screen = Hex("E6EDC2");       // fondo de la pantalla
    public static readonly Color Card = Hex("F7F9E8");         // tarjetas
    public static readonly Color Track = Hex("DCE3B4");        // fondo de las barras
    public static readonly Color Text = Hex("20250F");
    public static readonly Color TextMuted = Hex("6B7150");
    public static readonly Color TabInactive = Hex("8A9068");

    public static readonly Color Amber = Hex("E0A21E");
    public static readonly Color AmberText = Hex("7A5200");
    public static readonly Color Green = Hex("4E9A3A");
    public static readonly Color GreenText = Hex("3B7A2A");
    public static readonly Color Red = Hex("D63B30");
    public static readonly Color RedText = Hex("A8261D");
    public static readonly Color Blue = Hex("3E6FD0");
    public static readonly Color BlueText = Hex("244E9E");

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // Para usarlo en texto enriquecido: <color=#...>
    public static string ToHex(Color color) => ColorUtility.ToHtmlStringRGB(color);

    // "1:42"
    public static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return $"{s / 60}:{s % 60:00}";
    }

    /// <summary>
    /// Barra hecha con un hijo estirado de izquierda a derecha: 0 = vacía, 1 = llena.
    /// Se hace así y no con Image Filled porque con Filled las esquinas redondas se deforman.
    /// </summary>
    public static void SetFill(RectTransform fill, float amount)
    {
        if (fill == null) return;
        amount = Mathf.Clamp01(amount);
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(amount, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        bool visible = amount > 0.001f;
        if (fill.gameObject.activeSelf != visible) fill.gameObject.SetActive(visible);
    }
}
