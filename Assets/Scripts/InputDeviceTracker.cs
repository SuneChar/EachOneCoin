using System;
using UnityEngine;
using UnityEngine.EventSystems;

public enum InputDeviceKind { KeyboardMouse, Gamepad, Touch }

[DefaultExecutionOrder(-1000)]
public class InputDeviceTracker : MonoBehaviour
{
    public static InputDeviceTracker Instance { get; private set; }
    public bool UsingGamepad => CurrentDevice == InputDeviceKind.Gamepad;
    public bool UsingTouch => CurrentDevice == InputDeviceKind.Touch;
    public InputDeviceKind CurrentDevice { get; private set; }
    public event Action<bool> DeviceChanged;
    public event Action<InputDeviceKind> InputModeChanged;

    private static readonly KeyCode[] KeyboardKeys = GetKeyboardKeys();
    private static readonly string[] GamepadAxes = { "GamepadHorizontal", "GamepadVertical", "GamepadRightHorizontal", "GamepadRightVertical", "GamepadAxis3", "GamepadAxis6", "GamepadAxis7", "GamepadAxis8", "GamepadAxis9", "GamepadAxis10" };
    private readonly float[] previousAxes = new float[GamepadAxes.Length];
    private Vector3 mouseOrigin;
    private float nextConnectionCheck;
    private float disconnectedSince = -1f;
    private bool hasSeenConnectedGamepad;
    private const float MouseMovementThreshold = 6f;
    private const float DisconnectConfirmSeconds = 2f;

    private static KeyCode[] GetKeyboardKeys()
    {
        var values = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        var keys = new System.Collections.Generic.List<KeyCode>();
        foreach (var key in values)
            if (key > KeyCode.None && key < KeyCode.Mouse0) keys.Add(key);
        return keys.ToArray();
    }

    private void Awake()
    {
        Instance = this;
        CurrentDevice = Application.platform == RuntimePlatform.Android ? InputDeviceKind.Touch : InputDeviceKind.KeyboardMouse;
        mouseOrigin = Input.mousePosition;
        CheckConnections();
        for (int i = 0; i < GamepadAxes.Length; i++) previousAxes[i] = Input.GetAxisRaw(GamepadAxes[i]);
    }

    private void OnApplicationFocus(bool focused)
    {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = focused && UsingGamepad;
            if (!focused) return;
            mouseOrigin = Input.mousePosition;
            for (int i = 0; i < GamepadAxes.Length; i++) previousAxes[i] = Input.GetAxisRaw(GamepadAxes[i]);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
            if (!Application.isFocused) return;
            if (Time.unscaledTime >= nextConnectionCheck) CheckConnections();

        bool touchStarted = false;
        if (Application.platform == RuntimePlatform.Android)
            for (int i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).phase == TouchPhase.Began) { touchStarted = true; break; }
        bool mouseOrKeyboard = false;
        if (Input.anyKeyDown)
        {
            for (int i = 0; i < KeyboardKeys.Length && !mouseOrKeyboard; i++)
                mouseOrKeyboard = Input.GetKeyDown(KeyboardKeys[i]);
        }
        for (int i = 0; i < 3; i++) mouseOrKeyboard |= Input.GetMouseButtonDown(i);
        Vector3 mouse = Input.mousePosition;
        bool mouseMoved = (mouse - mouseOrigin).sqrMagnitude >= MouseMovementThreshold * MouseMovementThreshold;
        mouseOrKeyboard |= Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f;

        bool gamepad = false;
        for (int i = 0; i < 20; i++) gamepad |= Input.GetKeyDown(KeyCode.JoystickButton0 + i);
        for (int i = 0; i < GamepadAxes.Length; i++)
        {
            float value = Input.GetAxisRaw(GamepadAxes[i]);
            gamepad |= Mathf.Abs(value) > 0.25f && (Mathf.Abs(previousAxes[i]) <= 0.25f || Mathf.Abs(value - previousAxes[i]) > 0.15f);
            previousAxes[i] = value;
        }
        // Explicit keyboard/mouse actions win; controller activity wins over mouse motion.
        if (touchStarted)
        {
            mouseOrigin = mouse;
            SetDevice(InputDeviceKind.Touch);
        }
        else if (mouseOrKeyboard)
        {
            mouseOrigin = mouse;
            SetDevice(InputDeviceKind.KeyboardMouse);
        }
        else if (gamepad)
        {
            mouseOrigin = mouse;
            disconnectedSince = -1f;
            SetDevice(InputDeviceKind.Gamepad);
        }
        else if (mouseMoved && Application.platform != RuntimePlatform.Android)
        {
            mouseOrigin = mouse;
            SetDevice(InputDeviceKind.KeyboardMouse);
        }
    }

    private void LateUpdate()
    {
        if (UsingGamepad || EventSystem.current == null) return;
        var selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || selected.GetComponent<TMPro.TMP_InputField>() != null) return;
        EventSystem.current.SetSelectedGameObject(null);
    }

    private void CheckConnections()
    {
        nextConnectionCheck = Time.unscaledTime + 0.5f;
        bool connected = false;
        foreach (string name in Input.GetJoystickNames())
            if (!string.IsNullOrEmpty(name)) { connected = true; break; }
        if (connected)
        {
            hasSeenConnectedGamepad = true;
            disconnectedSince = -1f;
        }
        else if (UsingGamepad && hasSeenConnectedGamepad)
        {
            if (disconnectedSince < 0f) disconnectedSince = Time.unscaledTime;
            else if (Time.unscaledTime - disconnectedSince >= DisconnectConfirmSeconds)
                SetDevice(Application.platform == RuntimePlatform.Android ? InputDeviceKind.Touch : InputDeviceKind.KeyboardMouse);
        }
        else disconnectedSince = -1f;
    }

    private void SetDevice(InputDeviceKind device)
    {
        if (CurrentDevice == device) return;
        bool wasGamepad = UsingGamepad;
        CurrentDevice = device;
        if (wasGamepad != UsingGamepad) DeviceChanged?.Invoke(UsingGamepad);
        InputModeChanged?.Invoke(device);
    }
}
