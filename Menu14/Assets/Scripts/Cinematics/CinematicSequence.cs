using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CinematicSequence : MonoBehaviour
{
    public enum Transition { Cut, Blend }

    [System.Serializable]
    public class ActorCue
    {
        public CinematicActor actor;
        [Tooltip("Estado del Animator: idle, walk, emote-yes, emote-no, interact-right, pick-up... Vacío = no cambia")]
        public string animation;
        [Tooltip("Adónde va (se coloca también con el giro de este punto). Vacío = no se mueve")]
        public Transform moveTo;
        public float moveTime = 2f;
        [Tooltip("Hacia dónde se gira. Vacío = no se gira")]
        public Transform faceTowards;
        [Tooltip("Segundos desde que empieza el paso")]
        public float delay;
        [Tooltip("Desaparece al acabar de moverse (por ejemplo, al subir al coche)")]
        public bool hideAfterMove;
    }

    [System.Serializable]
    public class Step
    {
        [Tooltip("Solo para orientarse en el Inspector")]
        public string note;
        [Tooltip("Quién habla. Vacío = sin nombre (rótulo o plano sin diálogo)")]
        public CinematicActor speaker;
        [TextArea(2, 4)] public string line;
        [Tooltip("Se puede usar {deuda}, {intereses} y {noches}")]
        public string captionTitle;
        public string captionSubtitle;

        [Tooltip("Plano de cámara. Vacío = sigue el plano anterior sin cortar")]
        public CinematicShot shot;
        public Transition transition = Transition.Cut;
        public float blendTime = 1.2f;

        [Tooltip("Segundos antes de que salga la frase (para dejar respirar el plano)")]
        public float lineDelay;
        [Tooltip("Sin frase: pasa solo al cabo de estos segundos. Con frase siempre espera al botón")]
        public float autoAdvance = 3f;
        public ActorCue[] cues;
    }

    [SerializeField] private Camera cinematicCamera;
    [SerializeField] private CinematicDialogueUI ui;
    [SerializeField] private Step[] steps;

    [Header("Ritmo")]
    [SerializeField] private float fadeInTime = 1.5f;
    [SerializeField] private float fadeOutTime = 1.2f;
    [Tooltip("Tiempo mínimo entre pulsaciones, para no saltarse frases sin querer")]
    [SerializeField] private float inputCooldown = 0.2f;
    [SerializeField] private float skipHoldTime = 1.2f;

    [Header("Zona despejada")]
    [Tooltip("Los obstáculos que caigan dentro se ocultan mientras dura la cinemática")]
    [SerializeField] private Bounds clearArea = new Bounds(new Vector3(-48f, 1f, 0f), new Vector3(10f, 6f, 44f));
    [Tooltip("Oculta los coches del tráfico (también las patrullas) mientras dura")]
    [SerializeField] private bool hideTraffic;

    public bool Playing { get; private set; }

    private InputAction[] continueActions;
    private InputAction skipAction;
    private InputActionMap playerMap;
    private bool playerMapWasEnabled;
    private float lastPress;
    private float skipHeld;
    private bool skipped;

    private CinematicShot currentShot;
    private float shotTime;
    private Vector3 blendFromPosition;
    private Quaternion blendFromRotation;
    private float blendFromFov;
    private float blendDuration;
    private float blendTime;

    private readonly List<Behaviour> disabledBehaviours = new List<Behaviour>();
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private readonly List<GameObject> hiddenObjects = new List<GameObject>();

    public IEnumerator Play()
    {
        Playing = true;
        skipped = false;
        ui.ResetView();

        yield return null;
        yield return null;
        BeginTakeover();

        ui.ShowBars(true);
        ui.FadeTo(0f, fadeInTime);
        RefreshHints();
        InputHint.DeviceChanged += RefreshHints;

        for (int i = 0; i < steps.Length && !skipped; i++)
            yield return RunStep(steps[i]);

        ui.HideLine();
        ui.ShowCaption(null, null);
        ui.FadeTo(1f, skipped ? 0.4f : fadeOutTime);
        while (!ui.FadeDone) yield return null;
        yield return new WaitForSecondsRealtime(0.2f);

        EndTakeover();
        Playing = false;
    }

    private IEnumerator RunStep(Step step)
    {
        if (step.shot != null) StartShot(step.shot, step.transition, step.blendTime);
        if (step.cues != null)
            foreach (ActorCue cue in step.cues) StartCoroutine(RunCue(cue));

        ui.ShowCaption(Fill(step.captionTitle), Fill(step.captionSubtitle));

        if (step.lineDelay > 0f)
        {
            ui.HideLine();
            float wait = 0f;
            while (wait < step.lineDelay && !skipped) { wait += Time.deltaTime; yield return null; }
        }

        bool hasLine = !string.IsNullOrEmpty(step.line);
        if (!hasLine)
        {
            ui.HideLine();
            float wait = 0f;
            bool needsPress = step.autoAdvance <= 0f;
            ui.WaitingInput = needsPress;
            while (!skipped)
            {
                wait += Time.deltaTime;
                if (needsPress ? PressedContinue() : wait >= step.autoAdvance) break;
                yield return null;
            }
            ui.WaitingInput = false;
            yield break;
        }

        CinematicActor speaker = step.speaker;
        ui.ShowLine(speaker != null ? speaker.DisplayName : null,
                    speaker != null ? speaker.NameColor : Color.white, Fill(step.line));
        if (speaker != null) speaker.Talking = true;
        ui.WaitingInput = true;

        while (!skipped)
        {
            if (PressedContinue())
            {
                if (!ui.Typing) break;
                ui.FinishTyping();
            }
            if (!ui.Typing && speaker != null) speaker.Talking = false;
            yield return null;
        }

        ui.WaitingInput = false;
        if (speaker != null) speaker.Talking = false;
    }

    private IEnumerator RunCue(ActorCue cue)
    {
        if (cue.actor == null) yield break;
        if (cue.delay > 0f) yield return new WaitForSeconds(cue.delay);

        if (cue.moveTo != null)
        {
            cue.actor.MoveTo(cue.moveTo, cue.moveTime, cue.animation);
            if (cue.hideAfterMove)
            {
                yield return new WaitForSeconds(cue.moveTime);
                cue.actor.gameObject.SetActive(false);
            }
            yield break;
        }

        cue.actor.Play(cue.animation);
        if (cue.faceTowards != null) cue.actor.FaceTowards(cue.faceTowards.position);
    }

    private void StartShot(CinematicShot shot, Transition transition, float blend)
    {
        blendFromPosition = cinematicCamera.transform.position;
        blendFromRotation = cinematicCamera.transform.rotation;
        blendFromFov = cinematicCamera.fieldOfView;
        blendDuration = transition == Transition.Blend && currentShot != null ? Mathf.Max(0.01f, blend) : 0f;
        blendTime = 0f;
        currentShot = shot;
        shotTime = 0f;
        UpdateCamera(0f);
    }

    private void LateUpdate()
    {
        if (!Playing) return;
        UpdateCamera(Time.deltaTime);
        UpdateSkip();
    }

    private void UpdateCamera(float dt)
    {
        if (currentShot == null) return;
        shotTime += dt;
        currentShot.Evaluate(shotTime, out Vector3 pos, out Quaternion rot, out float fov);

        if (blendDuration > 0f && blendTime < blendDuration)
        {
            blendTime += dt;
            float k = Mathf.Clamp01(blendTime / blendDuration);
            k = k * k * (3f - 2f * k);
            pos = Vector3.Lerp(blendFromPosition, pos, k);
            rot = Quaternion.Slerp(blendFromRotation, rot, k);
            fov = Mathf.Lerp(blendFromFov, fov, k);
        }

        cinematicCamera.transform.SetPositionAndRotation(pos, rot);
        cinematicCamera.fieldOfView = fov;
    }

    private bool PressedContinue()
    {
        if (Time.unscaledTime - lastPress < inputCooldown) return false;
        foreach (InputAction action in continueActions)
        {
            if (action != null && action.WasPressedThisFrame())
            {
                lastPress = Time.unscaledTime;
                return true;
            }
        }
        return false;
    }

    private void UpdateSkip()
    {
        if (skipAction == null || skipped) return;
        if (skipAction.WasPressedThisFrame()) ui.PokeSkipHint();
        skipHeld = skipAction.IsPressed() ? skipHeld + Time.unscaledDeltaTime : 0f;
        ui.SetSkipProgress(Mathf.Clamp01(skipHeld / skipHoldTime));
        if (skipHeld >= skipHoldTime) skipped = true;
    }

    private void RefreshHints()
    {
        bool gamepad = InputHint.UsingGamepad;
        ui.SetContinueKey(gamepad ? InputHint.Glyph("cruz") : "Enter");
        ui.SetSkipText($"Mantén {(gamepad ? InputHint.Glyph("circulo") : "Esc")} para saltar");
    }

    private void OnDisable() => InputHint.DeviceChanged -= RefreshHints;

    private static string Fill(string text)
    {
        GameManager gm = GameManager.Instance;
        if (string.IsNullOrEmpty(text) || gm == null) return text;
        return text.Replace("{deuda}", gm.TotalMoneyGoal.ToString())
                   .Replace("{intereses}", gm.NightGoal.ToString())
                   .Replace("{noches}", gm.NightCount.ToString());
    }

    private void BeginTakeover()
    {
        playerMap = InputSystem.actions.FindActionMap("Player");
        playerMapWasEnabled = playerMap != null && playerMap.enabled;
        playerMap?.Disable();

        continueActions = new[]
        {
            InputSystem.actions.FindAction("Player/Interact"),
            InputSystem.actions.FindAction("Player/Jump"),
            InputSystem.actions.FindAction("UI/Submit"),
            InputSystem.actions.FindAction("UI/Click"),
        };
        skipAction = InputSystem.actions.FindAction("UI/Cancel");
        foreach (InputAction action in continueActions) action?.Enable();
        skipAction?.Enable();
        lastPress = Time.unscaledTime;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            if (cam != cinematicCamera) Disable(cam);
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace && !canvas.transform.IsChildOf(transform))
                Disable(canvas);

        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.transform.IsChildOf(transform) || !clearArea.Contains(r.bounds.center)) continue;
            Transform root = r.transform.root;
            if (!root.name.StartsWith("Obstaculo")) continue;
            Transform top = r.transform;
            while (top.parent != null && top.parent != root) top = top.parent;
            if (top.gameObject.activeSelf && !hiddenObjects.Contains(top.gameObject))
            {
                top.gameObject.SetActive(false);
                hiddenObjects.Add(top.gameObject);
            }
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) HideRenderers(player.transform);
        if (hideTraffic)
            foreach (TrafficSpawner traffic in FindObjectsByType<TrafficSpawner>(FindObjectsSortMode.None))
            {
                HideRenderers(traffic.transform);
                foreach (Light l in traffic.GetComponentsInChildren<Light>()) Disable(l);
            }

        cinematicCamera.cullingMask &= ~LayerMask.GetMask("UI");
        cinematicCamera.gameObject.SetActive(true);
    }

    private void HideRenderers(Transform root)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }
    }

    private void Disable(Behaviour b)
    {
        if (!b.enabled) return;
        b.enabled = false;
        disabledBehaviours.Add(b);
    }

    private void EndTakeover()
    {
        InputHint.DeviceChanged -= RefreshHints;
        foreach (Behaviour b in disabledBehaviours)
            if (b != null) b.enabled = true;
        disabledBehaviours.Clear();
        foreach (Renderer r in hiddenRenderers)
            if (r != null) r.enabled = true;
        hiddenRenderers.Clear();
        foreach (GameObject go in hiddenObjects)
            if (go != null) go.SetActive(true);
        hiddenObjects.Clear();

        cinematicCamera.gameObject.SetActive(false);
        if (playerMapWasEnabled) playerMap?.Enable();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireCube(clearArea.center, clearArea.size);
    }
#endif
}
