using System;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public enum TouchLayoutControl { Movement, Attack, Sprint, Spectator, Pause }

    [Serializable]
    public struct TouchLayoutEntry
    {
        public bool configured;
        public Vector2 normalizedPosition;
        public float scale;
    }

    [Serializable]
    public sealed class TouchLayoutData
    {
        public int version = 1;
        public TouchLayoutEntry[] controls = new TouchLayoutEntry[5];

        public TouchLayoutData Copy()
        {
            var result = new TouchLayoutData();
            Array.Copy(controls, result.controls, controls.Length);
            return result;
        }
    }

    public static class TouchLayoutSettings
    {
        private const string Key = "Touch.Layout.v1";
        public const float MinimumScale = 0.6f;
        public const float MaximumScale = 1.5f;

        public static TouchLayoutData Load()
        {
            var layout = LoadOverrides();
            for (int index = 0; index < layout.controls.Length; index++)
            {
                if (!layout.controls[index].configured)
                    layout.controls[index] = GetDefaultEntry((TouchLayoutControl)index);
            }
            return layout;
        }

        // The editor saves only the controls the player has customized.
        internal static TouchLayoutData LoadOverrides()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new TouchLayoutData();
            try
            {
                var value = JsonUtility.FromJson<TouchLayoutData>(json);
                return IsValid(value) ? value : new TouchLayoutData();
            }
            catch (ArgumentException) { return new TouchLayoutData(); }
        }

        internal static TouchLayoutEntry GetDefaultEntry(TouchLayoutControl control)
        {
            switch (control)
            {
                case TouchLayoutControl.Movement:
                    return DefaultEntry(new Vector2(0.151012212f, 0.276285470f), 1.5f);
                case TouchLayoutControl.Attack:
                    return DefaultEntry(new Vector2(0.748544574f, 0.354317158f), 1.225296736f);
                case TouchLayoutControl.Sprint:
                    return DefaultEntry(new Vector2(0.880458713f, 0.506060779f), 1.192723632f);
                default:
                    return default;
            }
        }

        public static bool Save(TouchLayoutData value)
        {
            if (!IsValid(value)) return false;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(value));
            PlayerPrefs.Save();
            return true;
        }

        public static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static bool IsValid(TouchLayoutData value)
        {
            if (value == null || value.version != 1 || value.controls == null || value.controls.Length != 5) return false;
            foreach (var entry in value.controls)
            {
                if (!entry.configured) continue;
                if (!Finite(entry.normalizedPosition.x) || !Finite(entry.normalizedPosition.y) || !Finite(entry.scale) ||
                    entry.normalizedPosition.x < 0f || entry.normalizedPosition.x > 1f ||
                    entry.normalizedPosition.y < 0f || entry.normalizedPosition.y > 1f ||
                    entry.scale < MinimumScale || entry.scale > MaximumScale) return false;
            }
            return true;
        }

        // Positions are stored relative to the safe rectangle, not the full screen.
        public static Vector2 ClampToSafeArea(Vector2 normalized, Rect safeArea, Vector2 controlSizePixels)
        {
            if (!Finite(normalized.x) || !Finite(normalized.y) || !Finite(safeArea.width) || !Finite(safeArea.height) ||
                !Finite(controlSizePixels.x) || !Finite(controlSizePixels.y) || safeArea.width <= 0f || safeArea.height <= 0f)
                return new Vector2(0.5f, 0.5f);
            float halfX = Mathf.Clamp01(Mathf.Max(0f, controlSizePixels.x) / safeArea.width * 0.5f);
            float halfY = Mathf.Clamp01(Mathf.Max(0f, controlSizePixels.y) / safeArea.height * 0.5f);
            float x = halfX >= 0.5f ? 0.5f : Mathf.Clamp(normalized.x, halfX, 1f - halfX);
            float y = halfY >= 0.5f ? 0.5f : Mathf.Clamp(normalized.y, halfY, 1f - halfY);
            return new Vector2(x, y);
        }

        private static TouchLayoutEntry DefaultEntry(Vector2 normalizedPosition, float scale) =>
            new TouchLayoutEntry { configured = true, normalizedPosition = normalizedPosition, scale = scale };

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
