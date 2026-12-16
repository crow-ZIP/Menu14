using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public static class InputHint
{
    public static event System.Action DeviceChanged;

    static bool? usingGamepad;
    static bool listening;

    public static bool UsingGamepad
    {
        get
        {
            Listen();
            return usingGamepad ?? Gamepad.current != null;
        }
    }

    static readonly Dictionary<string, string> GamepadGlyphs = new Dictionary<string, string>
    {
        { "buttonSouth", "cruz" }, { "{Submit}", "cruz" },
        { "buttonEast", "circulo" }, { "{Cancel}", "circulo" },
        { "buttonNorth", "triangulo" },
        { "buttonWest", "cuadrado" },
        { "leftTrigger", "L2" }, { "rightTrigger", "R2" },
        { "leftShoulder", "L1" }, { "rightShoulder", "R1" },
        { "leftStickPress", "L3" }, { "rightStickPress", "R3" },
        { "leftStick", "stick_izq" }, { "rightStick", "stick_der" },
        { "dpad/up", "cruceta_arriba" }, { "dpad/down", "cruceta_abajo" },
        { "dpad/left", "cruceta_izq" }, { "dpad/right", "cruceta_der" },
        { "dpad", "cruceta" },
        { "start", "options" }, { "select", "share" },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        usingGamepad = null;
        listening = false;
    }

    static void Listen()
    {
        if (listening) return;
        listening = true;
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;
    }

    static void OnActionChange(object target, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed || target is not InputAction action) return;
        InputControl control = action.activeControl;
        if (control == null || control.EvaluateMagnitude() < 0.5f) return;
        InputDevice device = control.device;
        bool? gamepad = device is Gamepad ? true : device is Keyboard || device is Mouse ? false : (bool?)null;
        if (gamepad == null || gamepad == usingGamepad) return;
        usingGamepad = gamepad;
        DeviceChanged?.Invoke();
    }

    public static string Glyph(string name) => $"<sprite name=\"{name}\">";

    public static string KeyName(InputAction action, string fallback = "E")
    {
        if (action == null) return fallback;
        Listen();
        if (UsingGamepad)
        {
            string glyph = GamepadGlyph(action);
            if (glyph != null) return Glyph(glyph);
        }

        string key = action.GetBindingDisplayString(InputBinding.MaskByGroup("Keyboard&Mouse"),
                                                   InputBinding.DisplayStringOptions.DontIncludeInteractions);
        return string.IsNullOrEmpty(key) ? fallback : key;
    }

    static string GamepadGlyph(InputAction action)
    {
        foreach (InputBinding binding in action.bindings)
        {
            if (binding.isComposite || binding.isPartOfComposite) continue;
            string path = binding.effectivePath;
            if (string.IsNullOrEmpty(path)) continue;

            bool gamepad = path.StartsWith("<Gamepad>") || (binding.groups != null && binding.groups.Contains("Gamepad"));
            bool usage = path.StartsWith("*/");
            if (!gamepad && !usage) continue;

            int slash = path.IndexOf('/');
            string control = slash >= 0 ? path.Substring(slash + 1) : path;
            if (GamepadGlyphs.TryGetValue(control, out string name)) return name;
        }
        return null;
    }
}
