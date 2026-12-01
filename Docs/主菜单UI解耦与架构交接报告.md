# EachOneCoin 主菜单 UI 解耦与架构交接报告

> **文档对象**：项目协作者及各 AI Agent  
> **更新日期**：2026-11-30  
> **负责范围**：主菜单与装扮工坊 UI（`BootScene.unity`、`Assets/Prefabs/UI/Boot/`、`Assets/Scripts/Gameplay/Boot/`、`BootMenu.cs`、`WardrobeUI.cs`、`WardrobePlayerNameView.cs`、主菜单 15 组音频及对应 EditMode 回归测试）  
> **未触碰边界**：对局 3D / 物理 / 相机 / 联机核心协议、`Assets/Prefabs/UI/Common/ControlPrompts.prefab`；**成就与图鉴（`CodexPanel` / `CodexUI`）因局内玩法机制仍在调整，当前暂不改动 UI**。

---

## 1. 面向协作者与 Agent 的速查摘要（TL;DR）

如果你即将修改主菜单、新增二级界面或重构装扮系统，请务必遵守以下 **6 条已固化架构契约**：

1. **单向接口边界（禁止反向依赖具体控制器）**：
   - 任何新二级界面或主菜单交互子控件，**禁止**新增对具体 `BootMenu` 或 `BootMenuNavigator` 类型的字段引用，统一依赖 [BootMenuContracts.cs](../Assets/Scripts/Gameplay/Boot/BootMenuContracts.cs) 中的抽象接口：
     - 播放 UI 音效 → `IBootUiAudioService`
     - 悬停联动反馈 → `IBootHoverSink`（用 `GetComponentInParent<IBootHoverSink>()`，禁止 `FindObjectOfType`）
     - 转场门锁 / 翻页动画 / 延时节拍 → `IBootTransitionHost`
2. **页面栈与合法嵌套回归**：
   - `BootMenu` 页面状态由纯 C# 状态机 [BootMenuNavigationState.cs](../Assets/Scripts/Gameplay/Boot/BootMenuNavigationState.cs)（基于 `BootMenuPage` 枚举）管理，已移除历史 9 个散落 `bool`。
   - 必须保持两条嵌套回归路径：`LanRoom -> Wardrobe` 关闭装扮后退回 `LanRoom`（非主界面）；`Settings -> KeyboardBindings / TouchLayout` 关闭子弹窗后退回 `Settings`。
3. **源 Prefab 内置 ViewRefs，零改动 `BootScene.unity`**：
   - 给已有面板新增视觉子控件时，在源 Prefab 根节点挂载强引用视图组件（如 [WardrobePaperViewRefs.cs](../Assets/Scripts/Gameplay/Boot/WardrobePaperViewRefs.cs)），由 Editor Setup 工具在 Prefab 内部完成序列化连线，避免为新子控件去修改 `BootScene.unity` 或编写运行时 `FindDeepChild`。
4. **Prefab fileID 与测试直属路径保护**：
   - `WardrobePanel.prefab` 与 `StartPanel.prefab` 中受 `BootScene.unity` 直接引用的对象严禁销毁重建，仅允许原地重排与修改属性。
   - `StartPanel/ReplayButton`、`WardrobePanel/PlayerNameRow`（`TMP_InputField.characterLimit` 必须保持 `0` 避免截断拼音输入法）、`WardrobePanel/PlayerNameStatusText` 必须保留为 Prefab 根节点直接子节点（通过 `BootAnchorFollower` 跟随等比缩放槽位）。
5. **Sub-Canvas 动静分层双要素（已有自动化测试守卫）**：
   - 凡在主菜单预制体或 `BootScene` 中拆出独立子 `Canvas` 且内部含 `Selectable` 时，必须挂启用态 `GraphicRaycaster`；含 `TMP_Text` 时必须启用 `TexCoord1 | Normal | Tangent` shader channels（由 `BootSubCanvasContractTests` 强制校验）。
