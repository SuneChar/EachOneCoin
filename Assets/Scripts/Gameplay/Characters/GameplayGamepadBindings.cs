using System;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public enum GamepadAction { Attack, Sprint, Pause, MinimapToggle, MinimapHold }

    // Menu confirm/cancel and left-stick navigation remain fixed and are not rebindable.
    public static class GameplayGamepadBindings
    {
        private const string Prefix = "Input.Gamepad.v1.";
        private static readonly KeyCode[] Defaults = { KeyCode.JoystickButton3, KeyCode.JoystickButton7, KeyCode.JoystickButton11, KeyCode.JoystickButton10 };
        private const KeyCode DefaultHoldButton = KeyCode.JoystickButton9;
        private static readonly KeyCode[] Buttons = new KeyCode[4];
        public static readonly string[] HoldAxes = { "GamepadAxis3", "GamepadAxis6", "GamepadAxis7", "GamepadAxis8", "GamepadAxis9", "GamepadAxis10" };
        private static bool loaded;
        private static bool holdIsAxis;
        private static KeyCode holdButton;
        private static int holdAxis;
        private static float holdRest;
        private static int holdSign;

        public static KeyCode GetButton(GamepadAction action)
        {
            EnsureLoaded();
            int index = (int)action;
            if (index < 0 || index >= Buttons.Length) throw new ArgumentOutOfRangeException(nameof(action));
            return Buttons[index];
        }

        public static bool HoldUsesAxis { get { EnsureLoaded(); return holdIsAxis; } }
        public static string HoldAxisName { get { EnsureLoaded(); return HoldAxes[holdAxis]; } }
        public static KeyCode HoldButton { get { EnsureLoaded(); return holdButton; } }
        public static float HoldRest { get { EnsureLoaded(); return holdRest; } }
        public static int HoldSign { get { EnsureLoaded(); return holdSign; } }
        public static string FormatButton(KeyCode button)
        {
            return button >= KeyCode.JoystickButton0 && button <= KeyCode.JoystickButton19
                ? "按键" + ((int)button - (int)KeyCode.JoystickButton0)
                : button.ToString();
        }

        public static string FormatHoldBinding()
        {
            EnsureLoaded();
            return holdIsAxis ? "轴" + HoldAxes[holdAxis].Substring("GamepadAxis".Length) : FormatButton(holdButton);
        }

        public static bool IsMinimapHoldPressed()
        {
            EnsureLoaded();
            return holdIsAxis ? (Input.GetAxisRaw(HoldAxes[holdAxis]) - holdRest) * holdSign > 0.5f : Input.GetKey(holdButton);
        }

        public static bool TrySetButton(GamepadAction action, KeyCode button, out GamepadAction conflict)
        {
            EnsureLoaded();
            int index = (int)action;
            if (index < 0 || index > 4) throw new ArgumentOutOfRangeException(nameof(action));
            conflict = action;
            if (!IsAllowedButton(button)) return false;
            for (int i = 0; i < Buttons.Length; i++)
            {
                if (i == index || Buttons[i] != button) continue;
                conflict = (GamepadAction)i;
                return false;
            }
            if (index != 4 && !holdIsAxis && holdButton == button) { conflict = GamepadAction.MinimapHold; return false; }
            if (index == 4) { holdIsAxis = false; holdButton = button; }
            else Buttons[index] = button;
            Save();
            return true;
        }

        public static bool TrySetHoldAxis(int index, float rest, int sign)
        {
            EnsureLoaded();
            if (index < 0 || index >= HoldAxes.Length || float.IsNaN(rest) || float.IsInfinity(rest) || rest < -1f || rest > 1f || (sign != -1 && sign != 1)) return false;
            holdIsAxis = true; holdAxis = index; holdRest = rest; holdSign = sign;
            Save();
            return true;
        }

        public static void ResetToDefaults()
        {
            Array.Copy(Defaults, Buttons, Defaults.Length);
            holdIsAxis = false; holdButton = DefaultHoldButton; holdAxis = 0; holdRest = 0f; holdSign = 1;
            loaded = true;
            Save();
        }

        public static void Reload() { loaded = false; EnsureLoaded(); }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            bool valid = true;
            for (int i = 0; i < Buttons.Length; i++)
            {
                Buttons[i] = (KeyCode)PlayerPrefs.GetInt(Prefix + (GamepadAction)i, (int)Defaults[i]);
                if (!IsAllowedButton(Buttons[i])) valid = false;
                for (int j = 0; j < i; j++) if (Buttons[i] == Buttons[j]) valid = false;
            }
            holdIsAxis = PlayerPrefs.GetInt(Prefix + "HoldIsAxis", 0) == 1;
            holdButton = (KeyCode)PlayerPrefs.GetInt(Prefix + "HoldButton", (int)DefaultHoldButton);
            holdAxis = PlayerPrefs.GetInt(Prefix + "HoldAxis", 0);
            holdRest = PlayerPrefs.GetFloat(Prefix + "HoldRest", 0f);
            holdSign = PlayerPrefs.GetInt(Prefix + "HoldSign", 1);
            if (holdAxis < 0 || holdAxis >= HoldAxes.Length || float.IsNaN(holdRest) || float.IsInfinity(holdRest) || holdRest < -1f || holdRest > 1f || (holdSign != -1 && holdSign != 1)) valid = false;
            if (!holdIsAxis)
            {
                if (!IsAllowedButton(holdButton)) valid = false;
                for (int i = 0; i < Buttons.Length; i++) if (Buttons[i] == holdButton) valid = false;
            }
            if (!valid) { Array.Copy(Defaults, Buttons, Defaults.Length); holdIsAxis = false; holdButton = DefaultHoldButton; holdAxis = 0; holdRest = 0f; holdSign = 1; }
            loaded = true;
        }

        private static bool IsAllowedButton(KeyCode key) => key >= KeyCode.JoystickButton2 && key <= KeyCode.JoystickButton19;
        private static void Save()
        {
            for (int i = 0; i < Buttons.Length; i++) PlayerPrefs.SetInt(Prefix + (GamepadAction)i, (int)Buttons[i]);
            PlayerPrefs.SetInt(Prefix + "HoldIsAxis", holdIsAxis ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "HoldButton", (int)holdButton);
            PlayerPrefs.SetInt(Prefix + "HoldAxis", holdAxis);
            PlayerPrefs.SetFloat(Prefix + "HoldRest", holdRest);
            PlayerPrefs.SetInt(Prefix + "HoldSign", holdSign);
            PlayerPrefs.Save();
        }
    }
}
