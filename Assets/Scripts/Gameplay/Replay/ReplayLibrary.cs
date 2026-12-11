using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace EachOneCoin.Gameplay.Replay
{
    // Local-only metadata: never changes the transferable recording itself.
    public sealed class ReplayLibrary
    {
        public const int MaximumRecordings = 50;
        public const int MaximumFavorites = 10;
        private const string Pattern = "*.replay.json";
        internal static readonly object StorageLock = new object();
        private readonly string directory;
        private string MetadataPath => Path.Combine(directory, "favorites.json");

        [Serializable] private sealed class Metadata { public int version = 1; public string[] favorites = Array.Empty<string>(); }

        public ReplayLibrary(string directoryPath) { directory = directoryPath; }

        public bool TryList(out string[] paths, out HashSet<string> favorites, out string error)
        {
            lock (StorageLock) return TryListLocked(out paths, out favorites, out error);
        }

        private bool TryListLocked(out string[] paths, out HashSet<string> favorites, out string error)
        {
            paths = Array.Empty<string>(); favorites = null; error = null;
            try
            {
                if (!ReadFavorites(out favorites, out error)) return false;
                if (!Directory.Exists(directory)) return true;
                paths = Directory.GetFiles(directory, Pattern);
                var timestamps = new DateTime[paths.Length];
                for (int i = 0; i < paths.Length; i++) timestamps[i] = RecordingTime(paths[i]);
                Array.Sort(timestamps, paths, Comparer<DateTime>.Create((a, b) => b.CompareTo(a)));
                // Array.Sort is not stable; preserve deterministic filename ordering for equal timestamps.
                for (int start = 0; start < paths.Length;)
                {
                    int end = start + 1;
                    while (end < paths.Length && timestamps[end] == timestamps[start]) end++;
                    Array.Sort(paths, start, end - start, Comparer<string>.Create((a, b) => string.CompareOrdinal(b, a)));
                    start = end;
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法读取录像列表：" + e.Message; return false; }
        }

        private DateTime RecordingTime(string path)
        {
            var info = new FileInfo(path);
            try
            {
                if (info.Length > 0 && info.Length <= ReplayStorage.MaximumBytes)
                {
                    // Replay headers precede the large frame arrays. Stream to the top-level field
                    // rather than loading and parsing the entire recording on every comparison.
                    using (var text = new StreamReader(path, Encoding.UTF8, true, 4096))
                    using (var reader = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None })
                    {
                        if (reader.Read() && reader.TokenType == JsonToken.StartObject)
                            while (reader.Read() && reader.TokenType == JsonToken.PropertyName)
                            {
                                string name = (string)reader.Value;
                                if (!reader.Read()) break;
                                if (name == "recordedUtc" && reader.TokenType == JsonToken.String &&
                                    DateTime.TryParse((string)reader.Value, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var time)) return time.ToUniversalTime();
                                reader.Skip();
                            }
                    }
                }
            }
            catch (Exception e) when (e is ArgumentException || e is JsonException || e is IOException || e is UnauthorizedAccessException) { }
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
                if (File.Exists(MetadataPath))
                {
                    // Windows can transiently deny replacement while another process inspects the file.
                    // Retry only while the temporary file still exists; never fall back to delete-then-move.
                    for (int attempt = 0; ; attempt++)
                    {
                        try { File.Replace(temp, MetadataPath, null); break; }
                        catch (IOException) when (attempt < 3 && File.Exists(temp)) { System.Threading.Thread.Sleep(10 * (attempt + 1)); }
                    }
                }
                else File.Move(temp, MetadataPath);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public bool TrySetFavorite(string path, bool favorite, out string error)
        {
            lock (StorageLock) return TrySetFavoriteLocked(path, favorite, out error);
        }

        private bool TrySetFavoriteLocked(string path, bool favorite, out string error)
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
            lock (StorageLock) return TryDeleteLocked(path, out error);
        }

        private bool TryDeleteLocked(string path, out string error)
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
            lock (StorageLock) return TryTrimLocked(newPath, out error);
        }

        private bool TryTrimLocked(string newPath, out string error)
        {
            if (!ReadFavorites(out _, out error)) return false;
            try
            {
                if (!Directory.Exists(directory) || Directory.GetFiles(directory, Pattern).Length <= MaximumRecordings) return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法读取录像目录：" + e.Message; return false; }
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
