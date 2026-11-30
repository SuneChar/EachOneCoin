using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using EachOneCoin.Gameplay;

public class BootMenu : MonoBehaviour
{
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject quitConfirmPanel;
    [SerializeField] private Button quitButton;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeValueText;
    [SerializeField] private Toggle promptsToggle;
    [SerializeField] private Toggle joystickModeToggle;
    [SerializeField] private Button keyboardBindingsButton;
    [SerializeField] private KeyboardBindingsPanel keyboardBindingsPanel;
    [SerializeField] private Button touchLayoutButton;
    [SerializeField] private TouchLayoutEditorPanel touchLayoutPanel;
    [SerializeField] private ControlPromptImages promptImages;
    [SerializeField] private GameAudio gameAudio;
    private InputDeviceTracker inputDevice;
    private bool usingGamepad;
    private bool showPrompts;
    private bool settingsOpen;
    private bool keyboardBindingsOpen;
    private bool touchLayoutOpen;
    private bool quitOpen;
    private bool lanRoomOpen;
    private bool wardrobeOpen;
    private bool codexOpen;
    private bool replayOpen;
    private bool singlePlayerOpen;
    private bool initialized;
    private EachOneCoin.Gameplay.Boot.BootMenuNavigator navigator;
    private EachOneCoin.Gameplay.Codex.CodexUI codexUi;
    [SerializeField] private EachOneCoin.Gameplay.Replay.ReplayBrowser replayBrowser;
    [SerializeField] private SinglePlayerMenuUI singlePlayerMenu;
    [SerializeField] private Button startButton;
    private TMP_Text joystickModeLabel;
    [SerializeField] private LanRoomUI lanRoom;
    [SerializeField] private WardrobeUI wardrobe;
    [SerializeField] private Button wardrobeButton;
    public bool UsingGamepad => usingGamepad;
    [SerializeField] private EachOneCoin.Gameplay.ArenaMapCatalog mapCatalog;
    [SerializeField] private EachOneCoin.Gameplay.ArenaMapDefinition replayMap;
    public EachOneCoin.Gameplay.ArenaMapDefinition ReplayMap => replayMap;
    public EachOneCoin.Gameplay.ArenaMapDefinition[] ReplayMaps => singlePlayerMaps;
    public EachOneCoin.Gameplay.ArenaMapCatalog MapCatalog => mapCatalog;
    // 单机选图由 SinglePlayerMenuUI 管理，联机选图由房间状态管理。
    private EachOneCoin.Gameplay.ArenaMapDefinition[] singlePlayerMaps => mapCatalog != null ? mapCatalog.Maps : null;

    private void Awake()
    {
        showPrompts = PlayerPrefs.GetInt("GameUI.ShowPrompts", 1) != 0;
        if (promptsToggle != null) promptsToggle.SetIsOnWithoutNotify(showPrompts);
        InitializeJoystickModeOption();
        inputDevice = GetComponent<InputDeviceTracker>();
        if (inputDevice != null)
        {
            usingGamepad = inputDevice.UsingGamepad;
            inputDevice.InputModeChanged += OnInputModeChanged;
        }
        else
        {
            usingGamepad = InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad;
        }
        if (wardrobe == null)
            Debug.LogWarning("[BootMenu] 换装系统组件尚未绑定，请在 Unity 菜单执行资产装配。");
        if (wardrobeButton != null) wardrobeButton.onClick.AddListener(OpenWardrobe);
        if (wardrobe != null) wardrobe.Initialize(this, lanRoom);
        if (lanRoom != null) lanRoom.Initialize(this);
        if (singlePlayerMenu != null) singlePlayerMenu.Initialize(this, mapCatalog);
        navigator = GetComponentInChildren<EachOneCoin.Gameplay.Boot.BootMenuNavigator>(true);
        codexUi = GetComponentInChildren<EachOneCoin.Gameplay.Codex.CodexUI>(true);
        if (navigator != null) navigator.InitializeIfNeeded();
        if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.AddListener(OpenKeyboardBindings);
        if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed += OnKeyboardBindingsClosed;
        if (touchLayoutButton != null) { touchLayoutButton.gameObject.SetActive(TouchSettings.TouchControlsAvailable); touchLayoutButton.onClick.AddListener(OpenTouchLayout); }
        if (touchLayoutPanel != null) touchLayoutPanel.Closed += OnTouchLayoutClosed;
        Refresh();
        if (replayBrowser != null) replayBrowser.Initialize(this);
        initialized = true;
    }

