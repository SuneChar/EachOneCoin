namespace EachOneCoin.Gameplay
{
    public enum ArenaSettingsSubModal
    {
        None = 0,
        KeyboardBindings = 1,
        TouchLayout = 2
    }

    public enum ArenaActivePanel
    {
        None = 0,
        SinglePlayerVictory = 1,
        Pause = 2,
        Result = 3,
        Settings = 4,
        KeyboardBindings = 5,
        TouchLayout = 6
    }

    public enum ArenaCancelAction
    {
        None = 0,
        CancelTouchLayout = 1,
        CancelKeyboardBindings = 2,
        CloseSettings = 3,
        ResumeMatch = 4,
        OpenPause = 5
    }

    /// <summary>
    /// 纯 C# 局内弹窗导航状态机，统一管理暂停、设置、键位/触控子弹窗、结算与单机提前获胜浮条的互斥与优先级。
    /// </summary>
    public sealed class ArenaModalNavigationState
    {
        public bool IsNetworkMenuOpen { get; private set; }
        public bool IsSettingsOpen { get; private set; }
        public ArenaSettingsSubModal ActiveSettingsSubModal { get; private set; }
        public bool IsKeyboardBindingsOpen => ActiveSettingsSubModal == ArenaSettingsSubModal.KeyboardBindings;
        public bool IsTouchLayoutOpen => ActiveSettingsSubModal == ArenaSettingsSubModal.TouchLayout;
        public bool IsSettingsSubModalOpen => ActiveSettingsSubModal != ArenaSettingsSubModal.None;
        public bool IsResultShown { get; private set; }
        public bool IsSinglePlayerVictoryShown { get; private set; }

        public void OpenNetworkMenu()
        {
            if (IsResultShown) return;
            IsNetworkMenuOpen = true;
        }

        public void CloseNetworkMenu()
        {
            IsNetworkMenuOpen = false;
        }

        public bool TryOpenSettings(bool isPausedOrNetworkMenu)
        {
            if (IsResultShown || !isPausedOrNetworkMenu) return false;
            IsSettingsOpen = true;
            return true;
        }

        public void CloseSettings()
        {
            IsSettingsOpen = false;
            ActiveSettingsSubModal = ArenaSettingsSubModal.None;
        }

        public bool TryOpenKeyboardBindings()
        {
            if (!IsSettingsOpen || IsSettingsSubModalOpen) return false;
            ActiveSettingsSubModal = ArenaSettingsSubModal.KeyboardBindings;
            return true;
        }

        public void CloseKeyboardBindings()
        {
            if (ActiveSettingsSubModal == ArenaSettingsSubModal.KeyboardBindings)
            {
                ActiveSettingsSubModal = ArenaSettingsSubModal.None;
            }
        }

        public bool TryOpenTouchLayout()
        {
            if (!IsSettingsOpen || IsSettingsSubModalOpen) return false;
            ActiveSettingsSubModal = ArenaSettingsSubModal.TouchLayout;
            return true;
        }

        public void CloseTouchLayout()
        {
            if (ActiveSettingsSubModal == ArenaSettingsSubModal.TouchLayout)
            {
                ActiveSettingsSubModal = ArenaSettingsSubModal.None;
            }
        }

        public bool EnterResult()
        {
            bool hadSubModal = IsSettingsSubModalOpen;
            IsResultShown = true;
            IsNetworkMenuOpen = false;
            IsSettingsOpen = false;
            ActiveSettingsSubModal = ArenaSettingsSubModal.None;
            IsSinglePlayerVictoryShown = false;
            return hadSubModal;
        }

        public void SetSinglePlayerVictoryShown(bool shown)
        {
            IsSinglePlayerVictoryShown = !IsResultShown && shown;
        }

        public void SyncExternalFlags(
            bool networkMenu,
            bool settings,
            bool keyboardBindings,
            bool touchLayout,
            bool result,
            bool singlePlayerVictory)
        {
            IsNetworkMenuOpen = networkMenu;
            IsSettingsOpen = settings;
            if (touchLayout)
            {
                ActiveSettingsSubModal = ArenaSettingsSubModal.TouchLayout;
            }
            else if (keyboardBindings)
            {
                ActiveSettingsSubModal = ArenaSettingsSubModal.KeyboardBindings;
            }
            else
            {
                ActiveSettingsSubModal = ArenaSettingsSubModal.None;
            }
            IsResultShown = result;
            IsSinglePlayerVictoryShown = !result && singlePlayerVictory;
        }

        public ArenaActivePanel ResolveActivePanel(bool isMatchPaused)
        {
            if (IsTouchLayoutOpen) return ArenaActivePanel.TouchLayout;
            if (IsKeyboardBindingsOpen) return ArenaActivePanel.KeyboardBindings;
            if (IsSettingsOpen) return ArenaActivePanel.Settings;
            if (IsResultShown) return ArenaActivePanel.Result;
            if (isMatchPaused || IsNetworkMenuOpen) return ArenaActivePanel.Pause;
            if (IsSinglePlayerVictoryShown) return ArenaActivePanel.SinglePlayerVictory;
            return ArenaActivePanel.None;
        }

        public ArenaCancelAction ResolveCancelAction(
            bool isMatchPaused,
            bool isNetworkMatch,
            bool isReplay,
            bool pauseKeyPressed,
            bool escapeOrBackPressed)
        {
            if (IsTouchLayoutOpen)
            {
                return escapeOrBackPressed ? ArenaCancelAction.CancelTouchLayout : ArenaCancelAction.None;
            }

            if (IsKeyboardBindingsOpen)
            {
                return escapeOrBackPressed ? ArenaCancelAction.CancelKeyboardBindings : ArenaCancelAction.None;
            }

            if (isReplay || IsResultShown)
            {
                return ArenaCancelAction.None;
            }

            if (IsSettingsOpen && (pauseKeyPressed || escapeOrBackPressed))
            {
                return ArenaCancelAction.CloseSettings;
            }

            if ((isMatchPaused || IsNetworkMenuOpen) && (pauseKeyPressed || escapeOrBackPressed))
            {
                return ArenaCancelAction.ResumeMatch;
            }

            if (pauseKeyPressed)
            {
                return ArenaCancelAction.OpenPause;
            }

            return ArenaCancelAction.None;
        }

        public bool BlocksMinimapToggle(bool isMatchPaused)
        {
            return IsResultShown
                || IsSettingsOpen
                || IsNetworkMenuOpen
                || IsSettingsSubModalOpen
                || isMatchPaused;
        }

        public bool BlocksVictoryCountdown(bool isMatchPaused)
        {
            return isMatchPaused
                || IsSettingsOpen
                || IsKeyboardBindingsOpen
                || IsTouchLayoutOpen;
        }
    }
}
