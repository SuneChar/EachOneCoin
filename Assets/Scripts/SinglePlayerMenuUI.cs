using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.Boot;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class SinglePlayerMenuUI : MonoBehaviour
{
    private static readonly Color InkPrimaryColor = new Color(0.122f, 0.133f, 0.157f, 1f);
    private static readonly Color InkMutedColor = new Color(0.122f, 0.133f, 0.157f, 0.72f);
    private static readonly Color UnselectedOutlineColor = new Color(0.122f, 0.133f, 0.157f, 0.14f);
    private static readonly Color SelectedStampBgColor = new Color(0.980f, 0.973f, 0.949f, 1f);
    private static readonly Color UnselectedStampBgColor = new Color(1f, 1f, 1f, 0f);
    private static readonly Color EasyAccentColor = new Color(0.078f, 0.651f, 0.451f, 1f);
    private static readonly Color NormalAccentColor = new Color(0.898f, 0.604f, 0.071f, 1f);
    private static readonly Color HardAccentColor = new Color(0.878f, 0.196f, 0.275f, 1f);

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text mapNameText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button previousMapButton;
    [SerializeField] private Button nextMapButton;
    [SerializeField] private Button previousDifficultyButton;
    [SerializeField] private Button nextDifficultyButton;
    [SerializeField] private Button startMatchButton;
    [SerializeField] private Button backButton;
    [SerializeField] private SinglePlayerPaperViewRefs paperRefs;

    private IBootSinglePlayerHost host;
    private ArenaMapCatalog mapCatalog;
    private int selectedMapIndex;
    private NpcController.Difficulty selectedDifficulty = NpcController.Difficulty.Normal;
    private bool listenersBound;
    private bool optionListenersBound;
    private bool difficultyDropdownBound;
    private UnityAction[] difficultyOptionCallbacks;
    private MatchDifficultyDropdownView difficultyView;
    private ArenaMapDefinition lastRenderedBlueprintMap;
    private bool hasRenderedBlueprint;

    public GameObject Panel => panel;
    public bool IsOpen => panel != null && panel.activeSelf;
    public ArenaMapDefinition SelectedMap => GetSelectedMap(Maps);

    private ArenaMapDefinition[] Maps => mapCatalog != null ? mapCatalog.Maps : null;
    private bool UsingGamepad => host != null
        ? host.UsingGamepad
        : (InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);

    private void Awake()
    {
        ResolvePaperRefs();
    }

    public void Initialize(IBootSinglePlayerHost owner, ArenaMapCatalog catalog)
    {
        host = owner;
        mapCatalog = catalog;
        ResolvePaperRefs();
        difficultyView = panel != null ? panel.GetComponent<MatchDifficultyDropdownView>() : null;
        BindListeners();
        selectedMapIndex = 0;
        if (difficultyView != null && difficultyView.IsConfigured)
        {
            EachOneCoin.MatchDifficultySettings initial = MatchDifficultySelection.Selected ?? EachOneCoin.MatchDifficultySettings.Default;
            difficultyView.SetSettings(initial);
            difficultyView.SyncPaperViews(true);
            selectedDifficulty = NpcController.SanitizeDifficulty(initial.npcDifficulty);
        }
        else
        {
            selectedDifficulty = NpcDifficultySelection.Selected.HasValue
                ? NpcController.SanitizeDifficulty((byte)NpcDifficultySelection.Selected.Value)
                : NpcController.Difficulty.Normal;
        }
        RefreshView();
        if (panel != null) panel.SetActive(false);
    }

    private void OnDestroy()
    {
        UnbindListeners();
    }

    private void Update()
    {
        if (!IsOpen || !Application.isFocused || SceneTransitionOverlay.BlocksGameplay || (host != null && host.IsTransitionLocked)) return;
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            PreviousMap();
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            NextMap();
        }
    }

    public void Open()
    {
        ResolvePaperRefs();
        if (difficultyView == null && panel != null)
            difficultyView = panel.GetComponent<MatchDifficultyDropdownView>();
        BindListeners();
        if (difficultyView != null && difficultyView.IsConfigured)
        {
            difficultyView.SyncPaperViews(true);
            selectedDifficulty = NpcController.SanitizeDifficulty(difficultyView.GetSettings().npcDifficulty);
        }
        if (panel != null) panel.SetActive(true);
        if (host != null) host.SetSinglePlayerOpen(true);
        RefreshView();
        if (panel != null && UsingGamepad)
        {
            if (host == null) GamepadNavigation.Configure(panel);
            GamepadNavigation.EnsureFocus(panel, true);
        }
    }

    public void Close()
    {
        if (host != null && Application.isPlaying)
        {
            host.RequestCloseSinglePlayer(CloseImmediate);
            return;
        }
        CloseImmediate();
    }

    public void CloseImmediate()
    {
        if (panel != null) panel.SetActive(false);
        if (host != null) host.SetSinglePlayerOpen(false);
    }

    public void PreviousMap()
    {
        ChangeMap(-1);
    }

    public void NextMap()
    {
        ChangeMap(1);
    }

    public void PreviousDifficulty()
    {
        ChangeDifficulty(-1);
    }

    public void NextDifficulty()
    {
        ChangeDifficulty(1);
    }

    public void SelectDifficulty(NpcController.Difficulty difficulty)
    {
        selectedDifficulty = difficulty == NpcController.Difficulty.Easy || difficulty == NpcController.Difficulty.Hard
            ? difficulty
            : NpcController.Difficulty.Normal;
        SyncDifficultyDropdownAi();
        RefreshView();
    }

    public void StartMatch()
    {
        if (SceneTransitionOverlay.BlocksGameplay) return;
        ArenaMapDefinition[] maps = Maps;
        bool hasCatalogMaps = maps != null && maps.Length > 0;
        ArenaMapDefinition selected = GetSelectedMap(maps);

        if ((hasCatalogMaps || selected != null) && !ArenaMapValidator.TryValidate(selected, out string err))
        {
            if (statusText != null) statusText.text = "无法开始：" + err;
            Debug.LogWarning("无法开始：" + err, selected);
            return;
        }

        if (host != null)
        {
            if (difficultyView != null && difficultyView.IsConfigured)
                host.LaunchSinglePlayerWithSettings(selected, difficultyView.GetSettings());
            else
                host.LaunchSinglePlayerMatch(selected, selectedDifficulty);
        }
    }

    private void ChangeMap(int step)
    {
        ArenaMapDefinition[] maps = Maps;
        if (maps == null || maps.Length == 0) return;
        selectedMapIndex = ((selectedMapIndex + step) % maps.Length + maps.Length) % maps.Length;
        RefreshView();
        if (paperRefs != null && paperRefs.BlueprintView != null)
        {
            paperRefs.BlueprintView.PlaySwapFlick(step);
        }
    }

    private void ChangeDifficulty(int step)
    {
        selectedDifficulty = NpcController.CycleDifficulty(selectedDifficulty, step);
        SyncDifficultyDropdownAi();
        RefreshView();
    }

    private void SyncDifficultyDropdownAi()
    {
        if (difficultyView == null || !difficultyView.IsConfigured) return;
        EachOneCoin.MatchDifficultySettings current = difficultyView.GetSettings();
        current.npcDifficulty = (byte)selectedDifficulty;
        difficultyView.SetSettings(current);
    }

    private void OnDifficultyDropdownChanged(int _)
    {
        if (difficultyView == null || !difficultyView.IsConfigured) return;
        selectedDifficulty = NpcController.SanitizeDifficulty(difficultyView.GetSettings().npcDifficulty);
        if (difficultyText != null)
            difficultyText.text = NpcController.DifficultyName(selectedDifficulty);
        RefreshDifficultyOptions();
    }

    private ArenaMapDefinition GetSelectedMap(ArenaMapDefinition[] maps)
    {
        if (maps == null || maps.Length == 0)
        {
            selectedMapIndex = 0;
            return null;
        }

        if (selectedMapIndex < 0 || selectedMapIndex >= maps.Length)
            selectedMapIndex = 0;

        return maps[selectedMapIndex];
    }

    private void ResolvePaperRefs()
    {
        if (paperRefs == null && panel != null)
            paperRefs = panel.GetComponent<SinglePlayerPaperViewRefs>();
    }

    private void RefreshView()
    {
        ArenaMapDefinition[] maps = Maps;
        int count = maps != null ? maps.Length : 0;
        ArenaMapDefinition selected = GetSelectedMap(maps);

        if (mapNameText != null)
        {
            mapNameText.text = selected != null
                ? (!string.IsNullOrWhiteSpace(selected.DisplayName) ? selected.DisplayName : "默认竞技场")
                : "默认竞技场";
        }

        if (previousMapButton != null) previousMapButton.interactable = count > 1;
        if (nextMapButton != null) nextMapButton.interactable = count > 1;

        if (difficultyText != null)
            difficultyText.text = NpcController.DifficultyName(selectedDifficulty);

        if (statusText != null)
        {
            if (selected != null)
            {
                int mineCount = selected.Mines != null ? selected.Mines.Length : 0;
                statusText.text = mineCount > 0
                    ? $"{selected.Width} × {selected.Height} · {mineCount} 金矿"
                    : $"{selected.Width} × {selected.Height}";
            }
            else
            {
                statusText.text = "默认竞技场";
            }
        }

        if (paperRefs != null && paperRefs.BlueprintView != null)
        {
            if (!hasRenderedBlueprint || !ReferenceEquals(lastRenderedBlueprintMap, selected))
            {
                paperRefs.BlueprintView.Render(selected);
                lastRenderedBlueprintMap = selected;
                hasRenderedBlueprint = true;
            }
        }

        RefreshDifficultyOptions();
    }

    private void RefreshDifficultyOptions()
    {
        if (paperRefs == null) return;

        int selectedIdx = DifficultyToOptionIndex(selectedDifficulty);
        bool managedByPaperViews = difficultyView != null && difficultyView.HasPaperViews;
        if (!managedByPaperViews)
        {
            Button[] optionButtons = paperRefs.DifficultyOptionButtons;
            Image[] optionBackgrounds = paperRefs.DifficultyOptionBackgrounds;
            Image[] optionOutlines = paperRefs.DifficultyOptionOutlines;
            Image[] optionAccentBars = paperRefs.DifficultyOptionAccentBars;
            TMP_Text[] optionLabels = paperRefs.DifficultyOptionLabels;

            for (int i = 0; i < 3; i++)
            {
                bool isSelected = i == selectedIdx;
                Color accent = OptionAccentColor(i);

                if (optionButtons != null && i < optionButtons.Length && optionButtons[i] != null)
                {
                    RectTransform btnRt = optionButtons[i].transform as RectTransform;
                    optionButtons[i].transform.localRotation = Quaternion.Euler(0f, 0f, isSelected ? 1f : 0f);
                    if (btnRt != null)
                    {
                        Vector2 pos = btnRt.anchoredPosition;
                        pos.y = isSelected ? 2f : 0f;
                        btnRt.anchoredPosition = pos;
                    }
                }

                if (optionBackgrounds != null && i < optionBackgrounds.Length && optionBackgrounds[i] != null)
                {
                    optionBackgrounds[i].color = isSelected ? SelectedStampBgColor : UnselectedStampBgColor;
                }

                if (optionOutlines != null && i < optionOutlines.Length && optionOutlines[i] != null)
                {
                    optionOutlines[i].color = isSelected ? accent : UnselectedOutlineColor;
                }

                if (optionAccentBars != null && i < optionAccentBars.Length && optionAccentBars[i] != null)
                {
                    Image bar = optionAccentBars[i];
                    bar.enabled = isSelected;
                    bar.color = isSelected ? accent : Color.clear;
                }

                if (optionLabels != null && i < optionLabels.Length && optionLabels[i] != null)
                {
                    optionLabels[i].color = isSelected ? InkPrimaryColor : InkMutedColor;
                }
            }
        }

        if (paperRefs.DifficultyTacticTipText != null)
        {
            paperRefs.DifficultyTacticTipText.text = DifficultyTacticTip(selectedIdx);
        }
    }

    private static int DifficultyToOptionIndex(NpcController.Difficulty difficulty)
    {
        switch (difficulty)
        {
            case NpcController.Difficulty.Easy: return 0;
            case NpcController.Difficulty.Hard: return 2;
            default: return 1;
        }
    }

    private static NpcController.Difficulty OptionIndexToDifficulty(int index)
    {
        switch (index)
        {
            case 0: return NpcController.Difficulty.Easy;
            case 2: return NpcController.Difficulty.Hard;
            default: return NpcController.Difficulty.Normal;
        }
    }

    private static Color OptionAccentColor(int index)
    {
        switch (index)
        {
            case 0: return EasyAccentColor;
            case 2: return HardAccentColor;
            default: return NormalAccentColor;
        }
    }

    private static string DifficultyTacticTip(int index)
    {
        switch (index)
        {
            case 0: return "走位温和从容，适合热身熟悉地形。";
            case 2: return "高侵略性追击拦截，精准预判抢矿。";
            default: return "攻防均衡，会主动争夺刷新的金矿。";
        }
    }

    private void BindListeners()
    {
        if (!listenersBound)
        {
            listenersBound = true;

            if (previousMapButton != null) previousMapButton.onClick.AddListener(PreviousMap);
            if (nextMapButton != null) nextMapButton.onClick.AddListener(NextMap);
            if (previousDifficultyButton != null) previousDifficultyButton.onClick.AddListener(PreviousDifficulty);
            if (nextDifficultyButton != null) nextDifficultyButton.onClick.AddListener(NextDifficulty);
            if (startMatchButton != null) startMatchButton.onClick.AddListener(StartMatch);
            if (backButton != null) backButton.onClick.AddListener(Close);
        }

        BindDifficultyOptionListeners();
        BindDifficultyDropdownListener();
    }

    private void BindDifficultyDropdownListener()
    {
        if (difficultyDropdownBound || difficultyView == null || !difficultyView.IsConfigured) return;
        difficultyDropdownBound = true;
        difficultyView.RemoveListener(OnDifficultyDropdownChanged);
        difficultyView.AddListener(OnDifficultyDropdownChanged);
    }

    private void BindDifficultyOptionListeners()
    {
        if (difficultyView != null && difficultyView.HasPaperViews) return;
        if (optionListenersBound || paperRefs == null || paperRefs.DifficultyOptionButtons == null) return;
        Button[] buttons = paperRefs.DifficultyOptionButtons;
        if (buttons.Length == 0) return;

        optionListenersBound = true;
        difficultyOptionCallbacks = new UnityAction[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            NpcController.Difficulty targetDifficulty = OptionIndexToDifficulty(i);
            UnityAction callback = () => SelectDifficulty(targetDifficulty);
            difficultyOptionCallbacks[i] = callback;
            buttons[i].onClick.AddListener(callback);
        }
    }

    private void UnbindListeners()
    {
        if (listenersBound)
        {
            listenersBound = false;

            if (previousMapButton != null) previousMapButton.onClick.RemoveListener(PreviousMap);
            if (nextMapButton != null) nextMapButton.onClick.RemoveListener(NextMap);
            if (previousDifficultyButton != null) previousDifficultyButton.onClick.RemoveListener(PreviousDifficulty);
            if (nextDifficultyButton != null) nextDifficultyButton.onClick.RemoveListener(NextDifficulty);
            if (startMatchButton != null) startMatchButton.onClick.RemoveListener(StartMatch);
            if (backButton != null) backButton.onClick.RemoveListener(Close);
        }

        UnbindDifficultyOptionListeners();
        UnbindDifficultyDropdownListener();
    }

    private void UnbindDifficultyDropdownListener()
    {
        if (!difficultyDropdownBound) return;
        difficultyDropdownBound = false;
        if (difficultyView != null)
            difficultyView.RemoveListener(OnDifficultyDropdownChanged);
    }

    private void UnbindDifficultyOptionListeners()
    {
        if (!optionListenersBound) return;
        optionListenersBound = false;

        if (paperRefs != null && paperRefs.DifficultyOptionButtons != null && difficultyOptionCallbacks != null)
        {
            Button[] buttons = paperRefs.DifficultyOptionButtons;
            int count = Mathf.Min(buttons.Length, difficultyOptionCallbacks.Length);
            for (int i = 0; i < count; i++)
            {
                if (buttons[i] != null && difficultyOptionCallbacks[i] != null)
                {
                    buttons[i].onClick.RemoveListener(difficultyOptionCallbacks[i]);
                }
            }
        }

        difficultyOptionCallbacks = null;
    }
}
