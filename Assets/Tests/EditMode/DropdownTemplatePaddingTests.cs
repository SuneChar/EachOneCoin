using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EachOneCoin.Tests
{
    public class DropdownTemplatePaddingTests
    {
        [TestCase("Assets/Prefabs/UI/Boot/SettingsPanel.prefab", 3)]
        [TestCase("Assets/Prefabs/UI/Arena/SettingsPanel.prefab", 3)]
        [TestCase("Assets/Prefabs/UI/Boot/SinglePlayerPanel.prefab", 4)]
        [TestCase("Assets/Prefabs/UI/Boot/LanRoomPanel.prefab", 4)]
        public void Templates_ReserveEightUnitsAboveAndBelowItems(string path, int expectedCount)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(root, Is.Not.Null, path);
            var dropdownType = Type.GetType("TMPro.TMP_Dropdown, Unity.TextMeshPro", true);
            var dropdowns = root.GetComponentsInChildren(dropdownType, true);
            Assert.That(dropdowns.Length, Is.EqualTo(expectedCount), path);
            foreach (var component in dropdowns)
            {
                var template = (RectTransform)dropdownType.GetProperty("template").GetValue(component);
                Assert.That(template, Is.Not.Null, component.name);
                var item = template.GetComponentInChildren<Toggle>(true).GetComponent<RectTransform>();
                var content = (RectTransform)item.parent;
                Vector2 offsetMin = item.rect.min - content.rect.min + (Vector2)item.localPosition;
                Vector2 offsetMax = item.rect.max - content.rect.max + (Vector2)item.localPosition;
                Assert.That(offsetMin.y, Is.EqualTo(8f).Within(0.001f), component.name + " 底部留白");
                Assert.That(-offsetMax.y, Is.EqualTo(8f).Within(0.001f), component.name + " 顶部留白");
                Assert.That(item.rect.height, Is.EqualTo(40f).Within(0.001f));
            }
        }
    }
}
