using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    // Covers the charge payoff rules: slow after a full swing, speed on connect, hazard damage while flying.
    public class CombatImpactTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Type combatType;
        private Type characterType;
        private GameObject host;
        private Component combat;

        [SetUp]
        public void SetUp()
        {
            combatType = Type.GetType("EachOneCoin.Gameplay.CombatController, Assembly-CSharp", true);
            characterType = Type.GetType("EachOneCoin.Gameplay.ArenaCharacter, Assembly-CSharp", true);
            host = new GameObject("Combat Impact Test");
            combat = host.AddComponent(combatType);
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            host = null;
            combat = null;
        }

        private float Field(string name) => (float)combatType.GetField(name, Private).GetValue(combat);

        private float Bonus(float charge) => (float)combatType.GetMethod("HitSpeedBonusFor").Invoke(combat, new object[] { charge });

        [Test]
        public void HitSpeedBonus_GrowsWithChargeAndStaysInConfiguredRange()
        {
            float minimum = Field("hitSpeedBonusMinimum");
            float maximum = Field("hitSpeedBonusMaximum");
            Assert.That(Bonus(0f), Is.EqualTo(minimum).Within(0.0001f));
            Assert.That(Bonus(1f), Is.EqualTo(maximum).Within(0.0001f));
            Assert.That(Bonus(0.5f), Is.GreaterThan(minimum).And.LessThan(maximum));
            Assert.That(Bonus(-1f), Is.EqualTo(minimum).Within(0.0001f), "out-of-range charge clamps instead of extrapolating");
            Assert.That(Bonus(3f), Is.EqualTo(maximum).Within(0.0001f));
            Assert.That(Bonus(float.NaN), Is.EqualTo(minimum).Within(0.0001f));
            Assert.That(maximum, Is.GreaterThanOrEqualTo(minimum), "a bonus must never slow the attacker down");
        }

        [Test]
        public void FullChargeSlow_IsAPenaltyWithAFiniteDuration()
        {
            float multiplier = Field("fullChargeSlowMultiplier");
            float seconds = Field("fullChargeSlowSeconds");
            Assert.That(multiplier, Is.LessThan(1f).And.GreaterThan(0f));
            Assert.That(seconds, Is.GreaterThan(0f));
            Assert.That(Field("hitSpeedBonusSeconds"), Is.GreaterThan(0f));
        }

        // The character owns the timing; the combat controller only requests the modifier.
        [Test]
        public void SpeedModifier_PenaltyAndBonusMultiplyAndExpireIndependently()
        {
            var characterHost = new GameObject("Speed Test", typeof(CharacterController));
            characterHost.SetActive(false);
            try
            {
                var character = characterHost.AddComponent(characterType);
                var apply = characterType.GetMethod("ApplySpeedModifier");
                var tick = characterType.GetMethod("TickSpeedModifiers", Private);
                var multiplier = characterType.GetProperty("CurrentSpeedMultiplier");
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(1f).Within(0.0001f));

                apply.Invoke(character, new object[] { 0.7f, 1f });
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(0.7f).Within(0.0001f));

                apply.Invoke(character, new object[] { 1.4f, 2f });
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(0.7f * 1.4f).Within(0.0001f), "the bonus stacks on the live penalty");

                tick.Invoke(character, new object[] { 1.1f });
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(1.4f).Within(0.0001f), "the expired penalty drops out");

                tick.Invoke(character, new object[] { 2f });
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(1f).Within(0.0001f), "everything returns to normal");
            }
            finally { UnityEngine.Object.DestroyImmediate(characterHost); }
        }

        [Test]
        public void SpeedModifier_RejectsInvalidValues()
        {
            var characterHost = new GameObject("Speed Test Invalid", typeof(CharacterController));
            characterHost.SetActive(false);
            try
            {
                var character = characterHost.AddComponent(characterType);
                var apply = characterType.GetMethod("ApplySpeedModifier");
                var multiplier = characterType.GetProperty("CurrentSpeedMultiplier");
                apply.Invoke(character, new object[] { 0f, 1f });
                apply.Invoke(character, new object[] { float.NaN, 1f });
                apply.Invoke(character, new object[] { 1.5f, 0f });
                apply.Invoke(character, new object[] { 1.5f, float.PositiveInfinity });
                Assert.That((float)multiplier.GetValue(character), Is.EqualTo(1f).Within(0.0001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(characterHost); }
        }

        [Test]
        public void CorpsePrefab_IsAuthoredWithBodyEyesAndShadow()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/CharacterCorpse.prefab");
            Assert.That(prefab, Is.Not.Null);
            var view = prefab.GetComponent(Type.GetType("EachOneCoin.Gameplay.CharacterCorpseView, Assembly-CSharp", true));
            Assert.That(view, Is.Not.Null);
            var serialized = new UnityEditor.SerializedObject(view);
            foreach (var name in new[] { "body", "eyeLeft", "eyeRight", "shadow" })
                Assert.That(serialized.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero, "a corpse must not affect physics");
        }

        [Test]
        public void CritNumberPrefab_IsWiredToTheRightSideOfTheScreen()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Arena/CritNumber.prefab");
            Assert.That(prefab, Is.Not.Null);
            var view = prefab.GetComponent(Type.GetType("EachOneCoin.Gameplay.CritNumberView, Assembly-CSharp", true));
            Assert.That(view, Is.Not.Null);
            var serialized = new UnityEditor.SerializedObject(view);
            foreach (var name in new[] { "group", "valueRoot", "valueLabel", "captionLabel", "impactRing", "shakeRoot" })
                Assert.That(serialized.FindProperty(name).objectReferenceValue, Is.Not.Null, name);
            var rect = (RectTransform)prefab.transform;
            Assert.That(rect.anchorMin.x, Is.EqualTo(1f).Within(0.001f), "anchored to the right edge");
            Assert.That(rect.anchoredPosition.x, Is.LessThan(0f), "inset from the right edge");
        }
    }
}
