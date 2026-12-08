using System;
using System.Collections.Generic;
using System.Collections;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using QFramework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Codex
{
    public sealed class CodexUI : MonoBehaviour
    {
        private sealed class EntryRecord
        {
            public string Id;
            public string Tag;
            public string Title;
            public string Subtitle;
            public string Description;
            public string Stats;
            public string Lore;
            public string Badge;
            public Color Accent;
            public Sprite Icon;
            public ArenaMapDefinition MapDefinition;
            public bool Unlocked;
            public bool PendingReveal;
        }

        [SerializeField] private GameObject panel;
        [SerializeField] private Image halftoneBackground;
        [SerializeField] private TMP_Text headerTitleText;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private Button[] tabButtons = new Button[4];
        [SerializeField] private Image[] tabBackgrounds = new Image[4];
        [SerializeField] private TMP_Text[] tabLabels = new TMP_Text[4];
        [SerializeField] private Transform contentRoot;
        [SerializeField] private CodexEntryCardView cardPrefab;
        [SerializeField] private TMP_Text detailTagText;
        [SerializeField] private TMP_Text detailTitleText;
        [SerializeField] private TMP_Text detailDescText;
        [SerializeField] private TMP_Text detailStatsText;
        [SerializeField] private TMP_Text detailLoreText;
        [SerializeField] private Image detailImage;
        [SerializeField] private Image achievementLargeImage;
        [SerializeField] private Button achievementImageButton;
        [SerializeField] private GameObject achievementZoomPanel;
        [SerializeField] private Button achievementZoomCloseButton;
        [SerializeField] private Image achievementZoomImage;
        [SerializeField] private TMP_Text achievementDescText;
        [SerializeField] private TMP_Text achievementStatsText;
        [SerializeField] private TMP_Text achievementLoreText;
        [SerializeField] private GameObject mapBlueprintSheetRoot;
        [SerializeField] private ArenaMapBlueprintView mapBlueprintView;
        [SerializeField] private TMP_Text mapLoreText;
        [SerializeField] private TMP_Text mapStatsText;
        [SerializeField, Min(0.1f)] private float achievementRevealSeconds = 1.15f;
        [SerializeField] private BootCornerFoldView returnCornerFold;
        [SerializeField] private Button fallbackBackButton;

        private readonly List<CodexEntryCardView> spawnedCards = new List<CodexEntryCardView>();
        private readonly List<CodexEntryCardView> pooledCards = new List<CodexEntryCardView>();
        private readonly List<EntryRecord> currentEntries = new List<EntryRecord>();
        private IBootUiAudioService audioService;
        private IBootTransitionHost transitionHost;
        private ArenaMapCatalog fallbackMapCatalog;
        private Action<bool> onOpenChanged;
        private Func<bool> usingGamepadProvider;
        private CodexCatalog catalog;
        private BootMenuThemeConfig theme;
        private CodexCategory activeCategory = CodexCategory.Achievements;
        private bool listenersBound;
        private ProgressionModel observedProgression;
        private string selectedEntryId;
        private Coroutine revealRoutine;
        private string revealingId;
        private GameObject focusBeforeZoom;
        private ArenaMapDefinition lastRenderedCodexMap;

        public GameObject Panel => panel;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsAchievementZoomOpen => achievementZoomPanel != null && achievementZoomPanel.activeSelf;
        public GameObject AchievementZoomPanel => achievementZoomPanel;

        public void Initialize(
            IBootUiAudioService audio,
            IBootTransitionHost host,
            CodexCatalog codexCatalog,
            BootMenuThemeConfig themeConfig,
            ArenaMapCatalog mapCatalog = null,
            Action<bool> openChangedCallback = null,
            Func<bool> gamepadStateProvider = null)
        {
            audioService = audio;
            transitionHost = host;
            catalog = codexCatalog;
            theme = themeConfig;
            fallbackMapCatalog = mapCatalog;
            onOpenChanged = openChangedCallback;
            usingGamepadProvider = gamepadStateProvider;
            BindListeners();
            ApplyCobaltTheme();
            if (panel != null) panel.SetActive(false);
        }

        public void Initialize(BootMenu owner, BootMenuNavigator nav, CodexCatalog codexCatalog, BootMenuThemeConfig themeConfig)
        {
            Initialize(
                owner,
                nav,
                codexCatalog,
                themeConfig,
                owner != null ? owner.MapCatalog : null,
                owner != null ? (Action<bool>)owner.SetCodexOpen : null,
                owner != null ? (Func<bool>)(() => owner.UsingGamepad) : null);
        }

        private void OnEnable()
        {
            observedProgression = GameArchitecture.Interface.GetModel<ProgressionModel>();
            if (observedProgression != null) observedProgression.Changed += HandleProgressChanged;
        }

        private void OnDisable()
        {
            CloseAchievementZoom(false);
            CancelReveal();
            if (observedProgression != null) observedProgression.Changed -= HandleProgressChanged;
            observedProgression = null;
        }

        private void HandleProgressChanged()
        {
            if (IsOpen) RebuildCards();
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void LateUpdate()
        {
            if (!IsOpen) return;
            bool usingGamepad = usingGamepadProvider != null && usingGamepadProvider();
            GameObject activeRoot = achievementZoomPanel != null && achievementZoomPanel.activeSelf
                ? achievementZoomPanel
                : panel;
            GamepadNavigation.EnsureFocus(activeRoot, usingGamepad);
        }

        public void Open()
        {
            if (panel == null) return;
            BindListeners();
            ApplyCobaltTheme();
            panel.SetActive(true);
            onOpenChanged?.Invoke(true);
            SelectCategory(activeCategory);
            GamepadNavigation.EnsureFocus(panel, usingGamepadProvider != null && usingGamepadProvider());
        }

        public void Close()
        {
            if (achievementZoomPanel != null && achievementZoomPanel.activeSelf)
            {
                CloseAchievementZoom();
                return;
            }
            if (transitionHost != null)
            {
                transitionHost.RequestCloseCodex(CloseImmediate);
            }
            else
            {
                CloseImmediate();
            }
        }

        public void CloseImmediate()
        {
            CloseAchievementZoom(false);
            CancelReveal();
            if (panel != null) panel.SetActive(false);
            onOpenChanged?.Invoke(false);
        }

        public void SelectCategory(CodexCategory category)
        {
            if (activeCategory != category) { CloseAchievementZoom(); CancelReveal(); selectedEntryId = null; }
            activeCategory = category;
            ApplyDetailLayout();
            RefreshTabs();
            RebuildCards();
        }

        private void ApplyCobaltTheme()
        {
            Color cobalt = theme != null ? theme.factionBlue : new Color(0.110f, 0.369f, 0.890f, 1f);
            Color lightInk = theme != null ? theme.inkOnDarkAccent : new Color(0.980f, 0.973f, 0.949f, 1f);
            if (halftoneBackground != null)
            {
                if (theme != null && theme.halftoneCodexMaterial != null) halftoneBackground.material = theme.halftoneCodexMaterial;
                halftoneBackground.color = cobalt;
            }
            if (headerTitleText != null) headerTitleText.color = lightInk;
            if (summaryText != null) summaryText.color = lightInk;
        }

        private void RefreshTabs()
        {
            Color cobalt = theme != null ? theme.factionBlue : new Color(0.110f, 0.369f, 0.890f, 1f);
            Color paper = theme != null ? theme.paperBackground : new Color(0.937f, 0.925f, 0.886f, 1f);
            Color inkLight = theme != null ? theme.inkOnDarkAccent : Color.white;

            for (int i = 0; i < 4; i++)
            {
                bool active = (int)activeCategory == i;
                if (tabBackgrounds != null && i < tabBackgrounds.Length && tabBackgrounds[i] != null)
                {
                    tabBackgrounds[i].color = active ? paper : new Color(1f, 0.992f, 0.973f, 0.14f);
                }
                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].color = active ? cobalt : inkLight;
                }
            }
        }

        private void RebuildCards()
        {
            string focusedEntryId = null;
            var eventSystem = EventSystem.current;
            var focused = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (focused != null)
            {
                for (int i = 0; i < spawnedCards.Count && i < currentEntries.Count; i++)
                {
                    var card = spawnedCards[i];
                    if (card != null && focused.transform.IsChildOf(card.transform))
                    {
                        focusedEntryId = currentEntries[i].Id;
                        break;
                    }
                }
            }
            currentEntries.Clear();
            if (contentRoot == null || cardPrefab == null) { ClearCards(); ClearDetail(); return; }

            var model = GameArchitecture.Interface.GetModel<ProgressionModel>();
            Color cobalt = theme != null ? theme.factionBlue : new Color(0.110f, 0.369f, 0.890f, 1f);

            switch (activeCategory)
            {
                case CodexCategory.Achievements:
                    BuildAchievementEntries(model, cobalt);
                    break;
                case CodexCategory.Cosmetics:
                    BuildCosmeticEntries(cobalt);
                    break;
                case CodexCategory.Hazards:
                    BuildHazardEntries();
                    break;
                case CodexCategory.Maps:
                    BuildMapEntries(cobalt);
                    break;
            }

            while (spawnedCards.Count > currentEntries.Count)
            {
                int last = spawnedCards.Count - 1;
                var extra = spawnedCards[last];
                spawnedCards.RemoveAt(last);
                if (extra != null)
                {
                    extra.gameObject.SetActive(false);
                    pooledCards.Add(extra);
                }
            }

            int selectedIndex = -1;
            GameObject restoredFocus = null;
            for (int i = 0; i < currentEntries.Count; i++)
            {
                var entry = currentEntries[i];
                var card = AcquireCardAt(i);
                card.Bind(entry.Id, entry.Title, entry.Subtitle, entry.Description, entry.Badge, entry.Accent, entry.PendingReveal && catalog != null ? catalog.LockedImage : entry.Icon, entry.Unlocked, HandleCardSelected, entry.PendingReveal);
                if (entry.Id == selectedEntryId) selectedIndex = i;
                if (!string.IsNullOrEmpty(focusedEntryId) && entry.Id == focusedEntryId) restoredFocus = card.gameObject;
            }

            if (currentEntries.Count > 0)
            {
                if (selectedIndex < 0) selectedIndex = 0;
                selectedEntryId = currentEntries[selectedIndex].Id;
                ShowDetail(currentEntries[selectedIndex]);
            }
            else
            {
                selectedEntryId = null;
                ClearDetail();
            }
            if (panel != null && panel.activeInHierarchy && usingGamepadProvider != null && usingGamepadProvider())
            {
                GamepadNavigation.Configure(panel);
            }
            if (restoredFocus != null && eventSystem != null) eventSystem.SetSelectedGameObject(restoredFocus);
        }

        private void BuildAchievementEntries(ProgressionModel model, Color accent)
        {
            var rules = catalog != null && catalog.AchievementCatalog != null && catalog.AchievementCatalog.Count > 0
                ? catalog.AchievementCatalog.Achievements
                : AchievementCatalog.CreateDefaultSpecs();

            int unlockedCount = 0;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule == null) continue;
                bool unlocked = model != null && model.IsAchievementUnlocked(rule.id);
                if (unlocked) unlockedCount++;
                int current = model != null ? model.GetMetricValue(rule.metric) : 0;
                int target = rule.target < 1 ? 1 : rule.target;
                var visibility = rule.hidden ? AchievementVisibility.Hidden : rule.visibility;
                bool showName = unlocked || visibility != AchievementVisibility.Hidden;
                bool showCondition = unlocked || visibility == AchievementVisibility.Visible;
                bool pending = model != null && model.Data.IsAchievementRevealPending(rule.id);
                string badge = pending ? "待查看" : !showName ? string.Empty : unlocked ? "已解锁" : showCondition ? $"{Mathf.Min(current, target)}/{target}" : "未解锁";
                string date = model != null ? model.Data.GetUnlockTime(rule.id) : string.Empty;
                string completed = DateTime.TryParse(date, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed)
                    ? parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "时间未知";

                currentEntries.Add(new EntryRecord
                {
                    Id = rule.id,
                    Tag = "ACHIEVEMENT · 成就记录",
                    Title = showName ? rule.title : string.Empty,
                    Subtitle = !showName ? string.Empty : unlocked ? "已完成" : showCondition ? $"进度 {Mathf.Min(current, target)} / {target}" : "未解锁",
                    Description = showCondition ? rule.description : string.Empty,
                    Stats = !showName ? string.Empty : unlocked ? $"完成时间：{completed}" : showCondition ? $"当前累计：{current} / 目标：{target}" : "未解锁",
                    Lore = unlocked ? rule.lore : string.Empty,
                    Icon = unlocked ? (rule.image != null ? rule.image : catalog != null ? catalog.MissingArtImage : null) : catalog != null ? catalog.LockedImage : null,
                    Badge = badge,
                    Accent = accent,
                    Unlocked = unlocked,
                    PendingReveal = pending
                });
            }

            if (summaryText != null) summaryText.text = $"成就进度：{unlockedCount} / {rules.Count}";
        }

        private void BuildCosmeticEntries(Color accent)
        {
            var appearances = catalog != null ? catalog.AppearanceCatalog : null;
            int count = appearances != null ? appearances.Count : 0;
            for (int i = 0; i < count; i++)
            {
                var profile = appearances.GetProfile(i);
                if (profile == null) continue;
                string subtitle = profile.IsEmptyOutfit ? "基础造型" : "配饰槽位：" + profile.AccessorySlotName;
                currentEntries.Add(new EntryRecord
                {
                    Id = "cosmetic_" + profile.AppearanceId,
                    Tag = "COSMETIC · 装扮图鉴",
                    Title = profile.DisplayName,
                    Subtitle = subtitle,
                    Description = "可在主界面左上朱红折角进入更衣室自由试穿，联机房间内会实时同步给其他玩家。",
                    Stats = $"外观编号：{profile.AppearanceId}\n挂点：{subtitle}",
                    Badge = "已收录",
                    Accent = accent,
                    Icon = profile.PreviewIcon != null ? profile.PreviewIcon : catalog != null ? catalog.MissingArtImage : null,
                    Lore = profile.CodexLore,
                    Unlocked = true
                });
            }
            if (summaryText != null) summaryText.text = $"装扮图鉴：共 {count} 套外观";
        }

        private void BuildHazardEntries()
        {
            var hazards = catalog != null && catalog.Hazards.Count > 0
                ? catalog.Hazards
                : CodexCatalog.CreateDefaultHazards();

            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                if (h == null) continue;
                currentEntries.Add(new EntryRecord
                {
                    Id = h.id,
                    Tag = "HAZARD · 场景机关与地形",
                    Title = h.title,
                    Subtitle = h.subtitle,
                    Description = h.description,
                    Stats = $"特性：{h.subtitle}",
                    Badge = "实机机制",
                    Accent = h.accentColor,
                    Icon = h.icon != null ? h.icon : catalog != null ? catalog.MissingArtImage : null,
                    Lore = h.lore,
                    Unlocked = true
                });
            }
            if (summaryText != null) summaryText.text = $"场景陷阱图鉴：共 {hazards.Count} 类";
        }

        private void BuildMapEntries(Color accent)
        {
            var mapCatalog = catalog != null && catalog.MapCatalog != null ? catalog.MapCatalog : fallbackMapCatalog;
            var maps = mapCatalog != null ? mapCatalog.Maps : null;
            int count = maps != null ? maps.Length : 0;
            for (int i = 0; i < count; i++)
            {
                var map = maps[i];
                if (map == null) continue;
                bool lanOk = ArenaMapFingerprint.IsFixedProtocolCompatible(map);
                string subtitle = lanOk ? "单人 / 局域网联机" : "仅单人模式";
                currentEntries.Add(new EntryRecord
                {
                    Id = "map_" + map.MapId,
                    Tag = "ARENA MAP · 赛场地图",
                    Title = map.DisplayName,
                    Subtitle = subtitle,
                    Description = $"尺寸 {map.Width}×{map.Height} 的竞技场地，{(lanOk ? "完整支持单人 AI 与局域网联机对战。" : "为单人模式专属场地，联机大厅选图时自动跳过。")}",
                    Stats = $"地图标识：{map.MapId}\n网格尺寸：{map.Width} × {map.Height}\n联机支持：{(lanOk ? "支持" : "不支持")}",
                    Badge = lanOk ? "单人+联机" : "单人专属",
                    Icon = null,
                    MapDefinition = map,
                    Lore = map.CodexLore,
                    Accent = accent,
                    Unlocked = true
                });
            }
            if (summaryText != null) summaryText.text = $"地图图鉴：共 {count} 张";
        }

        private void OpenAchievementZoom()
        {
            if (!IsOpen || activeCategory != CodexCategory.Achievements || revealRoutine != null || revealingId != null || achievementZoomPanel == null || achievementZoomImage == null) return;
            EntryRecord selected = currentEntries.Find(entry => entry.Id == selectedEntryId);
            if (selected == null || !selected.Unlocked || selected.PendingReveal || selected.Icon == null) return;
            focusBeforeZoom = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            achievementZoomImage.sprite = selected.Icon;
            achievementZoomPanel.SetActive(true);
            GamepadNavigation.Configure(achievementZoomPanel);
            if (EventSystem.current != null && achievementZoomCloseButton != null) EventSystem.current.SetSelectedGameObject(achievementZoomCloseButton.gameObject);
        }

        private void CloseAchievementZoom() => CloseAchievementZoom(true);

        private void CloseAchievementZoom(bool restoreFocus)
        {
            if (achievementZoomPanel == null || !achievementZoomPanel.activeSelf) return;
            achievementZoomPanel.SetActive(false);
            if (restoreFocus && EventSystem.current != null)
            {
                var target = focusBeforeZoom != null && focusBeforeZoom.activeInHierarchy ? focusBeforeZoom : achievementImageButton != null ? achievementImageButton.gameObject : null;
                EventSystem.current.SetSelectedGameObject(target);
            }
            focusBeforeZoom = null;
        }

        private void ApplyDetailLayout()
        {
            bool achievement = activeCategory == CodexCategory.Achievements && achievementLargeImage != null;
            bool mapPreview = activeCategory == CodexCategory.Maps && mapBlueprintView != null;
            bool standard = !achievement && !mapPreview;

            if (detailDescText != null) detailDescText.gameObject.SetActive(standard);
            if (detailStatsText != null) detailStatsText.gameObject.SetActive(standard);
            if (detailLoreText != null) detailLoreText.gameObject.SetActive(standard);
            if (achievementDescText != null) achievementDescText.gameObject.SetActive(achievement);
            if (achievementStatsText != null) achievementStatsText.gameObject.SetActive(achievement);
            if (achievementLoreText != null) achievementLoreText.gameObject.SetActive(achievement);
            if (achievementLargeImage != null) achievementLargeImage.gameObject.SetActive(achievement);
            if (mapBlueprintSheetRoot != null) mapBlueprintSheetRoot.SetActive(mapPreview);
            if (mapLoreText != null) mapLoreText.gameObject.SetActive(mapPreview);
            if (mapStatsText != null) mapStatsText.gameObject.SetActive(mapPreview);
            if (!mapPreview) lastRenderedCodexMap = null;
        }

        private void CancelReveal()
        {
            if (revealRoutine != null) StopCoroutine(revealRoutine);
            revealRoutine = null; revealingId = null;
        }

        private IEnumerator RevealAchievement(EntryRecord entry)
        {
            revealingId = entry.Id;
            if (detailLoreText != null) detailLoreText.text = string.Empty;
            if (achievementLoreText != null) achievementLoreText.text = string.Empty;
            if (achievementLargeImage != null)
            {
                achievementLargeImage.sprite = entry.Icon;
                achievementLargeImage.enabled = entry.Icon != null;
                achievementLargeImage.fillAmount = 0;
                achievementLargeImage.color = new Color(1, 1, 1, 0.35f);
            }
            float elapsed = 0;
            while (elapsed < achievementRevealSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, achievementRevealSeconds));
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                if (achievementLargeImage != null) { achievementLargeImage.fillAmount = eased; achievementLargeImage.color = new Color(1, 1, 1, Mathf.Lerp(0.35f, 1f, eased)); }
                yield return null;
            }
            revealRoutine = null; revealingId = null;
            entry.PendingReveal = false;
            GameArchitecture.Interface.GetSystem<ProgressionSystem>()?.MarkAchievementRevealed(entry.Id);
            ShowDetail(entry);
        }

        private void ShowDetail(EntryRecord entry)
        {
            if (entry == null) return;
            if (detailTagText != null) detailTagText.text = entry.Tag;
            if (detailTitleText != null) detailTitleText.text = entry.Title;
            if (detailDescText != null) detailDescText.text = entry.Description;
            if (detailStatsText != null) detailStatsText.text = entry.Stats;
            if (achievementDescText != null) achievementDescText.text = entry.Description;
            if (achievementStatsText != null) achievementStatsText.text = entry.Stats;
            if (mapStatsText != null) mapStatsText.text = entry.Stats;
            bool achievement = activeCategory == CodexCategory.Achievements && achievementLargeImage != null;
            bool mapPreview = activeCategory == CodexCategory.Maps && mapBlueprintView != null;
            bool revealing = achievement && revealingId == entry.Id;
            if (detailLoreText != null) detailLoreText.text = entry.PendingReveal || revealing ? string.Empty : entry.Lore ?? string.Empty;
            if (achievementLoreText != null) achievementLoreText.text = entry.PendingReveal || revealing ? string.Empty : entry.Lore ?? string.Empty;
            if (mapLoreText != null) mapLoreText.text = entry.Lore ?? string.Empty;
            if (achievementImageButton != null) achievementImageButton.interactable = achievement && entry.Unlocked && !entry.PendingReveal && !revealing && entry.Icon != null;
            if (detailImage != null) { detailImage.sprite = entry.Icon; detailImage.enabled = !achievement && !mapPreview && entry.Icon != null; }
            if (mapPreview)
            {
                bool hasMap = entry.MapDefinition != null;
                if (mapBlueprintSheetRoot != null && mapBlueprintSheetRoot.activeSelf != hasMap)
                {
                    mapBlueprintSheetRoot.SetActive(hasMap);
                }
                if (hasMap)
                {
                    if (!ReferenceEquals(lastRenderedCodexMap, entry.MapDefinition))
                    {
                        mapBlueprintView.Render(entry.MapDefinition);
                        lastRenderedCodexMap = entry.MapDefinition;
                    }
                }
                else
                {
                    lastRenderedCodexMap = null;
                }
            }
            if (achievement && !revealing)
            {
                achievementLargeImage.sprite = entry.PendingReveal ? (catalog != null ? catalog.LockedImage : null) : entry.Icon;
                achievementLargeImage.enabled = achievementLargeImage.sprite != null;
                achievementLargeImage.fillAmount = 1f;
                achievementLargeImage.color = Color.white;
            }
        }

        private void ClearDetail()
        {
            if (detailTagText != null) detailTagText.text = string.Empty;
            if (detailTitleText != null) detailTitleText.text = string.Empty;
            if (detailDescText != null) detailDescText.text = string.Empty;
            if (detailStatsText != null) detailStatsText.text = string.Empty;
            if (achievementDescText != null) achievementDescText.text = string.Empty;
            if (achievementStatsText != null) achievementStatsText.text = string.Empty;
            if (detailLoreText != null) detailLoreText.text = string.Empty;
            if (achievementLoreText != null) achievementLoreText.text = string.Empty;
            if (mapLoreText != null) mapLoreText.text = string.Empty;
            if (mapStatsText != null) mapStatsText.text = string.Empty;
            if (mapBlueprintSheetRoot != null) mapBlueprintSheetRoot.SetActive(false);
            lastRenderedCodexMap = null;
            if (achievementImageButton != null) achievementImageButton.interactable = false;
            if (achievementLargeImage != null) achievementLargeImage.enabled = false;
            if (detailImage != null) { detailImage.sprite = null; detailImage.enabled = false; }
        }

        private CodexEntryCardView AcquireCardAt(int index)
        {
            if (index < spawnedCards.Count && spawnedCards[index] != null)
            {
                var existing = spawnedCards[index];
                if (!existing.gameObject.activeSelf) existing.gameObject.SetActive(true);
                return existing;
            }

            CodexEntryCardView instance = null;
            while (pooledCards.Count > 0 && instance == null)
            {
                int last = pooledCards.Count - 1;
                instance = pooledCards[last];
                pooledCards.RemoveAt(last);
            }

            if (instance == null)
            {
                instance = Instantiate(cardPrefab, contentRoot);
            }

            instance.transform.SetAsLastSibling();
            instance.gameObject.SetActive(true);
            if (index < spawnedCards.Count)
            {
                spawnedCards[index] = instance;
            }
            else
            {
                spawnedCards.Add(instance);
            }
            return instance;
        }

        private void ClearCards()
        {
            for (int i = 0; i < spawnedCards.Count; i++)
            {
                if (spawnedCards[i] != null)
                {
                    spawnedCards[i].gameObject.SetActive(false);
                    pooledCards.Add(spawnedCards[i]);
                }
            }
            spawnedCards.Clear();
        }

        private void HandleCardSelected(string entryId)
        {
            if (IsOpen) audioService?.PlayUiSound(BootAudioKeys.TabSwitch);
            int previousIndex = -1;
            if (!string.IsNullOrEmpty(selectedEntryId))
            {
                for (int i = 0; i < currentEntries.Count; i++)
                {
                    if (currentEntries[i].Id == selectedEntryId)
                    {
                        previousIndex = i;
                        break;
                    }
                }
            }

            for (int i = 0; i < currentEntries.Count; i++)
            {
                if (currentEntries[i].Id == entryId)
                {
                    if (revealingId != entryId) CancelReveal();
                    bool switched = previousIndex >= 0 && previousIndex != i;
                    selectedEntryId = entryId;
                    ShowDetail(currentEntries[i]);
                    if (switched && activeCategory == CodexCategory.Maps && mapBlueprintView != null && currentEntries[i].MapDefinition != null)
                    {
                        mapBlueprintView.PlaySwapFlick(i > previousIndex ? 1 : -1);
                    }
                    if (currentEntries[i].PendingReveal && revealRoutine == null) revealRoutine = StartCoroutine(RevealAchievement(currentEntries[i]));
                    break;
                }
            }

            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression != null)
            {
                ProjectProgression.RecordCodexEntryViewed(progression, entryId);
            }
        }

        private void HandleTabButtonClicked(CodexCategory category)
        {
            if (category != activeCategory && IsOpen)
            {
                audioService?.PlayUiSound(BootAudioKeys.TabSwitch);
            }
            SelectCategory(category);
        }

        private void HandleReturnFoldHover(bool hovering)
        {
            if (hovering && IsOpen) audioService?.PlayUiSound(BootAudioKeys.FoldHop);
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;

            if (returnCornerFold != null)
            {
                returnCornerFold.Clicked += Close;
                returnCornerFold.HoverChanged += HandleReturnFoldHover;
            }
            if (achievementImageButton != null) achievementImageButton.onClick.AddListener(OpenAchievementZoom);
            if (achievementZoomCloseButton != null) achievementZoomCloseButton.onClick.AddListener(CloseAchievementZoom);
            if (fallbackBackButton != null) fallbackBackButton.onClick.AddListener(Close);

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length && i < 4; i++)
                {
                    if (tabButtons[i] == null) continue;
                    CodexCategory cat = (CodexCategory)i;
                    tabButtons[i].onClick.AddListener(() => HandleTabButtonClicked(cat));
                }
            }
        }

        private void UnbindListeners()
        {
            if (!listenersBound) return;
            listenersBound = false;

            if (returnCornerFold != null)
            {
                returnCornerFold.Clicked -= Close;
                returnCornerFold.HoverChanged -= HandleReturnFoldHover;
            }
            if (achievementImageButton != null) achievementImageButton.onClick.RemoveListener(OpenAchievementZoom);
            if (achievementZoomCloseButton != null) achievementZoomCloseButton.onClick.RemoveListener(CloseAchievementZoom);
            if (fallbackBackButton != null) fallbackBackButton.onClick.RemoveListener(Close);
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabButtons[i] != null) tabButtons[i].onClick.RemoveAllListeners();
                }
            }
        }
    }
}
