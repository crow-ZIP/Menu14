using System.Collections;
using TMPro;
using UnityEngine;

public class CinematicDialogueUI : MonoBehaviour
{
    [Header("Bandas negras")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [Tooltip("Alto de cada banda, en proporción a la pantalla")]
    [SerializeField] private float barHeight = 0.11f;

    [Header("Fundido")]
    [SerializeField] private CanvasGroup fade;

    [Header("Diálogo")]
    [SerializeField] private CanvasGroup dialogue;
    [SerializeField] private TMP_Text speakerLabel;
    [SerializeField] private TMP_Text lineLabel;
    [SerializeField] private CanvasGroup continueHint;
    [SerializeField] private TMP_Text continueLabel;
    [Tooltip("Letras por segundo al escribir la frase")]
    [SerializeField] private float lettersPerSecond = 45f;

    [Header("Rótulo de lugar y hora")]
    [SerializeField] private CanvasGroup caption;
    [SerializeField] private TMP_Text captionTitle;
    [SerializeField] private TMP_Text captionSubtitle;

    [Header("Saltar")]
    [SerializeField] private CanvasGroup skipHint;
    [SerializeField] private TMP_Text skipLabel;
    [SerializeField] private RectTransform skipFill;

    public bool Typing { get; private set; }
    public bool WaitingInput { get; set; }

    private float barsTarget;
    private float bars;
    private float dialogueTarget;
    private float captionTarget;
    private float fadeTarget = 1f;
    private float fadeSpeed = 1f;
    private float skipVisible;
    private float typed;
    private int totalLetters;

    public bool FadeDone => Mathf.Approximately(fade.alpha, fadeTarget);

    public void ResetView()
    {
        bars = barsTarget = 0f;
        dialogueTarget = captionTarget = 0f;
        dialogue.alpha = caption.alpha = 0f;
        fade.alpha = fadeTarget = 1f;
        skipHint.alpha = 0f;
        lineLabel.text = speakerLabel.text = string.Empty;
        ApplyBars();
    }

    public void ShowBars(bool show) => barsTarget = show ? 1f : 0f;

    public void FadeTo(float alpha, float seconds)
    {
        fadeTarget = alpha;
        fadeSpeed = seconds > 0f ? 1f / seconds : 1000f;
    }

    public void SetContinueKey(string key) => continueLabel.text = key;

    public void SetSkipText(string text) => skipLabel.text = text;

    public void SetSkipProgress(float progress)
    {
        skipFill.anchorMax = new Vector2(progress, 1f);
        if (progress > 0f) skipVisible = 2f;
    }

    public void PokeSkipHint() => skipVisible = 2.5f;

    public void ShowCaption(string title, string subtitle)
    {
        captionTitle.text = title;
        captionSubtitle.text = subtitle;
        captionTarget = string.IsNullOrEmpty(title) && string.IsNullOrEmpty(subtitle) ? 0f : 1f;
    }

    public void ShowLine(string speaker, Color speakerColor, string line)
    {
        bool hasLine = !string.IsNullOrEmpty(line);
        dialogueTarget = hasLine ? 1f : 0f;
        speakerLabel.text = speaker;
        speakerLabel.color = speakerColor;
        speakerLabel.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        lineLabel.text = line;
        lineLabel.ForceMeshUpdate();
        totalLetters = lineLabel.textInfo.characterCount;
        lineLabel.maxVisibleCharacters = 0;
        typed = 0f;
        Typing = hasLine;
    }

    public void HideLine() => dialogueTarget = 0f;

    public void FinishTyping()
    {
        typed = totalLetters;
        lineLabel.maxVisibleCharacters = totalLetters;
        Typing = false;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        bars = Mathf.MoveTowards(bars, barsTarget, dt * 1.6f);
        ApplyBars();

        fade.alpha = Mathf.MoveTowards(fade.alpha, fadeTarget, dt * fadeSpeed);
        dialogue.alpha = Mathf.MoveTowards(dialogue.alpha, dialogueTarget, dt * 5f);
        caption.alpha = Mathf.MoveTowards(caption.alpha, captionTarget, dt * 1.2f);

        if (Typing)
        {
            typed += dt * lettersPerSecond;
            lineLabel.maxVisibleCharacters = Mathf.Min(totalLetters, Mathf.FloorToInt(typed));
            if (typed >= totalLetters) Typing = false;
        }

        float hint = !Typing && WaitingInput ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        continueHint.alpha = Mathf.MoveTowards(continueHint.alpha, hint, dt * 6f);

        skipVisible = Mathf.Max(0f, skipVisible - dt);
        skipHint.alpha = Mathf.MoveTowards(skipHint.alpha, skipVisible > 0f ? 1f : 0f, dt * 4f);
    }

    private void ApplyBars()
    {
        float k = bars * bars * (3f - 2f * bars);
        float h = barHeight * k;
        topBar.anchorMin = new Vector2(0f, 1f - h);
        bottomBar.anchorMax = new Vector2(1f, h);
    }
}
