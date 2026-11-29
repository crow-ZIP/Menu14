using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SegmentBar : MonoBehaviour
{
    [Tooltip("Dónde se colocan los trozos de la barra (normalmente el propio fondo de la barra)")]
    [SerializeField] private RectTransform area;
    [Tooltip("Trozo de ejemplo, desactivado. Se copia uno por cada valor")]
    [SerializeField] private Image segmentTemplate;
    [Tooltip("Separación en píxeles entre trozos")]
    [SerializeField] private float gap = 3f;
    [Tooltip("Segundos que tarda la barra en llenarse")]
    [SerializeField] private float fillTime = 0.8f;

    private readonly List<Image> segments = new List<Image>();
    private readonly List<float> starts = new List<float>();
    private readonly List<float> ends = new List<float>();
    private float timer;
    private float delay;

    public void Show(IList<float> values, IList<Color> colors, float max, float startDelay)
    {
        if (area == null) area = (RectTransform)transform;
        foreach (Image s in segments) if (s != null) Destroy(s.gameObject);
        segments.Clear();
        starts.Clear();
        ends.Clear();

        float total = 0f;
        foreach (float v in values) total += Mathf.Max(0f, v);
        if (max <= 0f) max = Mathf.Max(1f, total);

        float pos = 0f;
        for (int i = 0; i < values.Count; i++)
        {
            float v = Mathf.Max(0f, values[i]);
            if (v <= 0f) continue;
            Image seg = Instantiate(segmentTemplate, area);
            seg.gameObject.SetActive(true);
            seg.color = colors[Mathf.Min(i, colors.Count - 1)];
            segments.Add(seg);
            starts.Add(pos / max);
            pos += v;
            ends.Add(Mathf.Min(1f, pos / max));
        }

        delay = startDelay;
        timer = 0f;
        Apply(0f);
    }

    private void Update()
    {
        if (segments.Count == 0) return;
        timer += Time.unscaledDeltaTime;
        float t = fillTime > 0f ? Mathf.Clamp01((timer - delay) / fillTime) : 1f;
        Apply(1f - (1f - t) * (1f - t));
    }

    private void Apply(float reveal)
    {
        float width = area.rect.width;
        float last = ends.Count > 0 ? ends[ends.Count - 1] : 0f;
        float cut = reveal * last;
        for (int i = 0; i < segments.Count; i++)
        {
            RectTransform rt = segments[i].rectTransform;
            float end = Mathf.Min(ends[i], cut);
            bool visible = end > starts[i];
            segments[i].enabled = visible;
            if (!visible) continue;

            rt.anchorMin = new Vector2(starts[i], 0f);
            rt.anchorMax = new Vector2(end, 1f);
            float inner = i > 0 && width > 0f ? gap * 0.5f : 0f;
            float outer = i < segments.Count - 1 && end >= ends[i] ? gap * 0.5f : 0f;
            rt.offsetMin = new Vector2(inner, 0f);
            rt.offsetMax = new Vector2(-outer, 0f);
        }
    }
}
