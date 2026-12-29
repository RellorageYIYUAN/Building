# 紫禁营造师 · C 第二轮交付（玩法规则与 UI）

> **2026-12-30 更新**　第二轮验收提出的 C 线修复（传送中重玩防护、积木本体提示高亮、成功卡一次性揭晓、开门重绑、巡检反馈、双指针对照、竞速文案、按钮禁用态）已完成并复验，B 的正式图鉴/锁标/验讫印已接入正式面板。最新结论、文件与证据见 [第二轮修复验证-20261230](第二轮修复验证-20261230.md)；下文为 12 月 28 日首批交付原文，其中“B 美术未到货”“真机未测”等状态以新记录为准。

**范围**　`docs/第二轮/C-玩法规则与UI.md` 的 C 侧全部内容：分层观察、巡殿查错、工匠竞速、古建图鉴、找不同、时辰控件、界面状态与互斥、`WorkshopUI` 知识工单接线。A 的 `R2World`、宫门、展台、灯光、传送、命中区与主场景不改写；B 的模型、贴图与缩略图不改写。

**结论**　C 侧实现完成。离线规则/UI 自动验收、首轮 `RulesTestCheck` 回归、六阶段知识工单实拍检查均通过。B 的正式 Round 2 UI 美术尚未到货，图鉴/验讫/锁标使用同尺寸灰底占位；A 已在其主场景用模拟手柄与鼠标跑通与本面板的联调（见[测试记录](测试记录.md)第 4 节）。

| C 交付 | 位置 | 说明 |
|---|---|---|
| 运行期规则与界面 | `Assets/Workshop/Scripts/Round2/` | `R2Flow.cs`（根节点总控与面板）、`WorkshopKnowledge.cs`（工单/图鉴共读文案）、`R2Codex.cs`、`R2RaceLedger.cs`、`R2WorldPort.cs`、`R2HoldButton.cs` |
| 仅测试场景使用的模拟端 | `Assets/Workshop/Scripts/Round2/Testing/` | `R2MockWorld.cs` 实现 `IR2WorldPort` 并模拟 A 的守卫；`R2OfflineConsole.cs` 运行时生成调试台。**不进入 `R2Panel.prefab`，不被主场景引用。** |
| 独立 UI 预制体 | `Assets/Workshop/Prefabs/UI/Round2/R2Panel.prefab` | 根节点挂 `R2Flow`，常启用；世界空间 1100 × 800、缩放 0.001；13 个可切换子页/控件。含配对 `.meta` |
| 占位美术 | `Assets/Workshop/Prefabs/UI/Round2/Placeholder/` | 六张 512 × 512 灰色图鉴占位、锁标、验讫印、C 自绘的晨/午/夜图标（均为 PNG + `.meta`） |
| 独立测试场景 | `Assets/Workshop/Scenes/R2RulesTest.unity` | 相机、三个世界锚点、`R2Panel` 实例、`Sandbox`（模拟世界）、右侧离线联调台、单一 EventSystem/XRUIInputModule |
| 编辑器生成与验收 | `Assets/Workshop/Editor/Round2/` 中 C 的六个文件 | `R2PanelBuilder.cs`、`R2RulesTestScene.cs`、`R2FlowBatch.cs`、`R2RulesCheck.cs`、`R2BaseUiCheck.cs`、`R2PanelCapture.cs`（同目录其余 `R2*` 为 A 的文件） |
| 首轮 UI 增量 | `Assets/Workshop/Scripts/WorkshopUI.cs`、`Assets/Workshop/Prefabs/UI/WorkshopUI.prefab` | 公开 `Configure` 与原有页面/按钮名不变；拆分问题/主动提示/成功讲解；新增 `ResultCard` 子物体承载结算长文案 |
| 本目录 | `Deliverables/Report/Round2/` | 本说明、[模式状态图与事件](模式状态图.md)、[测试记录](测试记录.md)、`Evidence/` 26 张实拍与归档日志 |

## 1. 运行与复现

Unity `6000.7.1f1`。Play 前请确认编辑器不在播放状态。

| 目的 | 操作 |
|---|---|
| 手动看界面/规则 | 只打开 `Assets/Workshop/Scenes/R2RulesTest.unity`，Play。左侧为 `R2Panel`，右侧深色“离线联调台”可模拟首轮进度、点选、开门与传送结果。也可直接点面板上的入口按钮。 |
| 重建预制体 | 菜单 `Workshop → Round 2 → Build R2Panel`，或批处理 `-executeMethod Workshop.Round2.Editor.R2FlowBatch.BuildPanel`。会重新生成占位图、更新 `R2Panel.prefab`，并确保 `WorkshopUI.prefab` 含 `ResultCard`。 |
| 重建测试场景 | 菜单 `Workshop → Round 2 → Generate R2RulesTest`。只重建 C 的 `R2RulesTest.unity`。 |
| 自动验收（离线） | `Unity.exe -batchmode -projectPath E:\dev\building -executeMethod Workshop.Round2.Editor.R2FlowBatch.CheckSandbox -logFile Logs\C-R2-Rules.log`（约 1 分钟，含三段真实 10 秒看样与取消后等待）。看 `[R2] RULES_PASS`。 |
| 首轮回归（无扩展） | `-executeMethod Workshop.Round2.Editor.R2FlowBatch.CheckLegacyRules`，运行原 `RulesTestCheck.Run()`，看 `C_RULES_PASS`。 |
| 知识工单与首轮界面 | `-executeMethod Workshop.Round2.Editor.R2FlowBatch.CheckBaseKnowledge`，在真实 `RulesTest.unity` 中移动真实刚体逐件落位并截图，看 `BASE_UI_PASS`。 |
| 重拍面板截图 | `-executeMethod Workshop.Round2.Editor.R2FlowBatch.CaptureSandbox`，输出到 `Deliverables/Report/Round2/Evidence/`。 |

