using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class BootSubCanvasContractTests
    {
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";
        private const string BootPrefabsFolder = "Assets/Prefabs/UI/Boot";
        private const AdditionalCanvasShaderChannels RequiredTmpChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        [Test]
        public void BootPrefabs_SubCanvases_HaveRequiredRaycasterAndShaderChannels()
        {
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { BootPrefabsFolder });
            Assert.That(prefabGuids.Length, Is.GreaterThan(0), "未找到 Boot UI 预制体");

            int inspectedSubCanvases = 0;
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                Assert.That(prefab, Is.Not.Null, "无法加载预制体: " + assetPath);

                Canvas[] canvases = prefab.GetComponentsInChildren<Canvas>(true);
                for (int c = 0; c < canvases.Length; c++)
                {
                    inspectedSubCanvases++;
                    AssertCanvasContract(canvases[c], tmpTextType, assetPath);
                }
            }

            Assert.That(inspectedSubCanvases, Is.GreaterThanOrEqualTo(3),
                "Boot UI 预制体中应至少包含 DynamicExtras / CoinSandboardZone / BootOrbitApparatus 子 Canvas");
        }

        [Test]
        public void BootScene_AllCanvases_HaveRequiredRaycasterAndShaderChannels()
        {
            Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
            Scene scene = SceneManager.GetSceneByPath(BootScenePath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            }

            try
            {
                var canvases = new List<Canvas>();
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    canvases.AddRange(roots[i].GetComponentsInChildren<Canvas>(true));
                }

                Assert.That(canvases.Count, Is.GreaterThanOrEqualTo(6),
                    "BootScene 应包含主 BootCanvas 及 5 个高频动态子 Canvas");

                for (int i = 0; i < canvases.Count; i++)
                {
                    AssertCanvasContract(canvases[i], tmpTextType, BootScenePath);
                }
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void AssertCanvasContract(Canvas canvas, Type tmpTextType, string assetContext)
        {
            Assert.That(canvas, Is.Not.Null);
            bool hasSelectable = false;
            bool hasTmpText = false;
            InspectOwnedSubtree(canvas.transform, canvas, tmpTextType, ref hasSelectable, ref hasTmpText);

            string label = assetContext + " -> " + GetHierarchyPath(canvas.transform);
            if (hasSelectable)
            {
                GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
                Assert.That(raycaster, Is.Not.Null,
                    "包含可交互 Selectable 控件的 Canvas 必须挂载 GraphicRaycaster: " + label);
                Assert.That(raycaster.enabled, Is.True,
                    "包含可交互 Selectable 控件的 Canvas 上 GraphicRaycaster 必须处于启用状态: " + label);
            }

            if (hasTmpText)
            {
                AdditionalCanvasShaderChannels missing = RequiredTmpChannels & ~canvas.additionalShaderChannels;
                Assert.That(missing, Is.EqualTo(AdditionalCanvasShaderChannels.None),
                    "包含 TMP_Text 的 Canvas 缺少必需 additionalShaderChannels (" + missing + "): " + label);
            }
        }

        private static void InspectOwnedSubtree(
            Transform node,
            Canvas ownerCanvas,
            Type tmpTextType,
            ref bool hasSelectable,
            ref bool hasTmpText)
        {
            if (node == null) return;
            if (node != ownerCanvas.transform && node.GetComponent<Canvas>() != null)
            {
                return;
            }

            if (!hasSelectable && node.GetComponent<Selectable>() != null)
            {
                hasSelectable = true;
            }

            if (!hasTmpText && node.GetComponent(tmpTextType) != null)
            {
                hasTmpText = true;
            }

            if (hasSelectable && hasTmpText) return;

            for (int i = 0; i < node.childCount; i++)
            {
                InspectOwnedSubtree(node.GetChild(i), ownerCanvas, tmpTextType, ref hasSelectable, ref hasTmpText);
                if (hasSelectable && hasTmpText) return;
            }
        }

        private static string GetHierarchyPath(Transform target)
        {
            if (target == null) return string.Empty;
            var stack = new Stack<string>();
            Transform current = target;
            while (current != null)
            {
                stack.Push(current.name);
                current = current.parent;
            }
            return string.Join("/", stack);
        }
    }
}
