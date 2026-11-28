using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class InputDeviceModeTests
    {
        [Test]
        public void SwitchingBetweenTouchGamepadAndKeyboard_EmitsCorrectModeAndLegacyEvents()
        {
            var trackerType = Type.GetType("InputDeviceTracker, Assembly-CSharp", true);
            var modeType = Type.GetType("InputDeviceKind, Assembly-CSharp", true);
            var root = new GameObject("InputDeviceModeTests");
            root.SetActive(false);
            var tracker = root.AddComponent(trackerType);
            var setDevice = trackerType.GetMethod("SetDevice", BindingFlags.Instance | BindingFlags.NonPublic);
            var legacyEvent = trackerType.GetEvent("DeviceChanged");
            int legacyChanges = 0;
            Action<bool> legacyHandler = _ => legacyChanges++;
            legacyEvent.AddEventHandler(tracker, legacyHandler);
            try
            {
                setDevice.Invoke(tracker, new[] { Enum.Parse(modeType, "Touch") });
                Assert.That(trackerType.GetProperty("UsingTouch").GetValue(tracker), Is.EqualTo(true));
                Assert.That(trackerType.GetProperty("UsingGamepad").GetValue(tracker), Is.EqualTo(false));
                Assert.That(legacyChanges, Is.EqualTo(0));

                setDevice.Invoke(tracker, new[] { Enum.Parse(modeType, "Gamepad") });
                Assert.That(trackerType.GetProperty("UsingGamepad").GetValue(tracker), Is.EqualTo(true));
                Assert.That(legacyChanges, Is.EqualTo(1));
                setDevice.Invoke(tracker, new[] { Enum.Parse(modeType, "Touch") });
                Assert.That(trackerType.GetProperty("UsingTouch").GetValue(tracker), Is.EqualTo(true));
                Assert.That(legacyChanges, Is.EqualTo(2));
                setDevice.Invoke(tracker, new[] { Enum.Parse(modeType, "KeyboardMouse") });
                Assert.That(trackerType.GetProperty("UsingTouch").GetValue(tracker), Is.EqualTo(false));
                Assert.That(legacyChanges, Is.EqualTo(2));
            }
            finally
            {
                legacyEvent.RemoveEventHandler(tracker, legacyHandler);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
