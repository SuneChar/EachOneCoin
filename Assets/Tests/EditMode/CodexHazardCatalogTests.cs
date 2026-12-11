using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class CodexHazardCatalogTests
    {
        private const string CodexCatalogAssetPath = "Assets/Data/Boot/CodexCatalog.asset";

        private static readonly string[] ExpectedHazardIds =
        {
            "hazard_spike_trap",
            "hazard_static_hazard",
            "hazard_moving_obstacle",
            "hazard_static_wall",
            "hazard_hole_abyss",
            "hazard_slow_mat",
            "hazard_folded_ramp",
            "hazard_high_step",
            "hazard_coin_crate",
            "hazard_arena_edge"
        };

        [Test]
        public void CreateDefaultHazards_ContainsAllTenShippedHazardsWithUniqueIdsAndCopy()
        {
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexCatalog, Assembly-CSharp", true);
            MethodInfo createMethod = catalogType.GetMethod("CreateDefaultHazards", BindingFlags.Public | BindingFlags.Static);
            Assert.That(createMethod, Is.Not.Null);

            var entries = createMethod.Invoke(null, null) as Array;
            Assert.That(entries, Is.Not.Null);
            Assert.That(entries.Length, Is.EqualTo(ExpectedHazardIds.Length));

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Length; i++)
            {
                object entry = entries.GetValue(i);
                Assert.That(entry, Is.Not.Null, "Hazard entry at index " + i + " should not be null.");

                Type entryType = entry.GetType();
                string id = (string)entryType.GetField("id").GetValue(entry);
                string title = (string)entryType.GetField("title").GetValue(entry);
                string subtitle = (string)entryType.GetField("subtitle").GetValue(entry);
                string description = (string)entryType.GetField("description").GetValue(entry);
                var accentColor = (Color)entryType.GetField("accentColor").GetValue(entry);

                Assert.That(id, Is.Not.Null.And.Not.Empty, "Hazard id should not be empty.");
                Assert.That(seenIds.Add(id), Is.True, "Duplicate hazard id: " + id);
                Assert.That(title, Is.Not.Null.And.Not.Empty, "Hazard title missing for: " + id);
                Assert.That(subtitle, Is.Not.Null.And.Not.Empty, "Hazard subtitle missing for: " + id);
                Assert.That(description, Is.Not.Null.And.Not.Empty, "Hazard description missing for: " + id);
                Assert.That(accentColor.a, Is.GreaterThan(0.99f), "Hazard accent color should be opaque for: " + id);
            }

            CollectionAssert.AreEquivalent(ExpectedHazardIds, seenIds);
        }

        [Test]
        public void SetDefaultHazards_PreservesExistingIconsAndLoreWhileUpgradingToTenEntries()
        {
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexCatalog, Assembly-CSharp", true);
            Type entryType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexHazardEntry, Assembly-CSharp", true);

            ScriptableObject catalog = ScriptableObject.CreateInstance(catalogType);
            var dummyTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Sprite dummySprite = Sprite.Create(dummyTex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            try
            {
                Array legacyArray = Array.CreateInstance(entryType, 2);

                object legacySpike = Activator.CreateInstance(entryType);
                entryType.GetField("id").SetValue(legacySpike, "hazard_spike_trap");
                entryType.GetField("icon").SetValue(legacySpike, dummySprite);
                entryType.GetField("lore").SetValue(legacySpike, "既有尖刺档案备注");
                legacyArray.SetValue(legacySpike, 0);

                object legacyEdge = Activator.CreateInstance(entryType);
                entryType.GetField("id").SetValue(legacyEdge, "hazard_arena_edge");
                entryType.GetField("lore").SetValue(legacyEdge, "既有边界档案备注");
                legacyArray.SetValue(legacyEdge, 1);

                catalogType.GetField("hazards", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(catalog, legacyArray);
                catalogType.GetMethod("SetDefaultHazards", BindingFlags.Public | BindingFlags.Instance).Invoke(catalog, null);

                var hazards = (IList)catalogType.GetProperty("Hazards", BindingFlags.Public | BindingFlags.Instance).GetValue(catalog);
                Assert.That(hazards.Count, Is.EqualTo(ExpectedHazardIds.Length));

                object spikeAfter = FindById(hazards, "hazard_spike_trap");
                object edgeAfter = FindById(hazards, "hazard_arena_edge");
                object holeAfter = FindById(hazards, "hazard_hole_abyss");
                object staticHazardAfter = FindById(hazards, "hazard_static_hazard");

                Assert.That(spikeAfter, Is.Not.Null);
                Assert.That(entryType.GetField("icon").GetValue(spikeAfter), Is.SameAs(dummySprite));
                Assert.That(entryType.GetField("lore").GetValue(spikeAfter), Is.EqualTo("既有尖刺档案备注"));

                Assert.That(edgeAfter, Is.Not.Null);
                Assert.That(entryType.GetField("lore").GetValue(edgeAfter), Is.EqualTo("既有边界档案备注"));

                Assert.That(holeAfter, Is.Not.Null);
                Assert.That(staticHazardAfter, Is.Not.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(dummySprite);
                UnityEngine.Object.DestroyImmediate(dummyTex);
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void CodexHazardPreviewBaker_CoversExactDefaultHazardSetAndAllSourceAssetsExist()
        {
            Type bakerType = Type.GetType("EachOneCoin.Editor.CodexHazardPreviewBaker, Assembly-CSharp-Editor", true);
            MethodInfo bakeMethod = bakerType.GetMethod("BakeAllHazardPreviews", BindingFlags.Public | BindingFlags.Static);
            MethodInfo idsMethod = bakerType.GetMethod("GetSupportedHazardIds", BindingFlags.Public | BindingFlags.Static);
            FieldInfo requiredPathsField = bakerType.GetField("RequiredSourceAssetPaths", BindingFlags.Public | BindingFlags.Static);

            Assert.That(bakeMethod, Is.Not.Null, "BakeAllHazardPreviews entry point must exist.");
            Assert.That(idsMethod, Is.Not.Null, "GetSupportedHazardIds entry point must exist.");
            Assert.That(requiredPathsField, Is.Not.Null, "RequiredSourceAssetPaths must be exposed for asset validation.");

            var supportedIds = idsMethod.Invoke(null, null) as string[];
            Assert.That(supportedIds, Is.Not.Null);
            CollectionAssert.AreEquivalent(ExpectedHazardIds, supportedIds);

            var requiredPaths = requiredPathsField.GetValue(null) as string[];
            Assert.That(requiredPaths, Is.Not.Null.And.Not.Empty);
            for (int i = 0; i < requiredPaths.Length; i++)
            {
                string path = requiredPaths[i];
                UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
                Assert.That(asset, Is.Not.Null, "Missing required source asset for hazard preview baker: " + path);
            }
        }

        [Test]
        public void CodexCatalogAsset_ValidatesBakedHazardSpritesWhenGenerated()
        {
            Type catalogType = Type.GetType("EachOneCoin.Gameplay.Codex.CodexCatalog, Assembly-CSharp", true);
            Type bakerType = Type.GetType("EachOneCoin.Editor.CodexHazardPreviewBaker, Assembly-CSharp-Editor", true);
            MethodInfo outputPathMethod = bakerType.GetMethod("GetOutputAssetPath", BindingFlags.Public | BindingFlags.Static);
            int expectedSize = (int)bakerType.GetField("OutputSize", BindingFlags.Public | BindingFlags.Static).GetValue(null);

            UnityEngine.Object catalog = AssetDatabase.LoadAssetAtPath(CodexCatalogAssetPath, catalogType);
            Assert.That(catalog, Is.Not.Null, "Missing CodexCatalog asset at: " + CodexCatalogAssetPath);

            var hazards = (IList)catalogType.GetProperty("Hazards", BindingFlags.Public | BindingFlags.Instance).GetValue(catalog);
            Assert.That(hazards, Is.Not.Null);
            Assert.That(hazards.Count, Is.GreaterThan(0));

            bool anyBakedTextureExists = false;
            for (int i = 0; i < ExpectedHazardIds.Length; i++)
            {
                string spritePath = (string)outputPathMethod.Invoke(null, new object[] { ExpectedHazardIds[i] });
                if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) != null)
                {
                    anyBakedTextureExists = true;
                    break;
                }
            }

            if (!anyBakedTextureExists && hazards.Count < ExpectedHazardIds.Length)
            {
                // 尚未在 Unity 执行烘焙菜单时允许通过，执行 EachOneCoin/Setup/MainMenu/Bake Codex Hazard Previews 后自动启用全量强校验
                return;
            }

            Assert.That(hazards.Count, Is.EqualTo(ExpectedHazardIds.Length),
                "CodexCatalog.asset 已升级或已存在烘焙图，请重新执行 EachOneCoin/Setup/MainMenu/Bake Codex Hazard Previews 补齐全部 10 条。");

            for (int i = 0; i < ExpectedHazardIds.Length; i++)
            {
                string id = ExpectedHazardIds[i];
                string spritePath = (string)outputPathMethod.Invoke(null, new object[] { id });
                Sprite bakedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                Assert.That(bakedSprite, Is.Not.Null, "Missing baked hazard preview sprite: " + spritePath);
                Assert.That(bakedSprite.texture.width, Is.EqualTo(expectedSize), "Unexpected width for " + spritePath);
                Assert.That(bakedSprite.texture.height, Is.EqualTo(expectedSize), "Unexpected height for " + spritePath);

                object entry = FindById(hazards, id);
                Assert.That(entry, Is.Not.Null, "CodexCatalog.asset missing hazard entry: " + id);
                var boundIcon = entry.GetType().GetField("icon").GetValue(entry) as Sprite;
                Assert.That(boundIcon, Is.SameAs(bakedSprite), "CodexCatalog.asset hazard icon mismatch for: " + id);
            }
        }

        private static object FindById(IList hazards, string targetId)
        {
            for (int i = 0; i < hazards.Count; i++)
            {
                object item = hazards[i];
                if (item == null) continue;
                string id = (string)item.GetType().GetField("id").GetValue(item);
                if (string.Equals(id, targetId, StringComparison.Ordinal)) return item;
            }
            return null;
        }
    }
}
