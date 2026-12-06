using System;
using System.Reflection;
using NUnit.Framework;

namespace EachOneCoin.Tests.EditMode
{
    public sealed class ArenaModalNavigationStateTests
    {
        private static Type ResolveRuntimeType(string fullName)
        {
            return Type.GetType(fullName + ", Assembly-CSharp", true);
        }

        private static object CreateState(out Type stateType)
        {
            stateType = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaModalNavigationState");
            return Activator.CreateInstance(stateType);
        }

        private static T GetProp<T>(object instance, Type type, string propertyName)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(prop, Is.Not.Null, type.Name + " 缺少公开属性 " + propertyName);
            return (T)prop.GetValue(instance);
        }

        private static object InvokeMethod(object instance, Type type, string methodName, params object[] args)
        {
            Type[] paramTypes = new Type[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                paramTypes[i] = args[i].GetType();
            }

            MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance, null, paramTypes, null);
            Assert.That(method, Is.Not.Null, type.Name + " 缺少公开方法 " + methodName);
            return method.Invoke(instance, args);
        }

        [Test]
        public void SettingsAndSubModals_PushStackAndCloseSettingsClearsSubModal()
        {
            object state = CreateState(out Type stateType);
            Type subModalEnum = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaSettingsSubModal");
            object subNone = Enum.Parse(subModalEnum, "None");
            object subKb = Enum.Parse(subModalEnum, "KeyboardBindings");
            object subTouch = Enum.Parse(subModalEnum, "TouchLayout");

            // 未暂停且未打开联机菜单时，不允许打开设置
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenSettings", false), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsOpen"), Is.False);

            // 未打开设置时，不允许打开子弹窗
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenKeyboardBindings"), Is.False);
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenTouchLayout"), Is.False);

            // 暂停后打开设置 -> 压栈键位弹窗
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenSettings", true), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsOpen"), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenKeyboardBindings"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsKeyboardBindingsOpen"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsSubModalOpen"), Is.True);
            Assert.That(GetProp<object>(state, stateType, "ActiveSettingsSubModal"), Is.EqualTo(subKb));

            // 已有子弹窗打开时，互斥阻止另一个子弹窗
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenTouchLayout"), Is.False);

            // 关闭键位弹窗后可打开触屏布局弹窗
            InvokeMethod(state, stateType, "CloseKeyboardBindings");
            Assert.That(GetProp<bool>(state, stateType, "IsKeyboardBindingsOpen"), Is.False);
            Assert.That(GetProp<object>(state, stateType, "ActiveSettingsSubModal"), Is.EqualTo(subNone));
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenTouchLayout"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsTouchLayoutOpen"), Is.True);
            Assert.That(GetProp<object>(state, stateType, "ActiveSettingsSubModal"), Is.EqualTo(subTouch));

            // 直接关闭设置必须自动清掉所有活跃子弹窗
            InvokeMethod(state, stateType, "CloseSettings");
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsTouchLayoutOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsSubModalOpen"), Is.False);
            Assert.That(GetProp<object>(state, stateType, "ActiveSettingsSubModal"), Is.EqualTo(subNone));
        }

        [Test]
        public void EnterResult_ClearsNetworkMenuSettingsSubModalsAndVictory()
        {
            object state = CreateState(out Type stateType);
            Type subModalEnum = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaSettingsSubModal");
            object subNone = Enum.Parse(subModalEnum, "None");

            // 模拟联机菜单 -> 设置 -> 触屏布局弹窗 + 单机获胜浮条同时存在
            InvokeMethod(state, stateType, "SetSinglePlayerVictoryShown", true);
            InvokeMethod(state, stateType, "OpenNetworkMenu");
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenSettings", true), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenTouchLayout"), Is.True);

            bool hadSubModal = (bool)InvokeMethod(state, stateType, "EnterResult");
            Assert.That(hadSubModal, Is.True, "此前存在打开的触屏布局子弹窗，EnterResult 应返回 true");
            Assert.That(GetProp<bool>(state, stateType, "IsResultShown"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsNetworkMenuOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsTouchLayoutOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsKeyboardBindingsOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsSubModalOpen"), Is.False);
            Assert.That(GetProp<object>(state, stateType, "ActiveSettingsSubModal"), Is.EqualTo(subNone));
            Assert.That(GetProp<bool>(state, stateType, "IsSinglePlayerVictoryShown"), Is.False);

            // 结算后尝试开启设置或获胜浮条必须被拦截
            Assert.That((bool)InvokeMethod(state, stateType, "TryOpenSettings", true), Is.False);
            InvokeMethod(state, stateType, "SetSinglePlayerVictoryShown", true);
            Assert.That(GetProp<bool>(state, stateType, "IsSinglePlayerVictoryShown"), Is.False);

            // 再次进入结算（无残留子弹窗）返回 false
            Assert.That((bool)InvokeMethod(state, stateType, "EnterResult"), Is.False);

            // 验证键位子弹窗残留同样返回 true 并清空
            object kbState = CreateState(out _);
            InvokeMethod(kbState, stateType, "OpenNetworkMenu");
            InvokeMethod(kbState, stateType, "TryOpenSettings", true);
            InvokeMethod(kbState, stateType, "TryOpenKeyboardBindings");
            Assert.That((bool)InvokeMethod(kbState, stateType, "EnterResult"), Is.True);
            Assert.That(GetProp<bool>(kbState, stateType, "IsKeyboardBindingsOpen"), Is.False);
        }

        [Test]
        public void ResolveCancelAction_FollowsFullPriorityAndReplayResultGuards()
        {
            object state = CreateState(out Type stateType);
            Type cancelEnum = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaCancelAction");
            object actNone = Enum.Parse(cancelEnum, "None");
            object actCancelTouch = Enum.Parse(cancelEnum, "CancelTouchLayout");
            object actCancelKb = Enum.Parse(cancelEnum, "CancelKeyboardBindings");
            object actCloseSettings = Enum.Parse(cancelEnum, "CloseSettings");
            object actResume = Enum.Parse(cancelEnum, "ResumeMatch");
            object actOpenPause = Enum.Parse(cancelEnum, "OpenPause");

            // 无弹窗：仅 pauseKeyPressed 打开暂停；escapeOrBack 不开暂停
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", false, false, false, false, true), Is.EqualTo(actNone));
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", false, false, false, true, false), Is.EqualTo(actOpenPause));

            // 暂停 / 联机菜单态：pause 或 escape 均恢复对局
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, false, true), Is.EqualTo(actResume));
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, true, false), Is.EqualTo(actResume));

            InvokeMethod(state, stateType, "OpenNetworkMenu");
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", false, true, false, false, true), Is.EqualTo(actResume));

            // 设置态优先级高于暂停/联机菜单
            InvokeMethod(state, stateType, "TryOpenSettings", true);
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, true, false), Is.EqualTo(actCloseSettings));
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, false, true), Is.EqualTo(actCloseSettings));

            // 键位子弹窗：escape/back 关闭键位；纯 pause 键不走 CancelKeyboardBindings（但若被按键拦截则按规则不误关）
            InvokeMethod(state, stateType, "TryOpenKeyboardBindings");
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, false, true), Is.EqualTo(actCancelKb));
            // 回放与结算时仍优先取消残余子弹窗，但若无子弹窗则拦截为 None
            InvokeMethod(state, stateType, "CloseKeyboardBindings");
            InvokeMethod(state, stateType, "TryOpenTouchLayout");
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, false, false, true), Is.EqualTo(actCancelTouch));

            // 回放与结算拦截（无子弹窗）
            InvokeMethod(state, stateType, "CloseTouchLayout");
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", true, false, true, true, true), Is.EqualTo(actNone));
            InvokeMethod(state, stateType, "EnterResult");
            Assert.That(InvokeMethod(state, stateType, "ResolveCancelAction", false, false, false, true, true), Is.EqualTo(actNone));
        }

        [Test]
        public void ResolveActivePanel_CoversAllSevenPanelPriorities()
        {
            object state = CreateState(out Type stateType);
            Type panelEnum = ResolveRuntimeType("EachOneCoin.Gameplay.ArenaActivePanel");
            object pNone = Enum.Parse(panelEnum, "None");
            object pVictory = Enum.Parse(panelEnum, "SinglePlayerVictory");
            object pPause = Enum.Parse(panelEnum, "Pause");
            object pResult = Enum.Parse(panelEnum, "Result");
            object pSettings = Enum.Parse(panelEnum, "Settings");
            object pKb = Enum.Parse(panelEnum, "KeyboardBindings");
            object pTouch = Enum.Parse(panelEnum, "TouchLayout");

            // 1. None
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", false), Is.EqualTo(pNone));

            // 2. SinglePlayerVictory
            InvokeMethod(state, stateType, "SetSinglePlayerVictoryShown", true);
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", false), Is.EqualTo(pVictory));

            // 3. Pause（单机暂停或联机菜单均优于 SinglePlayerVictory）
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", true), Is.EqualTo(pPause));
            InvokeMethod(state, stateType, "OpenNetworkMenu");
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", false), Is.EqualTo(pPause));

            // 4. Result 优于 Pause / SinglePlayerVictory
            InvokeMethod(state, stateType, "SyncExternalFlags", true, false, false, false, true, true);
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", true), Is.EqualTo(pResult));

            // 5. Settings 优于 Result / Pause
            InvokeMethod(state, stateType, "SyncExternalFlags", true, true, false, false, true, true);
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", true), Is.EqualTo(pSettings));

            // 6. KeyboardBindings 优于 Settings
            InvokeMethod(state, stateType, "SyncExternalFlags", true, true, true, false, true, true);
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", true), Is.EqualTo(pKb));

            // 7. TouchLayout 最高优先级
            InvokeMethod(state, stateType, "SyncExternalFlags", true, true, true, true, true, true);
            Assert.That(InvokeMethod(state, stateType, "ResolveActivePanel", true), Is.EqualTo(pTouch));
        }

        [Test]
        public void BlocksMinimapToggle_BlocksVictoryCountdown_AndSyncExternalFlags()
        {
            object state = CreateState(out Type stateType);

            // 初始无阻塞
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksMinimapToggle", false), Is.False);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksVictoryCountdown", false), Is.False);

            // 单机暂停阻塞小地图切换与获胜倒计时
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksMinimapToggle", true), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksVictoryCountdown", true), Is.True);

            // 仅联机菜单打开：阻塞小地图切换，但不阻塞单机获胜倒计时（isMatchPaused=false）
            InvokeMethod(state, stateType, "OpenNetworkMenu");
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksMinimapToggle", false), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksVictoryCountdown", false), Is.False);
            InvokeMethod(state, stateType, "CloseNetworkMenu");

            // SyncExternalFlags 精确同步全部外部反射布尔
            InvokeMethod(state, stateType, "SyncExternalFlags", false, true, false, true, false, true);
            Assert.That(GetProp<bool>(state, stateType, "IsNetworkMenuOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSettingsOpen"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsTouchLayoutOpen"), Is.True);
            Assert.That(GetProp<bool>(state, stateType, "IsKeyboardBindingsOpen"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsResultShown"), Is.False);
            Assert.That(GetProp<bool>(state, stateType, "IsSinglePlayerVictoryShown"), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksMinimapToggle", false), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksVictoryCountdown", false), Is.True);

            // 仅 Result 阻塞小地图切换
            InvokeMethod(state, stateType, "SyncExternalFlags", false, false, false, false, true, false);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksMinimapToggle", false), Is.True);
            Assert.That((bool)InvokeMethod(state, stateType, "BlocksVictoryCountdown", false), Is.False);
        }
    }
}
