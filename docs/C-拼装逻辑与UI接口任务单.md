# 紫禁营造师｜C 任务单 · 拼装规则、世界空间 UI 与 A 的接口

**接单人 C · 程序与界面　｜　对接人 A · 组长、Unity 集成　｜　配合人 B · 模型与界面美术**

**本轮增量**　[六阶段古建知识工单](增量任务-古建知识工单.md)列出每一步的题面、提示文案、高亮对象和成功讲解。六步均为必做，沿用第 3 节全部接口。

请独立完成从“开始营造”到“九件拼成、显示用时、重玩”的流程。**第一次交接先给 A 可编译的组件、公开接口和测试预制体**，这样 A 可以同步写摆放工具。用白模验证规则即可，不必等精模。本单是双方拟采用的首版开发约定，工程包内尚未实现这些正式类。

## 1. 谁负责哪一段

| 环节 | A 提供或执行 | C 提供或执行 |
|---|---|---|
| 工程和场景 | 发 `PalaceWorkshop-Starter-6000.7.1f1.zip`，维护包、项目设置、正式场景和生成器 | 在 `RulesTest.unity` 独立开发，不改正式场景、Packages、ProjectSettings 或验证脚本 |
| XR 与摆放 | 创建一套 XR Origin、Interaction Manager、EventSystem、XR UI Input Module，配传送与转向。读 B 的九件参照和托盘点，创建刚体、碰撞、抓取与吸附组件 | 编写并交付下文四个组件，负责运行时选择过滤、落位判定、锁定、提示、找回、重置与计时 |
| 数据与装配 | 实例化 C 的预制体，挂 C 的组件，调用 `Configure` 写入引用，保存场景。交成员姓名、UI 锚点、相机和高亮对象 | 检查引用，注册并解除 XRI 监听，提供可复用 UI 和反馈。交一张 Inspector 绑定示例 |
| 成片与文档 | 给出环境截图、集成说明、联调截图、课程 Word 模板和全组信息，完成电脑录屏 | 用 B 的美术和来源表完成 UI，整理测试证据，按模板交设计说明和打印件 |

**运行环境**　Unity `6000.7.1f1`，XRI 3.7.0，OpenXR 1.19.1，Input System 6.7.0，URP 17.7.0。PC 编辑器用 XR Interaction Simulator。可先单独打开 `Assets/TechValidation/PlacementProbe.unity`，进入 Play 后执行 `Workshop → Validation → Run Socket Check`。它验证两件物理吸附。正式规则始终按九件测试，缺美术就使用方块占位。

## 2. 双方固定的数据

组件命名空间统一用 `Workshop.Assembly`。C 定义 `PartKind`，A 按表赋值。`pieceId` 表示哪一件积木，`slotId` 表示哪个位置。两套 ID 文本相同，分别查表，区分大小写。禁止按数组顺序或场景中的 `(Clone)` 名称判断。

| step | PartKind | 积木 ID 和对应槽 ID | 阶段要求 | 该步完成时累计 |
|---:|---|---|---:|---:|
| 1 | `Base` | `Base_01` | 1 | 1/9 |
| 2 | `Pillar` | `Pillar_01`、`Pillar_02`、`Pillar_03`、`Pillar_04` | 4 | 5/9 |
| 3 | `Frame` | `Frame_01` | 1 | 6/9 |
| 4 | `Bracket` | `Bracket_01` | 1 | 7/9 |
| 5 | `Roof` | `Roof_01` | 1 | 8/9 |
| 6 | `Ridge` | `Ridge_01` | 1 | 9/9 |

**四柱可换位**　装完台基后，柱件 `Pillar_04` 可以进柱槽 `Pillar_01`。此时槽 01 已占用、柱件 04 已安装，柱槽 04 仍可接收其他柱件。用“槽 → 件”的占用表加已装件集合保证一槽一件、一件一槽。进度取实际占用数量。

## 3. A 调用的接口，由 C 交付

四个组件均继承 `MonoBehaviour`，每类一个同名 `.cs` 文件。下面是公开签名约定，按注释分属各类。类型用 `System.Action`、`UnityEngine` 以及 XRI 3.7 的 `Interactables` 和 `Interactors` 命名空间。A 和 C 先确认变更再一起改调用处。

