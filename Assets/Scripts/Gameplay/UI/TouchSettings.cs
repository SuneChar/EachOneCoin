using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // Shared access to the touch stick preference so the gameplay overlay and both settings
    // pages (main menu and in-game) read and write the same value.
    public static class TouchSettings
    {
        private const string JoystickModeKey = "Touch.JoystickMode";
        internal const TouchJoystickMode DefaultJoystickMode = TouchJoystickMode.Floating;

        // The device reports Android; Play Mode in the Editor reports the host platform, so the
        // Android build target is used as the preview switch there.
        public static bool TouchControlsAvailable
        {
            get
            {
                if (Application.platform == RuntimePlatform.Android) return true;
#if UNITY_EDITOR
                return UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android;
#else
                return false;
#endif
            }
        }

        public static TouchJoystickMode JoystickMode
        {
            get
            {
                int savedMode = PlayerPrefs.GetInt(JoystickModeKey, (int)DefaultJoystickMode);
                switch (savedMode)
                {
                    case (int)TouchJoystickMode.Fixed: return TouchJoystickMode.Fixed;
                    case (int)TouchJoystickMode.Floating: return TouchJoystickMode.Floating;
                    default: return DefaultJoystickMode;
                }
            }
            set
            {
                PlayerPrefs.SetInt(JoystickModeKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static string JoystickModeLabel(TouchJoystickMode mode)
        {
            return mode == TouchJoystickMode.Floating ? "摇杆：浮动" : "摇杆：固定";
        }
    }
}
