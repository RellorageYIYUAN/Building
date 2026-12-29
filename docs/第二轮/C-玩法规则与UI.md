# 紫禁营造师 · C 第二轮任务单

**负责人 C｜工单扩展、巡检、竞速、图鉴、找不同与界面状态**

`682e704` 已合入你的 `Workshop.Assembly` 脚本、`BuildSystem.prefab`、`WorkshopUI.prefab`、两段音效和 `RulesTest`。主场景仍为预览，由 A 切换。你保留首轮成果，直接扩展。以下是待开发增量，适用 Unity `6000.7.1f1`、XRI 3.7.0、世界空间 uGUI。

**建议节奏**　12 月 28 日先单测首轮，交占位面板和事件表。29 日接 A 的主场景和 B 的图片，30 日补交结果截图、测试记录和设计说明增量。

## 1. 你的文件与依赖

| 交付位置 | 新增内容 |
|---|---|
| `Assets/Workshop/Scripts/Round2/` | `R2Flow` 负责模式、事件与页面切换。竞速成绩、图鉴解锁、巡检和差异判定可分别用小类管理，避免复制 BuildManager |
| `Assets/Workshop/Prefabs/UI/Round2/R2Panel.prefab` | 根节点挂 `R2Flow`，始终保持启用，按状态切换子页。A 将其挂在扩展根并配置引用 |
| `Assets/Workshop/Scenes/R2RulesTest.unity` | 单独测试规则及界面。可用按钮模拟 A 的选中信号与首轮进度，模拟入口不得进入正式预制体 |
| `Deliverables/Report/Round2/` | 模式状态图、事件与测试记录、图鉴和成绩图、异常回退截图。合入原设计说明，不再做第二套报告 |

**不重复开发**　A 提供世界、门、灯光、分层动画、传送、选区与物体高亮。B 提供门和视觉件。你不改正式场景、生成器、XR 玩家、第一轮装配判定或成品灯。原 `BuildSocket` 仍是唯一落位上报者。第二轮不重新监听九个槽的 `selectEntered`。

**现有脚本只改接线处**　`Assets/Workshop/Scripts/WorkshopUI.cs` 已有 `Names / Tasks / Notes`、`ShowProgress`、`ShowResult`、`Replay` 和五个按钮。现状会在进入阶段时直接显示 `Notes`。按 `docs/增量任务-古建知识工单.md` 把待答问题、主动提示、成功讲解分开，图鉴读取同一份成功讲解。此处沿用首轮工单任务，不另写六套题、不另做通关音效或计时器。

**使用第一轮事件**　`ProgressChanged(step, placedInStep, requiredInStep, placedTotal)`、`Completed(float elapsedSeconds)`、`ResetPerformed()` 经 A 的 `R2World` 原样转发。原 UI 照常处理基本拼装，扩展业务只订阅转发端，不同时订阅原总控。第一轮 `Configure` 不改签名。

**与自己的首轮 UI 对接**　由 C 在运行时把同一场景中唯一的 `R2Flow` 与正式 `WorkshopUI` 配对一次。建议由 `R2Flow` 提供只读属性 `bool IsRaceMode` 和方法 `void NotifyHintPressed()`。准备、看样、计时和竞速结果页期间，首轮 UI 依据前者关闭冲突按钮和普通弹窗。后者从首轮“提示”按钮的有效点击路径调用一次，只在计时中累计。把现有 `hint.onClick` 直绑 `manager.ShowHint` 改成同一包装方法，在 `OnEnable / OnDisable` 对称增删，不保留旧直绑。附加页面打开时禁用底层“开始 / 重玩”射线，关闭后恢复。缺少扩展时走完整首轮流程。

## 2. 入口与模式互斥

