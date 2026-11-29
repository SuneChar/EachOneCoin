using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace EachOneCoin.Gameplay.Codex
{
    public sealed class JsonProgressionStorage : IProgressionStorage
    {
        private const string FilePrefix = "progression";
        private readonly string filePath;

        public string FilePath => filePath;

        public JsonProgressionStorage()
            : this(ResolveDefaultFilePath())
        {
        }

        public JsonProgressionStorage(string customFilePath)
        {
            filePath = string.IsNullOrWhiteSpace(customFilePath) ? ResolveDefaultFilePath() : customFilePath;
        }

        public bool TryLoad(out ProgressionSaveData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(filePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    BackupCorruptFile();
                    return false;
                }

                var parsed = JsonUtility.FromJson<ProgressionSaveData>(json);
                if (parsed == null)
                {
                    BackupCorruptFile();
                    return false;
                }

                if (parsed.counters == null) parsed.counters = new System.Collections.Generic.List<MetricCounterEntry>();
                if (parsed.unlockedAchievementIds == null) parsed.unlockedAchievementIds = new System.Collections.Generic.List<string>();
                if (parsed.playedMapIds == null) parsed.playedMapIds = new System.Collections.Generic.List<string>();
                if (parsed.viewedCodexIds == null) parsed.viewedCodexIds = new System.Collections.Generic.List<string>();
                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonProgressionStorage] Failed to load progression file '{filePath}', backing up and resetting: {ex.Message}");
                BackupCorruptFile();
                data = null;
                return false;
            }
        }

        public void Save(ProgressionSaveData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(filePath)) return;

            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, true);
                string tempPath = filePath + ".tmp";
                File.WriteAllText(tempPath, json, Encoding.UTF8);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                File.Move(tempPath, filePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonProgressionStorage] Failed to save progression file '{filePath}': {ex.Message}");
            }
        }

        public void Clear()
        {
            if (string.IsNullOrWhiteSpace(filePath)) return;
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonProgressionStorage] Failed to clear progression file '{filePath}': {ex.Message}");
            }
        }

        private void BackupCorruptFile()
        {
            try
            {
                if (!File.Exists(filePath)) return;
                string corruptPath = filePath + ".corrupt";
                if (File.Exists(corruptPath))
                {
                    File.Delete(corruptPath);
                }
                File.Move(filePath, corruptPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonProgressionStorage] Failed to backup corrupt file '{filePath}': {ex.Message}");
            }
        }

        public static string ResolveDefaultFilePath()
        {
            string baseDir = Application.persistentDataPath;
#if UNITY_EDITOR
            string fileName = BuildFileName(Application.dataPath, true);
#else
            string fileName = BuildFileName(string.Empty, false);
#endif
            return Path.Combine(baseDir, fileName);
        }

        public static string BuildFileName(string dataPath, bool isolateByPath)
        {
            if (!isolateByPath || string.IsNullOrWhiteSpace(dataPath))
            {
                return FilePrefix + ".json";
            }

            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(dataPath.Trim().ToLowerInvariant()));
                var sb = new StringBuilder(FilePrefix.Length + 1 + 16 + 5);
                sb.Append(FilePrefix).Append('.');
                for (int i = 0; i < 8 && i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                sb.Append(".json");
                return sb.ToString();
            }
        }
    }
}
