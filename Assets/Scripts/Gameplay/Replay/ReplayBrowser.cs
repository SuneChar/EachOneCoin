using System;
using System.Collections.Generic;
using System.IO;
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
        private BootMenu menu;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button entryButton;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button[] rows = new Button[PageSize];
        [SerializeField] private Button previous, next, back;
        private Button[] favoriteButtons = new Button[PageSize];
        private Button[] deleteButtons = new Button[PageSize];
        private GameObject deleteConfirmation;
        private TMP_Text confirmationText, messageText;
        private Button confirmDelete, cancelDelete;
        private sealed class RowSummary
        {
            public long length;
            public DateTime modifiedUtc;
            public bool valid;
            public string label;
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

        public void Initialize(BootMenu owner)
        {
            menu = owner;
            library = new ReplayLibrary(ReplayStorage.DirectoryPath);
            deleteConfirmation = panel.transform.Find("DeleteConfirmation").gameObject;
            confirmationText = deleteConfirmation.transform.Find("Message").GetComponent<TMP_Text>();
            messageText = panel.transform.Find("Message").GetComponent<TMP_Text>();
            confirmDelete = deleteConfirmation.transform.Find("Confirm").GetComponent<Button>();
            cancelDelete = deleteConfirmation.transform.Find("Cancel").GetComponent<Button>();
            entryButton.onClick.AddListener(OpenFromMenuButton);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                favoriteButtons[i] = rows[i].transform.Find("Favorite").GetComponent<Button>();
                deleteButtons[i] = rows[i].transform.Find("Delete").GetComponent<Button>();
                rows[i].onClick.AddListener(() => Select(index));
                favoriteButtons[i].onClick.AddListener(() => ToggleFavorite(index));
                deleteButtons[i].onClick.AddListener(() => RequestDelete(index));
            }
            previous.onClick.AddListener(PreviousPage);
            next.onClick.AddListener(NextPage);
            back.onClick.AddListener(Close);
            confirmDelete.onClick.AddListener(ConfirmDelete);
            cancelDelete.onClick.AddListener(CancelDelete);
            deleteConfirmation.SetActive(false);
            panel.SetActive(false);
            if (ReplaySelection.ReturnToList) { ReplaySelection.ReturnToList = false; Open(); }
        }

        private void PreviousPage() { page--; Refresh(); }
        private void NextPage() { page++; Refresh(); }

        private void OpenFromMenuButton()
        {
            if (Mirror.NetworkClient.active || Mirror.NetworkServer.active) return;
            if (menu != null)
            {
                menu.RequestOpenReplay(Open);
                return;
            }
            Open();
        }

        public void Open()
        {
            if (Mirror.NetworkClient.active || Mirror.NetworkServer.active) return;
            page = 0;
            summaries.Clear();
            panel.SetActive(true);
            menu.SetReplayOpen(true);
            Reload(ReplayStorage.LastSaveWarning);
        }

        public void Close() { CancelDelete(); panel.SetActive(false); menu.SetReplayOpen(false); }

        private void Reload(string message = null)
        {
            if (!library.TryList(out paths, out favorites, out string error))
            {
                paths = Array.Empty<string>();
                favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                message = error;
            }
            messageText.text = message ?? "";
            Refresh();
        }

        private void Refresh()
        {
            int pages = Math.Max(1, (paths.Length + PageSize - 1) / PageSize);
            page = Mathf.Clamp(page, 0, pages - 1);
            title.text = $"录像 {paths.Length}/50 · 收藏 {favorites.Count}/10   {page + 1}/{pages}";
            previous.interactable = page > 0;
            next.interactable = page + 1 < pages;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = page * PageSize + i;
                bool exists = index < paths.Length;
                rows[i].gameObject.SetActive(exists);
                if (!exists) continue;
                var summary = GetSummary(paths[index]);
                rows[i].interactable = summary.valid;
                rows[i].transform.Find("Label").GetComponent<TMP_Text>().text = summary.label;
                bool favorite = favorites.Contains(Path.GetFileName(paths[index]));
                favoriteButtons[i].GetComponentInChildren<TMP_Text>().text = favorite ? "已收藏" : "收藏";
            }
            GamepadNavigation.Configure(panel);
        }

        private RowSummary GetSummary(string path)
        {
            try
            {
                var file = new FileInfo(path);
                long length = file.Exists ? file.Length : -1;
                DateTime modified = file.Exists ? file.LastWriteTimeUtc : DateTime.MinValue;
                if (summaries.TryGetValue(path, out var cached) && cached.length == length && cached.modifiedUtc == modified) return cached;
                var result = new RowSummary { valid = false, length = length, modifiedUtc = modified,
                    label = Path.GetFileName(path) + (file.Exists ? "  读取中…" : "  录像文件不存在") };
                summaries[path] = result;
                if (file.Exists) LoadSummary(path, result, Application.version);
                return result;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            { return new RowSummary { valid = false, label = Path.GetFileName(path) + "  无法读取：" + e.Message }; }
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
                if (valid) valid = ReplayStorage.TryResolveMap(loaded.data, menu.ReplayMaps, out map, out error);
                string recorded = valid && DateTime.TryParse(loaded.data.recordedUtc, out var time) ? time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "";
                summary.valid = valid;
                summary.label = valid ? $"{recorded}   {(loaded.data.networkMatch ? "局域网" : "单机")}   {map.DisplayName}" : Path.GetFileName(path) + "  " + error;
                if (IsOpen) Refresh();
            }
            catch (Exception e)
            {
                if (this == null || !summaries.TryGetValue(path, out var current) || !ReferenceEquals(current, summary)) return;
                summary.valid = false;
                summary.label = Path.GetFileName(path) + "  无法读取：" + e.Message;
                if (IsOpen) Refresh();
            }
        }

        private int RowIndex(int row) => page * PageSize + row;

        private void ToggleFavorite(int row)
        {
            int index = RowIndex(row);
            if (index < 0 || index >= paths.Length) return;
            bool value = !favorites.Contains(Path.GetFileName(paths[index]));
            if (!library.TrySetFavorite(paths[index], value, out string error)) { Reload(error); return; }
            if (value) favorites.Add(Path.GetFileName(paths[index])); else favorites.Remove(Path.GetFileName(paths[index]));
            messageText.text = value ? "已收藏" : "已取消收藏";
            Refresh();
        }

        private void RequestDelete(int row)
        {
            int index = RowIndex(row);
            if (index < 0 || index >= paths.Length) return;
            deletePath = paths[index];
            confirmationText.text = (favorites.Contains(Path.GetFileName(deletePath)) ? "该录像已收藏。\n" : "") + "确定删除录像？\n" + Path.GetFileName(deletePath);
            deleteConfirmation.SetActive(true);
            GamepadNavigation.Configure(deleteConfirmation);
            if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(cancelDelete.gameObject);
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
            if (!library.TryDelete(path, out string error)) { Reload(error); return; }
            summaries.Remove(path);
            favorites.Remove(Path.GetFileName(path));
            var remaining = new List<string>(paths);
            remaining.Remove(path);
            paths = remaining.ToArray();
            messageText.text = "录像已删除";
            Refresh();
        }

        private void Select(int row)
        {
            int index = RowIndex(row);
            if (index < 0 || index >= paths.Length || !ReplayStorage.TryLoad(paths[index], out var data, out _) || !ReplayStorage.TryResolveMap(data, menu.ReplayMaps, out var map, out _)) return;
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            if (progression != null) progression.RecordReplayWatched();
            ReplaySelection.Pending = data;
            ReplaySelection.PendingMap = map;
            SceneManager.LoadScene("ArenaScene");
        }
    }
}
