using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Aviso del móvil: cuando se recoge el primer encargo del estante en la primera noche, enseña
///   [Tab]  Ver pedido y mapa
///   [Q]    Cambiar página
/// Las teclas salen de Player/Phone y Player/Next, así que si cambias los controles se actualizan solas.
/// El estilo y el tiempo en pantalla están en ControlsHint. Ponlo en un objeto vacío del HUD y colócalo donde quieras.
/// </summary>
public class PhoneControlsHint : ControlsHint
{
    [Header("Textos")]
    [SerializeField] private string openText = "Ver pedido y mapa";
    [SerializeField] private string switchText = "Cambiar página";
    [Tooltip("Separación entre las teclas y su texto")]
    [SerializeField] private float labelGap = 14f;

    private bool shown;

    private void OnEnable() => OrderPickup.PickedUp += HandlePickedUp;
    private void OnDisable() => OrderPickup.PickedUp -= HandlePickedUp;

    private void HandlePickedUp()
    {
        GameManager gm = GameManager.Instance;
        if (shown || gm == null || gm.CurrentNightIndex != 0) return;   // solo el primer encargo de la partida
        shown = true;
        Show();
    }

    protected override void Build()
    {
        string openKey = InputHint.KeyName(InputSystem.actions.FindAction("Player/Phone"), "Tab");
        string switchKey = InputHint.KeyName(InputSystem.actions.FindAction("Player/Next"), "Q");

        if (InputHint.UsingGamepad)
            BuildRows(labelGap,
                new Row(openText, openKey),
                new Row(switchText, InputHint.KeyName(InputSystem.actions.FindAction("Player/Previous"), "Q"), switchKey));
        else
            BuildRows(labelGap,
                new Row(openText, openKey),
                new Row(switchText, switchKey));
    }
}
