using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EachOneCoin.Editor
{
    public static class BootAudioSetupUtility
    {
        private const string AudioDefinitionDir = "Assets/Data/Audio/Boot";
        private const string AudioClipDir = "Assets/Media/Audio/Boot";
        private const string BootScenePath = "Assets/Scenes/BootScene.unity";

        private readonly struct BootAudioSpec
        {
            public readonly string Key;
            public readonly string WavFile;
            public readonly float Volume;

            public BootAudioSpec(string key, string wavFile, float volume)
            {
                Key = key;
                WavFile = wavFile;
                Volume = volume;
            }
        }

        private static readonly BootAudioSpec[] Specs =
        {
            new BootAudioSpec(BootAudioKeys.PaperRustle, "sfx_paper_rustle.wav", 0.85f),
            new BootAudioSpec(BootAudioKeys.PaperPop, "sfx_paper_pop.wav", 0.90f),
            new BootAudioSpec(BootAudioKeys.FoldHop, "sfx_fold_hop.wav", 0.90f),
            new BootAudioSpec(BootAudioKeys.Coin, "sfx_coin.wav", 1.00f),
            new BootAudioSpec(BootAudioKeys.StartSolo, "sfx_start.wav", 1.00f),
            new BootAudioSpec(BootAudioKeys.StartLan, "sfx_lan.wav", 1.00f),
            new BootAudioSpec(BootAudioKeys.WardrobeFaction, "sfx_wardrobe.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.Replay, "sfx_replay.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.Settings, "sfx_settings.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.Exit, "sfx_exit.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.ModeToLan, "sfx_mode_to_lan.wav", 0.90f),
            new BootAudioSpec(BootAudioKeys.ModeToSolo, "sfx_mode_to_solo.wav", 0.90f),
            new BootAudioSpec(BootAudioKeys.PageTurnOpen, "sfx_page_turn_open.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.PageTurnClose, "sfx_page_turn_close.wav", 0.95f),
            new BootAudioSpec(BootAudioKeys.TabSwitch, "sfx_tab_switch.wav", 0.90f)
        };

        // 已在 BootMainMenuSetupUtility.WireBootScene 中自动调用，保留静态入口不再单独占用顶层 Setup 菜单。
        public static void SetupBootMenuAudioDefinitions()
        {
            try
            {
                AudioDefinition[] definitions = EnsureBootAudioDefinitions();
                BindBootSceneUiSounds(definitions);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[BootAudioSetup] 已同步 {definitions.Length} 个主界面 AudioDefinition 资产并绑定至 BootScene/GameAudio.uiSounds。");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BootAudioSetup] 装配失败: " + ex);
                throw;
            }
        }

        public static AudioDefinition[] EnsureBootAudioDefinitions()
        {
            EnsureDirectory(AudioDefinitionDir);
            var definitions = new AudioDefinition[Specs.Length];

            for (int i = 0; i < Specs.Length; i++)
            {
                BootAudioSpec spec = Specs[i];
                string assetPath = $"{AudioDefinitionDir}/{spec.Key}.asset";
                string clipPath = $"{AudioClipDir}/{spec.WavFile}";

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (clip == null)
                {
                    Debug.LogError($"[BootAudioSetup] 未加载到有效 AudioClip: {clipPath}。请确认 WAV 已完成导入且不是未检出的 Git LFS 指针文件。");
                }

                var asset = AssetDatabase.LoadAssetAtPath<AudioDefinition>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<AudioDefinition>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                var so = new SerializedObject(asset);
                so.FindProperty("key").stringValue = spec.Key;
                so.FindProperty("clip").objectReferenceValue = clip;
                so.FindProperty("volume").floatValue = Mathf.Clamp01(spec.Volume);
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(asset);
                definitions[i] = asset;
            }

            AssetDatabase.SaveAssets();
            return definitions;
        }

        public static void BindBootSceneGameAudio(GameAudio gameAudio, AudioDefinition[] definitions)
        {
            if (gameAudio == null)
            {
                Debug.LogWarning("[BootAudioSetup] BootScene 中未找到 GameAudio 组件，跳过 uiSounds 绑定。");
                return;
            }

            var so = new SerializedObject(gameAudio);
            var prop = so.FindProperty("uiSounds");
            if (prop == null)
            {
                Debug.LogError("[BootAudioSetup] GameAudio 上未找到 uiSounds 序列化字段。");
                return;
            }

            int count = definitions != null ? definitions.Length : 0;
            prop.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = definitions[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(gameAudio);
        }

        private static void BindBootSceneUiSounds(AudioDefinition[] definitions)
        {
            Scene scene = SceneManager.GetSceneByPath(BootScenePath);
            bool openedAdditively = !scene.isLoaded;
            if (openedAdditively)
            {
                scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Additive);
            }

            try
            {
                GameAudio gameAudio = FindGameAudioInScene(scene);
                BindBootSceneGameAudio(gameAudio, definitions);
                if (gameAudio != null)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (openedAdditively && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static GameAudio FindGameAudioInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                var found = roots[i].GetComponentInChildren<GameAudio>(true);
                if (found != null) return found;
            }
            return null;
        }

        private static void EnsureDirectory(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
