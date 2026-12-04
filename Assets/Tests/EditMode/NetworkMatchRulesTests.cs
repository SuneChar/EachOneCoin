using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class NetworkMatchRulesTests
    {
        private Type rulesType;
        private Type acknowledgementType;
        private Type protocolType;
        private ushort version;

        [SetUp]
        public void SetUp()
        {
            TestMatchArchitecture.Interface.Deinit();
            rulesType = Type.GetType("EachOneCoin.Networking.MatchRulesMessage, Assembly-CSharp", true);
            acknowledgementType = Type.GetType("EachOneCoin.Networking.MatchRulesAcknowledged, Assembly-CSharp", true);
            protocolType = Type.GetType("EachOneCoin.Networking.MatchRulesProtocol, Assembly-CSharp", true);
            // Read the live protocol version so bumping the handshake does not leave stale literals here.
            version = (ushort)protocolType.GetField("Version", BindingFlags.Public | BindingFlags.Static).GetRawConstantValue();
        }

        [TearDown]
        public void TearDown() => TestMatchArchitecture.Interface.Deinit();

        private static object Message(Type type, ushort version, int coins, float duration)
        {
            var value = Activator.CreateInstance(type);
            type.GetField("protocolVersion").SetValue(value, version);
            type.GetField("coinsToWin").SetValue(value, coins);
            type.GetField("durationSeconds").SetValue(value, duration);
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset");
            var fingerprintType = Type.GetType("EachOneCoin.Gameplay.ArenaMapFingerprint, Assembly-CSharp", true);
            type.GetField("mapFingerprint").SetValue(value, fingerprintType.GetMethod("Compute").Invoke(null, new object[] { map }));
            return value;
        }

        [Test]
        public void Protocol_ValidatesVersionAndBounds()
        {
            var isValid = protocolType.GetMethod("IsValid");
            foreach (var (protocolVersion, coins, duration, expected) in new[]
            {
                (version, 10, 60f, true),
                (version, 6, 120f, true),
                ((ushort)0, 10, 60f, false),
                ((ushort)(version - 1), 10, 60f, false),
                ((ushort)(version + 1), 10, 60f, false),
                (version, 0, 60f, false),
                (version, 10001, 60f, false),
                (version, 10, 0f, false),
                (version, 10, 86401f, false)
            })
                Assert.That(isValid.Invoke(null, new[] { Message(rulesType, protocolVersion, coins, duration) }), Is.EqualTo(expected),
                    $"version={protocolVersion} coins={coins} duration={duration}");
        }

        [Test]
        public void Protocol_RejectsNonFiniteDurationAndMismatchedAcknowledgements()
        {
            var isValid = protocolType.GetMethod("IsValid");
            foreach (float value in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.That(isValid.Invoke(null, new[] { Message(rulesType, version, 10, value) }), Is.EqualTo(false));
            var rules = Message(rulesType, version, 6, 120f);
            var matches = protocolType.GetMethod("Matches");
            Assert.That(matches.Invoke(null, new[] { rules, Message(acknowledgementType, version, 6, 120f) }), Is.EqualTo(true));
            Assert.That(matches.Invoke(null, new[] { rules, Message(acknowledgementType, version, 7, 120f) }), Is.EqualTo(false));
            Assert.That(matches.Invoke(null, new[] { rules, Message(acknowledgementType, version, 6, 60f) }), Is.EqualTo(false));
            Assert.That(matches.Invoke(null, new[] { rules, Message(acknowledgementType, (ushort)(version - 1), 6, 120f) }), Is.EqualTo(false));
            Assert.That(matches.Invoke(null, new[] { rules, Message(acknowledgementType, (ushort)(version + 1), 6, 120f) }), Is.EqualTo(false));
            var otherMap = Message(acknowledgementType, version, 6, 120f);
            acknowledgementType.GetField("mapFingerprint").SetValue(otherMap, new string('b', 64));
            Assert.That(matches.Invoke(null, new[] { rules, otherMap }), Is.EqualTo(false));
        }

        [Test]
        public void Protocol_ValidatesDifficultyCodesAndRequiresExactAcknowledgement()
        {
            var valid = protocolType.GetMethod("IsValid");
            var matches = protocolType.GetMethod("Matches");
            foreach (var pair in new[] { ("paintDifficulty", (byte)4), ("coinDifficulty", (byte)3), ("healthDifficulty", (byte)4), ("npcDifficulty", (byte)3) })
            {
                var bad = Message(rulesType, version, 10, 60f);
                rulesType.GetField(pair.Item1).SetValue(bad, pair.Item2);
                Assert.That(valid.Invoke(null, new[] { bad }), Is.EqualTo(false), pair.Item1);
                var rules = Message(rulesType, version, 10, 60f);
                var acknowledgement = Message(acknowledgementType, version, 10, 60f);
                acknowledgementType.GetField(pair.Item1).SetValue(acknowledgement, (byte)1);
                Assert.That(matches.Invoke(null, new[] { rules, acknowledgement }), Is.EqualTo(false), pair.Item1);
            }
        }

        [Test]
        public void PaintProgressEntry_RejectsOutOfBoundsAndInvalidPercentage()
        {
            var controller = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var entryType = Type.GetType("EachOneCoin.Networking.PaintProgressEntry, Assembly-CSharp", true);
            var validate = controller.GetMethod("ValidPaintProgressEntry");
            object entry = Activator.CreateInstance(entryType);
            entryType.GetField("active").SetValue(entry, true);
            entryType.GetField("x").SetValue(entry, (ushort)14);
            entryType.GetField("y").SetValue(entry, (ushort)9);
            entryType.GetField("percent").SetValue(entry, (byte)100);
            Assert.That(validate.Invoke(null, new[] { entry, (object)15, 10 }), Is.EqualTo(true));
            entryType.GetField("x").SetValue(entry, (ushort)15);
            Assert.That(validate.Invoke(null, new[] { entry, (object)15, 10 }), Is.EqualTo(false));
            entryType.GetField("x").SetValue(entry, (ushort)1);
            entryType.GetField("percent").SetValue(entry, (byte)101);
            Assert.That(validate.Invoke(null, new[] { entry, (object)15, 10 }), Is.EqualTo(false));
        }

        [Test]
        public void PaintProgressReplica_RejectsInvalidOrStaleSnapshotsAtomically()
        {
            var session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            var model = session.CreateMatch(3, 3, new[] { new GridPosition(0, 0), new GridPosition(2, 0), new GridPosition(0, 2), new GridPosition(2, 2) }, 3, 100f);
            var coordinatorType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var characterType = Type.GetType("EachOneCoin.Gameplay.ArenaCharacter, Assembly-CSharp", true);
            var viewType = Type.GetType("EachOneCoin.Gameplay.PaintProgressView, Assembly-CSharp", true);
            var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var messageType = Type.GetType("EachOneCoin.Networking.PaintProgressMessage, Assembly-CSharp", true);
            var entryType = Type.GetType("EachOneCoin.Networking.PaintProgressEntry, Assembly-CSharp", true);
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var root = new GameObject("PaintReplicaTest");
            root.SetActive(false);
            try
            {
                var match = root.AddComponent(coordinatorType);
                var controller = root.AddComponent(controllerType);
                coordinatorType.GetProperty("Model").SetValue(match, model);
                var characters = Array.CreateInstance(characterType, 4);
                var views = new Component[4];
                for (int i = 0; i < 4; i++)
                {
                    var child = new GameObject("Player " + i);
                    child.transform.SetParent(root.transform, false);
                    var character = child.AddComponent(characterType);
                    views[i] = child.AddComponent(viewType);
                    characterType.GetField("paintView", hidden).SetValue(character, views[i]);
                    characters.SetValue(character, i);
                }
                coordinatorType.GetProperty("Characters").SetValue(match, characters);
                controllerType.GetField("match", hidden).SetValue(controller, match);
                controllerType.GetField("started", hidden).SetValue(controller, true);
                controllerType.GetField("hasAuthoritativeRules", hidden).SetValue(controller, true);
                object Message(uint sequence, ushort x, byte percent)
                {
                    object entry = Activator.CreateInstance(entryType);
                    entryType.GetField("active").SetValue(entry, true);
                    entryType.GetField("x").SetValue(entry, x);
                    entryType.GetField("y").SetValue(entry, (ushort)1);
                    entryType.GetField("percent").SetValue(entry, percent);
                    object message = Activator.CreateInstance(messageType);
                    messageType.GetField("sequence").SetValue(message, sequence);
                    messageType.GetField("p0").SetValue(message, entry);
                    return message;
                }
                var receive = controllerType.GetMethod("ReceivePaintProgress");
                receive.Invoke(controller, new[] { Message(1, 1, 50) });
                Assert.That(viewType.GetField("replicaActive", hidden).GetValue(views[0]), Is.EqualTo(true));
                Assert.That(viewType.GetField("replicaFraction", hidden).GetValue(views[0]), Is.EqualTo(0.5f));
                receive.Invoke(controller, new[] { Message(2, 3, 90) });
                Assert.That(controllerType.GetField("lastPaintSequence", hidden).GetValue(controller), Is.EqualTo(1u));
                receive.Invoke(controller, new[] { Message(1, 1, 90) });
                Assert.That(viewType.GetField("replicaFraction", hidden).GetValue(views[0]), Is.EqualTo(0.5f));
                receive.Invoke(controller, new[] { Message(2, 1, 75) });
                Assert.That(viewType.GetField("replicaFraction", hidden).GetValue(views[0]), Is.EqualTo(0.75f));
                Assert.That(controllerType.GetField("lastPaintSequence", hidden).GetValue(controller), Is.EqualTo(2u));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void AttackPrediction_ConfirmationRejectionDuplicatesAndReconnectAreIsolated()
        {
            var controller = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var type = controller.GetNestedType("AttackPredictionTracker", BindingFlags.NonPublic);
            var tracker = Activator.CreateInstance(type, true);
            var predict = type.GetMethod("TryPredict");
            var shouldPlay = type.GetMethod("ShouldPlayEvent");
            var reject = type.GetMethod("Reject");
            var reset = type.GetMethod("Reset");
            Assert.That(predict.Invoke(tracker, new object[] { 1u }), Is.EqualTo(true));
            Assert.That(predict.Invoke(tracker, new object[] { 2u }), Is.EqualTo(true));
            reject.Invoke(tracker, new object[] { 1u });
            Assert.That(shouldPlay.Invoke(tracker, new object[] { 2u }), Is.EqualTo(false), "Accepted prediction must not play twice.");
            Assert.That(shouldPlay.Invoke(tracker, new object[] { 2u }), Is.EqualTo(false), "Duplicate confirmation must be ignored.");
            Assert.That(shouldPlay.Invoke(tracker, new object[] { 0u }), Is.EqualTo(true), "Uncorrelated NPC events must remain playable.");
            Assert.That(predict.Invoke(tracker, new object[] { 3u }), Is.EqualTo(true));
            reject.Invoke(tracker, new object[] { 3u });
            Assert.That(shouldPlay.Invoke(tracker, new object[] { 4u }), Is.EqualTo(true), "An unpredicted authoritative swing must play.");
            reset.Invoke(tracker, null);
            Assert.That(predict.Invoke(tracker, new object[] { 1u }), Is.EqualTo(true));
            Assert.That(shouldPlay.Invoke(tracker, new object[] { 1u }), Is.EqualTo(false), "Reconnection must reset correlation state.");
        }

        [Test]
        public void AttackPrediction_PendingQueueIsBoundedAndFallsBackToAuthority()
        {
            var controller = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var type = controller.GetNestedType("AttackPredictionTracker", BindingFlags.NonPublic);
            var tracker = Activator.CreateInstance(type, true);
            var predict = type.GetMethod("TryPredict");
            for (uint i = 1; i <= 64; i++) Assert.That(predict.Invoke(tracker, new object[] { i }), Is.EqualTo(true));
            Assert.That(predict.Invoke(tracker, new object[] { 65u }), Is.EqualTo(false));
            Assert.That(type.GetMethod("ShouldPlayEvent").Invoke(tracker, new object[] { 65u }), Is.EqualTo(true));
        }

        [Test]
        public void LanQr_JoinedClientHidesScannerButHostRetainsInvitation()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Boot/LanRoomPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.SetActive(false);
            try
            {
                var type = Type.GetType("LanQrUI, Assembly-CSharp", true);
                var ui = instance.GetComponent(type);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var image = (Component)type.GetField("image", flags).GetValue(ui);
                var message = (Component)type.GetField("message", flags).GetValue(ui);
                var scan = (Component)type.GetField("scanButton", flags).GetValue(ui);
                var address = (Component)type.GetField("addressButton", flags).GetValue(ui);
                var apply = type.GetMethod("ApplyState", flags);
                image.gameObject.SetActive(true);
                message.GetType().GetProperty("text").SetValue(message, "连接中");
                apply.Invoke(ui, new object[] { false, false, true });
                Assert.That(scan.gameObject.activeSelf, Is.False);
                Assert.That(image.gameObject.activeSelf, Is.False);
                Assert.That(message.GetType().GetProperty("text").GetValue(message), Is.EqualTo(string.Empty));
                apply.Invoke(ui, new object[] { false, true, false });
                Assert.That(scan.gameObject.activeSelf, Is.True, "Leaving the room restores scanning.");
                type.GetField("displayingHost", flags).SetValue(ui, true);
                image.gameObject.SetActive(true);
                apply.Invoke(ui, new object[] { true, false, false });
                Assert.That(image.gameObject.activeSelf, Is.True, "Host invitation remains visible.");
                Assert.That(address.gameObject.activeSelf, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        [Test]
        public void HumanAim_RejectsInvalidSequenceChargeAndDirection()
        {
            var controller = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var inputType = Type.GetType("EachOneCoin.Networking.HumanAimInput, Assembly-CSharp", true);
            var validate = controller.GetMethod("IsValidHumanAim");
            object Input(uint sequence, bool aiming, Vector3 direction, byte charge)
            {
                var value = Activator.CreateInstance(inputType);
                inputType.GetField("sequence").SetValue(value, sequence);
                inputType.GetField("aiming").SetValue(value, aiming);
                inputType.GetField("direction").SetValue(value, direction);
                inputType.GetField("charge").SetValue(value, charge);
                return value;
            }
            Assert.That(validate.Invoke(null, new[] { Input(1, true, Vector3.right, 50) }), Is.EqualTo(true));
            Assert.That(validate.Invoke(null, new[] { Input(2, false, Vector3.zero, 0) }), Is.EqualTo(true));
            Assert.That(validate.Invoke(null, new[] { Input(0, true, Vector3.right, 50) }), Is.EqualTo(false));
            Assert.That(validate.Invoke(null, new[] { Input(1, true, Vector3.zero, 50) }), Is.EqualTo(false));
            Assert.That(validate.Invoke(null, new[] { Input(1, true, Vector3.right * 3f, 50) }), Is.EqualTo(false));
            Assert.That(validate.Invoke(null, new[] { Input(1, true, new Vector3(float.NaN, 0f, 1f), 50) }), Is.EqualTo(false));
            Assert.That(validate.Invoke(null, new[] { Input(1, true, Vector3.right, 101) }), Is.EqualTo(false));
        }

        [Test]
        public void MovementInput_RejectsInvalidAndDuplicateCommands_AndBoundsQueue()
        {
            var root = new GameObject("movement-input-test");
            root.SetActive(false);
            try
            {
                var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
                var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
                var inputType = Type.GetType("EachOneCoin.Networking.MovementInput, Assembly-CSharp", true);
                var controller = root.AddComponent(controllerType);
                var manager = root.AddComponent(managerType);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                controllerType.GetField("network", flags).SetValue(controller, manager);
                controllerType.GetField("started", flags).SetValue(controller, true);
                controllerType.GetField("humans", flags).SetValue(controller, (byte)2);
                controllerType.GetField("connectedHumans", flags).SetValue(controller, (byte)2);
                var receive = controllerType.GetMethod("ReceiveInput");
                object Input(uint sequence, float dt, Vector2 direction)
                {
                    var value = Activator.CreateInstance(inputType);
                    inputType.GetField("sequence").SetValue(value, sequence);
                    inputType.GetField("deltaTime").SetValue(value, dt);
                    inputType.GetField("direction").SetValue(value, direction);
                    return value;
                }
                controllerType.GetField("startScheduled", flags).SetValue(controller, true);
                receive.Invoke(controller, new[] { (object)1, Input(1, 0.02f, Vector2.right) });
                var receivedBeforeStart = (uint[])controllerType.GetField("receivedInputSequence", flags).GetValue(controller);
                Assert.That(receivedBeforeStart[1], Is.Zero, "Inputs must not be queued while the scheduled match is waiting.");
                controllerType.GetField("startScheduled", flags).SetValue(controller, false);
                receive.Invoke(controller, new[] { (object)1, Input(1, float.NaN, Vector2.right) });
                receive.Invoke(controller, new[] { (object)1, Input(1, 0.1f, Vector2.right) });
                receive.Invoke(controller, new[] { (object)1, Input(1, 0.02f, new Vector2(float.NaN, 0f)) });
                receive.Invoke(controller, new[] { (object)1, Input(1, 0.02f, Vector2.right) });
                receive.Invoke(controller, new[] { (object)1, Input(1, 0.02f, Vector2.left) });
                var queues = (Array)controllerType.GetField("serverInputQueues", flags).GetValue(controller);
                var queue = (System.Collections.ICollection)queues.GetValue(1);
                Assert.That(queue.Count, Is.EqualTo(1));
                for (uint i = 2; i <= 128; i++) Assert.That(receive.Invoke(controller, new[] { (object)1, Input(i, 0.02f, Vector2.right) }), Is.EqualTo(true));
                Assert.That(receive.Invoke(controller, new[] { (object)1, Input(129, 0.02f, Vector2.right) }), Is.EqualTo(false));
                Assert.That(queue.Count, Is.EqualTo(128));
                var received = (uint[])controllerType.GetField("receivedInputSequence", flags).GetValue(controller);
                Assert.That(received[1], Is.EqualTo(128u));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase(-1)]
        [TestCase(-391144544)]
        [TestCase(int.MinValue)]
        [TestCase(0)]
        [TestCase(7)]
        public void Handshake_AcceptsOpaqueSignedConnectionIds(int connectionId)
        {
            var type = Type.GetType("EachOneCoin.Networking.MatchRulesHandshake, Assembly-CSharp", true);
            var handshake = Activator.CreateInstance(type);
            var rules = Message(rulesType, version, 6, 120f);
            var acknowledgement = Message(acknowledgementType, version, 6, 120f);
            Assert.That(type.GetMethod("Offer").Invoke(handshake, new[] { (object)connectionId, rules }), Is.EqualTo(true));
            Assert.That(type.GetMethod("IsPending").Invoke(handshake, new object[] { connectionId }), Is.EqualTo(true));
            Assert.That(type.GetMethod("Confirm").Invoke(handshake, new[] { (object)connectionId, acknowledgement }), Is.EqualTo(true));
            Assert.That(type.GetMethod("IsPending").Invoke(handshake, new object[] { connectionId }), Is.EqualTo(false));
        }

        [Test]
        public void Handshake_RequiresMatchingOfferAndFreshConfirmationForReconnect()
        {
            var type = Type.GetType("EachOneCoin.Networking.MatchRulesHandshake, Assembly-CSharp", true);
            var handshake = Activator.CreateInstance(type);
            var offer = type.GetMethod("Offer");
            var confirm = type.GetMethod("Confirm");
            var pending = type.GetMethod("IsPending");
            var rules = Message(rulesType, version, 6, 120f);
            var acknowledgement = Message(acknowledgementType, version, 6, 120f);
            Assert.That(confirm.Invoke(handshake, new[] { (object)7, acknowledgement }), Is.EqualTo(false));
            Assert.That(offer.Invoke(handshake, new[] { (object)7, Message(rulesType, (ushort)(version - 1), 6, 120f) }), Is.EqualTo(false));
            Assert.That(offer.Invoke(handshake, new[] { (object)7, Message(rulesType, (ushort)(version + 1), 6, 120f) }), Is.EqualTo(false));
            Assert.That(offer.Invoke(handshake, new[] { (object)7, rules }), Is.EqualTo(true));
            Assert.That(confirm.Invoke(handshake, new[] { (object)7, Message(acknowledgementType, version, 7, 120f) }), Is.EqualTo(false));
            Assert.That(pending.Invoke(handshake, new object[] { 7 }), Is.EqualTo(true));
            Assert.That(confirm.Invoke(handshake, new[] { (object)7, acknowledgement }), Is.EqualTo(true));
            Assert.That(confirm.Invoke(handshake, new[] { (object)7, acknowledgement }), Is.EqualTo(false));
            Assert.That(offer.Invoke(handshake, new[] { (object)9, rules }), Is.EqualTo(true));
            type.GetMethod("Remove").Invoke(handshake, new object[] { 9 });
            Assert.That(confirm.Invoke(handshake, new[] { (object)9, acknowledgement }), Is.EqualTo(false));
            Assert.That(offer.Invoke(handshake, new[] { (object)9, rules }), Is.EqualTo(true));
            Assert.That(confirm.Invoke(handshake, new[] { (object)9, acknowledgement }), Is.EqualTo(true));
        }

        [Test]
        public void ClientRules_GateStartAndRestoreLongMatchSnapshots()
        {
            var serverType = Type.GetType("Mirror.NetworkServer, Mirror", true);
            Assert.That(serverType.GetProperty("active", BindingFlags.Public | BindingFlags.Static).GetValue(null), Is.EqualTo(false));
            var session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            var model = session.CreateMatch(2, 2, new[] { new GridPosition(0, 0) }, 3, 100f);
            var system = TestMatchArchitecture.Interface.GetSystem<MatchSystem>();
            var coordinatorType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var coinsType = Type.GetType("EachOneCoin.Gameplay.CoinSpawner, Assembly-CSharp", true);
            var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var stateType = Type.GetType("EachOneCoin.Networking.MatchStateMessage, Assembly-CSharp", true);
            var mineType = Type.GetType("EachOneCoin.Networking.MineStatusMessage, Assembly-CSharp", true);
            const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
            var root = new GameObject("NetworkRulesClientTest");
            root.SetActive(false);
            try
            {
                var coordinator = root.AddComponent(coordinatorType);
                var coins = root.AddComponent(coinsType);
                var controller = root.AddComponent(controllerType);
                coordinatorType.GetProperty("Model").SetValue(coordinator, model);
                coordinatorType.GetField("<IsNetworkMovementTest>k__BackingField", privateInstance).SetValue(coordinator, true);
                coordinatorType.GetField("session", privateInstance).SetValue(coordinator, session);
                coordinatorType.GetField("matchSystem", privateInstance).SetValue(coordinator, system);
                coordinatorType.GetField("mapDefinition", privateInstance).SetValue(coordinator, AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset"));
                coordinatorType.GetField("coins", privateInstance).SetValue(coordinator, coins);
                coinsType.GetField("match", privateInstance).SetValue(coins, coordinator);
                controllerType.GetField("match", privateInstance).SetValue(controller, coordinator);

                var state = Activator.CreateInstance(stateType);
                stateType.GetField("sequence").SetValue(state, 1u);
                stateType.GetField("matchStatus").SetValue(state, (byte)MatchStatus.Playing);
                stateType.GetField("participantMask").SetValue(state, (byte)1);
                stateType.GetField("remaining").SetValue(state, 100f);
                controllerType.GetMethod("ReceiveMatchState").Invoke(controller, new[] { state });
                controllerType.GetMethod("Begin").Invoke(controller, new object[] { (byte)1, false });
                Assert.That(controllerType.GetProperty("IsRunning").GetValue(controller), Is.EqualTo(false));
                Assert.That(controllerType.GetField("hasMatchState", privateInstance).GetValue(controller), Is.EqualTo(false));

                var receiveRules = controllerType.GetMethod("ReceiveAuthoritativeRules");
                Assert.That(receiveRules.Invoke(controller, new[] { Message(rulesType, (ushort)(version - 1), 6, 120f) }), Is.EqualTo(false));
                Assert.That(receiveRules.Invoke(controller, new[] { Message(rulesType, (ushort)(version + 1), 6, 120f) }), Is.EqualTo(false));
                var wrongMapRules = Message(rulesType, version, 6, 120f);
                rulesType.GetField("mapFingerprint").SetValue(wrongMapRules, new string('b', 64));
                Assert.That(receiveRules.Invoke(controller, new[] { wrongMapRules }), Is.EqualTo(false));
                var rules = Message(rulesType, version, 6, 120f);
                rulesType.GetField("paintDifficulty").SetValue(rules, (byte)1);
                rulesType.GetField("coinDifficulty").SetValue(rules, (byte)1);
                rulesType.GetField("healthDifficulty").SetValue(rules, (byte)1);
                rulesType.GetField("npcDifficulty").SetValue(rules, (byte)2);
                Assert.That(receiveRules.Invoke(controller, new[] { rules }), Is.EqualTo(true));
                Assert.That(receiveRules.Invoke(controller, new[] { rules }), Is.EqualTo(true));
                Assert.That(receiveRules.Invoke(controller, new[] { Message(rulesType, version, 7, 120f) }), Is.EqualTo(false));
                Assert.That(model.CoinsToWin, Is.EqualTo(6));
                Assert.That(model.RemainingTime, Is.EqualTo(120f));
                Assert.That(model.PaintRule, Is.EqualTo(PaintDifficulty.Relaxed));
                Assert.That(model.Participants[0].MaxHealth, Is.EqualTo(9));
                Assert.That(model.AttackDamageOverride, Is.EqualTo(3));
                Assert.That(coordinatorType.GetProperty("InitialHealth").GetValue(coordinator), Is.EqualTo(9));
                Assert.That(coinsType.GetField("coinsPerEvent", privateInstance).GetValue(coins), Is.EqualTo(4));
                Assert.That((double)coinsType.GetField("duration", privateInstance).GetValue(coins), Is.EqualTo(120d));

                controllerType.GetMethod("ReceiveMatchState").Invoke(controller, new[] { state });
                Assert.That(controllerType.GetProperty("RemainingTime").GetValue(controller), Is.EqualTo(100f));
                var mine = Activator.CreateInstance(mineType);
                mineType.GetField("sequence").SetValue(mine, 1u);
                mineType.GetField("elapsed").SetValue(mine, 100d);
                mineType.GetField("nextEvent").SetValue(mine, 13);
                mineType.GetField("warningMine").SetValue(mine, -1);
                mineType.GetField("warningX").SetValue(mine, Array.Empty<ushort>());
                mineType.GetField("warningY").SetValue(mine, Array.Empty<ushort>());
                controllerType.GetMethod("ReceiveMineStatus").Invoke(controller, new[] { mine });
                Assert.That(controllerType.GetField("hasMineStatus", privateInstance).GetValue(controller), Is.EqualTo(true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CoinReplica_UsesActualMapBoundsForSnapshotsChangesAndWarnings()
        {
            var session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            var model = session.CreateMatch(15, 15, new[] { new GridPosition(0, 0) }, 3, 100f);
            var coordinatorType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var coinsType = Type.GetType("EachOneCoin.Gameplay.CoinSpawner, Assembly-CSharp", true);
            var entryType = Type.GetType("EachOneCoin.Networking.CoinEntry, Assembly-CSharp", true);
            var statusType = Type.GetType("EachOneCoin.Networking.MineStatusMessage, Assembly-CSharp", true);
            const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
            var root = new GameObject("CoinReplicaBoundsTest");
            root.SetActive(false);
            try
            {
                var coordinator = root.AddComponent(coordinatorType);
                var coins = root.AddComponent(coinsType);
                coordinatorType.GetProperty("Model").SetValue(coordinator, model);
                coinsType.GetField("match", privateInstance).SetValue(coins, coordinator);
                coinsType.GetField("duration", privateInstance).SetValue(coins, 60d);

                object Entry(ushort x, ushort y)
                {
                    var entry = Activator.CreateInstance(entryType);
                    entryType.GetField("id").SetValue(entry, 1u);
                    entryType.GetField("kind").SetValue(entry, (byte)0);
                    entryType.GetField("x").SetValue(entry, x);
                    entryType.GetField("y").SetValue(entry, y);
                    return entry;
                }
                var validEntry = Entry(14, 14);
                var invalidX = Entry(15, 14);
                var invalidY = Entry(14, 15);
                var valid = coinsType.GetMethod("ValidEntry", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.That(valid.Invoke(null, new[] { validEntry, (object)15, 15 }), Is.EqualTo(true));
                var snapshot = coinsType.GetMethod("ApplyReplicaSnapshot");
                Assert.That(snapshot.Invoke(coins, new object[] { Array.CreateInstance(entryType, 0) }), Is.EqualTo(true));
                foreach (var entry in new[] { invalidX, invalidY })
                {
                    var entries = Array.CreateInstance(entryType, 1);
                    entries.SetValue(entry, 0);
                    Assert.That(snapshot.Invoke(coins, new object[] { entries }), Is.EqualTo(false));
                    Assert.That(coinsType.GetMethod("ApplyReplicaChange").Invoke(coins, new[] { (object)(byte)0, entry }), Is.EqualTo(false));
                }

                var status = Activator.CreateInstance(statusType);
                statusType.GetField("elapsed").SetValue(status, 3.5d);
                statusType.GetField("nextEvent").SetValue(status, 0);
                statusType.GetField("warningMine").SetValue(status, 0);
                statusType.GetField("warningX").SetValue(status, new ushort[] { 15 });
                statusType.GetField("warningY").SetValue(status, new ushort[] { 14 });
                Assert.That(coinsType.GetMethod("ApplyReplicaSchedule").Invoke(coins, new[] { status }), Is.EqualTo(false));
                statusType.GetField("warningX").SetValue(status, new ushort[] { 14 });
                statusType.GetField("warningY").SetValue(status, new ushort[] { 15 });
                Assert.That(coinsType.GetMethod("ApplyReplicaSchedule").Invoke(coins, new[] { status }), Is.EqualTo(false));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void PendingMatchRules_CanBeConfiguredBeforeStartButNotAfter()
        {
            var session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            var model = session.CreateMatch(2, 2, new[] { new GridPosition(0, 0) }, 3, 100f);
            var system = TestMatchArchitecture.Interface.GetSystem<MatchSystem>();
            Assert.That(system.ConfigureRulesBeforeStart(6, 120f), Is.True);
            Assert.That(model.CoinsToWin, Is.EqualTo(6));
            Assert.That(model.RemainingTime, Is.EqualTo(120f));
            Assert.That(system.ConfigureRulesBeforeStart(0, 40f), Is.False);
            Assert.That(model.CoinsToWin, Is.EqualTo(6));
            Assert.That(model.RemainingTime, Is.EqualTo(120f));
            Assert.That(system.StartMatch(), Is.True);
            Assert.That(system.ConfigureRulesBeforeStart(2, 40f), Is.False);
            Assert.That(model.CoinsToWin, Is.EqualTo(6));
            Assert.That(model.RemainingTime, Is.EqualTo(120f));
        }

        [Test]
        public void AuthoritativeAppearances_SanitizeAndApplyOnBegin_WithFivePresetsIncludingNone()
        {
            var serverType = Type.GetType("Mirror.NetworkServer, Mirror", true);
            Assert.That(serverType.GetProperty("active", BindingFlags.Public | BindingFlags.Static).GetValue(null), Is.EqualTo(false));

            var beginMsgType = Type.GetType("EachOneCoin.Networking.MovementBegin, Assembly-CSharp", true);
            var beginMsg = Activator.CreateInstance(beginMsgType);
            beginMsgType.GetField("appearance0").SetValue(beginMsg, (byte)2);
            beginMsgType.GetField("appearance1").SetValue(beginMsg, (byte)4);
            beginMsgType.GetField("appearance2").SetValue(beginMsg, (byte)0);
            beginMsgType.GetField("appearance3").SetValue(beginMsg, (byte)99);
            var beginAppearanceAt = beginMsgType.GetMethod("AppearanceAt");
            Assert.That(beginAppearanceAt.Invoke(beginMsg, new object[] { 0 }), Is.EqualTo((byte)2));
            Assert.That(beginAppearanceAt.Invoke(beginMsg, new object[] { 1 }), Is.EqualTo((byte)4));
            Assert.That(beginAppearanceAt.Invoke(beginMsg, new object[] { 2 }), Is.EqualTo((byte)0));
            Assert.That(beginAppearanceAt.Invoke(beginMsg, new object[] { 3 }), Is.EqualTo((byte)99));

            var snapshotType = Type.GetType("EachOneCoin.Networking.RoomSnapshot, Assembly-CSharp", true);
            var snapshot = Activator.CreateInstance(snapshotType);
            snapshotType.GetField("appearance0").SetValue(snapshot, (byte)4);
            snapshotType.GetField("appearance1").SetValue(snapshot, (byte)255);
            Assert.That(snapshotType.GetMethod("AppearanceAt").Invoke(snapshot, new object[] { 0 }), Is.EqualTo((byte)4));
            Assert.That(snapshotType.GetMethod("AppearanceAt").Invoke(snapshot, new object[] { 1 }), Is.EqualTo((byte)255));

            var selectReqType = Type.GetType("EachOneCoin.Networking.SelectAppearanceRequest, Assembly-CSharp", true);
            Assert.That(selectReqType.GetField("appearanceIndex"), Is.Not.Null);

            var session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            var spawns = new[] { new GridPosition(0, 0), new GridPosition(1, 0), new GridPosition(0, 1), new GridPosition(1, 1) };
            var model = session.CreateMatch(2, 2, spawns, 3, 100f);
            var system = TestMatchArchitecture.Interface.GetSystem<MatchSystem>();
            var coordinatorType = Type.GetType("EachOneCoin.Gameplay.MatchCoordinator, Assembly-CSharp", true);
            var coinsType = Type.GetType("EachOneCoin.Gameplay.CoinSpawner, Assembly-CSharp", true);
            var controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var characterType = Type.GetType("EachOneCoin.Gameplay.ArenaCharacter, Assembly-CSharp", true);
            var profileType = Type.GetType("EachOneCoin.Gameplay.CharacterAppearanceProfile, Assembly-CSharp", true);
            var catalogType = Type.GetType("EachOneCoin.Gameplay.CharacterAppearanceCatalog, Assembly-CSharp", true);
            const BindingFlags privateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

            var root = new GameObject("NetworkAppearanceBeginTest");
            root.SetActive(false);
            var createdAssets = new System.Collections.Generic.List<UnityEngine.Object>();
            var createdObjects = new System.Collections.Generic.List<GameObject> { root };
            try
            {
                var profiles = Array.CreateInstance(profileType, 5);
                for (int i = 0; i < 5; i++)
                {
                    var profile = ScriptableObject.CreateInstance(profileType);
                    createdAssets.Add(profile);
                    profileType.GetField("appearanceId", privateInstance).SetValue(profile, i < 4 ? "slot_" + i : "none");
                    profileType.GetField("accessorySlotName", privateInstance).SetValue(profile, i < 4 ? "Slot " + i : string.Empty);
                    profileType.GetField("displayName", privateInstance).SetValue(profile, i < 4 ? "套装" + i : "无配饰");
                    profiles.SetValue(profile, i);
                }

                var catalog = ScriptableObject.CreateInstance(catalogType);
                createdAssets.Add(catalog);
                catalogType.GetField("profiles", privateInstance).SetValue(catalog, profiles);

                var coordinator = root.AddComponent(coordinatorType);
                var coins = root.AddComponent(coinsType);
                var controller = root.AddComponent(controllerType);
                var characters = Array.CreateInstance(characterType, 4);
                for (int i = 0; i < 4; i++)
                {
                    var charObj = new GameObject("Char_" + i, typeof(CharacterController));
                    charObj.SetActive(false);
                    createdObjects.Add(charObj);
                    characters.SetValue(charObj.AddComponent(characterType), i);
                }

                coordinatorType.GetProperty("Model").SetValue(coordinator, model);
                coordinatorType.GetProperty("Characters").SetValue(coordinator, characters);
                coordinatorType.GetField("<IsNetworkMovementTest>k__BackingField", privateInstance).SetValue(coordinator, true);
                coordinatorType.GetField("session", privateInstance).SetValue(coordinator, session);
                coordinatorType.GetField("matchSystem", privateInstance).SetValue(coordinator, system);
                coordinatorType.GetField("coins", privateInstance).SetValue(coordinator, coins);
                coordinatorType.GetField("appearanceCatalog", privateInstance).SetValue(coordinator, catalog);
                coordinatorType.GetField("mapDefinition", privateInstance).SetValue(coordinator, AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Maps/DefaultArenaMap.asset"));
                coinsType.GetField("match", privateInstance).SetValue(coins, coordinator);
                controllerType.GetField("match", privateInstance).SetValue(controller, coordinator);

                Assert.That(controllerType.GetProperty("AppearanceCatalogCount").GetValue(controller), Is.EqualTo(5));
                Assert.That(controllerType.GetMethod("ReceiveAuthoritativeRules").Invoke(controller, new[] { Message(rulesType, version, 10, 60f) }), Is.EqualTo(true));

                var changedSlots = new System.Collections.Generic.List<int>();
                Action<int> onChanged = slot => changedSlots.Add(slot);
                var changedEvent = coordinatorType.GetEvent("ParticipantAppearanceChanged");
                changedEvent.AddEventHandler(coordinator, onChanged);
                try
                {
                    controllerType.GetMethod("SetAuthoritativeAppearances").Invoke(controller, new object[] { (byte)2, (byte)4, (byte)0, (byte)99 });
                    var indexAt = controllerType.GetMethod("AppearanceIndexAt");
                    Assert.That(indexAt.Invoke(controller, new object[] { 0 }), Is.EqualTo(2));
                    Assert.That(indexAt.Invoke(controller, new object[] { 1 }), Is.EqualTo(4));
                    Assert.That(indexAt.Invoke(controller, new object[] { 2 }), Is.EqualTo(0));
                    Assert.That(indexAt.Invoke(controller, new object[] { 3 }), Is.EqualTo(3));

                    var beginMethod = controllerType.GetMethod("Begin");
                    Assert.That(beginMethod, Is.Not.Null);
                    Assert.That(beginMethod.GetParameters().Length, Is.EqualTo(2));
                    beginMethod.Invoke(controller, new object[] { (byte)3, true });

                    Assert.That(controllerType.GetProperty("IsRunning").GetValue(controller), Is.EqualTo(true));
                    var getIndex = coordinatorType.GetMethod("GetParticipantAppearanceIndex");
                    var getId = coordinatorType.GetMethod("GetParticipantAppearanceId");
                    Assert.That(getIndex.Invoke(coordinator, new object[] { 0 }), Is.EqualTo(2));
                    Assert.That(getIndex.Invoke(coordinator, new object[] { 1 }), Is.EqualTo(4));
                    Assert.That(getIndex.Invoke(coordinator, new object[] { 2 }), Is.EqualTo(0));
                    Assert.That(getIndex.Invoke(coordinator, new object[] { 3 }), Is.EqualTo(3));
                    Assert.That(getId.Invoke(coordinator, new object[] { 1 }), Is.EqualTo("none"));
                    Assert.That(changedSlots, Is.EqualTo(new[] { 0, 1, 2, 3 }));
                }
                finally
                {
                    changedEvent.RemoveEventHandler(coordinator, onChanged);
                }
            }
            finally
            {
                for (int i = 0; i < createdObjects.Count; i++)
                    if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                for (int i = 0; i < createdAssets.Count; i++)
                    if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
        }
    }
}
