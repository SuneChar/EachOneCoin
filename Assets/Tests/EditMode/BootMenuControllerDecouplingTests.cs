using System;
using System.Reflection;
using NUnit.Framework;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class BootMenuControllerDecouplingTests
    {
        private static Type ResolveType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        [Test]
        public void BootMenuNavigationState_ExclusivePagesAndMainVisibility_TransitionsCleanly()
        {
            Type stateType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuNavigationState");
            Type pageType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuPage");
            object state = Activator.CreateInstance(stateType);

            object pageMain = Enum.Parse(pageType, "Main");
            object pageSettings = Enum.Parse(pageType, "Settings");
            object pageReplay = Enum.Parse(pageType, "Replay");

            PropertyInfo currentPage = stateType.GetProperty("CurrentPage");
            PropertyInfo isMainVisible = stateType.GetProperty("IsMainVisible");
            MethodInfo canOpenRoot = stateType.GetMethod("CanOpenRootPage");
            MethodInfo tryEnter = stateType.GetMethod("TryEnterPage");
            MethodInfo setPageOpen = stateType.GetMethod("SetPageOpen");

            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageMain));
            Assert.That((bool)isMainVisible.GetValue(state), Is.True);
            Assert.That((bool)canOpenRoot.Invoke(state, new[] { pageSettings }), Is.True);

            Assert.That((bool)tryEnter.Invoke(state, new[] { pageSettings }), Is.True);
            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageSettings));
            Assert.That((bool)isMainVisible.GetValue(state), Is.False);

            // 处于二级页面时拒绝重复进入或切换到互斥页面
            Assert.That((bool)canOpenRoot.Invoke(state, new[] { pageReplay }), Is.False);
            Assert.That((bool)tryEnter.Invoke(state, new[] { pageReplay }), Is.False);
            Assert.That((bool)tryEnter.Invoke(state, new[] { pageSettings }), Is.False);

            setPageOpen.Invoke(state, new[] { pageSettings, false });
            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageMain));
            Assert.That((bool)isMainVisible.GetValue(state), Is.True);
        }

        [Test]
        public void BootMenuNavigationState_LanRoomToWardrobe_ReturnsToLanRoomNotMain()
        {
            Type stateType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuNavigationState");
            Type pageType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuPage");
            object state = Activator.CreateInstance(stateType);

            object pageMain = Enum.Parse(pageType, "Main");
            object pageLanRoom = Enum.Parse(pageType, "LanRoom");
            object pageWardrobe = Enum.Parse(pageType, "Wardrobe");

            PropertyInfo currentPage = stateType.GetProperty("CurrentPage");
            PropertyInfo isMainVisible = stateType.GetProperty("IsMainVisible");
            PropertyInfo stackDepth = stateType.GetProperty("StackDepth");
            MethodInfo isPageOpen = stateType.GetMethod("IsPageOpen");
            MethodInfo tryEnter = stateType.GetMethod("TryEnterPage");
            MethodInfo setPageOpen = stateType.GetMethod("SetPageOpen");

            Assert.That((bool)tryEnter.Invoke(state, new[] { pageLanRoom }), Is.True);
            Assert.That((bool)tryEnter.Invoke(state, new[] { pageWardrobe }), Is.True);
            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageWardrobe));
            Assert.That((int)stackDepth.GetValue(state), Is.EqualTo(2));
            Assert.That((bool)isPageOpen.Invoke(state, new[] { pageLanRoom }), Is.True);
            Assert.That((bool)isPageOpen.Invoke(state, new[] { pageWardrobe }), Is.True);

            // 关闭换装页后必须回到 LanRoom 而非误回 Main
            setPageOpen.Invoke(state, new[] { pageWardrobe, false });
            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageLanRoom));
            Assert.That((bool)isMainVisible.GetValue(state), Is.False);
            Assert.That((bool)isPageOpen.Invoke(state, new[] { pageLanRoom }), Is.True);
            Assert.That((bool)isPageOpen.Invoke(state, new[] { pageWardrobe }), Is.False);

            setPageOpen.Invoke(state, new[] { pageLanRoom, false });
            Assert.That(currentPage.GetValue(state), Is.EqualTo(pageMain));
            Assert.That((bool)isMainVisible.GetValue(state), Is.True);
            Assert.That((int)stackDepth.GetValue(state), Is.EqualTo(0));
        }

        [Test]
        public void BootMenuNavigationState_SettingsSubModals_PushPopAndAutoClearOnClose()
        {
            Type stateType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuNavigationState");
            Type pageType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuPage");
            Type subModalType = ResolveType("EachOneCoin.Gameplay.Boot.BootSettingsSubModal");
            object state = Activator.CreateInstance(stateType);

            object pageSettings = Enum.Parse(pageType, "Settings");
            object modalNone = Enum.Parse(subModalType, "None");
            object modalKey = Enum.Parse(subModalType, "KeyboardBindings");
            object modalTouch = Enum.Parse(subModalType, "TouchLayout");

            PropertyInfo activeSub = stateType.GetProperty("ActiveSettingsSubModal");
            PropertyInfo isSubOpen = stateType.GetProperty("IsSettingsSubModalOpen");
            MethodInfo tryOpenSub = stateType.GetMethod("TryOpenSettingsSubModal");
            MethodInfo closeSub = stateType.GetMethod("CloseSettingsSubModal");
            MethodInfo setPageOpen = stateType.GetMethod("SetPageOpen");

            // 未进入设置页时不能打开设置子弹窗
            Assert.That((bool)tryOpenSub.Invoke(state, new[] { modalKey }), Is.False);

            setPageOpen.Invoke(state, new[] { pageSettings, true });
            Assert.That((bool)tryOpenSub.Invoke(state, new[] { modalKey }), Is.True);
            Assert.That((bool)isSubOpen.GetValue(state), Is.True);
            Assert.That(activeSub.GetValue(state), Is.EqualTo(modalKey));

            // 关闭不匹配的子弹窗不会误清当前弹窗
            closeSub.Invoke(state, new[] { modalTouch });
            Assert.That(activeSub.GetValue(state), Is.EqualTo(modalKey));

            closeSub.Invoke(state, new[] { modalKey });
            Assert.That(activeSub.GetValue(state), Is.EqualTo(modalNone));
            Assert.That((bool)isSubOpen.GetValue(state), Is.False);

            // 关闭设置页时自动清理残留子弹窗
            Assert.That((bool)tryOpenSub.Invoke(state, new[] { modalTouch }), Is.True);
            setPageOpen.Invoke(state, new[] { pageSettings, false });
            Assert.That(activeSub.GetValue(state), Is.EqualTo(modalNone));
        }

        [Test]
        public void BootMenuCoreControllers_ImplementDecoupledInterfacesWithoutConcreteBackDependencies()
        {
            Type bootMenuType = ResolveType("BootMenu");
            Type navigatorType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuNavigator");
            Type fxCoordinatorType = ResolveType("EachOneCoin.Gameplay.Boot.BootMainStageFxCoordinator");
            Type audioIface = ResolveType("EachOneCoin.Gameplay.Boot.IBootUiAudioService");
            Type hoverIface = ResolveType("EachOneCoin.Gameplay.Boot.IBootHoverSink");
            Type transitionIface = ResolveType("EachOneCoin.Gameplay.Boot.IBootTransitionHost");
            Type bindingsType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuHostBindings");
            Type parallaxType = ResolveType("EachOneCoin.Gameplay.Boot.BootPointerParallaxController");
            Type itemFxType = ResolveType("EachOneCoin.Gameplay.Boot.BootMenuItemEffectView");
            Type wardrobeType = ResolveType("WardrobeUI");
            Type codexType = ResolveType("EachOneCoin.Gameplay.Codex.CodexUI");

            Assert.That(audioIface.IsAssignableFrom(bootMenuType), Is.True, "BootMenu 应实现 IBootUiAudioService");
            Assert.That(transitionIface.IsAssignableFrom(navigatorType), Is.True, "BootMenuNavigator 应实现 IBootTransitionHost");
            Assert.That(hoverIface.IsAssignableFrom(navigatorType), Is.True, "BootMenuNavigator 应实现 IBootHoverSink");
            Assert.That(navigatorType.GetMethod("BindHost", new[] { bindingsType }), Is.Not.Null, "BootMenuNavigator 应支持宿主单向 BindHost 注入");

            Assert.That(fxCoordinatorType.GetMethod("SetMainVisible"), Is.Not.Null);
            Assert.That(fxCoordinatorType.GetMethod("SetHoverAction"), Is.Not.Null);
            Assert.That(fxCoordinatorType.GetMethod("PlayStartBurst"), Is.Not.Null);

            Assert.That(parallaxType.GetMethod("ConfigureAudio", new[] { audioIface }), Is.Not.Null);
            Assert.That(itemFxType.GetMethod("ConfigureHoverSink", new[] { hoverIface }), Is.Not.Null);

            const BindingFlags AllInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            AssertNoFieldOfType(parallaxType, bootMenuType, AllInstance, "BootPointerParallaxController 不应反向持有 BootMenu 具体类型");
            AssertNoFieldOfType(itemFxType, navigatorType, AllInstance, "BootMenuItemEffectView 不应反向持有 BootMenuNavigator 具体类型");
            AssertNoFieldOfType(wardrobeType, navigatorType, AllInstance, "WardrobeUI 不应反向持有 BootMenuNavigator 具体类型");
            AssertNoFieldOfType(codexType, bootMenuType, AllInstance, "CodexUI 不应反向持有 BootMenu 具体类型");
            AssertNoFieldOfType(codexType, navigatorType, AllInstance, "CodexUI 不应反向持有 BootMenuNavigator 具体类型");
        }

        private static void AssertNoFieldOfType(Type ownerType, Type forbiddenFieldType, BindingFlags flags, string message)
        {
            FieldInfo[] fields = ownerType.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                Assert.That(fields[i].FieldType, Is.Not.EqualTo(forbiddenFieldType), message + " (" + ownerType.Name + "." + fields[i].Name + ")");
            }
        }
    }
}