- **开场**　保留作品名、三人姓名、操作说明和“开始营造”。提供“观察结构”“古建图鉴”。首次普通通关后开放“工匠竞速”和“找不同”，未解锁说明“先完成一次营造”。
- **普通搭建中**　沿用六阶段工单。允许调时辰，暂停分层、巡检、找不同和图鉴入口，避免给出答案。提示、找回、重置沿用原按钮。
- **普通结算**　先保留正脊知识卡、已装 9/9、用时与重玩。另设“入殿验收”和“更多体验”。附加菜单可收起，不遮住讲解。图鉴、找不同、分层退出时回到打开它们的页面。
- **进入新区域**　`TryTravel(Gate)` 受理后等待实际落地。门外显示“靠近门环，握住向前推”，收到 `GatePassable(true)` 改为“门已开，请选门内落点”。禁止用按钮自动开门。`Arrived(Hall)` 后才显示巡检工单。门外与殿内一直有“返回工坊”。失败留在原区，可重试。
- **互斥**　同一时间仅一个主模式接受输入。图鉴、竞速、找不同不能与巡检叠加。时辰是独立环境设置。点击切换时停止旧倒计时、清答题反馈、关闭隐藏页射线，防止回调覆盖新页。返回工坊不调用 `ResetBuild()`，原成绩一直保留。

## 3. 六项逻辑与两项空间交接

### R2-01 分层观察

进入时调用 `SetDesk(Study)`，滑条从 0 开始，值变化只调 `SetSeparation(value01)`。题目为“请拉开各层，点出托住外伸屋檐的那一层。”玩家可随时合拢退出。

| 收到 `Selected(Study, id)` | 反馈 |
|---|---|
| `Frame_01` | “这圈额枋横连四柱，再往上一层看看。” |
| `Bracket_01` | “找到了！斗栱层层向外伸，托着屋檐。”本次只记一次观察完成 |
| `Roof_01` | “你点到了屋顶。看看檐口下面，由谁托住它？” |
| 其他合法件 | “从柱头往上看，找层层向外伸出的构件。” |

退出时滑条回零，调用 `SetDesk(Normal)`。观察题不解锁图鉴，不累计拼装进度。不要每帧对滑条重复订阅。

### R2-02 可入殿、R2-03 手推宫门、R2-04 巡殿查错

进入殿内先看到完整作品。玩家点“领取查验工单”才调用 `SetInspectionFault(true)`。此时显示“这是待验副样。檐下有一处承托缺口，请先指出异常位置。”A 在教学副本隐藏整圈斗栱，缺口本身仍能被点中。

| 状态 | 玩家动作 | C 应处理 |
|---|---|---|
| 查位置 | 点 `Pillar_01` / `Roof_01` | 分别反馈“柱子还在，往柱头上方看”“瓦面完好，请看看檐口下面”。不扣原分，不重置 |
| 查位置 | 点 `Bracket_01` | 锁定位置，进入“选择修法”。尚不能显示验收完成 |
| 选修法 | 选“补横连柱头的额枋”或“补屋面顶端的正脊” | 解释对应部件作用，保留修法页，可再选 |
| 选修法 | 选“补托住外檐的斗栱” | 调用 `SetInspectionFault(false)`，显示“验收通过 · 檐下承托已恢复”，只结算一次 |
| 已通过 | 按住“看修复前”，松手看修后 | 按下切故障副样，松手、取消或失焦恢复，忽略期间的点选，不重复领奖 |

验收通过与否都能返回工坊。到达 Court 后恢复完好副本并退出巡检，不清原 9/9 与用时。巡检只考一道题，不在这里再计三处差异。

### R2-05 时辰系统

晨、午、夜共用一条世界空间 Slider，初始 0.5。`[0,1/3)` 晨、`[1/3,2/3)` 午、`[2/3,1]` 夜。连续值交给 A 的 `SetTimeOfDay`，跨档才变更文字与图标。提供“回到正午”。切换地点保留同一数值，程序同步用不触发回调的赋值方式。普通重置回午。竞速临时锁午，退出恢复之前的值。不改变游戏时间倍率或得分。

### R2-06 工匠竞速

