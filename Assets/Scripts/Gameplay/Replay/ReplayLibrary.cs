using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace EachOneCoin.Gameplay.Replay
{
    // Local-only metadata: never changes the transferable recording itself.
    public sealed class ReplayLibrary
    {
        public const int MaximumRecordings = 50;
        public const int MaximumFavorites = 10;
        private const string Pattern = "*.replay.json";
        private readonly string directory;
        private string MetadataPath => Path.Combine(directory, "favorites.json");

        [Serializable] private sealed class Metadata { public int version = 1; public string[] favorites = Array.Empty<string>(); }
        [Serializable] private sealed class Timestamp { public string recordedUtc; }

        public ReplayLibrary(string directoryPath) { directory = directoryPath; }

        public bool TryList(out string[] paths, out HashSet<string> favorites, out string error)
        {
            paths = Array.Empty<string>(); favorites = null; error = null;
            try
            {
                if (!ReadFavorites(out favorites, out error)) return false;
                if (!Directory.Exists(directory)) return true;
                paths = Directory.GetFiles(directory, Pattern);
                Array.Sort(paths, (a, b) => { int order = RecordingTime(b).CompareTo(RecordingTime(a)); return order != 0 ? order : string.CompareOrdinal(b, a); });
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法读取录像列表：" + e.Message; return false; }
        }

        private DateTime RecordingTime(string path)
        {
            var info = new FileInfo(path);
            if (info.Length > 0 && info.Length <= ReplayStorage.MaximumBytes)
            {
                try
                {
                    var data = JsonUtility.FromJson<Timestamp>(File.ReadAllText(path, Encoding.UTF8));
                    if (data != null && DateTime.TryParse(data.recordedUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var time)) return time.ToUniversalTime();
                }
                catch (ArgumentException) { }
            }
            return info.LastWriteTimeUtc;
        }

        private bool ReadFavorites(out HashSet<string> favorites, out string error)
        {
            favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase); error = null;
            if (!File.Exists(MetadataPath)) return true;
            try
            {
                if (new FileInfo(MetadataPath).Length > 65536) throw new InvalidDataException("收藏数据过大");
                string json = File.ReadAllText(MetadataPath, Encoding.UTF8);
                if (!json.Contains("\"version\"") || !json.Contains("\"favorites\"")) throw new InvalidDataException("收藏数据缺少必要字段");
                var data = JsonUtility.FromJson<Metadata>(json);
                if (data == null || data.version != 1 || data.favorites == null || data.favorites.Length > MaximumFavorites) throw new InvalidDataException("收藏数据无效");
                foreach (string name in data.favorites)
                    if (!ValidName(name) || !favorites.Add(name)) throw new InvalidDataException("收藏数据无效");
                return true;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法读取收藏数据，已停止自动清理：" + e.Message; return false; }
        }

        private static bool ValidName(string name) => !string.IsNullOrEmpty(name) && name == Path.GetFileName(name) && name.EndsWith(".replay.json", StringComparison.OrdinalIgnoreCase);
        private bool IsLibraryPath(string path) => !string.IsNullOrEmpty(path) && ValidName(Path.GetFileName(path)) && string.Equals(Path.GetFullPath(Path.GetDirectoryName(path)), Path.GetFullPath(directory), StringComparison.OrdinalIgnoreCase);

        private void WriteFavorites(HashSet<string> favorites)
        {
            Directory.CreateDirectory(directory);
            var values = new string[favorites.Count]; favorites.CopyTo(values); Array.Sort(values, StringComparer.OrdinalIgnoreCase);
            string temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".favorites.tmp");
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(new Metadata { favorites = values }), Encoding.UTF8);
                if (File.Exists(MetadataPath)) File.Replace(temp, MetadataPath, null);
                else File.Move(temp, MetadataPath);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public bool TrySetFavorite(string path, bool favorite, out string error)
        {
            error = null;
            try
            {
                if (!IsLibraryPath(path) || !File.Exists(path)) { error = "录像文件不存在"; return false; }
                if (!ReadFavorites(out var favorites, out error)) return false;
                string name = Path.GetFileName(path);
                if (favorite && !favorites.Contains(name) && favorites.Count >= MaximumFavorites) { error = "最多收藏 10 个录像"; return false; }
                if (favorite ? favorites.Add(name) : favorites.Remove(name)) WriteFavorites(favorites);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法更新收藏：" + e.Message; return false; }
        }

        public bool TryDelete(string path, out string error)
        {
            error = null;
            try
            {
                if (!IsLibraryPath(path) || !File.Exists(path)) { error = "录像文件不存在"; return false; }
                if (!ReadFavorites(out var favorites, out error)) return false;
                File.Delete(path);
                if (favorites.Remove(Path.GetFileName(path))) WriteFavorites(favorites);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "删除录像或更新收藏失败：" + e.Message; return false; }
        }

        // The new recording is retained even if cleanup fails. Never delete a favorite.
        public bool TryTrim(string newPath, out string error)
        {
            if (!TryList(out var paths, out var favorites, out error)) return false;
            int excess = paths.Length - MaximumRecordings;
            for (int i = paths.Length - 1; i >= 0 && excess > 0; i--)
            {
                if (string.Equals(paths[i], newPath, StringComparison.OrdinalIgnoreCase) || favorites.Contains(Path.GetFileName(paths[i]))) continue;
                try { File.Delete(paths[i]); excess--; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                { error = "录像已保存，但自动清理失败：" + e.Message; return false; }
            }
            if (excess > 0) { error = "录像已保存，但没有足够的未收藏录像可清理"; return false; }
            return true;
        }
    }
}
