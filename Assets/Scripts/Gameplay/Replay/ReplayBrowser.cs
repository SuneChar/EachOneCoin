using System;
using System.Collections.Generic;
using System.IO;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using QFramework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Replay
{
    // Displays recordings using the preconfigured menu panel.
    public sealed class ReplayBrowser : MonoBehaviour
    {
        private const int PageSize = 6;
        private static readonly Color InkPrimaryColor = new Color(0.122f, 0.133f, 0.157f, 1f);
        private static readonly Color InkSoftColor = new Color(0.122f, 0.133f, 0.157f, 0.72f);
        private static readonly Color InkMutedColor = new Color(0.122f, 0.133f, 0.157f, 0.46f);
        private static readonly Color SoloAccentColor = new Color(0.878f, 0.196f, 0.275f, 1f);
        private static readonly Color LanAccentColor = new Color(0.110f, 0.369f, 0.890f, 1f);
        private static readonly Color InvalidAccentColor = new Color(0.620f, 0.604f, 0.569f, 1f);
        private static readonly Color FavoriteActiveColor = new Color(0.898f, 0.604f, 0.071f, 1f);
        private static readonly Color AmberDeepColor = new Color(0.714f, 0.455f, 0.024f, 1f);
        private static readonly Color ErrorMessageColor = new Color(0.710f, 0.125f, 0.200f, 1f);

        private IBootReplayHost host;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button entryButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button[] rows = new Button[PageSize];
        [SerializeField] private Button previous, next, back;
        [SerializeField] private ReplayPaperViewRefs paperRefs;
        private readonly TMP_Text[] rowLabels = new TMP_Text[PageSize];
        private readonly TMP_Text[] rowModeLabels = new TMP_Text[PageSize];
        private readonly TMP_Text[] rowScoreLabels = new TMP_Text[PageSize];
        private readonly TMP_Text[] rowDateLabels = new TMP_Text[PageSize];
        private readonly Button[] rowPlayButtons = new Button[PageSize];
        private readonly Button[] favoriteButtons = new Button[PageSize];
        private readonly TMP_Text[] favoriteLabels = new TMP_Text[PageSize];
        private readonly Button[] deleteButtons = new Button[PageSize];
        private readonly Image[] rowAccentBars = new Image[PageSize];
        private GameObject deleteConfirmation;
        private TMP_Text confirmationText, messageText;
        private Button confirmDelete, cancelDelete;
        private sealed class RowSummary
        {
            public long length;
            public DateTime modifiedUtc;
            public bool valid;
            public bool isNetworkMatch;
            public string label;
            public string mapName;
            public string modeText;
            public string scoreText;
            public string dateText;
        }
        private sealed class LoadedReplay
        {
            public ReplayData data;
            public string error;
            public bool valid;
        }
        private readonly Dictionary<string, RowSummary> summaries = new Dictionary<string, RowSummary>(StringComparer.OrdinalIgnoreCase);
        private string[] paths = Array.Empty<string>();
        private HashSet<string> favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ReplayLibrary library;
        private string deletePath;
        private int page;
        public GameObject Panel => panel;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsDeleteConfirmOpen => deleteConfirmation != null && deleteConfirmation.activeSelf;
        public GameObject DeleteConfirmationPanel => deleteConfirmation;

        public void Initialize(IBootReplayHost owner)
        {
            host = owner;
            library = new ReplayLibrary(ReplayStorage.DirectoryPath);
            if (paperRefs == null && panel != null)
            {
                paperRefs = panel.GetComponent<ReplayPaperViewRefs>();
            }

            if (paperRefs != null)
            {
                deleteConfirmation = paperRefs.DeleteConfirmationRoot;
                confirmationText = paperRefs.DeleteConfirmationMessage;
                messageText = paperRefs.MessageText;
                confirmDelete = paperRefs.ConfirmDeleteButton;
                cancelDelete = paperRefs.CancelDeleteButton;
            }
            else if (panel != null)
            {
                Transform deleteTransform = panel.transform.Find("DeleteConfirmation");
                deleteConfirmation = deleteTransform != null ? deleteTransform.gameObject : null;
                confirmationText = deleteConfirmation != null ? deleteConfirmation.transform.Find("Message")?.GetComponent<TMP_Text>() : null;
                messageText = panel.transform.Find("Message")?.GetComponent<TMP_Text>();
                confirmDelete = deleteConfirmation != null ? deleteConfirmation.transform.Find("Confirm")?.GetComponent<Button>() : null;
                cancelDelete = deleteConfirmation != null ? deleteConfirmation.transform.Find("Cancel")?.GetComponent<Button>() : null;
            }

            if (entryButton != null) entryButton.onClick.AddListener(OpenFromMenuButton);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                if (paperRefs != null)
                {
                    rowLabels[i] = paperRefs.RowLabels != null && i < paperRefs.RowLabels.Length ? paperRefs.RowLabels[i] : null;
                    rowModeLabels[i] = paperRefs.RowModeLabels != null && i < paperRefs.RowModeLabels.Length ? paperRefs.RowModeLabels[i] : null;
                    rowScoreLabels[i] = paperRefs.RowScoreLabels != null && i < paperRefs.RowScoreLabels.Length ? paperRefs.RowScoreLabels[i] : null;
                    rowDateLabels[i] = paperRefs.RowDateLabels != null && i < paperRefs.RowDateLabels.Length ? paperRefs.RowDateLabels[i] : null;
                    rowPlayButtons[i] = paperRefs.RowPlayButtons != null && i < paperRefs.RowPlayButtons.Length ? paperRefs.RowPlayButtons[i] : null;
                    favoriteButtons[i] = paperRefs.RowFavoriteButtons != null && i < paperRefs.RowFavoriteButtons.Length ? paperRefs.RowFavoriteButtons[i] : null;
                    favoriteLabels[i] = paperRefs.RowFavoriteLabels != null && i < paperRefs.RowFavoriteLabels.Length ? paperRefs.RowFavoriteLabels[i] : null;
                    deleteButtons[i] = paperRefs.RowDeleteButtons != null && i < paperRefs.RowDeleteButtons.Length ? paperRefs.RowDeleteButtons[i] : null;
                    rowAccentBars[i] = paperRefs.RowAccentBars != null && i < paperRefs.RowAccentBars.Length ? paperRefs.RowAccentBars[i] : null;
                }
                else if (rows[i] != null)
                {
                    Transform labelTf = rows[i].transform.Find("Label");
                    Transform favTf = rows[i].transform.Find("Favorite");
                    Transform delTf = rows[i].transform.Find("Delete");
                    rowLabels[i] = labelTf != null ? labelTf.GetComponent<TMP_Text>() : null;
                    favoriteButtons[i] = favTf != null ? favTf.GetComponent<Button>() : null;
                    favoriteLabels[i] = favoriteButtons[i] != null ? favoriteButtons[i].GetComponentInChildren<TMP_Text>() : null;
                    deleteButtons[i] = delTf != null ? delTf.GetComponent<Button>() : null;
                    rowAccentBars[i] = null;
                }

                if (rows[i] != null) rows[i].onClick.AddListener(() => Select(index));
                if (rowPlayButtons[i] != null) rowPlayButtons[i].onClick.AddListener(() => Select(index));
                if (favoriteButtons[i] != null) favoriteButtons[i].onClick.AddListener(() => ToggleFavorite(index));
                if (deleteButtons[i] != null) deleteButtons[i].onClick.AddListener(() => RequestDelete(index));
            }
            if (previous != null) previous.onClick.AddListener(PreviousPage);
            if (next != null) next.onClick.AddListener(NextPage);
            if (back != null) back.onClick.AddListener(Close);
            if (confirmDelete != null) confirmDelete.onClick.AddListener(ConfirmDelete);
            if (cancelDelete != null) cancelDelete.onClick.AddListener(CancelDelete);
            if (deleteConfirmation != null) deleteConfirmation.SetActive(false);
            if (panel != null) panel.SetActive(false);
            if (ReplaySelection.ReturnToList) { ReplaySelection.ReturnToList = false; Open(); }
        }

        private void PreviousPage() { page--; Refresh(); }
        private void NextPage() { page++; Refresh(); }

        private void OpenFromMenuButton()
        {
            if (Mirror.NetworkClient.active || Mirror.NetworkServer.active) return;
            if (host != null)
            {
                host.RequestOpenReplay(Open);
                return;
            }
            Open();
        }

        public void Open()
        {
            if (Mirror.NetworkClient.active || Mirror.NetworkServer.active) return;
            page = 0;
            if (panel != null) panel.SetActive(true);
            if (host != null) host.SetReplayOpen(true);
            Reload(ReplayStorage.LastSaveWarning);
        }

        public void Close()
        {
            if (IsDeleteConfirmOpen)
            {
                CancelDelete();
                return;
            }
            if (host != null && Application.isPlaying)
            {
                host.RequestCloseReplay(CloseImmediate);
                return;
            }
            CloseImmediate();
        }

        public void CloseImmediate()
        {
            CancelDelete();
            if (panel != null) panel.SetActive(false);
            if (host != null) host.SetReplayOpen(false);
        }

        private void Reload(string message = null)
        {
            bool hasError = false;
            if (!library.TryList(out paths, out favorites, out string error))
            {
                paths = Array.Empty<string>();
                favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                message = error;
                hasError = true;
            }
            SetStatusMessage(message ?? "", hasError);
            Refresh();
        }

        private void Refresh()
        {
            int pages = Math.Max(1, (paths.Length + PageSize - 1) / PageSize);
            page = Mathf.Clamp(page, 0, pages - 1);

            bool hasPaperMeta = paperRefs != null && paperRefs.MetaSummaryText != null;
            if (hasPaperMeta)
            {
                paperRefs.MetaSummaryText.text = $"共 {paths.Length} / 50 场 · 已收藏 {favorites.Count} / 10";
                if (paperRefs.PageIndicatorText != null)
                {
                    paperRefs.PageIndicatorText.text = $"{page + 1} / {pages}";
                }
                if (paperRefs.EmptyStateText != null)
                {
                    paperRefs.EmptyStateText.gameObject.SetActive(paths.Length == 0);
                }
            }
            else if (title != null)
            {
                title.text = $"录像 {paths.Length}/50 · 收藏 {favorites.Count}/10   {page + 1}/{pages}";
            }

            if (previous != null) previous.interactable = page > 0;
            if (next != null) next.interactable = page + 1 < pages;
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                int index = page * PageSize + i;
                bool exists = index < paths.Length;
                rows[i].gameObject.SetActive(exists);
                if (!exists) continue;
                var summary = GetSummary(paths[index]);
                rows[i].interactable = summary.valid;
                if (rowPlayButtons[i] != null) rowPlayButtons[i].interactable = summary.valid;

                Color accent = !summary.valid
                    ? InvalidAccentColor
                    : (summary.isNetworkMatch ? LanAccentColor : SoloAccentColor);

                bool hasMultiColumn = rowModeLabels[i] != null;
                if (rowLabels[i] != null)
                {
                    rowLabels[i].text = hasMultiColumn ? summary.mapName : summary.label;
                    rowLabels[i].color = summary.valid ? InkPrimaryColor : InkMutedColor;
                }
                if (hasMultiColumn)
                {
                    rowModeLabels[i].text = summary.modeText;
                    rowModeLabels[i].color = accent;
                    if (rowScoreLabels[i] != null)
                    {
                        rowScoreLabels[i].text = summary.scoreText;
                        rowScoreLabels[i].color = summary.valid ? InkSoftColor : InkMutedColor;
                    }
                    if (rowDateLabels[i] != null)
                    {
                        rowDateLabels[i].text = summary.dateText;
                    }
                }
                if (rowAccentBars[i] != null)
                {
                    rowAccentBars[i].color = accent;
                }
                bool favorite = favorites.Contains(Path.GetFileName(paths[index]));
                if (favoriteLabels[i] != null)
                {
                    favoriteLabels[i].text = hasMultiColumn ? (favorite ? "★" : "☆") : (favorite ? "已收藏" : "收藏");
                    favoriteLabels[i].color = favorite ? FavoriteActiveColor : InkMutedColor;
                }
            }
            if (panel != null && !IsDeleteConfirmOpen && (InputDeviceTracker.Instance == null || InputDeviceTracker.Instance.UsingGamepad))
            {
                GamepadNavigation.Configure(panel);
            }
        }

        private RowSummary GetSummary(string path)
        {
            try
            {
                var file = new FileInfo(path);
                long length = file.Exists ? file.Length : -1;
                DateTime modified = file.Exists ? file.LastWriteTimeUtc : DateTime.MinValue;
                if (summaries.TryGetValue(path, out var cached) && cached.length == length && cached.modifiedUtc == modified) return cached;
                string fileName = Path.GetFileName(path);
                var result = new RowSummary
                {
                    valid = false,
                    isNetworkMatch = false,
                    length = length,
                    modifiedUtc = modified,
                    label = fileName + (file.Exists ? "  读取中…" : "  录像文件不存在"),
                    mapName = fileName,
                    modeText = file.Exists ? "读取中" : "缺失",
                    scoreText = file.Exists ? "读取中…" : "文件不存在",
                    dateText = ""
                };
                summaries[path] = result;
                if (file.Exists) LoadSummary(path, result, Application.version);
                return result;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                string fileName = Path.GetFileName(path);
                return new RowSummary
                {
                    valid = false,
                    isNetworkMatch = false,
                    label = fileName + "  无法读取：" + e.Message,
                    mapName = fileName,
                    modeText = "异常",
                    scoreText = e.Message,
                    dateText = ""
                };
            }
        }

        private async void LoadSummary(string path, RowSummary summary, string version)
        {
            try
            {
                var loaded = await System.Threading.Tasks.Task.Run(() =>
                {
                    var result = new LoadedReplay();
                    result.valid = ReplayStorage.TryLoadForVersion(path, version, out result.data, out result.error);
                    return result;
                });
                if (this == null || !summaries.TryGetValue(path, out var current) || !ReferenceEquals(current, summary)) return;
                var file = new FileInfo(path);
                if (!file.Exists || file.Length != summary.length || file.LastWriteTimeUtc != summary.modifiedUtc)
                {
                    summaries.Remove(path);
                    if (IsOpen) Refresh();
                    return;
                }
                bool valid = loaded.valid;
                string error = loaded.error;
                ArenaMapDefinition map = null;
                ArenaMapDefinition[] maps = host != null ? host.ReplayMaps : null;
                if (valid) valid = ReplayStorage.TryResolveMap(loaded.data, maps, out map, out error);
                string recordedFull = valid && DateTime.TryParse(loaded.data.recordedUtc, out var time) ? time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "";
                string recordedShort = valid && DateTime.TryParse(loaded.data.recordedUtc, out var shortTime) ? shortTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "";
                summary.valid = valid;
                summary.isNetworkMatch = valid && loaded.data.networkMatch;
                if (valid)
                {
                    string mapDisplay = map != null && !string.IsNullOrWhiteSpace(map.DisplayName) ? map.DisplayName : "默认竞技场";
                    summary.label = $"{recordedFull}   {(loaded.data.networkMatch ? "局域网" : "单机")}   {mapDisplay}";
                    summary.mapName = mapDisplay;
                    summary.modeText = loaded.data.networkMatch ? "联机" : "单人";
                    summary.scoreText = FormatReplayScore(loaded.data);
                    summary.dateText = recordedShort;
                }
                else
                {
                    string fileName = Path.GetFileName(path);
                    summary.label = fileName + "  " + error;
                    summary.mapName = fileName;
                    summary.modeText = "不兼容";
                    summary.scoreText = error ?? "无法播放";
                    summary.dateText = "";
                }
                if (IsOpen) Refresh();
            }
            catch (Exception e)
            {
                if (this == null || !summaries.TryGetValue(path, out var current) || !ReferenceEquals(current, summary)) return;
                string fileName = Path.GetFileName(path);
                summary.valid = false;
                summary.isNetworkMatch = false;
                summary.label = fileName + "  无法读取：" + e.Message;
                summary.mapName = fileName;
                summary.modeText = "异常";
                summary.scoreText = e.Message;
                summary.dateText = "";
                if (IsOpen) Refresh();
            }
        }

        private static string FormatReplayScore(ReplayData data)
        {
            if (data == null) return "";
            int topCoins = 0;
            if (data.frames != null && data.frames.Length > 0)
            {
                ReplayParticipant[] parts = data.frames[data.frames.Length - 1].participants;
                if (parts != null)
                {
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (parts[i].participating && parts[i].coins > topCoins)
                        {
                            topCoins = parts[i].coins;
                        }
                    }
                }
            }
            int secs = Mathf.Max(0, Mathf.RoundToInt(data.duration));
            string durText = $"{secs / 60:00}:{secs % 60:00}";
            return topCoins > 0 ? $"最高 {topCoins} 金币 · {durText}" : $"时长 {durText}";
        }

        private int RowIndex(int row) => page * PageSize + row;

        private void ToggleFavorite(int row)
        {
            int index = RowIndex(row);
            if (index < 0 || index >= paths.Length) return;
            bool value = !favorites.Contains(Path.GetFileName(paths[index]));
            if (!library.TrySetFavorite(paths[index], value, out string error)) { Reload(error); SetStatusMessage(error, true); return; }
            if (value) favorites.Add(Path.GetFileName(paths[index])); else favorites.Remove(Path.GetFileName(paths[index]));
            SetStatusMessage(value ? "已收藏" : "已取消收藏", false);
            Refresh();
        }

        private void RequestDelete(int row)
        {
            int index = RowIndex(row);
            if (index < 0 || index >= paths.Length) return;
            deletePath = paths[index];
            if (confirmationText != null)
            {
                confirmationText.text = (favorites.Contains(Path.GetFileName(deletePath)) ? "该录像已收藏。\n" : "") + "确定删除录像？\n" + Path.GetFileName(deletePath);
            }
            if (deleteConfirmation != null)
            {
                deleteConfirmation.SetActive(true);
                GamepadNavigation.Configure(deleteConfirmation);
            }
            if (UnityEngine.EventSystems.EventSystem.current != null && cancelDelete != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(cancelDelete.gameObject);
            }
        }

        private void CancelDelete()
        {
            deletePath = null;
            if (deleteConfirmation != null) deleteConfirmation.SetActive(false);
            if (panel != null && panel.activeInHierarchy) GamepadNavigation.Configure(panel);
        }

        private void ConfirmDelete()
        {
            string path = deletePath;
            CancelDelete();
            if (path == null) return;
            if (!library.TryDelete(path, out string error)) { Reload(error); SetStatusMessage(error, true); return; }
            summaries.Remove(path);
            favorites.Remove(Path.GetFileName(path));
            var remaining = new List<string>(paths);
            remaining.Remove(path);
            paths = remaining.ToArray();
            SetStatusMessage("录像已删除", false);
            Refresh();
        }

        private void SetStatusMessage(string message, bool isError)
        {
            if (messageText == null) return;
            messageText.text = message ?? "";
            messageText.color = isError ? ErrorMessageColor : AmberDeepColor;
        }

        private void Select(int row)
        {
            if (SceneTransitionOverlay.BlocksGameplay) return;
            int index = RowIndex(row);
            ArenaMapDefinition[] maps = host != null ? host.ReplayMaps : null;
            if (index < 0 || index >= paths.Length || !ReplayStorage.TryLoad(paths[index], out var data, out _) || !ReplayStorage.TryResolveMap(data, maps, out var map, out _)) return;
            ReplaySelection.Pending = data;
            ReplaySelection.PendingMap = map;
            if (!SceneTransitionOverlay.Load("ArenaScene"))
            {
                ReplaySelection.Pending = null;
                ReplaySelection.PendingMap = null;
                return;
            }
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            ProjectProgression.RecordReplayWatched(progression);
        }
    }
}
