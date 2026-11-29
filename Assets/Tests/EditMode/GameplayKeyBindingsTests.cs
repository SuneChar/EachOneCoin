using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class GameplayKeyBindingsTests
    {
        private const string Prefix = "Input.Keyboard.v1.";
        private const string MigrationKey = "Input.Keyboard.v1.Migration.AttackMouse1";
        private Type bindings;
        private Type actionType;
        private string[] names;
        private bool[] existed;
        private int[] original;
        private bool migrationExisted;
        private int originalMigration;

        [SetUp]
        public void SetUp()
        {
            bindings = Type.GetType("EachOneCoin.Gameplay.GameplayKeyBindings, Assembly-CSharp", true);
            actionType = Type.GetType("EachOneCoin.Gameplay.KeyboardAction, Assembly-CSharp", true);
            names = Enum.GetNames(actionType);
            existed = new bool[names.Length];
            original = new int[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string key = Prefix + names[i];
                existed[i] = PlayerPrefs.HasKey(key);
                original[i] = PlayerPrefs.GetInt(key, 0);
            }
            migrationExisted = PlayerPrefs.HasKey(MigrationKey);
            originalMigration = PlayerPrefs.GetInt(MigrationKey, 0);
            bindings.GetMethod("ResetToDefaults").Invoke(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < names.Length; i++)
            {
                string key = Prefix + names[i];
                if (existed[i]) PlayerPrefs.SetInt(key, original[i]);
                else PlayerPrefs.DeleteKey(key);
            }
            if (migrationExisted) PlayerPrefs.SetInt(MigrationKey, originalMigration);
            else PlayerPrefs.DeleteKey(MigrationKey);
            PlayerPrefs.Save();
            bindings.GetMethod("Reload").Invoke(null, null);
        }

        [TestCase(KeyCode.Mouse0, true, false)]
        [TestCase(KeyCode.Mouse1, true, false)]
        [TestCase(KeyCode.Mouse0, false, true)]
        [TestCase(KeyCode.Space, true, true)]
        public void AttackInput_SuppressesTouchSimulatedMouseButPreservesOtherBindings(KeyCode key, bool simulatedTouch, bool expected)
        {
            var input = Type.GetType("EachOneCoin.Gameplay.LocalPlayerInput, Assembly-CSharp", true);
            var allowed = input.GetMethod("AllowKeyboardAttack", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(allowed.Invoke(null, new object[] { key, simulatedTouch }), Is.EqualTo(expected));
        }

        [Test]
        public void TouchAim_UsesCameraRelativeDirectionAndRejectsDeadZone()
        {
            var type = Type.GetType("EachOneCoin.Gameplay.LocalPlayerInput, Assembly-CSharp", true);
            var root = new GameObject("TouchAimTest");
            var cameraObject = new GameObject("TouchAimCamera");
            try
            {
                var input = root.AddComponent(type);
                var camera = cameraObject.AddComponent<Camera>();
                camera.transform.rotation = Quaternion.Euler(35f, 90f, 0f);
                var aim = type.GetProperty("TouchAim");
                var direction = type.GetMethod("TryTouchAimDirection");
                aim.SetValue(input, Vector2.up);
                object[] args = { camera, Vector3.zero };
                Assert.That(direction.Invoke(input, args), Is.True);
                Assert.That(Vector3.Dot((Vector3)args[1], Vector3.right), Is.GreaterThan(0.999f));
                aim.SetValue(input, Vector2.right);
                args[1] = Vector3.zero;
                Assert.That(direction.Invoke(input, args), Is.True);
                Assert.That(Vector3.Dot((Vector3)args[1], Vector3.back), Is.GreaterThan(0.999f));
                aim.SetValue(input, Vector2.one * 0.1f);
                Assert.That(direction.Invoke(input, args), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(cameraObject); UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void Binding_PersistsAndReloads()
        {
            var action = Enum.Parse(actionType, "Attack");
            var args = new object[] { action, KeyCode.F, action };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { action }), Is.EqualTo(KeyCode.F));
            Assert.That(PlayerPrefs.GetInt(Prefix + "Attack"), Is.EqualTo((int)KeyCode.F));
        }

        [Test]
        public void Binding_RejectsDuplicateAndNonKeyboardKeys()
        {
            var attack = Enum.Parse(actionType, "Attack");
            var args = new object[] { attack, KeyCode.A, attack };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(false));
            Assert.That(args[2].ToString(), Is.EqualTo("MoveLeft"));
            args = new object[] { attack, KeyCode.JoystickButton0, attack };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(false));
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.Mouse0));
        }

        [Test]
        public void Binding_AcceptsMouseButtonsAndMigratesTheOldSpaceDefault()
        {
            var attack = Enum.Parse(actionType, "Attack");
            var args = new object[] { attack, KeyCode.Mouse1, attack };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.Mouse1));

            // A player who still holds the previous Space default is moved to the new mouse default once.
            PlayerPrefs.DeleteKey(MigrationKey);
            PlayerPrefs.SetInt(Prefix + "Attack", (int)KeyCode.Space);
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.Mouse0));
            Assert.That(PlayerPrefs.GetInt(MigrationKey, 0), Is.EqualTo(1));
        }

        [Test]
        public void DefaultArrowFallback_DisablesWhenMovementIsReboundOrArrowIsAssigned()
        {
            var fallback = bindings.GetMethod("UseDefaultArrow");
            Assert.That(fallback.Invoke(null, new object[] { KeyCode.LeftArrow }), Is.EqualTo(true));
            var attack = Enum.Parse(actionType, "Attack");
            var args = new object[] { attack, KeyCode.LeftArrow, attack };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(true));
            Assert.That(fallback.Invoke(null, new object[] { KeyCode.LeftArrow }), Is.EqualTo(false));
            Assert.That(fallback.Invoke(null, new object[] { KeyCode.RightArrow }), Is.EqualTo(true));
            var left = Enum.Parse(actionType, "MoveLeft");
            args = new object[] { left, KeyCode.F, left };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(true));
            Assert.That(fallback.Invoke(null, new object[] { KeyCode.RightArrow }), Is.EqualTo(false));
        }

        [Test]
        public void CorruptOrDuplicateSavedKeys_FallBackToDefaults()
        {
            PlayerPrefs.SetInt(Prefix + "Attack", (int)KeyCode.A);
            bindings.GetMethod("Reload").Invoke(null, null);
            var attack = Enum.Parse(actionType, "Attack");
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.Mouse0));
            var args = new object[] { attack, KeyCode.F, attack };
            Assert.That(bindings.GetMethod("TrySetKey").Invoke(null, args), Is.EqualTo(true));
            bindings.GetMethod("Reload").Invoke(null, null);
            Assert.That(bindings.GetMethod("GetKey").Invoke(null, new[] { attack }), Is.EqualTo(KeyCode.F));
        }
    }
}
