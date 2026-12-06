using EachOneCoin;
using EachOneCoin.Gameplay;
using EachOneCoin.Gameplay.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public sealed class MatchDifficultyDropdownView : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown paintDropdown;
    [SerializeField] private TMP_Dropdown coinDropdown;
    [SerializeField] private TMP_Dropdown healthDropdown;
    [SerializeField] private TMP_Dropdown aiDropdown;
    [SerializeField] private PaperDifficultyAxisView paintView;
    [SerializeField] private PaperDifficultyAxisView coinView;
    [SerializeField] private PaperDifficultyAxisView healthView;
    [SerializeField] private PaperDifficultyAxisView aiView;

    public bool IsConfigured => paintDropdown != null && coinDropdown != null && healthDropdown != null && aiDropdown != null;
    public bool HasPaperViews => paintView != null || coinView != null || healthView != null || aiView != null;

    private void OnEnable()
    {
        SyncPaperViews(true);
    }

    public void SyncPaperViews(bool force = false)
    {
        if (paintView != null) paintView.SyncFromBacking(force);
        if (coinView != null) coinView.SyncFromBacking(force);
        if (healthView != null) healthView.SyncFromBacking(force);
        if (aiView != null) aiView.SyncFromBacking(force);
    }

    public void AddListener(UnityAction<int> listener)
    {
        if (!IsConfigured || listener == null) return;
        paintDropdown.onValueChanged.AddListener(listener);
        coinDropdown.onValueChanged.AddListener(listener);
        healthDropdown.onValueChanged.AddListener(listener);
        aiDropdown.onValueChanged.AddListener(listener);
    }

    public void RemoveListener(UnityAction<int> listener)
    {
        if (!IsConfigured || listener == null) return;
        paintDropdown.onValueChanged.RemoveListener(listener);
        coinDropdown.onValueChanged.RemoveListener(listener);
        healthDropdown.onValueChanged.RemoveListener(listener);
        aiDropdown.onValueChanged.RemoveListener(listener);
    }

    public void SetInteractable(bool enabled, bool aiEnabled)
    {
        if (!IsConfigured) return;
        paintDropdown.interactable = enabled;
        coinDropdown.interactable = enabled;
        healthDropdown.interactable = enabled;
        aiDropdown.interactable = enabled && aiEnabled;
        SyncPaperViews();
    }

    public void SetSettings(MatchDifficultySettings settings)
    {
        if (!IsConfigured || !settings.IsValid) return;
        paintDropdown.SetValueWithoutNotify(settings.paint == PaintDifficulty.Relaxed ? 0 : settings.paint == PaintDifficulty.Easy ? 1 : settings.paint == PaintDifficulty.Normal ? 2 : 3);
        coinDropdown.SetValueWithoutNotify(settings.coins == CoinDifficulty.Relaxed ? 0 : settings.coins == CoinDifficulty.Easy ? 1 : 2);
        healthDropdown.SetValueWithoutNotify(settings.health == HealthDifficulty.Relaxed ? 0 : settings.health == HealthDifficulty.Easy ? 1 : settings.health == HealthDifficulty.Normal ? 2 : 3);
        aiDropdown.SetValueWithoutNotify(settings.npcDifficulty == (byte)NpcController.Difficulty.Easy ? 0 : settings.npcDifficulty == (byte)NpcController.Difficulty.Hard ? 2 : 1);
        SyncPaperViews();
    }

    public MatchDifficultySettings GetSettings()
    {
        var settings = MatchDifficultySettings.Default;
        if (!IsConfigured) return settings;
        settings.paint = paintDropdown.value == 0 ? PaintDifficulty.Relaxed : paintDropdown.value == 2 ? PaintDifficulty.Normal : paintDropdown.value == 3 ? PaintDifficulty.Connected : PaintDifficulty.Easy;
        settings.coins = coinDropdown.value == 0 ? CoinDifficulty.Relaxed : coinDropdown.value == 2 ? CoinDifficulty.Hard : CoinDifficulty.Easy;
        settings.health = healthDropdown.value == 0 ? HealthDifficulty.Relaxed : healthDropdown.value == 2 ? HealthDifficulty.Normal : healthDropdown.value == 3 ? HealthDifficulty.Hard : HealthDifficulty.Easy;
        settings.npcDifficulty = (byte)(aiDropdown.value == 0 ? NpcController.Difficulty.Easy : aiDropdown.value == 2 ? NpcController.Difficulty.Hard : NpcController.Difficulty.Normal);
        return settings;
    }
}
