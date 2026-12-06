using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum InputScheme { KeyboardMouse, Gamepad }

public class InputSchemeTracker : MonoBehaviour
{
    public static InputScheme Current { get; private set; } = InputScheme.KeyboardMouse;
    public static event Action<InputScheme> Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    [Obsolete]
    private static void Boot()
    {
        if (FindFirstObjectByType<InputSchemeTracker>() != null) return;

        GameObject go = new GameObject("InputSchemeTracker");
        DontDestroyOnLoad(go);
        go.AddComponent<InputSchemeTracker>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
        {
            Set(InputScheme.KeyboardMouse);
            return;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null && AnyPadButtonPressed(pad))
            Set(InputScheme.Gamepad);
    }

    private static bool AnyPadButtonPressed(Gamepad pad)
    {
        var controls = pad.allControls;
        for (int i = 0; i < controls.Count; i++)
            if (controls[i] is ButtonControl b && b.wasPressedThisFrame) return true;
        return false;
    }

    private static void Set(InputScheme scheme)
    {
        if (scheme == Current) return;
        Current = scheme;
        Changed?.Invoke(scheme);
    }
}