6. **字体与文本规范**：
   - 主菜单及二级界面统一使用思源黑体动态 SDF（`SourceHanSansSC-Bold SDF` / `SourceHanSansSC-Regular SDF`）且强制 `FontStyles.Normal`（严禁 TMP 合成粗体），严禁使用旧版 `UnityEngine.UI.Text` / `InputField`。

---

## 2. 解耦前后架构对比

### 2.1 解耦前的主要痛点
- **三向环状耦合**：`BootMenu` ↔ `BootMenuNavigator`（19 个引用，兼管路由、转场、12 个视觉控件、音频转发与成就初始化）↔ `WardrobeUI` / `CodexUI` / `BootPointerParallaxController` / `BootMenuItemEffectView`。
- **9 个平铺布尔位**：`BootMenu` 用 7 个互斥页面 `bool` + 2 个设置子弹窗 `bool` 维护显隐，新增二级页极易漏改互斥判断。
- **运行时字符串查找**：`WardrobeUI` 与 `WardrobePlayerNameView` 含 10+ 处 `Find` / `FindDeepChild`，节点改名即静默失效。
- **巨型单文件 Editor 脚本**：`BootMenuRedesignSetupUtility.cs` 膨胀至 2623 行，混杂主菜单、装扮、图鉴、字体与场景连线。

### 2.2 解耦后的清晰分层架构

```mermaid
flowchart TB
    subgraph Contracts["抽象契约与纯 C# 状态层（零 MonoBehaviour 依赖）"]
        CT["BootMenuContracts.cs\nIBootUiAudioService / IBootHoverSink\nIBootTransitionHost / BootMenuHostBindings"]
        NS["BootMenuNavigationState.cs\n页面栈状态机（含 LanRoom→Wardrobe / Settings 子弹窗）"]
        FXC["BootMainStageFxCoordinator.cs\n纯 C# 主舞台 12 动效控件协作者"]
    end

    subgraph Orchestrators["薄门面与转场托管层（保留 100% 既有场景序列化）"]
        BM["BootMenu.cs\n场景入口门面 + IBootUiAudioService\nAwake 单向 BindHost 注入回调"]
        NAV["BootMenuNavigator.cs\n转场门锁 + 协程节拍 + IBootTransitionHost\n委托 BootMainStageFxCoordinator"]
    end

    subgraph SubViews["二级界面与交互视图（仅依赖抽象接口 / Prefab 强引用）"]
        WD["WardrobeUI.cs + WardrobePaperViewRefs.cs\n+ WardrobePlayerNameView.cs"]
        CX["CodexUI.cs（暂冻结 UI，仅完成接口解耦）"]
        PX["BootPointerParallaxController.cs"]
        IE["BootMenuItemEffectView.cs"]
    end

    BM --> NS
    BM -->|"单向 BindHost 注入"| NAV
    BM -.实现.-> CT
    NAV -.实现.-> CT
    NAV --> FXC
    FXC --> CT

    WD --> CT
    CX --> CT
    PX --> CT
    IE --> CT
```

---

## 3. 核心改动文件清单

