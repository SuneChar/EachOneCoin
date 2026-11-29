using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests
{
    // Covers the knockout presentation: cause text, corpse flight limits and the crit/death slot.
    public class KnockoutPresentationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Type reasonType;
        private Type textType;
        private Type corpseType;
        private Type critType;
        private Type followType;

        [SetUp]
        public void SetUp()
        {
            reasonType = Type.GetType("EachOneCoin.Gameplay.KnockoutReason, Assembly-CSharp", true);
            textType = Type.GetType("EachOneCoin.Gameplay.KnockoutReasonText, Assembly-CSharp", true);
            corpseType = Type.GetType("EachOneCoin.Gameplay.CharacterCorpseView, Assembly-CSharp", true);
            critType = Type.GetType("EachOneCoin.Gameplay.CritNumberView, Assembly-CSharp", true);
            followType = Type.GetType("EachOneCoin.Gameplay.KnockoutCameraFollow, Assembly-CSharp", true);
        }

        private object Reason(string name) => Enum.Parse(reasonType, name);
        private string Describe(string reasonName)
            => (string)textType.GetMethod("Describe").Invoke(null, new[] { Reason(reasonName) });

        [Test]
        public void KnockoutReason_NamesEachCause()
        {
            Assert.That(Describe("Swing"), Is.EqualTo("你被打死了"));
            Assert.That(Describe("Hole"), Is.EqualTo("你淹死了"));
            Assert.That(Describe("Spike"), Is.EqualTo("你被扎死了"));
            Assert.That(Describe("Obstacle"), Is.EqualTo("你被撞死了"));
            Assert.That(Describe("Wall"), Is.EqualTo("你被撞死了"));
        }

        [Test]
        public void CorpseDistance_IsTwiceTheLivingKnockback()
        {
            var host = new GameObject("Combat Corpse Scale Test");
            try
            {
                var combatType = Type.GetType("EachOneCoin.Gameplay.CombatController, Assembly-CSharp", true);
                var combat = host.AddComponent(combatType);
                var scale = (float)combatType.GetField("corpseFlightDistanceScale", Private).GetValue(combat);
                Assert.That(scale, Is.EqualTo(2f).Within(0.0001f));
                var knockback = combatType.GetMethod("KnockbackDistanceFor");
                float full = (float)knockback.Invoke(combat, new object[] { 1f });
                float light = (float)knockback.Invoke(combat, new object[] { 0f });
                Assert.That(full * scale, Is.EqualTo(12f).Within(0.0001f), "full charge launches the body 12 cells");
                Assert.That(light * scale, Is.EqualTo(4f).Within(0.0001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void CorpsePrefab_UsesASlowerFlightAndNoColliders()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/CharacterCorpse.prefab");
            Assert.That(prefab, Is.Not.Null);
            var view = prefab.GetComponent(corpseType);
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);
            var speed = serialized.FindProperty("flightSpeed").floatValue;
            Assert.That(speed, Is.GreaterThan(0f).And.LessThan(9f), "the body must be slower than the original 9 units/second");
            Assert.That(serialized.FindProperty("flightHeight").floatValue, Is.GreaterThan(0f));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Length, Is.Zero);
        }

        [Test]
        public void CritNumberPrefab_CentresTheValueInsideTheRing()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Arena/CritNumber.prefab");
            Assert.That(prefab, Is.Not.Null);
            var view = prefab.GetComponent(critType);
            Assert.That(view, Is.Not.Null);
            var serialized = new SerializedObject(view);
            var ring = serialized.FindProperty("impactRing").objectReferenceValue as Component;
            var label = serialized.FindProperty("valueLabel").objectReferenceValue as Component;
            Assert.That(ring, Is.Not.Null);
            Assert.That(label, Is.Not.Null);
            var ringRect = (RectTransform)ring.transform;
            var labelRect = (RectTransform)label.transform;
            Assert.That(ringRect.anchoredPosition.sqrMagnitude, Is.LessThan(0.01f), "the ring is centred on the value root");
            Assert.That(ringRect.parent, Is.SameAs(labelRect.parent), "value and ring share one container");
        }

        [Test]
        public void CritNumberPrefab_HasFirePools()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Arena/CritNumber.prefab");
            var view = prefab.GetComponent(critType);
            var serialized = new SerializedObject(view);
            foreach (var name in new[] { "flames", "embers" })
            {
                var array = serialized.FindProperty(name);
                Assert.That(array, Is.Not.Null, name);
                Assert.That(array.arraySize, Is.GreaterThan(0), name);
                for (int i = 0; i < array.arraySize; i++)
                    Assert.That(array.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null, name + "[" + i + "]");
            }
            Assert.That(serialized.FindProperty("flameRoot").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void DeathGrayProfile_DesaturatesFully()
        {
            var profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/DeathGrayProfile.asset");
            Assert.That(profile, Is.Not.Null);
            ScriptableObject adjustments = null;
            var componentsField = profile.GetType().GetField("components", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(componentsField, Is.Not.Null, "VolumeProfile.components must be reachable");
            var components = componentsField.GetValue(profile) as System.Collections.IList;
            Assert.That(components, Is.Not.Null, "the profile must expose its overrides");
            for (int i = 0; i < components.Count; i++)
            {
                if (components[i] == null || components[i].GetType().Name != "ColorAdjustments") continue;
                adjustments = (ScriptableObject)components[i];
                break;
            }
            Assert.That(adjustments, Is.Not.Null, "the gray profile needs Color Adjustments");
            var saturation = adjustments.GetType().GetField("saturation", Private | BindingFlags.Public).GetValue(adjustments);
            Assert.That(saturation, Is.Not.Null, "saturation parameter must be reachable");
            // VolumeParameter exposes both overrideState and value as properties.
            var overrideProperty = saturation.GetType().GetProperty("overrideState", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(overrideProperty, Is.Not.Null, "overrideState must be readable");
            var overrideState = (bool)overrideProperty.GetValue(saturation);
            var valueProperty = saturation.GetType().GetProperty("value", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(valueProperty, Is.Not.Null, "the parameter value must be readable");
            var value = (float)valueProperty.GetValue(saturation);
            Assert.That(overrideState, Is.True);
            Assert.That(value, Is.LessThanOrEqualTo(-90f), "the screen must be strongly gray");
        }

        [Test]
        public void CharacterPrefab_CameraCanFollowTheCorpse()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/ArenaCharacter.prefab");
            var camera = prefab.transform.Find("Main Camera");
            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.GetComponent(followType), Is.Not.Null);
        }
    }
}
