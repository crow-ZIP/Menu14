using System.Collections;
using UnityEngine;

public class CinematicActor : MonoBehaviour
{
    [Tooltip("Nombre que sale encima de sus frases")]
    [SerializeField] private string displayName = "Personaje";
    [SerializeField] private Color nameColor = Color.white;
    [Tooltip("Vacío = lo busca en los hijos. Los coches no tienen")]
    [SerializeField] private Animator animator;
    [Tooltip("Hueso de la cabeza: se mueve un poco mientras habla")]
    [SerializeField] private Transform head;

    [Header("Movimiento")]
    [SerializeField] private string idleState = "idle";
    [SerializeField] private string walkState = "walk";
    [SerializeField] private float turnSpeed = 360f;
    [Tooltip("Para coches: acelera al salir y frena al llegar")]
    [SerializeField] private bool easeMovement;

    [Header("Al hablar")]
    [SerializeField] private float talkNodAngle = 4f;
    [SerializeField] private float talkNodSpeed = 7f;

    public string DisplayName => displayName;
    public Color NameColor => nameColor;
    public bool Talking { get; set; }

    private Coroutine moveRoutine;
    private Coroutine turnRoutine;
    private float talkWeight;
    private float noiseSeed;
    private Quaternion lastOffset = Quaternion.identity;
    private Quaternion lastWritten;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        noiseSeed = Random.value * 100f;
    }

    public void Play(string state, float fade = 0.15f)
    {
        if (animator == null || string.IsNullOrEmpty(state)) return;
        animator.CrossFadeInFixedTime(state, fade);
    }

    public void MoveTo(Transform target, float duration, string moveState = null)
    {
        if (target == null) return;
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(Move(target.position, target.rotation, duration, moveState));
    }

    public void FaceTowards(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        if (turnRoutine != null) StopCoroutine(turnRoutine);
        turnRoutine = StartCoroutine(Turn(Quaternion.LookRotation(dir)));
    }

    private IEnumerator Move(Vector3 end, Quaternion endRotation, float duration, string moveState)
    {
        if (turnRoutine != null) StopCoroutine(turnRoutine);
        Vector3 start = transform.position;
        Vector3 dir = end - start;
        dir.y = 0f;
        Quaternion travel = dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir) : transform.rotation;

        Play(string.IsNullOrEmpty(moveState) ? walkState : moveState);

        float t = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / duration);
            float k = easeMovement ? t * t * (3f - 2f * t) : t;
            transform.position = Vector3.Lerp(start, end, k);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, travel, turnSpeed * Time.deltaTime);
            yield return null;
        }

        Play(idleState, 0.25f);
        moveRoutine = null;
        turnRoutine = StartCoroutine(Turn(endRotation));
    }

    private IEnumerator Turn(Quaternion target)
    {
        while (Quaternion.Angle(transform.rotation, target) > 0.5f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = target;
        turnRoutine = null;
    }

    private void LateUpdate()
    {
        talkWeight = Mathf.MoveTowards(talkWeight, Talking ? 1f : 0f, Time.deltaTime * 4f);
        if (head == null) return;

        if (head.localRotation == lastWritten) head.localRotation *= Quaternion.Inverse(lastOffset);

        float time = Time.time * talkNodSpeed + noiseSeed;
        float pitch = (Mathf.PerlinNoise(time, 0f) - 0.5f) * 2f * talkNodAngle;
        float yaw = (Mathf.PerlinNoise(0f, time * 0.5f) - 0.5f) * talkNodAngle;
        lastOffset = Quaternion.Euler(pitch * talkWeight, yaw * talkWeight, 0f);
        head.localRotation *= lastOffset;
        lastWritten = head.localRotation;
    }
}
