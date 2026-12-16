using UnityEngine;

/// <summary>
/// Aviso del patinete: la primera vez que el jugador se sube en la partida (primera noche), enseña
///   [W]      Acelerar
///   [S]      Frenar / marcha atrás
///   [A] [D]  Girar
/// El estilo y el tiempo en pantalla están en ControlsHint. Ponlo en un objeto vacío del HUD y colócalo donde quieras.
/// </summary>
public class ScooterControlsHint : ControlsHint
{
    [Header("Textos")]
    [SerializeField] private string accelerateText = "Acelerar";
    [SerializeField] private string brakeText = "Frenar / marcha atrás";
    [SerializeField] private string steerText = "Girar";
    [Tooltip("Separación entre las teclas y su texto")]
    [SerializeField] private float labelGap = 14f;

    private bool shown;

    private void OnEnable() => ScooterMount.Mounted += HandleMounted;
    private void OnDisable() => ScooterMount.Mounted -= HandleMounted;

    private void HandleMounted()
    {
        GameManager gm = GameManager.Instance;
        if (shown || gm == null || gm.CurrentNightIndex != 0) return;   // solo la primera vez de la partida
        shown = true;
        Show();
    }

    protected override void Build()
    {
        if (InputHint.UsingGamepad)
            BuildRows(labelGap,
                new Row(accelerateText, InputHint.Glyph("R2")),
                new Row(brakeText, InputHint.Glyph("L2")),
                new Row(steerText, InputHint.Glyph("stick_izq")));
        else
            BuildRows(labelGap,
                new Row(accelerateText, "W"),
                new Row(brakeText, "S"),
                new Row(steerText, "A", "D"));
    }
}
