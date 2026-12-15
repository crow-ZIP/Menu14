using UnityEngine;

/// Va en el estado "idle" de AC_PersonajeQuieto: cada NPC empieza la animación en un punto
/// al azar y con una velocidad algo distinta, para que no se muevan todos a la vez.
public class RandomIdleStart : StateMachineBehaviour
{
    [Tooltip("Velocidad mínima de la animación (1 = normal)")]
    [SerializeField] private float minSpeed = 0.9f;
    [Tooltip("Velocidad máxima de la animación (1 = normal)")]
    [SerializeField] private float maxSpeed = 1.1f;

    private int lastFrame = -10;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // El Play de abajo vuelve a entrar en este mismo estado: esa segunda entrada se ignora
        if (Time.frameCount - lastFrame <= 1) return;
        lastFrame = Time.frameCount;

        animator.speed = Random.Range(minSpeed, maxSpeed);
        animator.Play(stateInfo.fullPathHash, layerIndex, Random.value);
    }
}
