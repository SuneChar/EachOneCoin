using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class ReplayStorageTests
    {
        private Type dataType, frameType, participantType, coinType, spikeType, eventType, storageType;
        private MethodInfo validate;

        [SetUp]
        public void SetUp()
        {
            dataType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayData, Assembly-CSharp", true);
            frameType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayFrame, Assembly-CSharp", true);
            participantType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayParticipant, Assembly-CSharp", true);
            coinType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayCoin, Assembly-CSharp", true);
            spikeType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplaySpike, Assembly-CSharp", true);
            eventType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayEvent, Assembly-CSharp", true);
            storageType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayStorage, Assembly-CSharp", true);
            validate = storageType.GetMethod("Validate");
        }

        private object ValidData()
        {
            object data = Activator.CreateInstance(dataType);
            dataType.GetField("formatVersion").SetValue(data, (int)dataType.GetField("CurrentFormat").GetRawConstantValue());
            dataType.GetField("mapFingerprint").SetValue(data, new string('a', 64));
            dataType.GetField("mapWidth").SetValue(data, 21);
            dataType.GetField("mapHeight").SetValue(data, 21);
            dataType.GetField("gameVersion").SetValue(data, Application.version);
            dataType.GetField("recordedUtc").SetValue(data, DateTime.UtcNow.ToString("o"));
            dataType.GetField("duration").SetValue(data, 60f);
            dataType.GetField("coinsToWin").SetValue(data, 10);
            dataType.GetField("matchId").SetValue(data, Guid.NewGuid().ToString("N"));
            dataType.GetField("complete").SetValue(data, true);
            object frame = Activator.CreateInstance(frameType);
            frameType.GetField("matchStatus").SetValue(frame, 2);
            frameType.GetField("warningMine").SetValue(frame, -1);
            frameType.GetField("warningX").SetValue(frame, new ushort[0]);
            frameType.GetField("warningY").SetValue(frame, new ushort[0]);
            frameType.GetField("participants").SetValue(frame, Array.CreateInstance(participantType, 4));
            frameType.GetField("packedGridOwners").SetValue(frame, EncodeGrid(new byte[441]));
            frameType.GetField("coins").SetValue(frame, Array.CreateInstance(coinType, 0));
            frameType.GetField("patrolPositions").SetValue(frame, new Vector3[0]);
            frameType.GetField("spikes").SetValue(frame, Array.CreateInstance(spikeType, 0));
            Array frames = Array.CreateInstance(frameType, 1);
            frames.SetValue(frame, 0);
            dataType.GetField("frames").SetValue(data, frames);
            dataType.GetField("events").SetValue(data, Array.CreateInstance(eventType, 0));
            return data;
        }

        private string EncodeGrid(byte[] values)
        {
            var codec = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayGridCodec, Assembly-CSharp", true);
            return (string)codec.GetMethod("Encode", BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { values });
        }

        private bool Validate(object data, string version)
        {
            object[] args = { data, version, null };
            return (bool)validate.Invoke(null, args);
        }

        [Test]
        public void Validate_CompleteCompatibleRecording_Accepts()
        {
            Assert.That(Validate(ValidData(), Application.version), Is.True);
        }

        [TestCase(3)]
        [TestCase(4)]
        public void Validate_ExpandedWarningAndInitialHealth_AcceptsAndRoundTrips(int count)
        {
            object data = ValidData();
            dataType.GetField("initialMaxHealth").SetValue(data, 9);
            object frame = ((Array)dataType.GetField("frames").GetValue(data)).GetValue(0);
            frameType.GetField("warningMine").SetValue(frame, 0);
            frameType.GetField("warningX").SetValue(frame, new ushort[count]);
            frameType.GetField("warningY").SetValue(frame, new ushort[count]);
            Assert.That(Validate(data, Application.version), Is.True);
            object copy = JsonUtility.FromJson(JsonUtility.ToJson(data), dataType);
            Assert.That(Validate(copy, Application.version), Is.True);
            Assert.That(dataType.GetField("initialMaxHealth").GetValue(copy), Is.EqualTo(9));
        }

        [Test]
        public void Validate_InitialHealthRejectsInvalidBoundsButAcceptsOldOmission()
        {
            object data = ValidData();
            Assert.That(Validate(data, Application.version), Is.True);
            dataType.GetField("initialMaxHealth").SetValue(data, -1);
            Assert.That(Validate(data, Application.version), Is.False);
            dataType.GetField("initialMaxHealth").SetValue(data, 1001);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_PaintProgressSupportsOldRecordingsAndRejectsInvalidSnapshots()
        {
            var data = ValidData();
            var frame = ((Array)dataType.GetField("frames").GetValue(data)).GetValue(0);
            var paintType = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayPaintProgress, Assembly-CSharp", true);
            Assert.That(Validate(data, Application.version), Is.True, "旧录像没有进度数组时仍可播放。");
            var entries = Array.CreateInstance(paintType, 4);
            var item = Activator.CreateInstance(paintType);
            paintType.GetField("active").SetValue(item, true);
            paintType.GetField("x").SetValue(item, 20);
            paintType.GetField("y").SetValue(item, 20);
            paintType.GetField("percent").SetValue(item, (byte)50);
            entries.SetValue(item, 0);
            frameType.GetField("paintProgress").SetValue(frame, entries);
            Assert.That(Validate(data, Application.version), Is.True);
            var copy = JsonUtility.FromJson(JsonUtility.ToJson(data), dataType);
            Assert.That(Validate(copy, Application.version), Is.True);
            paintType.GetField("x").SetValue(item, 21);
            entries.SetValue(item, 0);
            Assert.That(Validate(data, Application.version), Is.False);
            frameType.GetField("paintProgress").SetValue(frame, Array.CreateInstance(paintType, 3));
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_IncompleteOrIncompatibleRecording_Rejects()
        {
            object data = ValidData();
            Assert.That(Validate(data, "different-version"), Is.False);
            dataType.GetField("complete").SetValue(data, false);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_JsonRoundTrip_PreservesCompleteRecording()
        {
            object original = ValidData();
            string json = JsonUtility.ToJson(original);
            object copy = JsonUtility.FromJson(json, dataType);
            Assert.That(Validate(copy, Application.version), Is.True);
            Assert.That(dataType.GetField("matchId").GetValue(copy), Is.EqualTo(dataType.GetField("matchId").GetValue(original)));
        }

        [Test]
        public void Validate_LegacyRecordingWithoutMapFingerprint_Rejects()
        {
            object data = ValidData();
            dataType.GetField("formatVersion").SetValue(data, 1);
            dataType.GetField("mapFingerprint").SetValue(data, null);
            object[] args = { data, Application.version, null };
            Assert.That((bool)validate.Invoke(null, args), Is.False);
            Assert.That((string)args[2], Does.Contain("地图"));
        }

        [Test]
        public void Validate_MalformedMapFingerprint_Rejects()
        {
            object data = ValidData();
            dataType.GetField("mapFingerprint").SetValue(data, "invalid");
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void MatchesMap_RejectsChangedMapBeforePlayback()
        {
            var type = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
            var map = ScriptableObject.CreateInstance(type);
            try
            {
                var serialized = new SerializedObject(map);
                serialized.FindProperty("mapId").stringValue = "replay-test";
                serialized.FindProperty("defaultTilePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/World/ArenaTile.prefab");
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
                object data = ValidData();
                dataType.GetField("mapFingerprint").SetValue(data, fingerprint.Invoke(null, new object[] { map }));
                var matches = storageType.GetMethod("MatchesMap");
                object[] args = { data, map, null };
                Assert.That(matches.Invoke(null, args), Is.EqualTo(true), args[2] as string);
                serialized.Update();
                serialized.FindProperty("mapId").stringValue = "changed-map";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                args = new object[] { data, map, null };
                Assert.That(matches.Invoke(null, args), Is.EqualTo(false));
            }
            finally { UnityEngine.Object.DestroyImmediate(map); }
        }

        [Test]
        public void ResolveMap_FindsFingerprintAndRejectsMissingOrAmbiguousMaps()
        {
            var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
            var original = AssetDatabase.LoadAssetAtPath("Assets/Data/Maps/DefaultArenaMap.asset", mapType);
            var copy = UnityEngine.Object.Instantiate(original);
            try
            {
                var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
                object data = ValidData();
                dataType.GetField("mapFingerprint").SetValue(data, fingerprint.Invoke(null, new object[] { original }));
                var resolve = storageType.GetMethod("TryResolveMap");
                var maps = Array.CreateInstance(mapType, 1);
                maps.SetValue(original, 0);
                object[] args = { data, maps, null, null };
                Assert.That(resolve.Invoke(null, args), Is.EqualTo(true), args[3] as string);
                Assert.That(args[2], Is.EqualTo(original));
                args = new object[] { data, Array.CreateInstance(mapType, 0), null, null };
                Assert.That(resolve.Invoke(null, args), Is.EqualTo(false));
                maps = Array.CreateInstance(mapType, 2);
                maps.SetValue(original, 0); maps.SetValue(copy, 1);
                args = new object[] { data, maps, null, null };
                Assert.That(resolve.Invoke(null, args), Is.EqualTo(false));
                Assert.That((string)args[3], Does.Contain("多个"));
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        [Test]
        public void MatchesMap_ValidNonFlatMap_IsSupportedForReplay()
        {
            var mapType = Type.GetType("EachOneCoin.Gameplay.ArenaMapDefinition, Assembly-CSharp", true);
            var original = AssetDatabase.LoadAssetAtPath("Assets/Data/Maps/DefaultArenaMap.asset", mapType);
            var map = UnityEngine.Object.Instantiate(original);
            try
            {
                var so = new SerializedObject(map);
                var cells = so.FindProperty("cells");
                bool changed = false;
                var validator = Type.GetType("EachOneCoin.Gameplay.ArenaMapValidator, Assembly-CSharp", true).GetMethod("TryValidate");
                for (int i = 0; i < cells.arraySize; i++)
                {
                    var terrain = cells.GetArrayElementAtIndex(i).FindPropertyRelative("terrain");
                    int previous = terrain.enumValueIndex;
                    terrain.enumValueIndex = 1; // Hole
                    so.ApplyModifiedPropertiesWithoutUndo();
                    object[] validation = { map, null };
                    if ((bool)validator.Invoke(null, validation)) { changed = true; break; }
                    so.Update(); terrain = cells.GetArrayElementAtIndex(i).FindPropertyRelative("terrain"); terrain.enumValueIndex = previous;
                    so.ApplyModifiedPropertiesWithoutUndo(); so.Update();
                }
                Assert.That(changed, Is.True);
                object data = ValidData();
                var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
                dataType.GetField("mapFingerprint").SetValue(data, fingerprint.Invoke(null, new object[] { map }));
                object[] args = { data, map, null };
                Assert.That(storageType.GetMethod("MatchesMap").Invoke(null, args), Is.EqualTo(true), args[2] as string);
            }
            finally { UnityEngine.Object.DestroyImmediate(map); }
        }

        [Test]
        public void Validate_CorpseEvent_AcceptsValidDataAndRejectsInvalidData()
        {
            object data = ValidData();
            object evt = Activator.CreateInstance(eventType);
            eventType.GetField("type").SetValue(evt, "corpse");
            eventType.GetField("actor").SetValue(evt, 1);
            eventType.GetField("charge").SetValue(evt, 2f);
            eventType.GetField("corpsePosition").SetValue(evt, new Vector3(3f, 2.5f, 4f));
            Array events = Array.CreateInstance(eventType, 1);
            events.SetValue(evt, 0);
            dataType.GetField("events").SetValue(data, events);
            Assert.That(Validate(data, Application.version), Is.True);
            object roundTrip = JsonUtility.FromJson(JsonUtility.ToJson(data), dataType);
            var storedEvent = ((Array)dataType.GetField("events").GetValue(roundTrip)).GetValue(0);
            Assert.That((Vector3)eventType.GetField("corpsePosition").GetValue(storedEvent), Is.EqualTo(new Vector3(3f, 2.5f, 4f)));
            eventType.GetField("corpsePosition").SetValue(evt, new Vector3(0f, float.NaN, 0f));
            events.SetValue(evt, 0);
            Assert.That(Validate(data, Application.version), Is.False);
            eventType.GetField("corpsePosition").SetValue(evt, Vector3.zero);
            eventType.GetField("charge").SetValue(evt, float.NaN);
            events.SetValue(evt, 0);
            Assert.That(Validate(data, Application.version), Is.False);
            eventType.GetField("charge").SetValue(evt, 2f);
            eventType.GetField("actor").SetValue(evt, 4);
            events.SetValue(evt, 0);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_LegacyFormatTwoWithoutAudioOrCharge_Accepts()
        {
            object legacy = ValidData();
            dataType.GetField("formatVersion").SetValue(legacy, 2);
            Array frames = (Array)dataType.GetField("frames").GetValue(legacy);
            frameType.GetField("gridOwners").SetValue(frames.GetValue(0), new byte[441]);
            string json = JsonUtility.ToJson(legacy).Replace("\"hasRecordedAudio\":false,", "")
                .Replace("\"aimCharge\":0.0,", "");
            object copy = JsonUtility.FromJson(json, dataType);
            Assert.That(Validate(copy, Application.version), Is.True);
            Assert.That(dataType.GetField("hasRecordedAudio").GetValue(copy), Is.EqualTo(false));
        }

        [Test]
        public void Validate_ChargeAndSoundEvents_RoundTripAndRejectInvalidValues()
        {
            object data = ValidData();
            dataType.GetField("hasRecordedAudio").SetValue(data, true);
            Array frames = (Array)dataType.GetField("frames").GetValue(data);
            Array participants = (Array)frameType.GetField("participants").GetValue(frames.GetValue(0));
            object participant = participants.GetValue(0);
            participantType.GetField("aimCharge").SetValue(participant, 0.65f);
            participants.SetValue(participant, 0);
            object evt = Activator.CreateInstance(eventType);
            eventType.GetField("type").SetValue(evt, "sound");
            eventType.GetField("value").SetValue(evt, 6);
            eventType.GetField("detail").SetValue(evt, 2);
            Array events = Array.CreateInstance(eventType, 1);
            events.SetValue(evt, 0);
            dataType.GetField("events").SetValue(data, events);
            object copy = JsonUtility.FromJson(JsonUtility.ToJson(data), dataType);
            Assert.That(Validate(copy, Application.version), Is.True);
            var copyFrames = (Array)dataType.GetField("frames").GetValue(copy);
            var copyParticipants = (Array)frameType.GetField("participants").GetValue(copyFrames.GetValue(0));
            Assert.That(participantType.GetField("aimCharge").GetValue(copyParticipants.GetValue(0)), Is.EqualTo(0.65f));
            participantType.GetField("aimCharge").SetValue(participant, float.NaN);
            participants.SetValue(participant, 0);
            Assert.That(Validate(data, Application.version), Is.False);
            participantType.GetField("aimCharge").SetValue(participant, 0.5f);
            participants.SetValue(participant, 0);
            eventType.GetField("value").SetValue(evt, 7);
            events.SetValue(evt, 0);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_UnknownOrOutOfOrderEvent_Rejects()
        {
            object data = ValidData();
            object evt = Activator.CreateInstance(eventType);
            eventType.GetField("type").SetValue(evt, "unknown");
            Array events = Array.CreateInstance(eventType, 1);
            events.SetValue(evt, 0);
            dataType.GetField("events").SetValue(data, events);
            Assert.That(Validate(data, Application.version), Is.False);
            eventType.GetField("type").SetValue(evt, "corpse");
            eventType.GetField("time").SetValue(evt, 1f);
            events.SetValue(evt, 0);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Validate_NonFiniteFrameTime_Rejects()
        {
            object data = ValidData();
            Array frames = (Array)dataType.GetField("frames").GetValue(data);
            frameType.GetField("time").SetValue(frames.GetValue(0), float.NaN);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void Library_SortsByRecordedTimeAndUsesFilenameForTies()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-library-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "a.replay.json"), "{\"frames\":[{\"recordedUtc\":\"2000-01-01T00:00:00Z\"}],\"recordedUtc\":\"2024-01-02T00:00:00Z\"}");
                System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "b.replay.json"), "{\"recordedUtc\":\"2024-01-02T00:00:00Z\"}");
                System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "c.replay.json"), "{\"recordedUtc\":\"2023-01-01T00:00:00Z\"}");
                var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayLibrary, Assembly-CSharp", true);
                var library = Activator.CreateInstance(type, directory);
                object[] args = { null, null, null };
                Assert.That(type.GetMethod("TryList").Invoke(library, args), Is.EqualTo(true), args[2] as string);
                var paths = (string[])args[0];
                Assert.That(System.IO.Path.GetFileName(paths[0]), Is.EqualTo("b.replay.json"));
                Assert.That(System.IO.Path.GetFileName(paths[1]), Is.EqualTo("a.replay.json"));
                Assert.That(System.IO.Path.GetFileName(paths[2]), Is.EqualTo("c.replay.json"));
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void Save_DetachedSnapshotCanBeSavedOnWorkerThread()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-save-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                object data = ValidData();
                string version = Application.version;
                var method = storageType.GetMethod("TrySaveToDirectory", BindingFlags.NonPublic | BindingFlags.Static);
                object[] args = { data, version, directory, null, null };
                bool success = System.Threading.Tasks.Task.Run(() => (bool)method.Invoke(null, args)).GetAwaiter().GetResult();
                Assert.That(success, Is.True, args[4] as string);
                Assert.That(System.IO.File.Exists((string)args[3]), Is.True);
                var load = storageType.GetMethod("TryLoadForVersion", BindingFlags.NonPublic | BindingFlags.Static);
                object[] readArgs = { (string)args[3], version, null, null };
                Assert.That(System.Threading.Tasks.Task.Run(() => (bool)load.Invoke(null, readArgs)).GetAwaiter().GetResult(), Is.True, readArgs[3] as string);
                Assert.That(Validate(readArgs[2], version), Is.True);
                object[] duplicate = { data, version, directory, null, null };
                Assert.That(System.Threading.Tasks.Task.Run(() => (bool)method.Invoke(null, duplicate)).GetAwaiter().GetResult(), Is.False);
                Assert.That(System.IO.Directory.GetFiles(directory, "*.replay.json").Length, Is.EqualTo(1));
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void Library_ProtectsFavoritesAndTrimsOldestUnfavorited()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-library-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayLibrary, Assembly-CSharp", true);
                var library = Activator.CreateInstance(type, directory);
                var setFavorite = type.GetMethod("TrySetFavorite");
                for (int i = 0; i < 51; i++)
                {
                    string path = System.IO.Path.Combine(directory, i.ToString("D2") + ".replay.json");
                    System.IO.File.WriteAllText(path, "{\"recordedUtc\":\"2024-01-01T00:00:00Z\"}");
                    System.IO.File.SetLastWriteTimeUtc(path, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(i));
                }
                string first = System.IO.Path.Combine(directory, "00.replay.json");
                object[] favoriteArgs = { first, true, null };
                Assert.That(setFavorite.Invoke(library, favoriteArgs), Is.EqualTo(true), favoriteArgs[2] as string);
                string newest = System.IO.Path.Combine(directory, "50.replay.json");
                object[] trimArgs = { newest, null };
                Assert.That(type.GetMethod("TryTrim").Invoke(library, trimArgs), Is.EqualTo(true), trimArgs[1] as string);
                Assert.That(System.IO.File.Exists(first), Is.True);
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(directory, "01.replay.json")), Is.False);
                Assert.That(System.IO.Directory.GetFiles(directory, "*.replay.json").Length, Is.EqualTo(50));
                for (int i = 2; i <= 10; i++)
                {
                    favoriteArgs = new object[] { System.IO.Path.Combine(directory, i.ToString("D2") + ".replay.json"), true, null };
                    Assert.That(setFavorite.Invoke(library, favoriteArgs), Is.EqualTo(true), favoriteArgs[2] as string);
                }
                favoriteArgs = new object[] { System.IO.Path.Combine(directory, "11.replay.json"), true, null };
                Assert.That(setFavorite.Invoke(library, favoriteArgs), Is.EqualTo(false));
                Assert.That((string)favoriteArgs[2], Does.Contain("10"));
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void Library_ManualDelete_RemovesFavoriteAndPersists()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-library-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                string path = System.IO.Path.Combine(directory, "sample.replay.json");
                System.IO.File.WriteAllText(path, "{}");
                var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayLibrary, Assembly-CSharp", true);
                var library = Activator.CreateInstance(type, directory);
                object[] set = { path, true, null };
                Assert.That(type.GetMethod("TrySetFavorite").Invoke(library, set), Is.EqualTo(true), set[2] as string);
                var reopened = Activator.CreateInstance(type, directory);
                object[] list = { null, null, null };
                Assert.That(type.GetMethod("TryList").Invoke(reopened, list), Is.EqualTo(true), list[2] as string);
                Assert.That((System.Collections.Generic.HashSet<string>)list[1], Does.Contain("sample.replay.json"));
                object[] delete = { path, null };
                Assert.That(type.GetMethod("TryDelete").Invoke(reopened, delete), Is.EqualTo(true), delete[1] as string);
                Assert.That(System.IO.File.Exists(path), Is.False);
                list = new object[] { null, null, null };
                Assert.That(type.GetMethod("TryList").Invoke(reopened, list), Is.EqualTo(true), list[2] as string);
                Assert.That((System.Collections.Generic.HashSet<string>)list[1], Is.Empty);
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void Library_CorruptFavorites_PreventsAutomaticDeletion()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-library-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                string path = System.IO.Path.Combine(directory, "sample.replay.json");
                System.IO.File.WriteAllText(path, "{}");
                System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "favorites.json"), "{}");
                var type = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayLibrary, Assembly-CSharp", true);
                var library = Activator.CreateInstance(type, directory);
                object[] args = { path, null };
                Assert.That(type.GetMethod("TryTrim").Invoke(library, args), Is.EqualTo(false));
                Assert.That(System.IO.File.Exists(path), Is.True);
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void Save_RectangularReplay_RoundTripsInTemporaryDirectory()
        {
            string directory = System.IO.Path.GetFullPath("Library/Locus/tmp/replay-rect-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                object data = ValidData();
                dataType.GetField("mapWidth").SetValue(data, 27);
                dataType.GetField("mapHeight").SetValue(data, 23);
                object frame = ((Array)dataType.GetField("frames").GetValue(data)).GetValue(0);
                frameType.GetField("packedGridOwners").SetValue(frame, EncodeGrid(new byte[27 * 23]));
                var save = storageType.GetMethod("TrySaveToDirectory", BindingFlags.NonPublic | BindingFlags.Static);
                object[] args = { data, Application.version, directory, null, null };
                Assert.That(save.Invoke(null, args), Is.True, args[4] as string);
                var load = storageType.GetMethod("TryLoadForVersion", BindingFlags.NonPublic | BindingFlags.Static);
                object[] read = { args[3], Application.version, null, null };
                Assert.That(load.Invoke(null, read), Is.True, read[3] as string);
                Assert.That(dataType.GetField("mapWidth").GetValue(read[2]), Is.EqualTo(27));
                Assert.That(dataType.GetField("mapHeight").GetValue(read[2]), Is.EqualTo(23));
            }
            finally { System.IO.Directory.Delete(directory, true); }
        }

        [Test]
        public void MatchesMap_RejectsDimensionsEvenWithMatchingFingerprint()
        {
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset");
            var fingerprint = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true).GetMethod("Compute");
            object data = ValidData();
            dataType.GetField("mapFingerprint").SetValue(data, fingerprint.Invoke(null, new object[] { map }));
            dataType.GetField("mapWidth").SetValue(data, 22);
            object[] args = { data, map, null };
            Assert.That(storageType.GetMethod("MatchesMap").Invoke(null, args), Is.False);
            Assert.That((string)args[2], Does.Contain("尺寸"));
        }

        [Test]
        public void Validate_RectangularMap_UsesActualBoundsAndRejectsInvalidCoordinates()
        {
            object data = ValidData();
            dataType.GetField("mapWidth").SetValue(data, 37);
            dataType.GetField("mapHeight").SetValue(data, 23);
            object frame = ((Array)dataType.GetField("frames").GetValue(data)).GetValue(0);
            frameType.GetField("packedGridOwners").SetValue(frame, EncodeGrid(new byte[37 * 23]));
            object coin = Activator.CreateInstance(coinType);
            coinType.GetField("id").SetValue(coin, 1u);
            coinType.GetField("x").SetValue(coin, 36);
            coinType.GetField("y").SetValue(coin, 22);
            Array coins = Array.CreateInstance(coinType, 1); coins.SetValue(coin, 0);
            frameType.GetField("coins").SetValue(frame, coins);
            frameType.GetField("warningMine").SetValue(frame, 0);
            frameType.GetField("warningX").SetValue(frame, new ushort[] { 36 });
            frameType.GetField("warningY").SetValue(frame, new ushort[] { 22 });
            Assert.That(Validate(data, Application.version), Is.True);
            coinType.GetField("x").SetValue(coin, 37); coins.SetValue(coin, 0);
            Assert.That(Validate(data, Application.version), Is.False);
            coinType.GetField("x").SetValue(coin, 36); coins.SetValue(coin, 0);
            frameType.GetField("warningY").SetValue(frame, new ushort[] { 23 });
            Assert.That(Validate(data, Application.version), Is.False);
            dataType.GetField("mapWidth").SetValue(data, int.MaxValue);
            Assert.That(Validate(data, Application.version), Is.False);
        }

        [Test]
        public void PackedGrid_RoundTripsAllOwners_AndRejectsMalformedData()
        {
            var codec = Type.GetType("EachOneCoin.Gameplay.Replay.ReplayGridCodec, Assembly-CSharp", true);
            var decode = codec.GetMethod("TryDecode", BindingFlags.Static | BindingFlags.Public);
            byte[] values = { 0, 1, 2, 3, 4, 3, 2, 1, 0, 4, 1 };
            object[] args = { EncodeGrid(values), values.Length, null };
            Assert.That(decode.Invoke(null, args), Is.True);
            Assert.That((byte[])args[2], Is.EqualTo(values));
            args = new object[] { "!!!=", 2, null };
            Assert.That(decode.Invoke(null, args), Is.False);
            args = new object[] { Convert.ToBase64String(new byte[] { 7 }), 1, null };
            Assert.That(decode.Invoke(null, args), Is.False);
        }

        [Test]
        public void Validate_MissingFrameState_Rejects()
        {
            object data = ValidData();
            Array frames = (Array)dataType.GetField("frames").GetValue(data);
            frameType.GetField("packedGridOwners").SetValue(frames.GetValue(0), "AA==");
            Assert.That(Validate(data, Application.version), Is.False);
        }
    }
}
