// 主菜单 UI 解耦架构、接口契约与协作交接详见：Docs/主菜单UI解耦与架构交接报告.md
using System;
using UnityEngine;

namespace EachOneCoin.Gameplay.Boot
{
    public interface IBootUiAudioService
    {
        bool PlayUiSound(string key);
    }

    public interface IBootHoverSink
    {
        BootPlayMode CurrentPlayMode { get; }
        void SetHoverAction(BootHoverAction action);
    }

    public interface IBootSinglePlayerHost
    {
        bool UsingGamepad { get; }
        bool IsTransitionLocked { get; }
        void SetSinglePlayerOpen(bool open);
        void RequestCloseSinglePlayer(Action closeAction);
        void LaunchSinglePlayerMatch(ArenaMapDefinition selected, NpcController.Difficulty difficulty);
        void LaunchSinglePlayerWithSettings(ArenaMapDefinition selected, EachOneCoin.MatchDifficultySettings settings);
    }

    public interface IBootLanRoomHost
    {
        ArenaMapCatalog MapCatalog { get; }
        bool UsingGamepad { get; }
        bool IsTransitionLocked { get; }
        void SetLanRoomOpen(bool open);
        void RequestCloseLanRoom(Action closeAction);
    }

    public interface IBootReplayHost
    {
        ArenaMapDefinition[] ReplayMaps { get; }
        void RequestOpenReplay(Action openAction);
        void RequestCloseReplay(Action closeAction);
        void SetReplayOpen(bool open);
    }

    public interface IBootTransitionHost : IBootHoverSink
    {
        bool IsTransitionLocked { get; }
        BootMenuThemeConfig ThemeConfig { get; }
        void NotifyMainMenuVisibility(bool isMainVisible);
        void RequestStartCurrentMode();
        void RequestCloseSinglePlayer(Action closeAction);
        void RequestCloseLanRoom(Action closeAction);
        void RequestOpenReplay(Action openAction);
        void RequestCloseReplay(Action closeAction);
        void RequestOpenSettings(Action openAction);
        void RequestOpenQuitConfirmation(Action openAction);
        void RequestOpenWardrobe();
        void RequestCloseWardrobe(Action closeAction);
        void RequestOpenCodex();
        void RequestCloseCodex(Action closeAction);
    }

    public interface IBootHistoryHost
    {
        BootMenuPage CurrentPage { get; }
        bool UsingGamepad { get; }
        void RefreshHistoryNavigation();
    }

    public sealed class BootMenuHostBindings
    {
        public IBootUiAudioService Audio;
        public Action OpenWardrobeImmediate;
        public Action OpenSinglePlayerMenu;
        public Action OpenLanRoom;
        public Action OpenCodexImmediate;
        public Action<bool> OnCodexOpenChanged;
        public Func<bool> IsUsingGamepad;
        public Func<ArenaMapCatalog> ResolveMapCatalog;
        public Func<Color> ResolveWardrobeFactionColor;
        public Func<bool> ResolveWardrobeIsGold;
    }
}
