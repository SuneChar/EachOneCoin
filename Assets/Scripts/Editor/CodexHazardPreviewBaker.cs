#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using EachOneCoin.Gameplay.Codex;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Editor
{
    /// <summary>
    /// 图鉴「场景陷阱」离线微缩舞台预渲染与自动绑定工具。
    /// 在独立 Preview Scene 中以统一等距纸艺布光渲染 10 类已实装机关/功能地形模型，
    /// 通过双背景差分抠图输出无黑边 512x512 透明 PNG 精灵图，并自动同步至 Assets/Data/Boot/CodexCatalog.asset。
    /// </summary>
    public static class CodexHazardPreviewBaker
    {
        public const string MenuPath = "EachOneCoin/Setup/MainMenu/Bake Codex Hazard Previews";
        public const string OutputDirectory = "Assets/Art/UI/Codex/Hazards";
        public const int OutputSize = 512;
        public const int RenderSupersampleSize = 1024;

        public const string AppearanceAssetPath = "Assets/Data/Appearance/DefaultArenaPaperAppearance.asset";
        public const string PaperTilePrefabPath = "Assets/Prefabs/World/BoardPieces/PaperArenaTile.prefab";
        public const string CentralMineTilePrefabPath = "Assets/Prefabs/World/CentralMineTile.prefab";
        public const string SpikeTrapPrefabPath = "Assets/Prefabs/Gameplay/Obstacles/SpikeTrap.prefab";
        public const string StaticHazardPrefabPath = "Assets/Prefabs/Gameplay/Obstacles/StaticHazard.prefab";
        public const string MovingObstaclePrefabPath = "Assets/Prefabs/Gameplay/Obstacles/MovingObstacle.prefab";
        public const string StaticObstaclePrefabPath = "Assets/Prefabs/Gameplay/Obstacles/StaticObstacle.prefab";
        public const string CoinPrefabPath = "Assets/Prefabs/Gameplay/Coins/Coin.prefab";
        public const string TornEdgePrefabPath = "Assets/Prefabs/World/BoardPieces/PaperBoardTornEdge.prefab";
        public const string FiberTractionMatPrefabPath = "Assets/Prefabs/World/BoardPieces/PaperBoardFiberTractionMat.prefab";
        public const string FoldedRampPrefabPath = "Assets/Prefabs/World/BoardPieces/PaperBoardFoldedRamp.prefab";
        public const string HighPlatformCornerPrefabPath = "Assets/Prefabs/World/BoardPieces/PaperBoardHighPlatformCorner.prefab";
        public const string CoinTrayPrefabPath = "Assets/Prefabs/World/BoardPieces/PaperBoardCoinTray.prefab";
        public const string FenceModelPath = "Assets/Media/Platformer/fence-straight.fbx";

        private const float TileSurfaceOffsetY = -0.2f;
        private const float DefaultHeightUnit = 0.25f;
        private const float DioramaStepHeight = 0.34f;
        private const float CameraDistance = 12f;
        private const float TargetFillRatio = 0.84f;

        public static readonly string[] RequiredSourceAssetPaths =
        {
            AppearanceAssetPath,
            PaperTilePrefabPath,
            CentralMineTilePrefabPath,
            SpikeTrapPrefabPath,
            StaticHazardPrefabPath,
            MovingObstaclePrefabPath,
            StaticObstaclePrefabPath,
            CoinPrefabPath,
            TornEdgePrefabPath,
            FiberTractionMatPrefabPath,
            FoldedRampPrefabPath,
            HighPlatformCornerPrefabPath,
            CoinTrayPrefabPath,
            FenceModelPath
        };

        private struct MeshStyleRule
        {
            public Mesh Source;
            public Material SourceMaterial;
            public Mesh Replacement;
            public Material[] Materials;
        }

        private sealed class PaperStyleSet
        {
            public MeshStyleRule[] Styles = Array.Empty<MeshStyleRule>();
            public MeshStyleRule[] MovingStyles = Array.Empty<MeshStyleRule>();
        }

        private struct HazardShotSpec
        {
            public string Id;
            public float AzimuthDeg;
            public float ElevationDeg;
            public Action<Transform, PaperStyleSet> BuildDiorama;
        }

        [MenuItem(MenuPath)]
        public static void BakeAllHazardPreviews()
        {
            if (BootSetupCommon.RejectIfPlaying("Bake Codex Hazard Previews")) return;

            ValidateRequiredSourceAssets();
            BootSetupCommon.EnsureDirectory(OutputDirectory);

            PaperStyleSet paperStyles = LoadPaperStyleSet();
            HazardShotSpec[] specs = CreateShotSpecs();
            var generatedPaths = new Dictionary<string, string>(specs.Length);

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            RenderTexture rtBlack = null;
            RenderTexture rtWhite = null;
            Texture2D texBlack = null;
            Texture2D texWhite = null;
            Texture2D outputTex = null;
            RenderTexture previousActive = RenderTexture.active;

            try
            {
                Camera camera = CreateStudioCamera(previewScene);
                CreateStudioLights(previewScene);

                rtBlack = CreateRenderTexture(RenderSupersampleSize);
                rtWhite = CreateRenderTexture(RenderSupersampleSize);
                texBlack = new Texture2D(RenderSupersampleSize, RenderSupersampleSize, TextureFormat.RGBA32, false, false);
                texWhite = new Texture2D(RenderSupersampleSize, RenderSupersampleSize, TextureFormat.RGBA32, false, false);
                outputTex = new Texture2D(OutputSize, OutputSize, TextureFormat.RGBA32, false, false);

                for (int i = 0; i < specs.Length; i++)
                {
                    HazardShotSpec spec = specs[i];
                    EditorUtility.DisplayProgressBar(
                        "烘焙图鉴场景陷阱预览",
                        string.Format("正在渲染 {0} ({1}/{2})...", spec.Id, i + 1, specs.Length),
                        (float)i / specs.Length);

                    var stageRoot = new GameObject("Stage_" + spec.Id);
                    SceneManager.MoveGameObjectToScene(stageRoot, previewScene);
                    try
                    {
                        spec.BuildDiorama(stageRoot.transform, paperStyles);
                        DisableNonVisualComponents(stageRoot);

                        if (!FrameCameraOnDiorama(camera, stageRoot, spec.AzimuthDeg, spec.ElevationDeg))
                        {
                            throw new InvalidOperationException("未能找到任何可渲染网格，无法烘焙: " + spec.Id);
                        }

                        RenderDualPassAndSave(
                            camera,
                            rtBlack,
                            rtWhite,
                            texBlack,
                            texWhite,
                            outputTex,
                            GetOutputAssetPath(spec.Id));

                        generatedPaths[spec.Id] = GetOutputAssetPath(spec.Id);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(stageRoot);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                RenderTexture.active = previousActive;
                if (rtBlack != null) { rtBlack.Release(); UnityEngine.Object.DestroyImmediate(rtBlack); }
                if (rtWhite != null) { rtWhite.Release(); UnityEngine.Object.DestroyImmediate(rtWhite); }
                if (texBlack != null) UnityEngine.Object.DestroyImmediate(texBlack);
                if (texWhite != null) UnityEngine.Object.DestroyImmediate(texWhite);
                if (outputTex != null) UnityEngine.Object.DestroyImmediate(outputTex);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            var spritesById = new Dictionary<string, Sprite>(generatedPaths.Count);
            foreach (KeyValuePair<string, string> pair in generatedPaths)
            {
                spritesById[pair.Key] = ImportAndConfigureHazardSprite(pair.Value);
            }

            BindSpritesToCodexCatalog(spritesById);
            AssetDatabase.SaveAssets();
            Debug.Log(string.Format(
                "[CodexHazardPreviewBaker] 已成功烘焙 {0} 张 512x512 透明预览图至 {1}，并已自动同步绑定至 {2}。",
                spritesById.Count,
                OutputDirectory,
                BootSetupCommon.CodexCatalogPath));
        }

        public static string GetOutputAssetPath(string hazardId)
        {
            return OutputDirectory + "/" + hazardId + ".png";
        }

        public static string[] GetSupportedHazardIds()
        {
            HazardShotSpec[] specs = CreateShotSpecs();
            var ids = new string[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                ids[i] = specs[i].Id;
            }
            return ids;
        }

        private static void ValidateRequiredSourceAssets()
        {
            var missing = new List<string>();
            for (int i = 0; i < RequiredSourceAssetPaths.Length; i++)
            {
                string path = RequiredSourceAssetPaths[i];
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    missing.Add(path);
                }
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "烘焙图鉴预览失败，缺少必要源资产:\n- " + string.Join("\n- ", missing));
            }
        }

        private static HazardShotSpec[] CreateShotSpecs()
        {
            return new[]
            {
                new HazardShotSpec
                {
                    Id = "hazard_spike_trap",
                    AzimuthDeg = 38f,
                    ElevationDeg = 34f,
                    BuildDiorama = BuildSpikeTrapDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_static_hazard",
                    AzimuthDeg = 38f,
                    ElevationDeg = 30f,
                    BuildDiorama = BuildStaticHazardDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_moving_obstacle",
                    AzimuthDeg = 32f,
                    ElevationDeg = 32f,
                    BuildDiorama = BuildMovingObstacleDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_static_wall",
                    AzimuthDeg = 38f,
                    ElevationDeg = 30f,
                    BuildDiorama = BuildStaticWallDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_hole_abyss",
                    AzimuthDeg = 40f,
                    ElevationDeg = 38f,
                    BuildDiorama = BuildHoleAbyssDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_slow_mat",
                    AzimuthDeg = 38f,
                    ElevationDeg = 36f,
                    BuildDiorama = BuildSlowMatDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_folded_ramp",
                    AzimuthDeg = 48f,
                    ElevationDeg = 30f,
                    BuildDiorama = BuildFoldedRampDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_high_step",
                    AzimuthDeg = 40f,
                    ElevationDeg = 32f,
                    BuildDiorama = BuildHighStepDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_coin_crate",
                    AzimuthDeg = 36f,
                    ElevationDeg = 34f,
                    BuildDiorama = BuildCoinCrateDiorama
                },
                new HazardShotSpec
                {
                    Id = "hazard_arena_edge",
                    AzimuthDeg = 38f,
                    ElevationDeg = 32f,
                    BuildDiorama = BuildArenaEdgeDiorama
                }
            };
        }

        private static void BuildSpikeTrapDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            GameObject trap = InstantiatePrefab(SpikeTrapPrefabPath, root, new Vector3(0f, 0.01f, 0f), Quaternion.identity);
            ApplyPaperStyles(trap.transform, styles, false);

            Transform progress = trap.transform.Find("Ground Progress");
            if (progress != null) progress.gameObject.SetActive(false);

            // 使用 TimedSpikeTrap 自身序列化参数摆出伸出态并套用警示红纸染色，与局内实战一致
            var spikeComponent = trap.GetComponent<TimedSpikeTrap>();
            if (spikeComponent != null)
            {
                var so = new SerializedObject(spikeComponent);
                var spikesTransform = so.FindProperty("spikes")?.objectReferenceValue as Transform;
                float raisedOffset = so.FindProperty("raisedOffset")?.floatValue ?? 0.085f;
                float raisedLengthScale = so.FindProperty("raisedLengthScale")?.floatValue ?? 1.765f;
                Color extendedTint = so.FindProperty("extendedTint")?.colorValue ?? new Color(1f, 0.23f, 0.19f, 1f);

                if (spikesTransform != null)
                {
                    Vector3 pos = spikesTransform.localPosition;
                    pos.y += raisedOffset;
                    spikesTransform.localPosition = pos;

                    Vector3 scale = spikesTransform.localScale;
                    scale.y *= raisedLengthScale;
                    spikesTransform.localScale = scale;

                    var spikeRenderer = spikesTransform.GetComponent<MeshRenderer>();
                    if (spikeRenderer != null)
                    {
                        var block = new MaterialPropertyBlock();
                        Material mat = spikeRenderer.sharedMaterial;
                        string colorProp = mat != null && mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                        block.SetColor(colorProp, extendedTint);
                        spikeRenderer.SetPropertyBlock(block);
                    }
                }
            }
        }

        private static void BuildStaticHazardDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            GameObject hazard = InstantiatePrefab(StaticHazardPrefabPath, root, new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            ApplyPaperStyles(hazard.transform, styles, false);
        }

        private static void BuildMovingObstacleDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(-0.5f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0.5f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            GameObject mover = InstantiatePrefab(MovingObstaclePrefabPath, root, new Vector3(0.22f, 0f, 0f), Quaternion.identity);
            ApplyPaperStyles(mover.transform, styles, true);
        }

        private static void BuildStaticWallDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            GameObject wall = InstantiatePrefab(StaticObstaclePrefabPath, root, new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            ApplyPaperStyles(wall.transform, styles, false);
        }

        private static void BuildHoleAbyssDiorama(Transform root, PaperStyleSet styles)
        {
            // 2x2 缺前右角 (0.5, -0.5) 形成L型悬空深渊，并在两条断边贴合 TornEdge 撕纸边
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(-0.5f, TileSurfaceOffsetY, 0.5f), Quaternion.identity);
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0.5f, TileSurfaceOffsetY, 0.5f), Quaternion.identity);
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(-0.5f, TileSurfaceOffsetY, -0.5f), Quaternion.identity);

            InstantiatePrefab(TornEdgePrefabPath, root, new Vector3(0.5f, 0f, 0.5f), Quaternion.Euler(0f, 180f, 0f));
            InstantiatePrefab(TornEdgePrefabPath, root, new Vector3(-0.5f, 0f, -0.5f), Quaternion.Euler(0f, 90f, 0f));
        }

        private static void BuildSlowMatDiorama(Transform root, PaperStyleSet styles)
        {
            // FiberTractionMat.asset 设置 replaceFloor=1，本身即完整厚度的粗纤维减速地块
            InstantiatePrefab(FiberTractionMatPrefabPath, root, Vector3.zero, Quaternion.identity);
        }

        private static void BuildFoldedRampDiorama(Transform root, PaperStyleSet styles)
        {
            GameObject ramp = InstantiatePrefab(FoldedRampPrefabPath, root, new Vector3(0f, 0f, -0.5f), Quaternion.identity);
            Vector3 rampScale = ramp.transform.localScale;
            rampScale.y *= DioramaStepHeight / DefaultHeightUnit;
            ramp.transform.localScale = rampScale;

            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, DioramaStepHeight + TileSurfaceOffsetY, 0.5f), Quaternion.identity);
        }

        private static void BuildHighStepDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, -0.5f), Quaternion.identity);
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, DioramaStepHeight + TileSurfaceOffsetY, 0.5f), Quaternion.identity);
            InstantiatePrefab(HighPlatformCornerPrefabPath, root, new Vector3(0f, DioramaStepHeight, 0.5f), Quaternion.Euler(0f, 180f, 0f));
        }

        private static void BuildCoinCrateDiorama(Transform root, PaperStyleSet styles)
        {
            GameObject mineTile = InstantiatePrefab(CentralMineTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, 0f), Quaternion.identity);
            ApplyPaperStyles(mineTile.transform, styles, false);

            InstantiatePrefab(CoinTrayPrefabPath, root, Vector3.zero, Quaternion.identity);

            GameObject coin = InstantiatePrefab(CoinPrefabPath, root, new Vector3(0f, 0.44f, 0f), Quaternion.Euler(14f, 28f, 0f));
            coin.transform.localScale = Vector3.one * 1.15f;
        }

        private static void BuildArenaEdgeDiorama(Transform root, PaperStyleSet styles)
        {
            InstantiatePrefab(PaperTilePrefabPath, root, new Vector3(0f, TileSurfaceOffsetY, 0f), Quaternion.identity);

            GameObject northFence = InstantiatePrefab(FenceModelPath, root, new Vector3(0f, 0f, 0.5f), Quaternion.Euler(0f, 180f, 0f));
            ApplyPaperStyles(northFence.transform, styles, false);
            SnapBottomToY(northFence, 0f);

            GameObject westFence = InstantiatePrefab(FenceModelPath, root, new Vector3(-0.5f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            ApplyPaperStyles(westFence.transform, styles, false);
            SnapBottomToY(westFence, 0f);
        }

        private static GameObject InstantiatePrefab(string assetPath, Transform parent, Vector3 localPosition, Quaternion localRotation)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                throw new InvalidOperationException("加载源预制体/模型失败: " + assetPath);
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent);
            instance.name = prefab.name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            return instance;
        }

        private static void SnapBottomToY(GameObject target, float targetMinY)
        {
            if (!TryComputeRendererBounds(target, out Bounds bounds)) return;
            Vector3 pos = target.transform.position;
            pos.y += targetMinY - bounds.min.y;
            target.transform.position = pos;
        }

        private static void DisableNonVisualComponents(GameObject root)
        {
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null) mb.enabled = false;
            }
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                if (col != null) col.enabled = false;
            }
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                if (rb != null) { rb.isKinematic = true; rb.detectCollisions = false; }
            }
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas != null) canvas.gameObject.SetActive(false);
            }
            foreach (LineRenderer line in root.GetComponentsInChildren<LineRenderer>(true))
            {
                if (line != null) line.enabled = false;
            }
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps != null) ps.gameObject.SetActive(false);
            }
        }

        private static PaperStyleSet LoadPaperStyleSet()
        {
            UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(AppearanceAssetPath);
            if (asset == null)
            {
                throw new InvalidOperationException("缺少默认纸艺外观配置: " + AppearanceAssetPath);
            }

            var so = new SerializedObject(asset);
            return new PaperStyleSet
            {
                Styles = ReadMeshStyleRules(so.FindProperty("styles")),
                MovingStyles = ReadMeshStyleRules(so.FindProperty("movingStyles"))
            };
        }

        private static MeshStyleRule[] ReadMeshStyleRules(SerializedProperty arrayProp)
        {
            if (arrayProp == null || !arrayProp.isArray) return Array.Empty<MeshStyleRule>();

            var rules = new MeshStyleRule[arrayProp.arraySize];
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                SerializedProperty elem = arrayProp.GetArrayElementAtIndex(i);
                SerializedProperty matsProp = elem.FindPropertyRelative("materials");
                Material[] mats = Array.Empty<Material>();
                if (matsProp != null && matsProp.isArray && matsProp.arraySize > 0)
                {
                    mats = new Material[matsProp.arraySize];
                    for (int m = 0; m < matsProp.arraySize; m++)
                    {
                        mats[m] = matsProp.GetArrayElementAtIndex(m).objectReferenceValue as Material;
                    }
                }

                rules[i] = new MeshStyleRule
                {
                    Source = elem.FindPropertyRelative("source")?.objectReferenceValue as Mesh,
                    SourceMaterial = elem.FindPropertyRelative("sourceMaterial")?.objectReferenceValue as Material,
                    Replacement = elem.FindPropertyRelative("replacement")?.objectReferenceValue as Mesh,
                    Materials = mats
                };
            }

            return rules;
        }

        private static void ApplyPaperStyles(Transform root, PaperStyleSet styleSet, bool useMovingOverrides)
        {
            if (root == null || styleSet == null) return;

            MeshStyleRule[] overrides = useMovingOverrides ? styleSet.MovingStyles : null;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter filter = filters[i];
                if (filter == null || !filter.TryGetComponent<MeshRenderer>(out MeshRenderer renderer)) continue;

                Mesh mesh = filter.sharedMesh;
                Material material = renderer.sharedMaterial;
                if (!TryFindMeshStyle(overrides, mesh, material, out MeshStyleRule rule) &&
                    !TryFindMeshStyle(styleSet.Styles, mesh, material, out rule))
                {
                    continue;
                }

                if (rule.Replacement != null)
                {
                    filter.sharedMesh = rule.Replacement;
                }

                if (rule.Materials != null && rule.Materials.Length > 0)
                {
                    renderer.sharedMaterials = rule.Materials;
                }
            }
        }

        private static bool TryFindMeshStyle(MeshStyleRule[] rules, Mesh mesh, Material material, out MeshStyleRule matched)
        {
            if (mesh != null && rules != null)
            {
                for (int i = 0; i < rules.Length; i++)
                {
                    MeshStyleRule candidate = rules[i];
                    if (candidate.Source != mesh) continue;
                    if (candidate.SourceMaterial != null && candidate.SourceMaterial != material) continue;
                    matched = candidate;
                    return true;
                }
            }

            matched = default;
            return false;
        }

        private static Camera CreateStudioCamera(Scene previewScene)
        {
            var camGo = new GameObject("HazardPreviewCamera");
            SceneManager.MoveGameObjectToScene(camGo, previewScene);

            var camera = camGo.AddComponent<Camera>();
            camera.scene = previewScene;
            camera.cameraType = CameraType.Game;
            camera.orthographic = true;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.useOcclusionCulling = false;
            camera.enabled = false;

            ConfigureUrpCameraData(camGo);
            return camera;
        }

        private static void ConfigureUrpCameraData(GameObject camGo)
        {
            Type urpDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpDataType == null) return;

            Component urpData = camGo.GetComponent(urpDataType) ?? camGo.AddComponent(urpDataType);
            if (urpData == null) return;

            SetMemberValue(urpData, "renderPostProcessing", false);
            SetMemberValue(urpData, "renderShadows", true);
            SetMemberValue(urpData, "stopNaN", true);
            SetMemberValue(urpData, "dithering", false);
            SetMemberValue(urpData, "volumeLayerMask", (LayerMask)0);
        }

        private static void SetMemberValue(object target, string memberName, object value)
        {
            Type type = target.GetType();
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, value);
                return;
            }

            FieldInfo field = type.GetField(memberName, BindingFlags.Public | BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private static void CreateStudioLights(Scene previewScene)
        {
            // 主光：暖白纸艺工作室顶斜光，带柔和投影
            CreateDirectionalLight(
                previewScene,
                "StudioKeyLight",
                new Vector3(48f, -32f, 0f),
                new Color(1.0f, 0.97f, 0.92f, 1f),
                1.30f,
                LightShadows.Soft,
                0.32f);

            // 辅光：清冷柔和天空补光，避免阴影面死黑
            CreateDirectionalLight(
                previewScene,
                "StudioFillLight",
                new Vector3(28f, 138f, 0f),
                new Color(0.82f, 0.88f, 0.97f, 1f),
                0.58f,
                LightShadows.None,
                0f);

            // 底反光：暖纸反光提亮折痕与纸边厚度
            CreateDirectionalLight(
                previewScene,
                "StudioBounceLight",
                new Vector3(-32f, -155f, 0f),
                new Color(0.96f, 0.91f, 0.83f, 1f),
                0.36f,
                LightShadows.None,
                0f);
        }

        private static void CreateDirectionalLight(
            Scene previewScene,
            string name,
            Vector3 eulerAngles,
            Color color,
            float intensity,
            LightShadows shadows,
            float shadowStrength)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, previewScene);
            go.transform.rotation = Quaternion.Euler(eulerAngles);

            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = shadowStrength;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.1f;
        }

        private static RenderTexture CreateRenderTexture(int size)
        {
            // 使用 1024->512 2x2 预乘超采样替代硬件 MSAA ReadPixels，避免不同 D3D11/URP 质量档位下 MSAA 解析差异
            var desc = new RenderTextureDescriptor(size, size, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = 1,
                sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear,
                useMipMap = false,
                autoGenerateMips = false
            };

            var rt = new RenderTexture(desc);
            rt.Create();
            return rt;
        }

        private static bool FrameCameraOnDiorama(Camera camera, GameObject stageRoot, float azimuthDeg, float elevationDeg)
        {
            if (!TryComputeRendererBounds(stageRoot, out Bounds bounds)) return false;

            float az = azimuthDeg * Mathf.Deg2Rad;
            float el = elevationDeg * Mathf.Deg2Rad;
            Vector3 camDir = new Vector3(
                Mathf.Sin(az) * Mathf.Cos(el),
                Mathf.Sin(el),
                -Mathf.Cos(az) * Mathf.Cos(el)).normalized;

            Vector3 center = bounds.center;
            camera.transform.position = center + camDir * CameraDistance;
            camera.transform.LookAt(center, Vector3.up);

            Vector3 right = camera.transform.right;
            Vector3 up = camera.transform.up;
            Vector3 ext = bounds.extents;

            float maxHalfExtent = 0.01f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        var offset = new Vector3(ext.x * sx, ext.y * sy, ext.z * sz);
                        float projX = Mathf.Abs(Vector3.Dot(offset, right));
                        float projY = Mathf.Abs(Vector3.Dot(offset, up));
                        if (projX > maxHalfExtent) maxHalfExtent = projX;
                        if (projY > maxHalfExtent) maxHalfExtent = projY;
                    }
                }
            }

            // 预留 1.18 倍安全边距供后续按精确像素透明度轮廓二次居中裁切
            camera.orthographicSize = maxHalfExtent * 1.18f;
            return true;
        }

        private static bool TryComputeRendererBounds(GameObject root, out Bounds combined)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
            bool hasBounds = false;
            combined = default;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;

                // 跳过 PaperArenaHiddenVisual 等空顶点占位网格
                if (r.TryGetComponent<MeshFilter>(out MeshFilter mf))
                {
                    if (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0) continue;
                }

                Bounds b = r.bounds;
                if (b.size.sqrMagnitude <= 1e-8f) continue;

                if (!hasBounds)
                {
                    combined = b;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(b);
                }
            }

            return hasBounds;
        }

        private static void RenderDualPassAndSave(
            Camera camera,
            RenderTexture rtBlack,
            RenderTexture rtWhite,
            Texture2D texBlack,
            Texture2D texWhite,
            Texture2D outputTex,
            string outputAssetPath)
        {
            int srcSize = RenderSupersampleSize;

            camera.backgroundColor = Color.black;
            camera.targetTexture = rtBlack;
            camera.Render();
            RenderTexture.active = rtBlack;
            texBlack.ReadPixels(new Rect(0, 0, srcSize, srcSize), 0, 0, false);
            texBlack.Apply(false, false);

            camera.backgroundColor = Color.white;
            camera.targetTexture = rtWhite;
            camera.Render();
            RenderTexture.active = rtWhite;
            texWhite.ReadPixels(new Rect(0, 0, srcSize, srcSize), 0, 0, false);
            texWhite.Apply(false, false);

            camera.targetTexture = null;

            Color[] blackPixels = texBlack.GetPixels();
            Color[] whitePixels = texWhite.GetPixels();
            Color[] mattePixels = ExtractDifferenceMatte(
                blackPixels,
                whitePixels,
                srcSize,
                out int minX,
                out int minY,
                out int maxX,
                out int maxY);

            Color[] finalPixels = CropAndDownsamplePremultiplied(
                mattePixels,
                srcSize,
                minX,
                minY,
                maxX,
                maxY,
                OutputSize,
                TargetFillRatio);

            outputTex.SetPixels(finalPixels);
            outputTex.Apply(false, false);

            byte[] pngBytes = outputTex.EncodeToPNG();
            string fullPath = Path.GetFullPath(outputAssetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllBytes(fullPath, pngBytes);
        }

        private static Color[] ExtractDifferenceMatte(
            Color[] onBlack,
            Color[] onWhite,
            int size,
            out int minX,
            out int minY,
            out int maxX,
            out int maxY)
        {
            bool isLinear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var result = new Color[size * size];

            minX = size;
            minY = size;
            maxX = -1;
            maxY = -1;

            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    int idx = row + x;
                    Color b = isLinear ? onBlack[idx].linear : onBlack[idx];
                    Color w = isLinear ? onWhite[idx].linear : onWhite[idx];

                    float diff = ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f;
                    float alpha = Mathf.Clamp01(1f - diff);

                    if (alpha <= 0.004f)
                    {
                        result[idx] = Color.clear;
                        continue;
                    }

                    if (alpha >= 0.992f) alpha = 1f;

                    var straight = new Color(
                        Mathf.Clamp01(b.r / alpha),
                        Mathf.Clamp01(b.g / alpha),
                        Mathf.Clamp01(b.b / alpha),
                        1f);

                    Color srgb = isLinear ? straight.gamma : straight;
                    srgb.a = alpha;
                    result[idx] = srgb;

                    if (alpha > 0.02f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = 0;
                minY = 0;
                maxX = size - 1;
                maxY = size - 1;
            }

            return result;
        }

        private static Color[] CropAndDownsamplePremultiplied(
            Color[] src,
            int srcSize,
            int minX,
            int minY,
            int maxX,
            int maxY,
            int dstSize,
            float fillRatio)
        {
            var dst = new Color[dstSize * dstSize];
            float contentW = Mathf.Max(1f, maxX - minX + 1f);
            float contentH = Mathf.Max(1f, maxY - minY + 1f);
            float contentMax = Mathf.Max(contentW, contentH);
            float cropSpan = contentMax / Mathf.Clamp(fillRatio, 0.5f, 0.96f);

            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;
            float originX = centerX - cropSpan * 0.5f;
            float originY = centerY - cropSpan * 0.5f;
            float pixelFootprint = cropSpan / dstSize;

            // 2x2 分层超采样（预乘 Alpha 混合），在 1024 -> 512 缩放时保持锯齿平滑且完全无黑边/白边
            for (int dy = 0; dy < dstSize; dy++)
            {
                float baseY = originY + (dy + 0.5f) * pixelFootprint;
                int dstRow = dy * dstSize;
                for (int dx = 0; dx < dstSize; dx++)
                {
                    float baseX = originX + (dx + 0.5f) * pixelFootprint;
                    dst[dstRow + dx] = SampleSupersampledPremultiplied(src, srcSize, baseX, baseY, pixelFootprint * 0.25f);
                }
            }

            return dst;
        }

        private static Color SampleSupersampledPremultiplied(Color[] src, int size, float cx, float cy, float offset)
        {
            Color s0 = SampleBilinearPremultiplied(src, size, cx - offset, cy - offset);
            Color s1 = SampleBilinearPremultiplied(src, size, cx + offset, cy - offset);
            Color s2 = SampleBilinearPremultiplied(src, size, cx - offset, cy + offset);
            Color s3 = SampleBilinearPremultiplied(src, size, cx + offset, cy + offset);

            float a = (s0.a + s1.a + s2.a + s3.a) * 0.25f;
            if (a <= 0.002f) return Color.clear;

            float pr = (s0.r * s0.a + s1.r * s1.a + s2.r * s2.a + s3.r * s3.a) * 0.25f;
            float pg = (s0.g * s0.a + s1.g * s1.a + s2.g * s2.a + s3.g * s3.a) * 0.25f;
            float pb = (s0.b * s0.a + s1.b * s1.a + s2.b * s2.a + s3.b * s3.a) * 0.25f;

            return new Color(
                Mathf.Clamp01(pr / a),
                Mathf.Clamp01(pg / a),
                Mathf.Clamp01(pb / a),
                Mathf.Clamp01(a));
        }

        private static Color SampleBilinearPremultiplied(Color[] src, int size, float x, float y)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            int x1 = x0 + 1;
            int y1 = y0 + 1;

            float fx = x - x0;
            float fy = y - y0;

            Color c00 = ReadPixelOrClear(src, size, x0, y0);
            Color c10 = ReadPixelOrClear(src, size, x1, y0);
            Color c01 = ReadPixelOrClear(src, size, x0, y1);
            Color c11 = ReadPixelOrClear(src, size, x1, y1);

            float w00 = (1f - fx) * (1f - fy);
            float w10 = fx * (1f - fy);
            float w01 = (1f - fx) * fy;
            float w11 = fx * fy;

            float a = c00.a * w00 + c10.a * w10 + c01.a * w01 + c11.a * w11;
            if (a <= 0.002f) return Color.clear;

            float pr = c00.r * c00.a * w00 + c10.r * c10.a * w10 + c01.r * c01.a * w01 + c11.r * c11.a * w11;
            float pg = c00.g * c00.a * w00 + c10.g * c10.a * w10 + c01.g * c01.a * w01 + c11.g * c11.a * w11;
            float pb = c00.b * c00.a * w00 + c10.b * c10.a * w10 + c01.b * c01.a * w01 + c11.b * c11.a * w11;

            return new Color(
                Mathf.Clamp01(pr / a),
                Mathf.Clamp01(pg / a),
                Mathf.Clamp01(pb / a),
                Mathf.Clamp01(a));
        }

        private static Color ReadPixelOrClear(Color[] src, int size, int x, int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return Color.clear;
            return src[y * size + x];
        }

        private static Sprite ImportAndConfigureHazardSprite(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.npotScale = TextureImporterNPOTScale.None;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    dirty = true;
                }
                if (importer.maxTextureSize != OutputSize)
                {
                    importer.maxTextureSize = OutputSize;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                throw new InvalidOperationException("烘焙后未能加载为 Sprite: " + assetPath);
            }
            return sprite;
        }

        private static void BindSpritesToCodexCatalog(Dictionary<string, Sprite> spritesById)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CodexCatalog>(BootSetupCommon.CodexCatalogPath);
            if (catalog == null)
            {
                throw new InvalidOperationException("找不到 CodexCatalog 资产: " + BootSetupCommon.CodexCatalogPath);
            }

            catalog.SetDefaultHazards();

            var so = new SerializedObject(catalog);
            SerializedProperty hazardsProp = so.FindProperty("hazards");
            if (hazardsProp == null || !hazardsProp.isArray)
            {
                throw new InvalidOperationException("CodexCatalog 缺少 hazards 序列化数组。");
            }

            for (int i = 0; i < hazardsProp.arraySize; i++)
            {
                SerializedProperty elem = hazardsProp.GetArrayElementAtIndex(i);
                string id = elem.FindPropertyRelative("id")?.stringValue;
                if (!string.IsNullOrEmpty(id) && spritesById.TryGetValue(id, out Sprite sprite))
                {
                    elem.FindPropertyRelative("icon").objectReferenceValue = sprite;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }
    }
}
#endif
