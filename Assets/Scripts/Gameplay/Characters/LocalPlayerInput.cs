using UnityEngine;
using UnityEngine.EventSystems;

namespace EachOneCoin.Gameplay
{
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        private const float AxisThreshold = 0.25f;
        // Releasing the attack button over HUD buttons must not swing; replaceable for tests.
        internal static System.Func<bool> PointerOverGameplayUI = QueryPointerOverGameplayUI;
        // The Editor keeps running while another window has focus, so preview input must not be
        // dropped just because the Game view is not the active window.
        private static bool InputActive => Application.isFocused || Application.isEditor;
        private CardinalInputResolver direction = new CardinalInputResolver();
        private int sampledFrame = -1;
        private Vector3 sampledMovement;
        private bool focusReset;
        private bool suppressGamepadAttack, suppressGamepadSprint;
        public Vector2 TouchMovement { get; set; }
        public Vector2 TouchAim { get; set; }
        public bool TouchAttackHeld { get; set; }
        public bool TouchSprintHeld { get; set; }
        public int TouchAttackReleaseCount { get; private set; }
        public int TouchAttackReleaseAtPress { get; private set; }
        private bool touchAttackPending;

        public void BeginTouchAttack() { TouchAttackReleaseAtPress = TouchAttackReleaseCount; TouchAttackHeld = true; touchAttackPending = true; }
        public bool ConsumeTouchAttackPress() { bool pending = touchAttackPending; touchAttackPending = false; return pending; }
        public void CancelTouchAttack() { TouchAttackHeld = false; touchAttackPending = false; }
        public void ReleaseTouchAttack() { TouchAttackHeld = false; TouchAttackReleaseCount++; }
        public void CancelTouchInput() { TouchMovement = Vector2.zero; TouchAim = Vector2.zero; TouchAttackHeld = false; TouchSprintHeld = false; touchAttackPending = false; sampledFrame = -1; }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            CancelTouchInput();
            direction = new CardinalInputResolver();
            focusReset = true;
            sampledFrame = -1;
            SuppressGamepadActionsUntilReleased();
        }

        public void SuppressGamepadActionsUntilReleased()
        {
            suppressGamepadAttack = true;
            suppressGamepadSprint = true;
        }

        private static bool GamepadActionAllowed(ref bool suppressed, KeyCode key)
        {
            if (suppressed && !Input.GetKey(key)) suppressed = false;
            return !suppressed;
        }

        private static bool QueryPointerOverGameplayUI()
        {
            var events = EventSystem.current;
            return events != null && events.IsPointerOverGameObject();
        }

        // Sampled once per frame and cached so callers reading it twice never advance the
        // resolver state. Directions are unit vectors on a single axis.
        public Vector3 Movement
        {
            get
            {
                if (!InputActive)
                {
                    if (!focusReset) direction = new CardinalInputResolver();
                    focusReset = true;
                    sampledFrame = -1;
                    return Vector3.zero;
                }
                focusReset = false;
                if (sampledFrame == Time.frameCount) return sampledMovement;
                sampledFrame = Time.frameCount;
                sampledMovement = direction.Update(
                    Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveLeft)) || (GameplayKeyBindings.UseDefaultArrow(KeyCode.LeftArrow) && Input.GetKey(KeyCode.LeftArrow)),
                    Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveRight)) || (GameplayKeyBindings.UseDefaultArrow(KeyCode.RightArrow) && Input.GetKey(KeyCode.RightArrow)),
                    Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveUp)) || (GameplayKeyBindings.UseDefaultArrow(KeyCode.UpArrow) && Input.GetKey(KeyCode.UpArrow)),
                    Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.MoveDown)) || (GameplayKeyBindings.UseDefaultArrow(KeyCode.DownArrow) && Input.GetKey(KeyCode.DownArrow)),
                    TouchMovement.sqrMagnitude > 0.0001f ? TouchMovement.x : Input.GetAxisRaw("GamepadLeftHorizontal"),
                    TouchMovement.sqrMagnitude > 0.0001f ? TouchMovement.y : Input.GetAxisRaw("GamepadLeftVertical"),
                    AxisThreshold);
                return sampledMovement;
            }
        }

        // Unity can synthesize mouse input from the first touch. It must not start a
        // mouse-aim windup before the touch UI receives its pointer event.
        internal static bool AllowKeyboardAttack(KeyCode key, bool simulatedMouseTouch) =>
            !simulatedMouseTouch || key < KeyCode.Mouse0 || key > KeyCode.Mouse6;
        private static bool KeyboardAttackAllowed(KeyCode key) =>
            AllowKeyboardAttack(key, Input.simulateMouseWithTouches && Input.touchCount > 0);
        public static bool IsMouseAttackBinding()
        {
            KeyCode key = GameplayKeyBindings.GetKey(KeyboardAction.Attack);
            return key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6;
        }

        public bool KeyboardAttackDown
        {
            get
            {
                KeyCode key = GameplayKeyBindings.GetKey(KeyboardAction.Attack);
                return InputActive && KeyboardAttackAllowed(key) && Input.GetKeyDown(key);
            }
        }
        public bool GamepadAttackDown => InputActive && GamepadActionAllowed(ref suppressGamepadAttack, GameplayGamepadBindings.GetButton(GamepadAction.Attack)) && Input.GetKeyDown(GameplayGamepadBindings.GetButton(GamepadAction.Attack));
        public bool AttackHeld(bool gamepad) => InputActive && (gamepad
            ? GamepadActionAllowed(ref suppressGamepadAttack, GameplayGamepadBindings.GetButton(GamepadAction.Attack)) && Input.GetKey(GameplayGamepadBindings.GetButton(GamepadAction.Attack))
            : KeyboardAttackAllowed(GameplayKeyBindings.GetKey(KeyboardAction.Attack)) && Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.Attack)));
        public Vector2 GamepadAim => InputActive ? new Vector2(Input.GetAxisRaw("GamepadLeftHorizontal"), Input.GetAxisRaw("GamepadLeftVertical")) : Vector2.zero;

        public bool TryAimDirection(bool gamepad, Vector3 origin, Camera camera, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (camera == null) return false;
            if (gamepad)
            {
                Vector2 stick = GamepadAim;
                if (stick.sqrMagnitude < 0.0625f) return false;
                Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
                direction = right * stick.x + forward * stick.y;
            }
            else
            {
                Ray ray = camera.ScreenPointToRay(Input.mousePosition);
                var plane = new Plane(Vector3.up, origin);
                if (!plane.Raycast(ray, out float distance)) return false;
                direction = ray.GetPoint(distance) - origin;
                direction.y = 0f;
            }
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
            return true;
        }
        public bool TryTouchAimDirection(Camera camera, out Vector3 result)
        {
            result = Vector3.zero;
            if (camera == null || TouchAim.sqrMagnitude < 0.0625f) return false;
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
            result = (right * TouchAim.x + forward * TouchAim.y).normalized;
            return result.sqrMagnitude > 0.0001f;
        }

        public bool SprintHeld => InputActive && (TouchSprintHeld || Input.GetKey(GameplayKeyBindings.GetKey(KeyboardAction.Sprint)) ||
            (GamepadActionAllowed(ref suppressGamepadSprint, GameplayGamepadBindings.GetButton(GamepadAction.Sprint)) && Input.GetKey(GameplayGamepadBindings.GetButton(GamepadAction.Sprint))));
    }
}
