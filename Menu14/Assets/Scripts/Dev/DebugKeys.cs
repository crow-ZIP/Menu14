using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Atajos de teclado para probar el dinero y la sospecha sin jugar entera la noche.
///   N = terminar la noche      M = +100 € esta noche      K = +20 de sospecha
/// Está en City y funciona también en la build final. Para quitarlos, desactiva el objeto DebudKeys de City.
/// </summary>
public class DebugKeys : MonoBehaviour
{
    void Update()
    {
        Keyboard kb = Keyboard.current;
        GameManager gm = GameManager.Instance;
        if (kb == null || gm == null || gm.IsGameOver) return;

        if (kb.nKey.wasPressedThisFrame) gm.CompleteNight();
        if (kb.mKey.wasPressedThisFrame) gm.AddNightMoney(100);
        if (kb.kKey.wasPressedThisFrame) gm.AddSuspicion(20);
    }
}
