using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace EachOneCoin.Gameplay.Replay
{
    public static class ReplayStorage
    {
        public const int MaximumBytes = 16 * 1024 * 1024;
        public const int MaximumGridCells = 65536;
        public static string LastSaveWarning { get; private set; }
        public static string DirectoryPath => Path.Combine(Application.persistentDataPath, "Replays");

        public static bool Validate(ReplayData data, string gameVersion, out string error)
        {
            error = null;
            if (data == null || !data.complete) error = "录像不完整";
            else if (data.formatVersion == 1) error = "旧版录像缺少地图校验信息，无法安全播放";
            else if (!SupportedFormat(data.formatVersion) || data.gameVersion != gameVersion) error = "录像版本不兼容";
            else if (!TryDimensions(data, out _, out _)) error = "录像地图尺寸无效或超出限制";
            else if (!ValidFingerprint(data.mapFingerprint)) error = "录像地图校验信息无效";
            else if (!Guid.TryParseExact(data.matchId, "N", out _) || !DateTime.TryParse(data.recordedUtc, out _) ||
                data.coinsToWin <= 0 || data.initialMaxHealth < 0 || data.initialMaxHealth > 1000 || !Finite(data.duration) || data.duration <= 0f || data.frames == null ||
                data.frames.Length == 0 || data.frames.Length > 10000 || data.events == null || data.events.Length > 30000) error = "录像数据无效";
            else
            {
                TryDimensions(data, out int width, out int height);
                int cellCount = width * height;
                float previous = -1f;
                int patrolCount = -1, spikeCount = -1;
                foreach (var frame in data.frames)
                {
                    if (frame == null || !Finite(frame.time) || frame.time < 0f || frame.time < previous ||
                        !Finite(frame.remaining) || frame.remaining < 0f || frame.remaining > data.duration + 0.1f ||
                        frame.matchStatus < 0 || frame.matchStatus > (int)MatchStatus.Finished ||
                        frame.participants == null || frame.participants.Length != 4 ||
                        (frame.paintProgress != null && frame.paintProgress.Length != 0 && frame.paintProgress.Length != 4) ||
                        (data.formatVersion == ReplayData.LegacyFormat ? frame.gridOwners == null || frame.gridOwners.Length != cellCount : !ReplayGridCodec.TryDecode(frame.packedGridOwners, cellCount, out _)) ||
                        frame.coins == null || frame.coins.Length > cellCount || frame.patrolPositions == null || frame.spikes == null ||
                        frame.patrolPositions.Length > 256 || frame.spikes.Length > 256 ||
                        (patrolCount >= 0 && patrolCount != frame.patrolPositions.Length) || (spikeCount >= 0 && spikeCount != frame.spikes.Length) ||
                        double.IsNaN(frame.mineElapsed) || double.IsInfinity(frame.mineElapsed) || frame.mineElapsed < 0 || frame.mineElapsed > data.duration + 0.1 ||
                        frame.nextMineEvent < 0 || frame.nextMineEvent > CoinSpawnSchedule.EventCount || frame.warningMine < -1 || frame.warningMine > 3 ||
                        frame.warningX == null || frame.warningY == null || frame.warningX.Length != frame.warningY.Length || frame.warningX.Length > CoinSpawnSchedule.MaximumCoinsPerEvent ||
                        (frame.warningMine < 0 && frame.warningX.Length != 0) || (frame.warningMine >= 0 && frame.warningX.Length == 0))
                    { error = "录像帧无效"; break; }
                    patrolCount = frame.patrolPositions.Length; spikeCount = frame.spikes.Length;
                    foreach (var p in frame.participants)
                        if (!Finite(p.position) || !Finite(p.facing) || !Finite(p.aimDirection) || !Finite(p.aimCharge) || p.aimCharge < 0f || p.aimCharge > 1f || !Finite(p.stamina) || p.stamina < 0 || p.status < 0 || p.status > (int)ParticipantStatus.Lost ||
                            p.health < 0 || p.maxHealth < 0 || p.health > p.maxHealth || p.coins < 0 || p.finishOrder < 0 || p.finishOrder > 4)
                            error = "录像参与者无效";
                    if (frame.paintProgress != null)
                        foreach (var paint in frame.paintProgress)
                            if (paint.active && (paint.x < 0 || paint.x >= width || paint.y < 0 || paint.y >= height || paint.percent > 100)) error = "录像涂色进度无效";
                    if (data.formatVersion == ReplayData.LegacyFormat) foreach (byte owner in frame.gridOwners) if (owner > 4) error = "录像格子无效";
                    var ids = new System.Collections.Generic.HashSet<uint>();
                    foreach (var coin in frame.coins)
                        if (coin.id == 0 || coin.kind > 1 || coin.x < 0 || coin.x >= width || coin.y < 0 || coin.y >= height || !ids.Add(coin.id)) error = "录像金币无效";
                    for (int i = 0; i < frame.warningX.Length; i++) if (frame.warningX[i] >= width || frame.warningY[i] >= height) error = "录像警告无效";
                    foreach (var p in frame.patrolPositions) if (!Finite(p)) error = "录像障碍无效";
                    foreach (var spike in frame.spikes) if (!Finite(spike.height) || !Finite(spike.remainingFraction) || spike.remainingFraction < 0 || spike.remainingFraction > 1) error = "录像障碍无效";
                    if (error != null) break;
                    previous = frame.time;
                }
                if (error == null && (data.frames[0].time != 0f || data.frames[data.frames.Length - 1].matchStatus != (int)MatchStatus.Finished)) error = "录像缺少完整起止状态";
                float eventTime = -1f;
                int sequence = -1;
                foreach (var item in data.events)
                {
                    if (!Finite(item.time) || item.time < 0f || item.time < eventTime || item.time > previous || item.sequence <= sequence)
                    { error = "录像事件顺序无效"; break; }
                    if (!Finite(item.direction) || (item.type != "attack" && item.type != "feed" && item.type != "corpse" && item.type != "sound") ||
                        (item.type == "sound" && (!data.hasRecordedAudio || item.value < 0 || item.value > 6 || item.detail < 0 || (item.value != 6 && item.detail != 0))) ||
                        (item.type == "corpse" && (item.actor < 0 || item.actor >= 4 || !Finite(item.charge) || item.charge < 0f || (data.formatVersion >= 3 && !Finite(item.corpsePosition)))))
                    { error = "录像事件数据无效"; break; }
                    eventTime = item.time;
                    sequence = item.sequence;
                }
            }
            return error == null;
        }

        public static bool IsMapSupported(ArenaMapDefinition map, out string error)
        {
            if (!ArenaMapValidator.TryValidate(map, out error)) return false;
            if (!ValidDimensions(map.Width, map.Height))
            { error = "录像地图尺寸超出限制（最多 65536 格，单边最多 65536 格）"; return false; }
            int patrols = 0, spikes = 0;
            foreach (var item in map.Objects)
            {
                patrols += item.prefab.GetComponentsInChildren<LinearPatrolObstacle>(true).Length;
                spikes += item.prefab.GetComponentsInChildren<TimedSpikeTrap>(true).Length;
            }
            if (patrols > 256 || spikes > 256) { error = "地图动态障碍过多，无法录制"; return false; }
            return true;
        }

        public static bool TryResolveMap(ReplayData data, ArenaMapDefinition[] maps, out ArenaMapDefinition map, out string error)
        {
            map = null;
            if (data == null || !SupportedFormat(data.formatVersion) || !TryDimensions(data, out int width, out int height) || !ValidFingerprint(data.mapFingerprint))
            { error = "录像缺少有效地图校验信息"; return false; }
            if (maps != null) foreach (var candidate in maps)
            {
                if (candidate == null || candidate.Width != width || candidate.Height != height || !IsMapSupported(candidate, out _) ||
                    !string.Equals(data.mapFingerprint, ArenaMapFingerprint.Compute(candidate), StringComparison.Ordinal)) continue;
                if (map != null && map != candidate)
                { map = null; error = "录像地图匹配到多个资源"; return false; }
                map = candidate;
            }
            if (map == null) { error = "录像地图缺失、已更改或不受支持"; return false; }
            error = null;
            return true;
        }

        public static bool MatchesMap(ReplayData data, ArenaMapDefinition map, out string error)
        {
            error = null;
            if (data == null || !SupportedFormat(data.formatVersion) || !TryDimensions(data, out int width, out int height) || !ValidFingerprint(data.mapFingerprint))
            { error = "录像缺少有效地图校验信息"; return false; }
            if (!IsMapSupported(map, out error)) return false;
            if (map.Width != width || map.Height != height) { error = "录像地图尺寸不匹配"; return false; }
            if (!string.Equals(data.mapFingerprint, ArenaMapFingerprint.Compute(map), StringComparison.Ordinal))
            { error = "录像地图与所选地图不一致"; return false; }
            return true;
        }

        private static bool SupportedFormat(int version) => version == ReplayData.LegacyFormat || version == ReplayData.CurrentFormat;
        private static bool ValidDimensions(int width, int height) => width > 0 && height > 0 && width <= 65536 && height <= 65536 && (long)width * height <= MaximumGridCells;
        internal static bool TryDimensions(ReplayData data, out int width, out int height)
        {
            width = data != null && data.formatVersion == ReplayData.LegacyFormat ? ArenaGridView.Size : data != null ? data.mapWidth : 0;
            height = data != null && data.formatVersion == ReplayData.LegacyFormat ? ArenaGridView.Size : data != null ? data.mapHeight : 0;
            return data != null && SupportedFormat(data.formatVersion) && ValidDimensions(width, height);
        }

        private static bool ValidFingerprint(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);

        public sealed class SaveResult
        {
            public bool success;
            public string path;
            public string error;
        }

        // The recording must be a detached snapshot and must not be changed after this call.
        public static Task<SaveResult> SaveAsync(ReplayData data)
        {
            string version = Application.version;
            string directory = DirectoryPath;
            return Task.Run(() =>
            {
                var result = new SaveResult();
                result.success = TrySaveToDirectory(data, version, directory, out result.path, out result.error);
                return result;
            });
        }

        public static void ReportSaveResult(SaveResult result)
        {
            if (result != null && result.success) LastSaveWarning = result.error;
        }

        public static bool TrySave(ReplayData data, out string path, out string error)
        {
            bool success = TrySaveToDirectory(data, Application.version, DirectoryPath, out path, out error);
            if (success) LastSaveWarning = error;
            return success;
        }

        internal static bool TrySaveToDirectory(ReplayData data, string version, string directory, out string path, out string error)
        {
            path = null;
            if (!Validate(data, version, out error)) return false;
            string temp = null;
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
                if (bytes.Length > MaximumBytes) { error = "录像文件过大"; return false; }
                Directory.CreateDirectory(directory);
                string destination = Path.Combine(directory, data.matchId + ".replay.json");
                temp = Path.Combine(directory, data.matchId + "." + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllBytes(temp, bytes);
                // Serialize with favorite changes and other saves: never replace an existing recording.
                lock (ReplayLibrary.StorageLock)
                {
                    File.Move(temp, destination);
                    path = destination;
                    if (!new ReplayLibrary(directory).TryTrim(destination, out var warning)) error = warning;
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { error = "无法保存录像：" + e.Message; return false; }
            finally
            {
                if (temp != null) try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        public static bool TryLoad(string path, out ReplayData data, out string error)
        {
            return TryLoadForVersion(path, Application.version, out data, out error);
        }

        internal static bool TryLoadForVersion(string path, string version, out ReplayData data, out string error)
        {
            data = null;
            error = null;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length <= 0 || file.Length > MaximumBytes) { error = "录像文件不存在或大小无效"; return false; }
                data = JsonUtility.FromJson<ReplayData>(File.ReadAllText(path, Encoding.UTF8));
                if (Validate(data, version, out error)) return true;
                data = null;
                return false;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { data = null; error = "无法读取录像：" + e.Message; return false; }
        }
    }
}
