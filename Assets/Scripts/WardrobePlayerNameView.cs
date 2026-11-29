using EachOneCoin.Gameplay;
using EachOneCoin.Networking;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WardrobePlayerNameView : MonoBehaviour
{
    private static readonly Color NameStatusSuccessColor = new Color(0.46f, 0.90f, 0.58f, 1f);
    private static readonly Color NameStatusErrorColor = new Color(1f, 0.46f, 0.46f, 1f);

    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button savePlayerNameButton;
    [SerializeField] private TMP_Text playerNameStatusText;

    private bool listenersBound;

    public TMP_InputField InputField => playerNameInput;
    public Button SaveButton => savePlayerNameButton;
    public TMP_Text StatusText => playerNameStatusText;
    public bool IsEditingName => playerNameInput != null && playerNameInput.isFocused;

    private void OnDestroy()
    {
        UnbindListeners();
    }

    public void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;
        if (savePlayerNameButton != null) savePlayerNameButton.onClick.AddListener(OnSaveClicked);
        if (playerNameInput != null) playerNameInput.onValueChanged.AddListener(OnInputChanged);
    }

    public void UnbindListeners()
    {
        if (!listenersBound) return;
        listenersBound = false;
        if (savePlayerNameButton != null) savePlayerNameButton.onClick.RemoveListener(OnSaveClicked);
        if (playerNameInput != null) playerNameInput.onValueChanged.RemoveListener(OnInputChanged);
    }

    public void LoadSavedName()
    {
        BindListeners();
        if (playerNameInput != null)
        {
            // Keep characterLimit unrestricted so mobile/desktop IME pinyin composition is never cut off mid-input.
            playerNameInput.characterLimit = 0;
            playerNameInput.SetTextWithoutNotify(PlayerNameStore.LoadPlayerName());
        }
        ClearStatus();
    }

    public void CancelEditing()
    {
        if (playerNameInput == null) return;
        playerNameInput.DeactivateInputField();
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == playerNameInput.gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public bool SavePlayerName()
    {
        string raw = playerNameInput != null ? playerNameInput.text : string.Empty;
        if (!PlayerNameStore.SavePlayerName(raw, out string saved, out string error))
        {
            SetStatus(error, true);
            return false;
        }

        if (playerNameInput != null)
            playerNameInput.SetTextWithoutNotify(saved);

        var network = NetworkManager.singleton as LanNetworkManager;
        if (network != null)
            network.SetLocalPlayerName(saved);

        SetStatus(string.IsNullOrEmpty(saved) ? "已恢复默认昵称" : "昵称已保存", false);
        return true;
    }

    private void OnSaveClicked()
    {
        SavePlayerName();
    }

    private void OnInputChanged(string _)
    {
        ClearStatus();
    }

    private void SetStatus(string message, bool isError)
    {
        if (playerNameStatusText == null) return;
        playerNameStatusText.text = message ?? string.Empty;
        playerNameStatusText.color = isError ? NameStatusErrorColor : NameStatusSuccessColor;
    }

    private void ClearStatus()
    {
        if (playerNameStatusText != null)
            playerNameStatusText.text = string.Empty;
    }
}