    private void OnDestroy()
    {
        if (inputDevice != null) inputDevice.InputModeChanged -= OnInputModeChanged;
        if (wardrobeButton != null) wardrobeButton.onClick.RemoveListener(OpenWardrobe);
        if (keyboardBindingsButton != null) keyboardBindingsButton.onClick.RemoveListener(OpenKeyboardBindings);
        if (keyboardBindingsPanel != null) keyboardBindingsPanel.Closed -= OnKeyboardBindingsClosed;
        if (touchLayoutButton != null) touchLayoutButton.onClick.RemoveListener(OpenTouchLayout);
        if (touchLayoutPanel != null) touchLayoutPanel.Closed -= OnTouchLayoutClosed;
    }

    // The row is authored in the settings panel; only its initial state and label are handled here.
    private void InitializeJoystickModeOption()
    {
        if (joystickModeToggle == null) return;
            joystickModeToggle.gameObject.SetActive(false);
        joystickModeLabel = joystickModeToggle.GetComponentInChildren<TMP_Text>(true);
        joystickModeToggle.SetIsOnWithoutNotify(TouchSettings.JoystickMode == TouchJoystickMode.Floating);
        RefreshJoystickModeLabel();
    }

    public void OnJoystickModeChanged(bool floating)
    {
        TouchSettings.JoystickMode = floating ? TouchJoystickMode.Floating : TouchJoystickMode.Fixed;
        RefreshJoystickModeLabel();
    }

    private void RefreshJoystickModeLabel()
    {
        if (joystickModeLabel != null) joystickModeLabel.text = TouchSettings.JoystickModeLabel(TouchSettings.JoystickMode);
    }

