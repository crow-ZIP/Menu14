using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class TextBackdrop : MonoBehaviour
{
    [Tooltip("La caja que se ajusta al texto. Tiene que ser hermana del texto y estar justo antes que él")]
    [SerializeField] RectTransform backdrop;
    [SerializeField] Vector2 padding = new Vector2(34f, 14f);
    [SerializeField] float minWidth = 220f;

    public static float ScreenBottom { get; private set; } = float.PositiveInfinity;

    static readonly Vector3[] corners = new Vector3[4];
    TMP_Text label;
    string lastText;
    bool lastActive;

    void Awake() => label = GetComponent<TMP_Text>();

    void OnEnable() => lastText = null;

    void OnDisable()
    {
        if (backdrop != null) backdrop.gameObject.SetActive(false);
        lastActive = false;
        ScreenBottom = float.PositiveInfinity;
    }

    void LateUpdate()
    {
        if (backdrop == null) return;

        bool active = label.enabled && !string.IsNullOrWhiteSpace(label.text) && label.color.a > 0.01f;
        UpdateScreenBottom();
        if (active == lastActive && label.text == lastText) return;
        lastText = label.text;
        lastActive = active;

        backdrop.gameObject.SetActive(active);
        if (!active) return;

        label.ForceMeshUpdate();
        Bounds bounds = label.textBounds;
        backdrop.pivot = new Vector2(0.5f, 0.5f);
        backdrop.localPosition = label.transform.localPosition + bounds.center;
        backdrop.sizeDelta = new Vector2(Mathf.Max(bounds.size.x + padding.x * 2f, minWidth), bounds.size.y + padding.y * 2f);
    }

    void UpdateScreenBottom()
    {
        if (!backdrop.gameObject.activeInHierarchy)
        {
            ScreenBottom = float.PositiveInfinity;
            return;
        }
        backdrop.GetWorldCorners(corners);
        ScreenBottom = corners[0].y;
    }
}
