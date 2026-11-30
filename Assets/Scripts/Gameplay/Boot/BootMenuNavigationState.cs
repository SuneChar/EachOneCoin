using System.Collections.Generic;

namespace EachOneCoin.Gameplay.Boot
{
    public enum BootSettingsSubModal
    {
        None = 0,
        KeyboardBindings = 1,
        TouchLayout = 2
    }

    /// <summary>
    /// 纯 C# 主菜单页面栈状态机，统一管理互斥二级界面以及合法嵌套路径（LanRoom -> Wardrobe、Settings -> 子弹窗）。
    /// </summary>
    public sealed class BootMenuNavigationState
    {
        private readonly List<BootMenuPage> pageStack = new List<BootMenuPage>(4);
        private BootSettingsSubModal activeSettingsSubModal = BootSettingsSubModal.None;

        public BootMenuPage CurrentPage => pageStack.Count > 0 ? pageStack[pageStack.Count - 1] : BootMenuPage.Main;
        public bool IsMainVisible => pageStack.Count == 0;
        public BootSettingsSubModal ActiveSettingsSubModal => activeSettingsSubModal;
        public bool IsSettingsSubModalOpen => activeSettingsSubModal != BootSettingsSubModal.None;
        public int StackDepth => pageStack.Count;

        public bool IsPageOpen(BootMenuPage page)
        {
            if (page == BootMenuPage.Main) return pageStack.Count == 0;
            return pageStack.Contains(page);
        }

        public bool CanOpenRootPage(BootMenuPage page)
        {
            return page != BootMenuPage.Main && pageStack.Count == 0;
        }

        public bool TryEnterPage(BootMenuPage page)
        {
            if (page == BootMenuPage.Main)
            {
                ResetToMain();
                return true;
            }
            if (IsPageOpen(page)) return false;

            bool allowed = pageStack.Count == 0
                || (page == BootMenuPage.Wardrobe && CurrentPage == BootMenuPage.LanRoom);
            if (!allowed) return false;

            pageStack.Add(page);
            return true;
        }

        public void SetPageOpen(BootMenuPage page, bool open)
        {
            if (page == BootMenuPage.Main)
            {
                if (open) ResetToMain();
                return;
            }

            if (open)
            {
                int idx = pageStack.IndexOf(page);
                if (idx >= 0)
                {
                    if (idx != pageStack.Count - 1)
                    {
                        pageStack.RemoveAt(idx);
                        pageStack.Add(page);
                    }
                }
                else
                {
                    pageStack.Add(page);
                }
            }
            else
            {
                pageStack.Remove(page);
                if (page == BootMenuPage.Settings)
                {
                    activeSettingsSubModal = BootSettingsSubModal.None;
                }
            }
        }

        public bool TryOpenSettingsSubModal(BootSettingsSubModal modal)
        {
            if (modal == BootSettingsSubModal.None || !IsPageOpen(BootMenuPage.Settings)) return false;
            activeSettingsSubModal = modal;
            return true;
        }

        public void CloseSettingsSubModal(BootSettingsSubModal modal = BootSettingsSubModal.None)
        {
            if (modal == BootSettingsSubModal.None || activeSettingsSubModal == modal)
            {
                activeSettingsSubModal = BootSettingsSubModal.None;
            }
        }

        public void ResetToMain()
        {
            pageStack.Clear();
            activeSettingsSubModal = BootSettingsSubModal.None;
        }
    }
}