```csharp
public enum PartKind { Base, Pillar, Frame, Bracket, Roof, Ridge }

// BuildPiece.cs   A 挂在每个可抓件根上
public void Configure(string pieceId, PartKind kind, XRGrabInteractable grab,
                      Transform home);

// BuildSocket.cs  A 挂在每个槽的根上
public void Configure(string slotId, PartKind kind, XRSocketInteractor socket,
                      GameObject hint);

// BuildManager.cs  A 在场景中只放一份
public void Configure(BuildPiece[] pieces, BuildSocket[] slots);
public void StartBuild();
public bool CanPlace(string slotId, string pieceId);
public bool OnPlaced(string slotId, string pieceId);
public void ShowHint();
public void RecallLoosePieces();
public void ResetBuild();
public event Action<int, int, int, int> ProgressChanged;
public event Action<float> Completed;
public event Action ResetPerformed;

// WorkshopUI.cs  C 挂在界面预制体根上
public void Configure(BuildManager manager, Camera eventCamera,
                      string projectTitle, string[] memberNames);
```

### 编辑模式 · A 如何接线

1. **积木**　A 建九个可抓根，各配单选 `XRGrabInteractable`、刚体、简化碰撞体和 `BuildPiece`。`home` 指向独立的 `TrayRoot/<pieceId>`，用于按世界位置和旋转找回。绝不能把随积木一起移动的子物体当回位点。
2. **插槽**　A 从 `AssemblyRoot/<slotId>` 读取目标姿态，配触发器、`XRSocketInteractor` 和底面中心的 `attachTransform`，再挂 `BuildSocket`。`hint` 是 A 提供的独立高亮子物体，默认隐藏，C 控显隐。关闭提示不能禁用槽本体。
3. **总控**　A 放置 C 的 `BuildSystem.prefab`，将两组各九个组件传给 `BuildManager.Configure`。重新生成后重新绑定。C 对空引用、重复 ID、缺件、类别不匹配给出含具体 ID 的错误并阻止开局。
4. **界面**　A 将 C 的 `WorkshopUI.prefab` 挂到正式场景，按 B 的 `SignAnchor` 对齐开场面板，指定 XR 主相机、作品名和三名成员。C 让世界空间 Canvas 使用该相机和 `TrackedDeviceGraphicRaycaster`。预制体不带第二套相机、玩家或 EventSystem。

**关键约定**　所有 `Configure` 都由 A 的编辑器生成器在 Play 之前调用。C 将入参存入可序列化字段，支持重复覆盖，避免只写运行时字典。A 负责记录预制体覆盖、标记并保存场景。C 在运行时从序列化引用重建索引，统一注册事件，禁用时成对解除。重开工程不需要手动重新拖引用。

**A 的调用示例**　下例中，两个编号为 01 和 04 的对象分别在生成各自实例时配置。它们最终能否互相匹配由 C 在玩家放手时判断。

```csharp
// 生成时分别绑定。home04 来自 TrayRoot，socket01 对准 AssemblyRoot 的柱槽 01。
piece04.Configure("Pillar_04", PartKind.Pillar, grab04, home04);
slot01.Configure("Pillar_01", PartKind.Pillar, socket01, hint01);

// 九件和九槽都生成后执行一次。memberNames 由 A 填入三名实际成员。
manager.Configure(allPieces, allSlots);
ui.Configure(manager, xrCamera, "紫禁营造师", memberNames);
```

### 运行模式 · 谁调用谁

| 调用方 → 接收方 | 约定行为 |
|---|---|
| C 的 UI → `StartBuild()` | 待开始时启动计时，显示第 1 步，开放台基。重复按开始不清空进度或重启计时 |
| C 的 `BuildSocket` → `CanPlace(slotId, pieceId)` | 新选择发生前只读判断。仅建造中、当前阶段、类别相符、槽空且件未安装时放行。未知 ID 返回 false。查询不计分、不播音效 |
| C 的 `BuildSocket` → `OnPlaced(slotId, pieceId)` | 由该槽的 `selectEntered` 唯一调用。核实真实选中关系，再验证并登记。首次成功返回 true，重复、越级、重置期间返回 false。只有 true 触发一次落位反馈 |
| UI → `ShowHint()` | 显示本题线索，同时点亮正确构件和合法空槽。四柱阶段只亮未安装的柱件和剩余空槽。换阶段、重置、完成时清除 |
| UI → `RecallLoosePieces()` | 仅找回未安装且没有被手持的件，按各自 `home` 回位并清除运动残量。进度和计时不变 |
| UI → `ResetBuild()` | 任意阶段都能重置，回到开场。先暂停规则和吸附，释放双手与槽，恢复抓取和物理设置，全部回位，清占用、提示、用时与结算标记。重玩按钮等重置完成后再调用一次 `StartBuild()` |