    private void OnInputModeChanged(InputDeviceKind device) { usingGamepad = device == InputDeviceKind.Gamepad; Refresh(); }
    private void Refresh()
    {
        bool mainVisible = !settingsOpen && !quitOpen && !lanRoomOpen && !wardrobeOpen && !codexOpen && !replayOpen && !singlePlayerOpen;
        if (startPanel != null) startPanel.SetActive(mainVisible);
        if (settingsPanel != null) settingsPanel.SetActive(settingsOpen && !keyboardBindingsOpen && !touchLayoutOpen);
        if (quitConfirmPanel != null) quitConfirmPanel.SetActive(quitOpen);
        if (navigator != null) navigator.NotifyMainMenuVisibility(mainVisible);
        if (EventSystem.current != null)
        {
            EventSystem.current.sendNavigationEvents = usingGamepad && Application.isFocused;
            EventSystem.current.SetSelectedGameObject(null);
            var active = GetActiveNavigationPanel();
            GamepadNavigation.Configure(active);
            GamepadNavigation.EnsureFocus(active, usingGamepad);
        }
        bool hideMainPrompts = mainVisible && !usingGamepad && navigator != null && (navigator.ThemeConfig == null || !navigator.ThemeConfig.showControlPromptsOnMainMenu);
        if (promptImages != null) promptImages.Refresh(showPrompts && !hideMainPrompts && (inputDevice == null || !inputDevice.UsingTouch), usingGamepad, false, settingsOpen || quitOpen || wardrobeOpen || codexOpen || singlePlayerOpen);
    }
    private GameObject GetActiveNavigationPanel()
    {
        if (touchLayoutOpen && touchLayoutPanel != null) return touchLayoutPanel.gameObject;
        if (keyboardBindingsOpen && keyboardBindingsPanel != null) return keyboardBindingsPanel.gameObject;
        if (replayOpen && replayBrowser != null) return replayBrowser.Panel;
        if (singlePlayerOpen && singlePlayerMenu != null) return singlePlayerMenu.Panel;
        if (codexOpen && codexUi != null) return codexUi.Panel;
        if (lanRoomOpen || wardrobeOpen) return null;
        if (quitOpen) return quitConfirmPanel;
        if (settingsOpen) return settingsPanel;
        return startPanel;
    }
    private void LateUpdate()
    {
        if (lanRoomOpen || wardrobeOpen || codexOpen) return;
        GamepadNavigation.EnsureFocus(GetActiveNavigationPanel(), usingGamepad);
    }
    private void Update()
    {
        if (!Application.isFocused) return;
        if (navigator != null && navigator.IsTransitionLocked) return;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7) || Input.GetKeyDown(KeyCode.JoystickButton1))
        {
            if (touchLayoutOpen && touchLayoutPanel != null) touchLayoutPanel.Cancel();
            else if (keyboardBindingsOpen && keyboardBindingsPanel != null)
            {
                // Menu/Start is a valid gameplay binding; only Esc or B cancels capture.
                if (!keyboardBindingsPanel.IsCapturing || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))
                    keyboardBindingsPanel.Back();
            }
            else if (replayOpen && replayBrowser != null) replayBrowser.Close();
            else if (singlePlayerOpen && singlePlayerMenu != null) singlePlayerMenu.Close();
            else if (codexOpen && codexUi != null) codexUi.Close();
            else if (wardrobeOpen)
            {
                if (wardrobe != null)
                {
                    if (wardrobe.IsEditingName) wardrobe.CancelNameEditing();
                    else wardrobe.Close();
                }
            }
            else if (lanRoomOpen) { if (lanRoom != null) lanRoom.Close(); }
            else if (quitOpen) CancelQuit();
            else if (settingsOpen) CloseSettings();
        }
    }
    public bool PlayUiSound(string key) => gameAudio != null && gameAudio.PlaySound(key);
    public void RequestOpenReplay(System.Action openAction)
    {
        if (openAction == null || settingsOpen || quitOpen || wardrobeOpen || lanRoomOpen || replayOpen || singlePlayerOpen || codexOpen) return;
        if (navigator != null)
        {
            navigator.RequestOpenReplay(openAction);
            return;
        }
        if (initialized) PlayUiSound(BootAudioKeys.Replay);
        openAction();
    }
    public void SetReplayOpen(bool open)
    {
        replayOpen = open;
        Refresh();
    }
    public void SetLanRoomOpen(bool open) { lanRoomOpen = open; Refresh(); }
    public void SetCodexOpen(bool open)
    {
        codexOpen = open;
        Refresh();
    }
    public void OpenSinglePlayerMenu()
    {
        if (settingsOpen || quitOpen || lanRoomOpen || wardrobeOpen || codexOpen || replayOpen || singlePlayerOpen || singlePlayerMenu == null) return;
        singlePlayerMenu.Open();
    }
    public void SetSinglePlayerOpen(bool open)
    {
        singlePlayerOpen = open;
        Refresh();
        if (!open && !lanRoomOpen && !settingsOpen && !quitOpen && !wardrobeOpen && !codexOpen && !replayOpen && usingGamepad && startButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(startButton.gameObject);
    }
    public void OpenWardrobe()
    {
        if (settingsOpen || quitOpen || lanRoomOpen || codexOpen || replayOpen || singlePlayerOpen || wardrobe == null) return;
        if (navigator != null)
        {
            navigator.RequestOpenWardrobe();
            return;
        }
        OpenWardrobeImmediate();
    }
    public void OpenWardrobeImmediate()
    {
        if (settingsOpen || quitOpen || lanRoomOpen || codexOpen || replayOpen || singlePlayerOpen || wardrobe == null) return;
        wardrobe.Open(false);
    }
    public void SetWardrobeOpen(bool open)
    {
        wardrobeOpen = open;
        Refresh();
        if (!open && !lanRoomOpen && !settingsOpen && !quitOpen && !replayOpen && !codexOpen && !singlePlayerOpen && usingGamepad && wardrobeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(wardrobeButton.gameObject);
    }
    public void StartGame()
    {
        if (settingsOpen || quitOpen || lanRoomOpen || wardrobeOpen || codexOpen || replayOpen || singlePlayerOpen) return;
        if (navigator != null)
        {
            navigator.RequestStartCurrentMode();
            return;
        }
        if (singlePlayerMenu != null)
        {
            OpenSinglePlayerMenu();
            return;
        }
        var selected = singlePlayerMaps != null && singlePlayerMaps.Length > 0 ? singlePlayerMaps[0] : null;
        LaunchSinglePlayerMatch(selected, NpcController.Difficulty.Normal);
    }
    public void LaunchSinglePlayerMatch(ArenaMapDefinition selected, NpcController.Difficulty difficulty)
    {
        if (selected != null && !ArenaMapValidator.TryValidate(selected, out string error))
        {
            Debug.LogWarning("无法开始：" + error, selected);
            return;
        }
        ArenaMapSelection.Selected = selected;
        NpcDifficultySelection.Selected = NpcController.SanitizeDifficulty((byte)difficulty);
        SceneManager.LoadScene("ArenaScene");
    }
    public void OpenSettings()
    {
        if (settingsOpen || quitOpen || wardrobeOpen || lanRoomOpen || replayOpen || singlePlayerOpen || codexOpen) return;
        if (navigator != null)
        {
            navigator.RequestOpenSettings(OpenSettingsImmediate);
            return;
        }
        PlayUiSound(BootAudioKeys.Settings);
        OpenSettingsImmediate();
    }
    public void OpenSettingsImmediate()
    {
        if (settingsOpen || quitOpen || wardrobeOpen || lanRoomOpen || replayOpen || singlePlayerOpen || codexOpen) return;
        settingsOpen = true;
        float volume = gameAudio != null ? gameAudio.Volume : 0.7f;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        UpdateVolumeLabel(volume);
        Refresh();
    }
    public void OpenKeyboardBindings()
    {
        if (!settingsOpen || keyboardBindingsPanel == null) return;
        keyboardBindingsOpen = true;
        keyboardBindingsPanel.Open();
        Refresh();
    }
    private void OnKeyboardBindingsClosed() { keyboardBindingsOpen = false; Refresh(); }
    public void OpenTouchLayout()
    {
        if (!settingsOpen || touchLayoutPanel == null) return;
        touchLayoutOpen = true;
        touchLayoutPanel.Open();
        Refresh();
    }
    private void OnTouchLayoutClosed(bool saved) { touchLayoutOpen = false; Refresh(); }
    public void CloseSettings() { settingsOpen = false; Refresh(); }
    public void SetVolume(float value)
    {
        if (gameAudio != null) gameAudio.SetVolume(value);
        UpdateVolumeLabel(gameAudio != null ? gameAudio.Volume : value);
    }
    private void UpdateVolumeLabel(float value)
    {
        if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
    public void SetPromptsVisible(bool visible)
    {
        showPrompts = visible;
        PlayerPrefs.SetInt("GameUI.ShowPrompts", visible ? 1 : 0);
        PlayerPrefs.Save();
        Refresh();
    }
    public void OpenQuitConfirmation()
    {
        if (quitOpen || settingsOpen || wardrobeOpen || lanRoomOpen || replayOpen || singlePlayerOpen || codexOpen) return;
        if (navigator != null)
        {
            navigator.RequestOpenQuitConfirmation(OpenQuitConfirmationImmediate);
            return;
        }
        PlayUiSound(BootAudioKeys.Exit);
        OpenQuitConfirmationImmediate();
    }
    public void OpenQuitConfirmationImmediate()
    {
        if (quitOpen || settingsOpen || wardrobeOpen || lanRoomOpen || replayOpen || singlePlayerOpen || codexOpen) return;
        quitOpen = true;
        Refresh();
    }
    public void CancelQuit()
    {
        quitOpen = false;
        Refresh();
        if (usingGamepad && quitButton != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(quitButton.gameObject);
    }
    public void ConfirmQuit()
    {
        if (!quitOpen) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