1. **解锁和准备**　普通通关后才允许开始。先显示“开始挑战将收回九件积木，取消看样会回到开场”，确认前不动原局。保存当前时辰，设为准备态，调用 `ResetForRace()`，等到 `ResetPerformed` 后调用 `SetDesk(RaceView)`，锁正午并显示“看样 10 秒”。看样期间禁止提前抓取，取消则停止倒计时、切回 `Normal`、恢复原时辰并回到开场，不写成绩。
2. **起跑**　倒计时结束先隐藏展示模型和分层台 `SetDesk(Covered)`，置竞速中，再调用一次 `BeginRaceBuild()`。只用首轮计时器。保留件数、当前阶段序号、主动提示、找回和退赛。临时隐藏构件名称、答案与中途自动讲解，结束后可回图鉴复习。
3. **提示和计时**　沿用正式 `ShowHint()` 在同一阶段已亮时忽略重复请求的行为。首次主动请求才计一次，四柱同属一阶段，进入下一阶段后重新允许计数。悬停、找回、错误尝试、系统刷新不算提示。原 `ShowResult` 会向下取整到秒，竞速必须取原始 `Completed(elapsedSeconds)` 作为成绩，排除准备、观赏和巡检时间。普通通关不进入竞速榜。
4. **成绩**　显示本次用时、提示次数、个人最佳和“再赛 / 回工坊”。用 `floor(elapsedSeconds × 10 + 0.5)` 得到十分之一秒的整数值进行比较，用时相同则提示少者优先，完全相同保留旧纪录。举例，65.2 秒用两次提示后再跑 65.2 秒用一次，更新最佳，66.0 秒零提示不覆盖。
5. **退出**　中途退赛先撤销成绩资格，再调用 `ResetForRace()`。结算后“回工坊”同样重置到普通开场，“再赛”回到准备态，仅重置一次。退出竞速时清倒计时与临时提示，调用 `SetDesk(Normal)`，恢复原时辰、普通工单和按钮。竞速结束不能自动打开入殿任务。竞速后的普通重玩必须能照常显示知识卡。

### R2-07 古建图鉴

复用第一轮知识工单原文，每条一份内容，由工单和图鉴共读。以普通拼装的累计件数首次达到下表阈值解锁，按类别去重。不要用下一步的 `step` 直接当已完成阶段。

| 累计 | 卡片 | B 的缩略图 | 观察重点 |
|---:|---|---|---|
| 1 | 台基 | `Codex_Base.png` | 台阶与防潮 |
| 5 | 立柱与柱础 | `Codex_Pillar.png` | 四柱齐才解锁，观察柱脚 |
| 6 | 额枋 | `Codex_Frame.png` | 横连柱头 |
| 7 | 斗栱 | `Codex_Bracket.png` | 层层出挑 |
| 8 | 重檐屋顶 | `Codex_Roof.png` | 屋面排水与两层檐口 |
| 9 | 正脊与正吻 | `Codex_Ridge.png` | 两坡交汇与两端封护 |

采用六格目录、收集数 N/6、同一张详情卡、上一条、下一条和返回。未解锁格只给锁标与“完成第 N 阶段解锁”，不提前展示名称、答案或缩略图。详情只在已解锁项间翻页，空图鉴禁用翻页。重置后保留本次运行已获得的卡片。个人最佳、首通标记和图鉴只在当前应用运行期间保留，换人清除需使用开场页独立入口，不能与普通重玩混用。

### R2-08 找不同

**题面**　“左边是原样，右边有三处变化。请在右边逐一点出。”调用 `SetDesk(Compare)`。A 给右侧九个区域提供独立命中区。输入仅接收 `Selected(Difference, id)`。

| 正确 ID | 异常与首次命中反馈 |
|---|---|
| `Base_01` | 台基转了半圈。“看看前阶，它转到背面去了。” |
| `Pillar_02` | 右前柱缺失。“这里的柱位空了。” |
| `Ridge_01` | 正脊沿横向偏移。“脊端与座的位置没有对齐。” |

