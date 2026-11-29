using System;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class GamepadBindingsTests
    {
        private const string Prefix = "Input.Gamepad.v1.";
        private readonly string[] keys = { "Attack", "Sprint", "Pause", "MinimapToggle", "HoldIsAxis", "HoldButton", "HoldAxis", "HoldRest", "HoldSign" };
        private bool[] existed;
        private int[] integers;
        private float previousRest;
        private Type bindings, actions;

        [SetUp]
        public void SetUp()
        {
            bindings = Type.GetType("EachOneCoin.Gameplay.GameplayGamepadBindings, Assembly-CSharp", true);
            actions = Type.GetType("EachOneCoin.Gameplay.GamepadAction, Assembly-CSharp", true);
            existed = new bool[keys.Length]; integers = new int[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                existed[i] = PlayerPrefs.HasKey(Prefix + keys[i]);
                if (keys[i] == "HoldRest") previousRest = PlayerPrefs.GetFloat(Prefix + keys[i]);
                else integers[i] = PlayerPrefs.GetInt(Prefix + keys[i]);
            }
            bindings.GetMethod("ResetToDefaults").Invoke(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                string key = Prefix + keys[i];
                if (!existed[i]) PlayerPrefs.DeleteKey(key);
                else if (keys[i] == "HoldRest") PlayerPrefs.SetFloat(key, previousRest);
                else PlayerPrefs.SetInt(key, integers[i]);
            }
            PlayerPrefs.Save();
            bindings.GetMethod("Reload").Invoke(null, null);
        }

        [Test]
        public void Defaults_NoSavedValuesAndReset_UseCurrentGamepadLayout()
        {
            foreach (string key in keys) PlayerPrefs.DeleteKey(Prefix + key);
            bindings.GetMethod("Reload").Invoke(null, null);
            AssertDefaults();
            bindings.GetMethod("ResetToDefaults").Invoke(null, null);
            bindings.GetMethod("Reload").Invoke(null, null);
            AssertDefaults();
        }

        private void AssertDefaults()
        {
            var get = bindings.GetMethod("GetButton");
            Assert.That(get.Invoke(null, new[] { Enum.Parse(actions, "Attack") }), Is.EqualTo(KeyCode.JoystickButton3));
            Assert.That(get.Invoke(null, new[] { Enum.Parse(actions, "Sprint") }), Is.EqualTo(KeyCode.JoystickButton7));
            Assert.That(get.Invoke(null, new[] { Enum.Parse(actions, "Pause") }), Is.EqualTo(KeyCode.JoystickButton11));
            Assert.That(get.Invoke(null, new[] { Enum.Parse(actions, "MinimapToggle") }), Is.EqualTo(KeyCode.JoystickButton10));
            Assert.That(bindings.GetProperty("HoldUsesAxis").GetValue(null), Is.EqualTo(false));
            Assert.That(bindings.GetProperty("HoldButton").GetValue(null), Is.EqualTo(KeyCode.JoystickButton9));
        }

        [Test]
        public void DisplayNames_UseShortButtonAndAxisNames()
        {
            Assert.That(bindings.GetMethod("FormatButton").Invoke(null, new object[] { KeyCode.JoystickButton11 }), Is.EqualTo("按键11"));
            Assert.That(bindings.GetMethod("FormatHoldBinding").Invoke(null, null), Is.EqualTo("按键9"));
            Assert.That(bindings.GetMethod("TrySetHoldAxis").Invoke(null, new object[] { 1, -1f, 1 }), Is.EqualTo(true));
            Assert.That(bindings.GetMethod("FormatHoldBinding").Invoke(null, null), Is.EqualTo("轴6"));
        }

        [Test]
        public void Buttons_PersistAndRejectDuplicatesAndMenuControls()
        {
            var attack = Enum.Parse(actions, "Attack");
            var args = new object[] { attack, KeyCode.JoystickButton8, attack };
            Assert.That(bindings.GetMethod("TrySetButton").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetButton").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.JoystickButton8));
            args = new object[] { attack, KeyCode.JoystickButton7, attack };
            Assert.That(bindings.GetMethod("TrySetButton").Invoke(null, args), Is.EqualTo(false));
            Assert.That(args[2].ToString(), Is.EqualTo("Sprint"));
            args = new object[] { attack, KeyCode.JoystickButton0, attack };
            Assert.That(bindings.GetMethod("TrySetButton").Invoke(null, args), Is.EqualTo(false));
        }

        [Test]
        public void HoldAxis_PersistsCalibrationAndCanSwitchToButton()
        {
            Assert.That(bindings.GetMethod("TrySetHoldAxis").Invoke(null, new object[] { 1, -1f, 1 }), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetProperty("HoldUsesAxis").GetValue(null), Is.EqualTo(true));
            Assert.That(bindings.GetProperty("HoldAxisName").GetValue(null), Is.EqualTo("GamepadAxis6"));
            Assert.That(bindings.GetProperty("HoldRest").GetValue(null), Is.EqualTo(-1f));
            var hold = Enum.Parse(actions, "MinimapHold");
            var args = new object[] { hold, KeyCode.JoystickButton9, hold };
            Assert.That(bindings.GetMethod("TrySetButton").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetProperty("HoldUsesAxis").GetValue(null), Is.EqualTo(false));
            Assert.That(bindings.GetProperty("HoldButton").GetValue(null), Is.EqualTo(KeyCode.JoystickButton9));
        }

        [Test]
        public void InvalidSavedBinding_FallsBackToDefaultsAndCanBeReplaced()
        {
            PlayerPrefs.SetInt(Prefix + "Attack", (int)KeyCode.JoystickButton7);
            bindings.GetMethod("Reload").Invoke(null, null);
            var attack = Enum.Parse(actions, "Attack");
            Assert.That(bindings.GetMethod("GetButton").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.JoystickButton3));
            var args = new object[] { attack, KeyCode.JoystickButton8, attack };
            Assert.That(bindings.GetMethod("TrySetButton").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetButton").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.JoystickButton8));
        }
    }
}
