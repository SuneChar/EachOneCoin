using EachOneCoin.Gameplay;
using EachOneCoin.Networking;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WardrobePlayerNameView : MonoBehaviour
{
    private static readonly Color NameStatusSuccessOnDark = new Color(0.86f, 1f, 0.90f, 1f);
    private static readonly Color NameStatusErrorOnDark = new Color(1f, 0.91f, 0.56f, 1f);
    private static readonly Color NameStatusSuccessOnLight = new Color(0.05f, 0.37f, 0.24f, 1f);
    private static readonly Color NameStatusErrorOnLight = new Color(0.62f, 0.08f, 0.14f, 1f);
    private static readonly Color CharcoalInk = new Color(0.122f, 0.133f, 0.157f, 1f);

    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button savePlayerNameButton;
    [SerializeField] private TMP_Text playerNameStatusText;

    [Header("纸艺主题强引用（由 Setup 工具序列化）")]
    [SerializeField] private TMP_Text nameLabelText;
    [SerializeField] private Image inputBgImage;
    [SerializeField] private Image inputBorderImage;
    [SerializeField] private Image saveButtonBgImage;
    [SerializeField] private TMP_Text saveButtonLabelText;

    private bool listenersBound;
    private bool themedForLightBackground;
    private bool lastStatusIsError;
    private bool hasActiveStatus;
    private bool themeRefsResolved;

    public event System.Action<bool> NameSaveAttempted;

    public TMP_InputField InputField => playerNameInput;
    public Button SaveButton => savePlayerNameButton;
    public TMP_Text StatusText => playerNameStatusText;
    public bool IsEditingName => playerNameInput != null && playerNameInput.isFocused;

    public void ApplyPaperTheme(bool isLightGold, Color inkColor, Color mutedInkColor, Color cardBgColor, Color cardBorderColor, Color paperColor)
    {
        ResolveThemeRefs();
        themedForLightBackground = isLightGold;

        if (nameLabelText != null) nameLabelText.color = mutedInkColor;
        if (inputBgImage != null) inputBgImage.color = cardBgColor;
        if (inputBorderImage != null) inputBorderImage.color = cardBorderColor;

        if (playerNameInput != null)
        {
            if (playerNameInput.textComponent != null) playerNameInput.textComponent.color = inkColor;
            if (playerNameInput.placeholder is Graphic placeholderGraphic)
            {
                Color ph = mutedInkColor;
                ph.a = isLightGold ? 0.62f : 0.68f;
                placeholderGraphic.color = ph;
            }
            playerNameInput.caretColor = inkColor;
            playerNameInput.selectionColor = isLightGold
                ? new Color(0.122f, 0.133f, 0.157f, 0.22f)
                : new Color(0.937f, 0.925f, 0.886f, 0.30f);
        }

        if (saveButtonBgImage != null) saveButtonBgImage.color = isLightGold ? CharcoalInk : paperColor;
        if (saveButtonLabelText != null) saveButtonLabelText.color = isLightGold ? paperColor : CharcoalInk;

        if (hasActiveStatus && playerNameStatusText != null)
        {
            playerNameStatusText.color = ResolveStatusColor(lastStatusIsError);
        }
    }

    private void ResolveThemeRefs()
    {
        if (themeRefsResolved) return;
        themeRefsResolved = true;

        if (nameLabelText == null)
        {
            Transform lblTr = transform.Find("NameLabel");
            if (lblTr != null) nameLabelText = lblTr.GetComponent<TMP_Text>();
        }

        if (playerNameInput != null)
        {
            if (inputBgImage == null) inputBgImage = playerNameInput.GetComponent<Image>();
            if (inputBorderImage == null)
            {
                Transform borderTr = playerNameInput.transform.Find("Border");
                if (borderTr != null) inputBorderImage = borderTr.GetComponent<Image>();
            }
        }

        if (savePlayerNameButton != null)
        {
            if (saveButtonBgImage == null) saveButtonBgImage = savePlayerNameButton.GetComponent<Image>();
            if (saveButtonLabelText == null) saveButtonLabelText = savePlayerNameButton.GetComponentInChildren<TMP_Text>(true);
        }
    }

    private Color ResolveStatusColor(bool isError)
    {
        if (themedForLightBackground)
            return isError ? NameStatusErrorOnLight : NameStatusSuccessOnLight;
        return isError ? NameStatusErrorOnDark : NameStatusSuccessOnDark;
    }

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
        bool ok = SavePlayerName();
        NameSaveAttempted?.Invoke(ok);
    }

    private void OnInputChanged(string _)
    {
        ClearStatus();
    }

    private void SetStatus(string message, bool isError)
    {
        lastStatusIsError = isError;
        hasActiveStatus = !string.IsNullOrEmpty(message);
        if (playerNameStatusText == null) return;
        playerNameStatusText.text = message ?? string.Empty;
        playerNameStatusText.color = ResolveStatusColor(isError);
    }

    private void ClearStatus()
    {
        hasActiveStatus = false;
        if (playerNameStatusText != null)
            playerNameStatusText.text = string.Empty;
    }
}