### 3.1 运行时架构与接口解耦
| 文件 | 类型 | 职责说明 |
|---|---|---|
| `Assets/Scripts/Gameplay/Boot/BootMenuContracts.cs` | 新增 | 定义 `IBootUiAudioService`、`IBootHoverSink`、`IBootTransitionHost` 与单向宿主绑定 `BootMenuHostBindings` |
| `Assets/Scripts/Gameplay/Boot/BootMenuNavigationState.cs` | 新增 | 纯 C# 页面栈状态机（复用 `BootMenuPage` 与 `BootSettingsSubModal`），取代 9 个平铺 `bool` |
| `Assets/Scripts/Gameplay/Boot/BootMainStageFxCoordinator.cs` | 新增 | 纯 C# 内部协作者，接管主界面 12 个纸艺动效控件的暂停/恢复、悬停联动、点击爆裂与整页翻页调度 |
| `Assets/Scripts/Gameplay/Boot/WardrobePaperViewRefs.cs` | 新增 | 挂于 `WardrobePanel.prefab` 根节点的 19 项强引用视图绑定组件，消除运行时 `FindDeepChild` |
| `Assets/Scripts/BootMenu.cs` | 修改 | 实现 `IBootUiAudioService`；切至 `BootMenuNavigationState`；持有 `IBootTransitionHost` 并单向 `BindHost`；100% 保留既有 `[SerializeField]` 与公开 `UnityEvent` 方法 |
| `Assets/Scripts/Gameplay/Boot/BootMenuNavigator.cs` | 修改 | 实现 `IBootTransitionHost` 与 `BindHost(...)`，保留全部既有 `[SerializeField]`（零改 `BootScene.unity`），内部委托 `BootMainStageFxCoordinator` 并兼容任意 `Awake()` 顺序 |
| `Assets/Scripts/WardrobeUI.cs` | 修改 | 改依赖 `IBootTransitionHost` + `IBootUiAudioService`；优先读取 `WardrobePaperViewRefs` 跳过名称查找；支持置顶「无配饰/取消配饰」+ 4 栏循环分页 + 页码同步（不改 `CharacterAppearanceCatalog` 索引） |
| `Assets/Scripts/WardrobePlayerNameView.cs` | 修改 | 5 项纸艺主题控件引用升级为 `[SerializeField]` 序列化强引用；保持 `characterLimit = 0` 与四阵营高对比主题 |
| `Assets/Scripts/Gameplay/Codex/CodexUI.cs` | 修改 | 去除 `BootMenu` 与 `BootMenuNavigator` 具体字段，新增接口化 `Initialize(IBootUiAudioService, IBootTransitionHost, ...)` 并保留旧重载兼容 |
| `Assets/Scripts/Gameplay/Boot/BootPointerParallaxController.cs` | 修改 | `_bootMenu` 替换为 `IBootUiAudioService`（提供 `ConfigureAudio` + `GetComponent<IBootUiAudioService>` 兜底） |
| `Assets/Scripts/Gameplay/Boot/BootMenuItemEffectView.cs` | 修改 | `BootMenuNavigator` 替换为 `IBootHoverSink`，改用 `GetComponentInParent<IBootHoverSink>()` 移除 `FindObjectOfType` |

### 3.2 拆分后的 Editor 装配工具（2623 行单文件 → 5 个专职文件）
| 文件 | 行数 | 职责说明 |
|---|---|---|
| `Assets/Scripts/Editor/BootSetupCommon.cs` | ~439 | 共享路径常量、动态 SDF 字体、切图 9-Slice 导入、Sub-Canvas、双行返回折角、通用构建辅助与 `RejectIfPlaying` Play Mode 阻断护栏 |
| `Assets/Scripts/Editor/BootMainMenuSetupUtility.cs` | ~1000 | 主界面 SO、5 个子预制体、`StartPanel.prefab`、`BootScene.unity` / `ArenaScene.unity` 接线与 Overlay Sub-Canvas |
| `Assets/Scripts/Editor/BootWardrobeSetupUtility.cs` | ~937 | `WardrobePanel.prefab` HTML 纸艺重塑，自动序列化 `WardrobePaperViewRefs`（19 项）与 `WardrobePlayerNameView`（5 项），原地复用全部既有节点 |
| `Assets/Scripts/Editor/BootCodexSetupUtility.cs` | ~228 | `CodexEntryCard` / `CodexPanel` 基础预制体装配（独立模块，当前冻结等待机制定型） |
| `Assets/Scripts/Editor/BootMenuRedesignSetupUtility.cs` | ~170 | 轻量统一菜单门面，收拢为 `EachOneCoin/Setup/MainMenu/` 下 2 个精简入口（`Apply All (MainMenu + Wardrobe + Audio)` 与 `Apply Wardrobe Only`），原有静态方法签名全部保留 |

