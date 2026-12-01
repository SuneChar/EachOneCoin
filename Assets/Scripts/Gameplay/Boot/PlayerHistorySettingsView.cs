using System;
using EachOneCoin.Gameplay;
using EachOneCoin.Networking;
using Mirror;
using QFramework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EachOneCoin.Gameplay.Boot
{
    public sealed class PlayerHistorySettingsView : MonoBehaviour
    {
        [SerializeField] private Button clearButton;
        [SerializeField] private GameObject confirmationPanel;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text statusText;
        private BootMenu owner;
        private bool bound;

        public bool IsConfirmOpen => confirmationPanel != null && confirmationPanel.activeSelf;
        public GameObject ConfirmationPanel => confirmationPanel;

        public void Initialize(BootMenu menu)
        {
            owner = menu;
            if (bound) return;
            bound = true;
            if (clearButton != null) clearButton.onClick.AddListener(OpenConfirmation);
            if (cancelButton != null) cancelButton.onClick.AddListener(CancelConfirmation);
            if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmClear);
            if (confirmationPanel != null) confirmationPanel.SetActive(false);
            SetStatus(string.Empty, false);
        }

        private void OnDestroy()
        {
            if (clearButton != null) clearButton.onClick.RemoveListener(OpenConfirmation);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelConfirmation);
            if (confirmButton != null) confirmButton.onClick.RemoveListener(ConfirmClear);
        }

        private void OnDisable()
        {
            if (confirmationPanel != null) confirmationPanel.SetActive(false);
        }

        public void OpenConfirmation()
        {
            if (confirmationPanel == null || owner == null || owner.CurrentPage != BootMenuPage.Settings) return;
            SetStatus(string.Empty, false);
            confirmationPanel.SetActive(true);
            owner.RefreshHistoryNavigation();
            if (owner.UsingGamepad && cancelButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
        }

        public void CancelConfirmation()
        {
            if (!IsConfirmOpen) return;
            confirmationPanel.SetActive(false);
            if (owner != null) owner.RefreshHistoryNavigation();
            if (owner != null && owner.UsingGamepad && clearButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(clearButton.gameObject);
        }

        public void ConfirmClear()
        {
            if (!IsConfirmOpen) return;
            var progression = GameArchitecture.Interface.GetSystem<ProgressionSystem>();
            bool ok = TryClearHistory(progression, PlayerNameStore.Clear, out string message);
            if (ok)
            {
                var network = NetworkManager.singleton as LanNetworkManager;
                if (network != null)
                {
                    try { network.SetLocalPlayerName(string.Empty); }
                    catch (Exception ex) { Debug.LogWarning("[PlayerHistory] Nickname sync failed: " + ex.Message); message = "历史已清空，联机昵称刷新失败。"; ok = false; }
                }
            }
            CancelConfirmation();
            SetStatus(message, !ok);
        }

        public static bool TryClearHistory(ProgressionSystem progression, Action clearName, out string message)
        {
            if (progression == null || clearName == null)
            {
                message = "历史记录服务尚未初始化，请稍后重试。";
                return false;
            }
            if (!progression.TryClearAllProgress(out message)) return false;
            try
            {
                clearName();
                message = "玩家历史已清空。";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PlayerHistory] Failed to clear player name: " + ex.Message);
                message = "成就进度已清空，但昵称清除失败，请重试。";
                return false;
            }
        }

        private void SetStatus(string text, bool error)
        {
            if (statusText == null) return;
            statusText.text = text ?? string.Empty;
            statusText.color = error ? new Color(1f, 0.45f, 0.4f) : new Color(0.8f, 0.95f, 0.8f);
        }
    }
}