用本局 ID 集合去重。首次正确才调用 `MarkDifference(id)` 并显示 1/3、2/3、3/3。重复命中提示“这里已找到”，其余点“此处与原样一致”。三处齐后允许看完整对照或再来一次。重新开局先切 `Normal` 再切 `Compare`，清成绩和标记。离开回原页，不能修改原件、图鉴、主线用时与巡检完成标记。

## 4. 视觉输入与 B 的交接

B 交 `Assets/Workshop/Art/UI/Round2/` 的六张 512 × 512 缩略图，以及 `BadgeLocked.png`、`MarkerNeutral.png`、`SealPassed.png`。原底图沿用 `PanelOrder`、`PanelComplete`、`HintBox`、`KnowledgeCard`、红绿按钮三态。先用等尺寸占位。图内不写文字，核对“柱础、额枋、斗栱、重檐、正吻、验讫”。

画布按现有 1100 × 800、缩放 0.001 的世界空间面板起步，挂到指定锚点并绑定传入的 XR 相机。配置 `TrackedDeviceGraphicRaycaster`，编辑器 Point and Click 还要核对 `GraphicRaycaster`。隐藏页不得拦截射线。滑条从按下到松手不触发后方物体。不能给同一按钮同时注册 uGUI 和 XR 两套计数回调。

## A 与 C 共用接口 · R2 v1

以下为待实现的公开签名清单。**A 唯一提交** `Assets/Workshop/XR/Round2/R2World.cs` 及三个枚举，命名空间 `Workshop.Round2`。C 引用同一份类型。两张任务单附相同清单，不能各写一份同名实现。

```csharp
public enum R2Area { Court, Gate, Hall }
public enum R2Desk { Normal, Study, Compare, RaceView, Covered }
public enum R2Station { Study, Inspection, Difference }

// A 的 R2World。以下为成员签名，不是完整类定义
public void SetDesk(R2Desk mode);
public void SetSeparation(float value01);
public void SetTimeOfDay(float value01);
public bool TryTravel(R2Area destination);
public void SetInspectionFault(bool missingBracket);
public void MarkDifference(string partId);
public void ResetForRace();
public void BeginRaceBuild();
public event Action<R2Area> Arrived;
public event Action<R2Area> TravelFailed;
public event Action<bool> GatePassable;
public event Action<R2Station, string> Selected;
public event Action<int, int, int, int> ProgressChanged;
public event Action<float> Completed;
public event Action ResetPerformed;

// C 的 R2Flow，挂 R2Panel.prefab 根节点，供 A 绑定
public void Configure(R2World world, Camera xrCamera, Transform courtUI,
                      Transform gateUI, Transform hallUI);
```