批处理入口不带 `-quit` 的由脚本在 Play 结束后 `EditorApplication.Exit`；单独构建预制体使用 `-quit`。

## 2. 与 A、与首轮 UI 的契约

- `R2Flow.Configure(R2World world, Camera xrCamera, Transform courtUI, Transform gateUI, Transform hallUI)` 与任务单签名一致；A 已可在生成器用反射或直接调用。引用落在序列化字段，重复配置覆盖旧引用；运行期重配会先解除旧订阅再绑定。
- `R2Flow` 只通过 `R2WorldPort` 转发调用 A 的 `R2World`；进度、完成、重置只订阅 A 转发来的三条事件，不监听槽或 `BuildManager`。启用时订阅、禁用时成对解除，`OnEnable/OnDisable` 可重复循环（自动验收含两次禁用/启用与两次重配）。
- 对外只读/对接面：`IsRaceMode`、`IsRaceTiming`、`BlocksBaseInput`、`RaceHintCount`、`TimeValue`、`CurrentArea`、`Mode`、`UnlockedCards`、`FirstClear`、`HasBest/BestTicks/BestHints`，以及 `NotifyHintPressed()`。
- `WorkshopUI` 运行时在同一场景寻找唯一 `R2Flow` 配对一次：`AttachFlow/DetachFlow` 对称订阅 `ViewChanged`。`hint.onClick` 不再直绑 `manager.ShowHint`，统一走 `RequestHint()`：先调用原 `ShowHint()`，再通知 `R2Flow`；是否计数由 `R2Flow` 按“仅计时中、每阶段一次”判定。四柱同一阶段；悬停、找回、错误尝试、系统刷新均不经过此调用。
- `R2Flow.BlocksBaseInput` 为真时，`WorkshopUI` 关闭根 `CanvasGroup.blocksRaycasts` 并把首轮“开始/重玩”目标图形的 `raycastTarget` 置假，关闭附加页后恢复。竞速非计时阶段整张首轮画布停用；计时阶段首轮画布只显示竞速 HUD（隐藏构件名称、自动讲解与普通重置，保留进度/题目/提示/找回），退赛由 `R2Flow` 的“退赛”按钮承担。缺 `R2Flow` 时 `WorkshopUI` 走完整首轮流程。
- `R2Panel` 是**自包含的浮动世界空间面板**，绘制在 A 给的 `CourtUI/GateUI/HallUI` 锚点（每帧 `LateUpdate` 对齐）。开场/结算的体验入口是面板自己的完整页，不覆盖主场景牌面文字；“开始营造/重玩/提示/找回/重置”仍在首轮 `WorkshopUI` 上。

## 3. 已知边界与待办

1. **B 美术未到货（截至 2026-12-28 20:27）**　`Assets/Workshop/Art/UI/Round2/` 没有 `Codex_*.png`、`BadgeLocked.png`、`SealPassed.png`。`R2PanelBuilder.Art()` 会优先读取该目录的真实 Sprite，不存在时使用 `Placeholder/` 灰底占位。到货后重跑 `Build R2Panel`（随后 A 重生成主场景以记录新引用）即可替换，无需改代码。`MarkerNeutral.png` 由 A 直接使用，不在 C 面板内。晨/午/夜小图标是 C 自绘的可用图形，不在 B 的交付清单内。
2. **真机未测**　本机为 Windows 编辑器与 XR Interaction Simulator；没有 Android/Quest 构建、真机手柄或头显帧率数据。C 的离线验收用 `R2MockWorld` 模拟 A 的事件与守卫，不等价于真实物理；真实 `R2World` 的联调证据见 A 的运行日志与 `Deliverables/Report/Evidence/Round2-A/`。
3. **最终录屏需 A 复跑**　A 的 `Logs/R2-Panel-Snapshot4.log` 已在本面板上通过按钮、滑条、点选与实际推门/巡检/竞速回程（`WORLD_PASS`）。之后 C 仅做了运行期视觉可读性打磨（图鉴格底板、紧凑文字、首轮成功/结算卡底板），未改序列化字段、预制体根对象 fileID 或事件契约；归档时已核对 `Workshop.unity` 对 `R2Panel.prefab` 的 4 个实例覆盖目标在重建后全部存在。最终主场景回归与录屏由 A 在其唯一写入的场景内完成。
4. **编译告警**　Unity 生命周期分析器对 `R2PanelBuilder` 的静态缓存给出 UAL0010/UAL0013 提示（编辑器生成器，不影响运行）。未改其他同学的告警或代码。
5. **单次运行内记录**　首通标记、六张图鉴、竞速最佳只在本次应用运行内保存于内存；不写磁盘、无账号与排行榜。开场独立“换人”清除三项；普通重玩/重置/退赛/取消看样都不清除。退出应用即清空。
