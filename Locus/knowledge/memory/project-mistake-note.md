---
id: kd_builtin_memory_project_mistake_note
injectMode: full
injectAgents:
- '*'
aiEditMode: auto
maintenanceRules: |-
  - Record only verified problems, rework causes, and avoidance steps
  - Prioritize recurring pitfalls, constraints, regression points, and confirmed fixes
  - Keep each entry short and focused on one lesson or constraint
  - Keep the list within 20 items and merge duplicates regularly
  - Remove outdated issues, non-reproducible issues, and unsupported guesses
---

- PlayMode 自动化在本项目无法通过 Locus 内置测试集成执行：Unity Test Framework 为 1.1.33，而 `Packages/com.farlocus.locus` 的测试服务要求 ≥1.4（`LOCUS_HAS_UNITY_TEST_FRAMEWORK` 未定义），且 `UnityEditor.TestRunner` 为 `autoReferenced=false`。EditMode 可用 TestRunnerApi 反射运行；PlayMode 需人工在 Test Runner 运行，代理验证改用 Play Mode 内脚本直接调用被测方法，并注明“脚本实测，非 Test Runner 结果”。
- Reflection.Emit 实现 `ICallbacks` 收集测试结果时，`ArrayList.Add` 返回 int，必须补 `Pop` 否则抛 `InvalidProgramException`；`ExecutionSettings` 只有 `ExecutionSettings(Filter[])` 构造，`Activator.CreateInstance(type)` 会失败。
- 改动 `MatchRulesProtocol.Version` 会让 `NetworkMatchRulesTests` 中原有版本字面量成批失效；测试应读取 `MatchRulesProtocol.Version` 常量，只用 `Version±1` 表示不匹配版本。
- 纯代码创建（无场景/Prefab 序列化）的 `MatchCoordinator` 的 `mapDefinition` 为 null，`NetworkMatchController.ReceiveAuthoritativeRules` 会直接返回 false；写联机规则测试或验收前需显式赋值地图资源。
- Windows 下连续原子替换录像收藏元数据时曾间歇抛出“无法删除要被替换的文件”；保留 `File.Replace` 并有限重试，不以先删除目标再移动临时文件的方式回退。
