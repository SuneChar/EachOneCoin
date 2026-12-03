using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class CombatChargeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Type type;
        private GameObject host;
        private Component combat;

        [SetUp]
        public void SetUp()
        {
            type = Type.GetType("EachOneCoin.Gameplay.CombatController, Assembly-CSharp", true);
            host = new GameObject("Combat Charge Test");
            combat = host.AddComponent(type);
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            host = null;
            combat = null;
        }

        private float Normalize(float heldSeconds, float chargeSeconds)
        {
            return (float)type.GetMethod("NormalizeCharge").Invoke(null, new object[] { heldSeconds, chargeSeconds });
        }

        private float Knockback(float chargeRatio)
        {
            return (float)type.GetMethod("KnockbackDistanceFor").Invoke(combat, new object[] { chargeRatio });
        }

        private float Field(string name) => (float)type.GetField(name, Private).GetValue(combat);
        private int IntField(string name) => (int)type.GetField(name, Private).GetValue(combat);

        [Test]
        public void SwingCharge_SaturatesAtTheFullChargeTime()
        {
            Assert.That(Normalize(0f, 1f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Normalize(0.25f, 1f), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(Normalize(1f, 1f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Normalize(4f, 1f), Is.EqualTo(1f).Within(0.0001f), "holding longer than the charge time must not exceed full force");
            Assert.That(Normalize(-1f, 1f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(Normalize(0.5f, 0f), Is.EqualTo(1f).Within(0.0001f), "a zero charge time is treated as instant full force");
            Assert.That(Normalize(float.NaN, 1f), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void KnockbackDistance_GrowsLinearlyBetweenMinimumAndMaximum()
        {
            Assert.That(Knockback(0f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(Knockback(0.5f), Is.EqualTo(4f).Within(0.0001f));
            Assert.That(Knockback(1f), Is.EqualTo(6f).Within(0.0001f));
            Assert.That(Knockback(-1f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(Knockback(2f), Is.EqualTo(6f).Within(0.0001f));
            Assert.That(Knockback(float.NaN), Is.EqualTo(2f).Within(0.0001f));
        }

        [Test]
        public void Defaults_MatchTheDesignedTwoCellRangeAndSixCellFullCharge()
        {
            Assert.That(Field("attackRange"), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(Field("fullChargeSeconds"), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(IntField("minimumKnockbackCells"), Is.EqualTo(2));
            Assert.That(IntField("maximumKnockbackCells"), Is.EqualTo(6));
            Assert.That(IntField("damage"), Is.EqualTo(1));
        }

        [Test]
        public void AttackRange_CombinesCloseCircleAndSectorWithoutChangingDirectionValidation()
        {
            var within = type.GetMethod("IsWithinAttackWithCloseRadius");
            bool Hit(Vector3 offset, Vector3 direction) => (bool)within.Invoke(null, new object[] { offset, direction, 2f, 100f, 0.7f });
            Assert.That(Hit(Vector3.back * 0.7f, Vector3.forward), Is.True);
            Assert.That(Hit(Vector3.left * 0.69f, Vector3.forward), Is.True);
            Assert.That(Hit(Vector3.right * 0.69f, Vector3.forward), Is.True);
            Assert.That(Hit(Vector3.back * 0.71f, Vector3.forward), Is.False);
            Assert.That(Hit(Vector3.forward * 1.9f, Vector3.forward), Is.True);
            Assert.That(Hit(Vector3.forward * 2.01f, Vector3.forward), Is.False);
            Assert.That(Hit(Vector3.back * 0.5f, Vector3.zero), Is.False);
            Assert.That(Field("closeAttackRadius"), Is.EqualTo(0.7f).Within(0.0001f));
        }

        [TestCase(55f, 5.05f)]
        [TestCase(-55f, -5.05f)]
        [TestCase(58f, 8f)]
        public void AimAssist_CorrectsOnlyEnoughToReachSector(float targetAngle, float expectedCorrection)
        {
            var method = type.GetMethod("TryGetAimAssistCorrection");
            Vector3 offset = Quaternion.AngleAxis(targetAngle, Vector3.up) * Vector3.forward * 1.5f;
            object[] args = { Vector3.forward, offset, 2f, 100f, 0.7f, 8f, 0f };
            Assert.That((bool)method.Invoke(null, args), Is.True);
            float correction = (float)args[6];
            Assert.That(correction, Is.EqualTo(expectedCorrection).Within(0.01f));
            Vector3 assisted = Quaternion.AngleAxis(correction, Vector3.up) * Vector3.forward;
            Assert.That(CombatHit(offset, assisted), Is.True);
        }

        private bool CombatHit(Vector3 offset, Vector3 direction) => (bool)type.GetMethod("IsWithinAttackWithCloseRadius").Invoke(null, new object[] { offset, direction, 2f, 100f, 0.7f });

        [Test]
        public void AimAssist_IgnoresCoveredDistantCloseAndInvalidTargets()
        {
            var method = type.GetMethod("TryGetAimAssistCorrection");
            bool Eligible(Vector3 direction, float angle, float distance, float maximum = 8f)
            {
                Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * distance;
                object[] args = { direction, offset, 2f, 100f, 0.7f, maximum, 0f };
                return (bool)method.Invoke(null, args);
            }
            Assert.That(Eligible(Vector3.forward, 45f, 1.5f), Is.False);
            Assert.That(Eligible(Vector3.forward, 59f, 1.5f), Is.False);
            Assert.That(Eligible(Vector3.forward, 55f, 2.01f), Is.False);
            Assert.That(Eligible(Vector3.forward, 55f, 0.7f), Is.False);
            Assert.That(Eligible(Vector3.zero, 55f, 1.5f), Is.False);
            Assert.That(Eligible(Vector3.forward, 55f, 1.5f, 0f), Is.False);
        }

        [Test]
        public void FullCharge_IsRequiredForDamage()
        {
            var isFull = type.GetMethod("IsFullCharge");
            Assert.That((bool)isFull.Invoke(null, new object[] { 1f }), Is.True);
            Assert.That((bool)isFull.Invoke(null, new object[] { 0.99f }), Is.False);
            Assert.That((bool)isFull.Invoke(null, new object[] { 0.5f }), Is.False);
            Assert.That((bool)isFull.Invoke(null, new object[] { float.NaN }), Is.False);
        }
    }
}