- **绑定与生命周期**　A 在编辑器把新根中的世界组件、唯一 XR 相机及 `CourtUI`、`GateUI`、`HallUI` 三个等比锚点传给 `R2Flow.Configure`。引用落在序列化字段，重复配置覆盖旧引用。C 在启用时订阅、禁用时解除。A 沿用 `WORKSHOP_USE_C` 选择 `Workshop.Assembly` 或原预览类型，运行时从本轮 `WorkshopAssembly.Manager` 原样转发最后三个事件各一次。扩展逻辑只订阅这一条来源。C 的第二轮面板合入前，A 的场景生成不强依赖 `R2Flow`，以独立白模控制器测世界动作。
- **桌面与时辰**　`Normal` 恢复原参照，`Study` 独占分层副本，`Compare` 重新开始左右对照，`RaceView` 显示参照并暂时禁止抓取已归位的九件，`Covered` 隐藏参照与附加副本。离开 RaceView 立即恢复原抓取开关。切换不改任何物件姿态、槽位、进度或计时。分层值限 0～1，仅在 Study 生效。时辰 0 为晨、0.5 为午、1 为夜。晨、午、夜的范围分别为 `[0,1/3)`、`[1/3,2/3)`、`[2/3,1]`。程序回填滑条不重复触发回调。
- **区域切换**　`TryTravel` 返回 true 只表示已受理，期间禁用重复请求。被门禁拒绝返回 false，界面留在原区。已受理的请求最终只发一次 `Arrived` 或 `TravelFailed`。地垫实际跨区也走同一回报。`GatePassable` 仅在跨越开闭阈值时通知。退出优先回 Court，落地成功后再清门与故障，失败保留返回入口。
- **点选**　A 只上报一次有效 Select，传精确 ID，Hover 不计。Study 和 Difference 可点九件，Inspection 只发 `Pillar_01`、`Bracket_01`、`Roof_01`。C 只处理当前模式的信号。`SetInspectionFault(true)` 显示缺斗栱副样及三个等样式选区，false 恢复原样。`MarkDifference` 只标记确认正确的 ID，退出 Compare 时 A 清标记。
- **竞速**　C 先设“准备竞速”，再调用 `ResetForRace()`。A 只转调一次原 `ResetBuild()`。正式总控在 `Resetting` 仍为 true 时同步发重置事件，回调内不能调用 `StartBuild()`。C 收到 `ResetPerformed` 后切 `RaceView`，开始 10 秒看样。倒计时结束先切 `Covered`、进入计时态再调用 `BeginRaceBuild()`。A 标记本局为竞速后转调原 `StartBuild()`，不另起秒表。只有普通局的 `Completed` 能开放入殿，重置时 A 清入殿许可和竞速标记。退赛清标志后调用同一重置入口。取消看样切回 `Normal` 即可。普通按钮沿用原流程，不能额外触发一次。
- **首轮边界**　不改已有 `BuildPiece`、`BuildSocket`、`BuildManager`、`WorkshopUI` 的 `Configure` 签名。C 在自己的正式界面内部统一转发主动提示与竞速状态，只监听一次，A 不读按钮名称或统计分数。扩展组件缺席时普通拼装可单独运行。

## 5. 分批交付与自测

- [ ] 先单独打开 `Assets/Workshop/Scenes/RulesTest.unity`，进入 Play 后执行 `Workshop → Rules → Check RulesTest`。保留原 `Start / Hint / Replay` 路径，确认无扩展时仍能连续三轮。将结果和当前提交号发 A。

**先交界面占位和事件记录**　与 A 约定好公共类型和锚点，给 B 回传图鉴卡和定位圈显示尺寸。后交可联调的 `R2Panel.prefab`、脚本及配套 `.meta`。实测日志写清场景、操作、期望、结果和未解决问题，区分模拟事件与正式操作。

- [ ] 连续启用、禁用、重绑两次后，点击一次只触发一次。分层选错后可以改选，未答退出仍能开始普通拼装。
- [ ] 门禁拦截、传送受理后失败均保留重试或返回。开门后成功到殿内才显示领单。巡检先选错位置再选错修法，最终可修好。按住修前对照时退出也能恢复。
- [ ] 时辰从晨拖到夜，进殿、回工坊仍是夜。夜间开启竞速切到午，取消后回夜。普通重置再回正午。
- [ ] 在看样第 9 秒取消，再等 2 秒不会自动起跑。另测 10 秒看样后拼装用时 65.2 秒，榜上显示 65.2 秒。同一阶段连点提示只计一次，退赛不覆盖最佳。
- [ ] 普通进度按 `0 → 1 → 2 → 3 → 4 → 5 → 6 → 7 → 8 → 9` 走一遍，图鉴数依次为 `0、1、1、1、1、2、3、4、5、6`。重玩保留，换人归零。普通第六张知识卡与成绩仍能同时读到。
- [ ] 找不同点左侧、错处、同一正确位置两遍，仍只有 1/3。集齐退出再进是 0/3。回到普通结算时九件、用时和图鉴保持不变。
- [ ] 在 A 的正式场景跑通“普通 → 入殿 → 巡检 → 回程 → 竞速 → 普通重玩”。交给 A 可录屏操作顺序、给组长 UI 截图与验收表。不得仅靠调试按钮判定通过。
