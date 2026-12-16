using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pestañas del móvil. Con el móvil abierto, Player/Next (tecla Q o cruceta derecha) pasa a la
/// página siguiente y Player/Previous (cruceta izquierda) a la anterior. Al llegar al final da la vuelta.
/// Solo se ve una página a la vez. Ponlo en el objeto Phone, junto a PhoneUI.
/// </summary>
public class PhoneTabs : MonoBehaviour
{
    [Tooltip("Las páginas del móvil, en orden: Pantalla (Info), PantallaMapa...")]
    [SerializeField] private GameObject[] pages;
    [Tooltip("Opcional: los textos de las pestañas de arriba, en el mismo orden que las páginas")]
    [SerializeField] private TMP_Text[] tabLabels;
    [Tooltip("Opcional: los iconos de las pestañas, en el mismo orden que las páginas")]
    [SerializeField] private Graphic[] tabIcons;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.35f);

    public int Current { get; private set; }

    private PhoneUI phone;
    private InputAction previousAction;
    private InputAction nextAction;

    private void Start()
    {
        phone = GetComponent<PhoneUI>();
        previousAction = InputSystem.actions.FindAction("Player/Previous");
        nextAction = InputSystem.actions.FindAction("Player/Next");
        Show(0);
    }

    private void Update()
    {
        if (phone != null && !phone.IsOpen) return;   // con el móvil guardado, Q no hace nada

        if (previousAction != null && previousAction.WasPressedThisFrame()) Cycle(-1);
        if (nextAction != null && nextAction.WasPressedThisFrame()) Cycle(+1);
    }

    // Avanza o retrocede una página dando la vuelta: con 2 páginas, Q alterna entre ellas
    private void Cycle(int step)
    {
        if (pages == null || pages.Length == 0) return;
        int count = pages.Length;
        Show(((Current + step) % count + count) % count);
    }

    public bool ShowPageContaining(Transform target)
    {
        if (pages == null || target == null) return false;
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null || !target.IsChildOf(pages[i].transform)) continue;
            Show(i);
            return true;
        }
        return false;
    }

    public void Show(int index)
    {
        if (pages == null || pages.Length == 0) return;
        Current = Mathf.Clamp(index, 0, pages.Length - 1);

        for (int i = 0; i < pages.Length; i++)
            if (pages[i] != null) pages[i].SetActive(i == Current);

        if (tabLabels != null)
        {
            for (int i = 0; i < tabLabels.Length; i++)
            {
                if (tabLabels[i] == null) continue;
                tabLabels[i].color = i == Current ? activeColor : inactiveColor;
                tabLabels[i].fontStyle = i == Current ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        if (tabIcons != null)
            for (int i = 0; i < tabIcons.Length; i++)
                if (tabIcons[i] != null) tabIcons[i].color = i == Current ? activeColor : inactiveColor;
    }
}
