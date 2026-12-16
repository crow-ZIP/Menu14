using UnityEngine;

public class CinematicShot : MonoBehaviour
{
    [Tooltip("Dónde empieza la cámara (hijo del plano). Para colocarlo: selecciónalo y GameObject > Align With View")]
    [SerializeField] private Transform from;
    [Tooltip("Dónde acaba. Vacío = cámara fija en el inicio")]
    [SerializeField] private Transform to;
    [SerializeField] private float duration = 6f;
    [SerializeField] private float fovFrom = 45f;
    [SerializeField] private float fovTo = 45f;
    [Tooltip("Suaviza el arranque y la parada del movimiento")]
    [SerializeField] private bool ease = true;

    [Header("Seguir a un personaje")]
    [Tooltip("Si hay objetivo, la cámara lo mira todo el rato (ignora el giro de Inicio y Fin)")]
    [SerializeField] private Transform lookAt;
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.6f, 0f);
    [Tooltip("Con objetivo: gira alrededor de él en arco en vez de ir en línea recta")]
    [SerializeField] private bool orbit;

    [Header("Cámara al hombro")]
    [Tooltip("Grados de temblor (0 = trípode)")]
    [SerializeField] private float shake = 0.3f;
    [SerializeField] private float shakeSpeed = 0.6f;

    public float Duration => duration;

    public void Evaluate(float time, out Vector3 position, out Quaternion rotation, out float fov)
    {
        float t = to != null && duration > 0f ? Mathf.Clamp01(time / duration) : 0f;
        if (ease) t = t * t * (3f - 2f * t);

        Transform start = from != null ? from : transform;
        Transform end = to != null ? to : start;
        fov = Mathf.Lerp(fovFrom, fovTo, t);

        if (lookAt != null)
        {
            Vector3 target = lookAt.position + lookOffset;
            position = orbit ? Orbit(start.position, end.position, target, t) : Vector3.Lerp(start.position, end.position, t);
            Vector3 dir = target - position;
            rotation = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : start.rotation;
        }
        else
        {
            position = Vector3.Lerp(start.position, end.position, t);
            rotation = Quaternion.Slerp(start.rotation, end.rotation, t);
        }

        if (shake > 0f)
        {
            float n = time * shakeSpeed;
            rotation *= Quaternion.Euler((Mathf.PerlinNoise(n, 1.3f) - 0.5f) * 2f * shake,
                                         (Mathf.PerlinNoise(4.7f, n) - 0.5f) * 2f * shake,
                                         (Mathf.PerlinNoise(n, 9.1f) - 0.5f) * shake);
        }
    }

    private static Vector3 Orbit(Vector3 a, Vector3 b, Vector3 center, float t)
    {
        Vector3 da = a - center;
        Vector3 db = b - center;
        float angleA = Mathf.Atan2(da.x, da.z);
        float angleB = Mathf.Atan2(db.x, db.z);
        float angle = angleA + Mathf.DeltaAngle(angleA * Mathf.Rad2Deg, angleB * Mathf.Rad2Deg) * Mathf.Deg2Rad * t;
        float radius = Mathf.Lerp(new Vector2(da.x, da.z).magnitude, new Vector2(db.x, db.z).magnitude, t);
        float height = Mathf.Lerp(a.y, b.y, t);
        return new Vector3(center.x + Mathf.Sin(angle) * radius, height, center.z + Mathf.Cos(angle) * radius);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Transform start = from != null ? from : transform;
        Gizmos.color = new Color(1f, 0.78f, 0.34f);
        DrawCamera(start, fovFrom);
        if (to == null) return;
        Gizmos.color = new Color(1f, 0.45f, 0.3f);
        DrawCamera(to, fovTo);
        Gizmos.DrawLine(start.position, to.position);
    }

    private static void DrawCamera(Transform t, float fov)
    {
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
        Gizmos.DrawFrustum(Vector3.zero, fov, 1.2f, 0.05f, 16f / 9f);
        Gizmos.matrix = old;
    }

    [ContextMenu("Ver el inicio en la Scene View")]
    private void ViewStart() => AlignSceneView(from != null ? from : transform);

    [ContextMenu("Ver el final en la Scene View")]
    private void ViewEnd() => AlignSceneView(to != null ? to : (from != null ? from : transform));

    private static void AlignSceneView(Transform t)
    {
        UnityEditor.SceneView view = UnityEditor.SceneView.lastActiveSceneView;
        if (view == null) return;
        view.AlignViewToObject(t);
    }
#endif
}
