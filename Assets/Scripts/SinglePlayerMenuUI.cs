using EachOneCoin.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SinglePlayerMenuUI : MonoBehaviour
{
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

    private BootMenu menu;
    private ArenaMapCatalog mapCatalog;
    private int selectedMapIndex;
    private NpcController.Difficulty selectedDifficulty = NpcController.Difficulty.Normal;
    private bool listenersBound;
    private MatchDifficultyDropdownView difficultyView;

    public GameObject Panel => panel;
    public bool IsOpen => panel != null && panel.activeSelf;
    public ArenaMapDefinition SelectedMap => GetSelectedMap(Maps);

    private ArenaMapDefinition[] Maps => mapCatalog != null ? mapCatalog.Maps : null;
    private bool UsingGamepad => menu != null
        ? menu.UsingGamepad
        : (InputDeviceTracker.Instance != null && InputDeviceTracker.Instance.UsingGamepad);

    public void Initialize(BootMenu owner, ArenaMapCatalog catalog)
    {
        menu = owner;
        mapCatalog = catalog;
        BindListeners();
        selectedMapIndex = 0;
        difficultyView = panel != null ? panel.GetComponent<MatchDifficultyDropdownView>() : null;
        if (difficultyView != null && difficultyView.IsConfigured)
            difficultyView.SetSettings(MatchDifficultySelection.Selected ?? EachOneCoin.MatchDifficultySettings.Default);
        selectedDifficulty = NpcDifficultySelection.Selected.HasValue
            ? NpcController.SanitizeDifficulty((byte)NpcDifficultySelection.Selected.Value)
            : NpcController.Difficulty.Normal;
        RefreshView();
        if (panel != null) panel.SetActive(false);
    }

    private void OnDestroy()
    {
        UnbindListeners();
    }

    public void Open()
    {
        BindListeners();
        if (panel != null) panel.SetActive(true);
        if (menu != null) menu.SetSinglePlayerOpen(true);
        RefreshView();
        if (panel != null)
        {
            GamepadNavigation.Configure(panel);
            GamepadNavigation.EnsureFocus(panel, UsingGamepad);
        }
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        if (menu != null) menu.SetSinglePlayerOpen(false);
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

    public void StartMatch()
    {
        ArenaMapDefinition[] maps = Maps;
        bool hasCatalogMaps = maps != null && maps.Length > 0;
        ArenaMapDefinition selected = GetSelectedMap(maps);

        if ((hasCatalogMaps || selected != null) && !ArenaMapValidator.TryValidate(selected, out string err))
        {
            if (statusText != null) statusText.text = "无法开始：" + err;
            Debug.LogWarning("无法开始：" + err, selected);
            return;
        }

        if (menu != null)
        {
            if (difficultyView != null && difficultyView.IsConfigured)
                menu.LaunchSinglePlayerWithSettings(selected, difficultyView.GetSettings());
            else
                menu.LaunchSinglePlayerMatch(selected, selectedDifficulty);
        }
    }

    private void ChangeMap(int step)
    {
        ArenaMapDefinition[] maps = Maps;
        if (maps == null || maps.Length == 0) return;
        selectedMapIndex = ((selectedMapIndex + step) % maps.Length + maps.Length) % maps.Length;
        RefreshView();
    }

    private void ChangeDifficulty(int step)
    {
        selectedDifficulty = NpcController.CycleDifficulty(selectedDifficulty, step);
        RefreshView();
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
            statusText.text = selected != null
                ? $"{selected.Width}×{selected.Height} · 4 人竞技"
                : "默认竞技场";
        }
    }

    private void BindListeners()
    {
        if (listenersBound) return;
        listenersBound = true;

        if (previousMapButton != null) previousMapButton.onClick.AddListener(PreviousMap);
        if (nextMapButton != null) nextMapButton.onClick.AddListener(NextMap);
        if (previousDifficultyButton != null) previousDifficultyButton.onClick.AddListener(PreviousDifficulty);
        if (nextDifficultyButton != null) nextDifficultyButton.onClick.AddListener(NextDifficulty);
        if (startMatchButton != null) startMatchButton.onClick.AddListener(StartMatch);
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    private void UnbindListeners()
    {
        if (!listenersBound) return;
        listenersBound = false;

        if (previousMapButton != null) previousMapButton.onClick.RemoveListener(PreviousMap);
        if (nextMapButton != null) nextMapButton.onClick.RemoveListener(NextMap);
        if (previousDifficultyButton != null) previousDifficultyButton.onClick.RemoveListener(PreviousDifficulty);
        if (nextDifficultyButton != null) nextDifficultyButton.onClick.RemoveListener(NextDifficulty);
        if (startMatchButton != null) startMatchButton.onClick.RemoveListener(StartMatch);
        if (backButton != null) backButton.onClick.RemoveListener(Close);
    }
}