---

## 4. 新增二级界面的标准接入指引（供后续开发参考）

后续若要新增或纸艺重塑某个二级界面（如设置、单人选图、回放或机制定型后的图鉴）：
1. **视图强引用**：在对应 `*Panel.prefab` 根节点挂独立的 `*ViewRefs` 组件，在专属 `Editor/Boot*SetupUtility.cs` 中直接序列化绑定，**不要**往 `BootScene.unity` 的控制器加内部子控件字段，也**不要**在运行时写 `FindDeepChild`。
2. **控制器接入**：
   - 在 `BootMenuPage`（如为新页面）中确认枚举值，在 `BootMenu` 通过 `navState.CanOpenRootPage` / `navState.SetPageOpen` 管理显隐与 `Esc` 退栈；
   - 播音效仅接收 `IBootUiAudioService`，转场仅接收 `IBootTransitionHost`，不在新界面脚本中持有 `BootMenu` 或 `BootMenuNavigator` 字段。
3. **测试守卫**：新增或修改带 Sub-Canvas 的预制体后，直接运行 `BootSubCanvasContractTests` 与 `BootMenuControllerDecouplingTests` 校验架构约束。

---

## 5. 自动化测试门禁与验证基线

截至 **2026-11-30 23:34**，Unity Test Runner（EditMode）实测结果：**373 通过 / 1 失败**。

### 主菜单与解耦专项测试（全部通过）
- `Assets/Tests/EditMode/BootMenuControllerDecouplingTests.cs`（4 项）：页面栈互斥、`LanRoom -> Wardrobe` 嵌套回归、`Settings` 子弹窗压栈与清理、反射断言防反向具体类依赖。
- `Assets/Tests/EditMode/WardrobePaperViewRefsTests.cs`（3 项）：非标准节点名下 `WardrobeUI` 与 `WardrobePlayerNameView` 仅靠序列化强引用运行、拆分后 5 个 Editor 工具入口齐全。
- `Assets/Tests/EditMode/BootSubCanvasContractTests.cs`（2 项）：扫描全部 Boot Prefab 与 `BootScene.unity` 子 Canvas 的 `GraphicRaycaster` 与 TMP Shader Channels 完备性。
- `Assets/Tests/EditMode/SinglePlayerAndDifficultyMenuTests.cs`（6 项）：已对齐 `StartPanel/StageBox/MenuColumn` 层级。
- `Assets/Tests/EditMode/PlayerNameWardrobeTests.cs`、`CosmeticSystemTests.cs`、`BootMenuRedesignContractTests.cs`、`AudioDefinitionTests.cs`（31 项）：全部通过。

### 唯一已知无关失败（不属主菜单范围，已保持不越界）
- `RightHudPrefabTests.Minimap_UsesGridAndMarkerTemplatesWithoutDuplicateInitialization`：期望 `(-35, 27)`、实际 `(35, -27)`。根因为局内小地图（`ArenaMinimapView.cs:134, 401`）早先迁移至左上角并将 `bottomRightOffset` 取反为 `TopLeftOffset`，旧测试断言尚未同步，归属局内 HUD 侧处理。

---

## 6. 后续低优先级演进项（非阻塞）

- **P2-A（样式单一真值）**：将散落在 `WardrobeUI`、`WardrobePlayerNameView`、`BootMenuItemEffectView` 中的四阵营色、半色调点色与卡片底/描边色收敛到 `BootMenuThemeConfig.asset`。
- **P2-B（装扮展示全数据驱动）**：若后续扩充第 5 套以上实机配饰，可将英文副标与肖像预览图层配置扩展进 `CharacterAppearanceProfile` ScriptableObject，使装扮页做到零代码扩容。
- **成就与图鉴 UI（暂缓）**：待局内玩法与成就触发机制定型后，基于已拆出的 `BootCodexSetupUtility.cs` 与接口化 `CodexUI.cs` 独立推进。
