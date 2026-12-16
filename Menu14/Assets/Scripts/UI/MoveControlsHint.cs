using TMPro;
using UnityEngine;

/// <summary>
/// Enseña las teclas de movimiento (W A S D) con el texto "Moverse" debajo cuando se cierran
/// las pantallas de tutorial de la primera noche (TutorialTopic.Intro).
/// El estilo y el tiempo en pantalla están en ControlsHint. Ponlo en un objeto vacío del HUD y colócalo donde quieras.
/// </summary>
public class MoveControlsHint : ControlsHint
{
    [Header("Texto de las teclas")]
    [Tooltip("Lo que se lee debajo de las teclas")]
    [SerializeField] private string labelText = "Moverse";
    [Tooltip("Separación entre las teclas y el texto")]
    [SerializeField] private float labelGap = 6f;

    private void OnEnable() => TutorialUI.Closed += HandleTutorialClosed;
    private void OnDisable() => TutorialUI.Closed -= HandleTutorialClosed;

    private void HandleTutorialClosed(TutorialTopic topic)
    {
        if (topic == TutorialTopic.Intro) Show();
    }

    // W arriba, A S D debajo y el texto debajo de todo
    protected override void Build()
    {
        float step = keySize + spacing;
        float keysHeight = 2f * keySize + spacing;
        float labelHeight = labelSize * 1.3f;
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(3f * keySize + 2f * spacing, keysHeight + labelGap + labelHeight);

        if (InputHint.UsingGamepad)
        {
            MakeKey(InputHint.Glyph("stick_izq"), new Vector2((rect.sizeDelta.x - keySize) * 0.5f, -(keysHeight - keySize) * 0.5f), keySize);
        }
        else
        {
            MakeKey("W", new Vector2(step, 0f), keySize);
            MakeKey("A", new Vector2(0f, -step), keySize);
            MakeKey("S", new Vector2(step, -step), keySize);
            MakeKey("D", new Vector2(2f * step, -step), keySize);
        }

        if (string.IsNullOrEmpty(labelText)) return;
        TMP_Text label = MakeLabel(labelText, TextAlignmentOptions.Top);
        var labelRect = (RectTransform)label.transform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.offsetMin = new Vector2(-40f, -(keysHeight + labelGap + labelHeight));
        labelRect.offsetMax = new Vector2(40f, -(keysHeight + labelGap));
    }
}