**避免掉件和重复计数**　由 C 在槽的 `selectFilters` 里过滤新选择。已由该槽选中的原件应继续保持有效，即使阶段已经变化。已安装件拒绝手部再次选取，同时保留原槽选中关系。不要关闭整个 `XRGrabInteractable` 来上锁。A 不再额外挂计分监听，UI 也不自行累加。快速重置时忽略上一轮延迟回调。

### C 发出的事件，A 和 UI 只订阅

- `ProgressChanged(step, placedInStep, requiredInStep, placedTotal)` 的四个参数都是整数。开始发 `(1,0,1,0)`。每次成功只发一次。前五个阶段结束时事件已指向下一步，界面先展示刚完成阶段的知识卡，再显示下一题。台基完成为 `(2,0,4,1)`，两柱完成为 `(2,2,4,3)`，四柱完成为 `(3,0,1,5)`，屋顶完成为 `(6,0,1,8)`，正脊完成为 `(6,1,1,9)`。重置回开场，显示归零，不能触发完成。
- `Completed(elapsedSeconds)` 在最后一次进度通知之后发一次，单位秒，`float`。C 停表、显示完成页、播放完成音效。A 订阅后点亮成品灯。
- `ResetPerformed()` 在全部回位后、重新允许开始前发一次。A 关闭成品灯，C 恢复开场面板。如果通过“重玩”触发，C 在重置完成后进入新一轮。

## 4. 交付物和时间

| 组内节点 | C 交付 | A 验收 |
|---|---|---|
| 12 月 28 日 | `Assets/Workshop/Scripts/` 下的枚举、四个组件与上述签名。`Assets/Workshop/Prefabs/UI/WorkshopUI.prefab`、`Assets/Workshop/Prefabs/BuildSystem.prefab`、`Assets/Workshop/Scenes/RulesTest.unity`，先用九件白模 | 能挂组件、调用 Configure，保存后重开引用不丢。A 的生成器能编译 |
| 12 月 29 日 | 三态 UI、工单、提示和知识卡，落位与完成反馈。中文字体和声音附来源 | 正式场景只保留一套事件系统，射线能点按钮，点 UI 不会误传送 |
| 12 月 30 日 | 下表实测结果、失败截图、修复记录，设计说明初稿 | 与 C 连续完成三轮，录制开场姓名、错误尝试、提示、拼成和素材说明 |
| 12 月 31 日 | `Deliverables/Report/设计说明.docx` 和打印件 | 核对模板、素材声明、真实分工、影像和最终提交目录 |

**界面清单**　开场显示作品名、全组姓名、操作说明和“开始营造”。工单显示第几步、当前进度、总件数、本步问题及“提示、找回、重置”。各阶段完成后揭晓构件名称和作用。完成页保留第六步讲解，同时显示已装 9/9、用时和“重玩”。逐字检查“柱础、斗栱、额枋、重檐、正脊、正吻”。

**设计说明**　沿用教师模板，保留评分表，填清作品名、姓名学号、分工、素材声明、设计概念、流程图、对象和组件关系、交互规则、实际截图及课程总结。向 B 收来源表，向 A 收环境和成片截图。注明网络素材与 AI 参与范围，让 A 同步写入视频。只把确实测过的设备和效果写成实测。

## 5. 联调验收表

| 操作 | 应看到的结果 |
|---|---|
| 未开始放台基，开始后先放屋顶 | 两次均不得吸附或累计。正确台基放下后累计 1/9 |
| 用柱件 04 进柱槽 01，重复上报，再尝试让它进槽 02 | 首次成功，重复和再次占位失败。累计 2/9，槽 04 仍能接收其他柱 |
| 已装三柱时试投额枋，再装最后一柱 | 三柱时拒绝额枋，四柱齐后开放。台基和柱子保持牢固 |
| 两手抢同一件、两件抢一槽、连续点击提示 | 每件和每槽最多一次有效落位，不叠加计分、提示或音效 |
| 一件掉落、一件手持、其余已有安装，先找回再重置 | 找回只动散件。重置后手和槽均释放，九件归架，成品灯灭，无残留高亮 |
| 屋顶、正脊依次就位，点击重玩，连续三轮 | 8/9 不结算，9/9 只结算一次。每轮从零开始，三轮共三次完成 |
| A 连续重新生成两次，保存、关闭、重开、Play | 引用有效，没有重复订阅、空引用或 Console 错误 |

请回传本人负责目录和配对的 `.meta`，附绑定截图、测试结果和遗留问题。无需发 Library、Temp、Logs 或本机登录配置。接口有变化时请列出旧签名、新签名和 A 需要修改的调用位置。
