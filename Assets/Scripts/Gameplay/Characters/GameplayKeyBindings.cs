using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public enum KeyboardAction
    {
        MoveLeft,
        MoveRight,
        MoveUp,
        MoveDown,
        Attack,
        Sprint,
        Pause,
        MinimapToggle,
        MinimapHold
    }

    // Gameplay keyboard bindings are separate from menu navigation and controller axes.
    public static class GameplayKeyBindings
    {
        private const string PreferencePrefix = "Input.Keyboard.v1.";
        private static readonly KeyCode[] Defaults =
        {
            KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S,
            KeyCode.Space, KeyCode.LeftShift, KeyCode.Escape, KeyCode.M, KeyCode.CapsLock
        };
        private static readonly KeyCode[] Current = new KeyCode[Defaults.Length];
        private static bool loaded;

        public static KeyCode GetKey(KeyboardAction action)
        {
            EnsureLoaded();
            return Current[ActionIndex(action)];
        }

        public static KeyCode GetDefault(KeyboardAction action) => Defaults[ActionIndex(action)];

        // Preserve the original arrow-key alternatives while default movement bindings are in use.
        // A key explicitly assigned to any action must never also drive an alternative direction.
        public static bool UseDefaultArrow(KeyCode arrow)
        {
            EnsureLoaded();
            for (int i = 0; i < 4; i++) if (Current[i] != Defaults[i]) return false;
            for (int i = 0; i < Current.Length; i++) if (Current[i] == arrow) return false;
            return true;
        }

        // Duplicate keys are rejected rather than silently stealing another action's binding.
        public static bool TrySetKey(KeyboardAction action, KeyCode key, out KeyboardAction conflict)
        {
            EnsureLoaded();
            int index = ActionIndex(action);
            conflict = action;
            if (!IsKeyboardKey(key)) return false;
            for (int i = 0; i < Current.Length; i++)
            {
                if (i == index || Current[i] != key) continue;
                conflict = (KeyboardAction)i;
                return false;
            }
            Current[index] = key;
            // Write a complete valid snapshot, including after a corrupt configuration fallback.
            for (int i = 0; i < Current.Length; i++)
                PlayerPrefs.SetInt(PreferencePrefix + (KeyboardAction)i, (int)Current[i]);
            PlayerPrefs.Save();
            return true;
        }

        public static void ResetToDefaults()
        {
            for (int i = 0; i < Current.Length; i++)
            {
                Current[i] = Defaults[i];
                PlayerPrefs.DeleteKey(PreferencePrefix + (KeyboardAction)i);
            }
            loaded = true;
            PlayerPrefs.Save();
        }

        // Re-read after external preference changes or in isolated tests.
        public static void Reload()
        {
            loaded = false;
            EnsureLoaded();
        }

        private static void EnsureLoaded()
        {
            if (loaded) return;
            bool valid = true;
            for (int i = 0; i < Current.Length; i++)
            {
                var action = (KeyboardAction)i;
                var key = (KeyCode)PlayerPrefs.GetInt(PreferencePrefix + action, (int)Defaults[i]);
                if (!IsKeyboardKey(key)) valid = false;
                for (int j = 0; j < i; j++) if (Current[j] == key) valid = false;
                Current[i] = key;
            }
            // A partial or corrupt saved configuration must not create unreachable actions.
            if (!valid) System.Array.Copy(Defaults, Current, Defaults.Length);
            loaded = true;
        }

        private static bool IsKeyboardKey(KeyCode key)
        {
            return key > KeyCode.None && key < KeyCode.Mouse0 && System.Enum.IsDefined(typeof(KeyCode), key);
        }

        private static int ActionIndex(KeyboardAction action)
        {
            int index = (int)action;
            if (index < 0 || index >= Defaults.Length) throw new System.ArgumentOutOfRangeException(nameof(action));
            return index;
        }
    }
}
