using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace EachOneCoin.Tests
{
    public class AimAssistSettingsTests
    {
        private const string Key = "Gameplay.AimAssistStrength";
        private Type settings;
        private FieldInfo cache;
        private PropertyInfo strength;
        private PropertyInfo angle;
        private bool hadKey;
        private int previous;
        private object previousCache;

        [SetUp]
        public void SetUp()
        {
            settings = Type.GetType("EachOneCoin.Gameplay.AimAssistSettings, Assembly-CSharp", true);
            cache = settings.GetField("cached", BindingFlags.Static | BindingFlags.NonPublic);
            strength = settings.GetProperty("Strength");
            angle = settings.GetProperty("MaxAngle");
            hadKey = PlayerPrefs.HasKey(Key);
            previous = PlayerPrefs.GetInt(Key);
            previousCache = cache.GetValue(null);
            PlayerPrefs.DeleteKey(Key);
            cache.SetValue(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadKey) PlayerPrefs.SetInt(Key, previous); else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            cache.SetValue(null, previousCache);
        }

        [Test]
        public void DefaultsAndInvalidValues_UseMedium()
        {
            Assert.That((float)angle.GetValue(null), Is.EqualTo(8f));
            PlayerPrefs.SetInt(Key, 99);
            cache.SetValue(null, null);
            Assert.That((float)angle.GetValue(null), Is.EqualTo(8f));
        }

        [TestCase(0, 0f)]
        [TestCase(1, 4f)]
        [TestCase(2, 8f)]
        [TestCase(3, 12f)]
        public void Strength_PersistsAndRestoresItsAngle(int value, float expected)
        {
            strength.SetValue(null, Enum.ToObject(strength.PropertyType, value));
            Assert.That(PlayerPrefs.GetInt(Key), Is.EqualTo(value));
            cache.SetValue(null, null);
            Assert.That((float)angle.GetValue(null), Is.EqualTo(expected));
        }
    }
}
