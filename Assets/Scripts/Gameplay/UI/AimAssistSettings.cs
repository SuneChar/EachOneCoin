using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public enum AimAssistStrength { Off, Low, Medium, High }

    // One local preference is shared by both settings pages and both match modes.
    public static class AimAssistSettings
    {
        private const string Key = "Gameplay.AimAssistStrength";
        private static AimAssistStrength? cached;

        public static AimAssistStrength Strength
        {
            get
            {
                if (!cached.HasValue) cached = ValidStrength(PlayerPrefs.GetInt(Key, (int)AimAssistStrength.Medium));
                return cached.Value;
            }
            set
            {
                cached = ValidStrength((int)value);
                PlayerPrefs.SetInt(Key, (int)cached.Value);
                PlayerPrefs.Save();
            }
        }

        public static float MaxAngle
        {
            get
            {
                switch (Strength)
                {
                    case AimAssistStrength.Low: return 4f;
                    case AimAssistStrength.High: return 12f;
                    case AimAssistStrength.Off: return 0f;
                    default: return 8f;
                }
            }
        }

        private static AimAssistStrength ValidStrength(int value) =>
            value >= (int)AimAssistStrength.Off && value <= (int)AimAssistStrength.High
                ? (AimAssistStrength)value : AimAssistStrength.Medium;
    }
}
