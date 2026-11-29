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
        // Older builds defaulted attack to Space; saved values are migrated once to the new default.
        private const string AttackMigrationPrefix = "Input.Keyboard.v1.Migration.AttackMouse1";
        private const KeyCode LegacyAttackDefault = KeyCode.Space;
        private static readonly KeyCode[] Defaults =
        {
            KeyCode.A, KeyCode.D, KeyCode.W, KeyCode.S,
            KeyCode.Mouse0, KeyCode.LeftShift, KeyCode.Escape, KeyCode.M, KeyCode.CapsLock
        };
        private static readonly KeyCode[] Current = new KeyCode[Defaults.Length];
        private static bool loaded;

        public static KeyCode GetKey(KeyboardAction action)
        {
            EnsureLoaded();
            return Current[ActionIndex(action)];
        }

        public static KeyCode GetDefault(KeyboardAction action) => Defaults[ActionIndex(action)];

        // Mouse buttons are bindable, so the raw enum name ("Mouse0") is not a usable label.
        public static string FormatKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "鼠标左键";
                case KeyCode.Mouse1: return "鼠标右键";
                case KeyCode.Mouse2: return "鼠标中键";
                default: return key.ToString();
            }
        }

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
            MigrateLegacyAttackDefault();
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

        // Attack is bound to a mouse button, so the three primary mouse buttons are valid bindings.
        private static bool IsKeyboardKey(KeyCode key)
        {
            return key > KeyCode.None && key <= KeyCode.Mouse2 && System.Enum.IsDefined(typeof(KeyCode), key);
        }

        // A player who never rebound attack still has the old Space default in PlayerPrefs; without a
        // one-time migration that stored value would keep overriding the new left-mouse default.
        private static void MigrateLegacyAttackDefault()
        {
            if (PlayerPrefs.GetInt(AttackMigrationPrefix, 0) != 0) return;
            string key = PreferencePrefix + KeyboardAction.Attack;
            if (!PlayerPrefs.HasKey(key) || PlayerPrefs.GetInt(key, (int)LegacyAttackDefault) == (int)LegacyAttackDefault)
            {
                PlayerPrefs.SetInt(key, (int)GetDefault(KeyboardAction.Attack));
            }
            PlayerPrefs.SetInt(AttackMigrationPrefix, 1);
            PlayerPrefs.Save();
        }

        private static int ActionIndex(KeyboardAction action)
        {
            int index = (int)action;
            if (index < 0 || index >= Defaults.Length) throw new System.ArgumentOutOfRangeException(nameof(action));
            return index;
        }
    }
}
