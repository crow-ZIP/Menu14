using UnityEngine;

public class PlayerArms : MonoBehaviour
{
    [Tooltip("Hombro del brazo izquierdo: el brazo cuelga de aquí y gira sobre este punto")]
    [SerializeField] private Transform leftShoulder;
    [SerializeField] private Transform rightShoulder;
    [Tooltip("De aquí sale la velocidad a la que andas. Si se deja vacío, se busca en el padre")]
    [SerializeField] private CharacterController body;

    [Header("Postura")]
    [Tooltip("Grados que se separa cada brazo del cuerpo")]
    [SerializeField] private float spread = 6f;

    [Header("Al andar")]
    [Tooltip("Grados que va cada brazo hacia delante y hacia atrás")]
    [SerializeField] private float swingAngle = 28f;
    [Tooltip("Pasos por cada metro andado")]
    [SerializeField] private float stepsPerMeter = 0.6f;
    [Tooltip("Metros que bajan los brazos en cada paso")]
    [SerializeField] private float bobHeight = 0.015f;
    [Tooltip("Velocidad (m/s) a la que el balanceo es completo. 0 = la de PlayerMovement")]
    [SerializeField] private float fullSwingSpeed = 0f;
    [Tooltip("Rapidez con la que pasa de quieto a andando y al revés")]
    [SerializeField] private float blendSpeed = 6f;

    [Header("Quieto")]
    [Tooltip("Grados que se mueven los brazos al respirar")]
    [SerializeField] private float breathAngle = 1.5f;
    [Tooltip("Respiraciones por segundo")]
    [SerializeField] private float breathRate = 0.3f;

    private Vector3 basePosition;
    private float phase;
    private float weight;

    private void Awake()
    {
        basePosition = transform.localPosition;
        if (body == null) body = GetComponentInParent<CharacterController>();
        if (fullSwingSpeed <= 0f)
        {
            PlayerMovement movement = GetComponentInParent<PlayerMovement>();
            fullSwingSpeed = movement != null ? movement.walkSpeed : 3.5f;
        }
    }

    private void OnDisable()
    {
        weight = 0f;
        phase = 0f;
        Pose(0f, 0f, 0f);
    }

    private void Update()
    {
        float speed = 0f;
        if (body != null && body.isGrounded)
        {
            Vector3 v = body.velocity;
            v.y = 0f;
            speed = v.magnitude;
        }

        float target = Mathf.Clamp01(speed / Mathf.Max(0.01f, fullSwingSpeed));
        weight = Mathf.Lerp(weight, target, 1f - Mathf.Exp(-blendSpeed * Time.deltaTime));
        phase += speed * stepsPerMeter * Mathf.PI * Time.deltaTime;
        if (phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;

        float breath = Mathf.Sin(Time.time * breathRate * Mathf.PI * 2f) * breathAngle * (1f - weight);
        Pose(phase, weight, breath);
    }

    private void Pose(float stepPhase, float amount, float breath)
    {
        float swing = Mathf.Sin(stepPhase) * swingAngle * amount;

        if (leftShoulder != null)
            leftShoulder.localRotation = Quaternion.Euler(-swing - breath, 0f, -spread - breath);
        if (rightShoulder != null)
            rightShoulder.localRotation = Quaternion.Euler(swing - breath, 0f, spread + breath);

        float bob = -Mathf.Abs(Mathf.Sin(stepPhase)) * bobHeight * amount;
        transform.localPosition = basePosition + new Vector3(0f, bob, 0f);
    }
}
