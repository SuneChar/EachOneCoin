using EachOneCoin;
using EachOneCoin.Gameplay;
using TMPro;
using UnityEngine;

public sealed class MatchDifficultyDropdownView : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown paintDropdown;
    [SerializeField] private TMP_Dropdown coinDropdown;
    [SerializeField] private TMP_Dropdown healthDropdown;
    [SerializeField] private TMP_Dropdown aiDropdown;

    public bool IsConfigured => paintDropdown != null && coinDropdown != null && healthDropdown != null && aiDropdown != null;

    public void SetSettings(MatchDifficultySettings settings)
    {
        if (!IsConfigured || !settings.IsValid) return;
        paintDropdown.SetValueWithoutNotify(settings.paint == PaintDifficulty.Relaxed ? 0 : settings.paint == PaintDifficulty.Easy ? 1 : 2);
        coinDropdown.SetValueWithoutNotify(settings.coins == CoinDifficulty.Relaxed ? 0 : settings.coins == CoinDifficulty.Easy ? 1 : 2);
        healthDropdown.SetValueWithoutNotify(settings.health == HealthDifficulty.Relaxed ? 0 : settings.health == HealthDifficulty.Easy ? 1 : settings.health == HealthDifficulty.Normal ? 2 : 3);
        aiDropdown.SetValueWithoutNotify(settings.npcDifficulty == (byte)NpcController.Difficulty.Easy ? 0 : settings.npcDifficulty == (byte)NpcController.Difficulty.Hard ? 2 : 1);
    }

    public MatchDifficultySettings GetSettings()
    {
        var settings = MatchDifficultySettings.Default;
        if (!IsConfigured) return settings;
        settings.paint = paintDropdown.value == 0 ? PaintDifficulty.Relaxed : paintDropdown.value == 2 ? PaintDifficulty.Connected : PaintDifficulty.Easy;
        settings.coins = coinDropdown.value == 0 ? CoinDifficulty.Relaxed : coinDropdown.value == 2 ? CoinDifficulty.Hard : CoinDifficulty.Easy;
        settings.health = healthDropdown.value == 0 ? HealthDifficulty.Relaxed : healthDropdown.value == 2 ? HealthDifficulty.Normal : healthDropdown.value == 3 ? HealthDifficulty.Hard : HealthDifficulty.Easy;
        settings.npcDifficulty = (byte)(aiDropdown.value == 0 ? NpcController.Difficulty.Easy : aiDropdown.value == 2 ? NpcController.Difficulty.Hard : NpcController.Difficulty.Normal);
        return settings;
    }
}
