using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    // Deterministic delivery schedules exercise the production receivers, not a replacement transport.
    // These tests do not emulate KCP, wall-clock jitter, bandwidth, or a real two-device connection.
    public class MovementTransportSimulationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject root;
        private Component controller;
        private Type controllerType, inputType, snapshotType;
        private MethodInfo receiveInput, receiveSnapshot;

        [SetUp]
        public void SetUp()
        {
            controllerType = Type.GetType("EachOneCoin.Networking.NetworkMatchController, Assembly-CSharp", true);
            var managerType = Type.GetType("EachOneCoin.Networking.LanNetworkManager, Assembly-CSharp", true);
            inputType = Type.GetType("EachOneCoin.Networking.MovementInput, Assembly-CSharp", true);
            snapshotType = Type.GetType("EachOneCoin.Networking.MovementSnapshot, Assembly-CSharp", true);
            root = new GameObject("MovementTransportSimulationTests");
            root.SetActive(false);
            controller = root.AddComponent(controllerType);
            var manager = root.AddComponent(managerType);
            controllerType.GetField("network", Private).SetValue(controller, manager);
            controllerType.GetField("started", Private).SetValue(controller, true);
            controllerType.GetField("humans", Private).SetValue(controller, (byte)2);
            controllerType.GetField("connectedHumans", Private).SetValue(controller, (byte)2);
            // Snapshot tests inspect admission only; bypass first-snapshot presentation without a scene.
            controllerType.GetField("hasSnapshot", Private).SetValue(controller, true);
            receiveInput = controllerType.GetMethod("ReceiveInput");
            receiveSnapshot = controllerType.GetMethod("ReceiveSnapshot");
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
        }

        private object Input(uint sequence, Vector2 direction, float duration = 0.02f)
        {
            object input = Activator.CreateInstance(inputType);
            inputType.GetField("sequence").SetValue(input, sequence);
            inputType.GetField("direction").SetValue(input, direction);
            inputType.GetField("deltaTime").SetValue(input, duration);
            return input;
        }

        private bool Deliver(uint sequence, Vector2 direction) => (bool)receiveInput.Invoke(controller, new[] { (object)1, Input(sequence, direction) });

        private uint[] QueuedSequences()
        {
            var queues = (Array)controllerType.GetField("serverInputQueues", Private).GetValue(controller);
            var result = new List<uint>();
            foreach (object item in (IEnumerable)queues.GetValue(1)) result.Add((uint)inputType.GetField("sequence").GetValue(item));
            return result.ToArray();
        }

        private IList Snapshots => (IList)controllerType.GetField("snapshots", Private).GetValue(controller);
        private double SnapshotTime(object snapshot) => (double)snapshotType.GetField("serverTime").GetValue(snapshot);
        private void DeliverSnapshot(double time)
        {
            object snapshot = Activator.CreateInstance(snapshotType);
            snapshotType.GetField("serverTime").SetValue(snapshot, time);
            // visible=0 makes this an admission-only test; no gameplay characters are required.
            receiveSnapshot.Invoke(controller, new[] { snapshot });
        }

        [Test]
        public void OrderedBurstAndDuplicate_QueuesEachInputOnceInSequence()
        {
            Assert.That(Deliver(1, Vector2.right), Is.True);
            Assert.That(Deliver(2, Vector2.up), Is.True);
            Assert.That(Deliver(2, Vector2.left), Is.True);
            Assert.That(Deliver(3, Vector2.zero), Is.True);
            Assert.That(QueuedSequences(), Is.EqualTo(new uint[] { 1, 2, 3 }));
            var latest = (Vector3[])controllerType.GetField("inputs", Private).GetValue(controller);
            Assert.That(latest[1], Is.EqualTo(Vector3.zero), "A delivered release must replace the held direction.");
            var processed = (uint[])controllerType.GetField("processedInputSequence", Private).GetValue(controller);
            Assert.That(processed[1], Is.Zero, "Receiving a burst is not the same as simulating and acknowledging it.");
        }

        [Test]
        public void LostInputThenLaterSequence_LateRetransmissionIsNotRecoveredByCurrentReceiver()
        {
            Deliver(1, Vector2.right);
            // Simulate losing input 2, then delivering 3 before a later retransmission of 2.
            Deliver(3, Vector2.up);
            Deliver(2, Vector2.left);
            Assert.That(QueuedSequences(), Is.EqualTo(new uint[] { 1, 3 }),
                "Current receiver discards older sequence 2; unreliable transport needs a new gap-recovery protocol.");
        }

        [Test]
        public void LostRelease_DoesNotStopUntilAReleaseStateIsActuallyDelivered()
        {
            Deliver(1, Vector2.right);
            // Input 2 (release) is dropped; a duplicate older message cannot clear the last state.
            Deliver(1, Vector2.zero);
            var latest = (Vector3[])controllerType.GetField("inputs", Private).GetValue(controller);
            Assert.That(latest[1], Is.EqualTo(Vector3.right));
            Deliver(3, Vector2.zero);
            Assert.That(latest[1], Is.EqualTo(Vector3.zero));
            Assert.That(QueuedSequences(), Is.EqualTo(new uint[] { 1, 3 }));
        }

        [Test]
        public void SnapshotReorderingAndDuplicates_OnlyNewerTimestampsEnterBuffer()
        {
            foreach (double time in new[] { 1.0, 1.2, 1.1, 1.2, 1.3 }) DeliverSnapshot(time);
            Assert.That(Snapshots.Count, Is.EqualTo(3));
            Assert.That(SnapshotTime(Snapshots[0]), Is.EqualTo(1.0));
            Assert.That(SnapshotTime(Snapshots[1]), Is.EqualTo(1.2));
            Assert.That(SnapshotTime(Snapshots[2]), Is.EqualTo(1.3));
        }

        [Test]
        public void SnapshotBurst_StaysBoundedAndKeepsNewestSamples()
        {
            for (int i = 1; i <= 70; i++) DeliverSnapshot(i);
            Assert.That(Snapshots.Count, Is.EqualTo(64));
            Assert.That(SnapshotTime(Snapshots[0]), Is.EqualTo(7));
            Assert.That(SnapshotTime(Snapshots[63]), Is.EqualTo(70));
        }
    }
}
