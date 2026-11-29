using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EachOneCoin.Gameplay
{
    public static class PlayerNameStore
    {
        public const int MaxNameLength = 12;
        private const string KeyPrefix = "EachOneCoin.PlayerName";

        private static string CurrentKey
        {
            get
            {
#if UNITY_EDITOR
                return BuildStorageKey(Application.dataPath, true);
#else
                return KeyPrefix;
#endif
            }
        }

        public static string CleanRaw(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (char.IsControl(c) || c == '<' || c == '>') continue;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        public static int MeasureLength(string raw)
        {
            return CleanRaw(raw).Length;
        }

        public static bool TryValidate(string raw, out string sanitized, out int length, out string error)
        {
            sanitized = CleanRaw(raw);
            length = sanitized.Length;
            if (length > MaxNameLength)
            {
                error = $"昵称过长（当前 {length}/{MaxNameLength} 字），请删减后再保存";
                return false;
            }
            error = string.Empty;
            return true;
        }

        public static string SanitizeForStorage(string raw)
        {
            string cleaned = CleanRaw(raw);
            if (string.IsNullOrEmpty(cleaned)) return string.Empty;
            if (cleaned.Length <= MaxNameLength) return cleaned;
            return cleaned.Substring(0, MaxNameLength).Trim();
        }

        public static string LoadPlayerName(string fallback = "")
        {
            string stored = PlayerPrefs.GetString(CurrentKey, string.Empty);
            string sanitized = SanitizeForStorage(stored);
            if (string.IsNullOrEmpty(sanitized)) return fallback ?? string.Empty;
            return sanitized;
        }

        public static bool SavePlayerName(string raw, out string saved, out string error)
        {
            if (!TryValidate(raw, out saved, out _, out error)) return false;
            PlayerPrefs.SetString(CurrentKey, saved);
            PlayerPrefs.Save();
            return true;
        }

        public static void SavePlayerName(string name)
        {
            string sanitized = SanitizeForStorage(name);
            PlayerPrefs.SetString(CurrentKey, sanitized);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(CurrentKey);
            PlayerPrefs.Save();
        }

        internal static string BuildStorageKey(string dataPath, bool isolateByPath)
        {
            if (!isolateByPath || string.IsNullOrWhiteSpace(dataPath)) return KeyPrefix;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(dataPath.Trim().ToLowerInvariant()));
                var sb = new StringBuilder(KeyPrefix.Length + 1 + 16);
                sb.Append(KeyPrefix).Append('.');
                for (int i = 0; i < 8 && i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }
    }
}
