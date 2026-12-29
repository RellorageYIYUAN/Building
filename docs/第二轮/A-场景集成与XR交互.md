# 紫禁营造师 · A 第二轮任务单

**负责人 A｜场景集成、XR 交互、世界表现与最终验收**

请先交给 C 可编译的共享接口，再用白模验证手推门与返回。你是 `Workshop.unity` 唯一保存人。以下均为拟开发内容，目录相对项目根，沿用 Unity `6000.7.1f1`、XRI 3.7.0 和 URP 17.7.0。

**建议节奏**　12 月 28 日先切正式规则、交接口与落点、接 B 的门白模。29 日接齐八项并复验重生成，30 日回归与录屏。只提交自己维护的工程和场景文件。

## 1. 只新增这些内容

| 位置 | 你的职责 |
|---|---|
| `Assets/Workshop/XR/Round2/` | `R2World` 接口与事件转接、分层展示、宫门限轴、区域传送、控光、命中区与副本表现 |
| `Assets/Workshop/Editor/Round2/` | 扩展根装配、引用重绑、检查入口。必要时在原生成器增加一次重绑调用 |
| `Assets/Workshop/Prefabs/Round2/World/` | 可反复放置的门交互外层、巡检选区、左右对照台、时辰光照引用 |
| `Assets/Workshop/Scenes/Workshop.unity` | 唯一正式场景。先在 `R2WorldTest.unity` 验证，再合入 |

沿用原玩家、XR 相机、交互管理器、EventSystem、七块传送面和 `Teleport` 第 31 层。`GeneratedWorkshop` 保持九件九槽，`ManualDecor` 继续留给手摆。你不重写计分和 UI，不制作 B 的精模，不把巡检对象塞入原件数组。

## 2. 先定主场景边界

```text
WorkshopExtensions                       A 持久根，局部缩放 1
├─ World                                 R2World 与控制组件
├─ Desk                                  Study、CompareLeft、CompareRight，按需显示
├─ Visit                                 可进入区域，根缩放 1
│  ├─ Gate                               门、门外落点
│  ├─ HallVisual                         只放大视觉副本
│  └─ WalkAndInspect                     台面碰撞、落点、巡检命中区
├─ Anchors                               CourtUI、GateUI、HallUI
└─ R2Panel                               C 的预制体实例
```

1. 新根在 `GeneratedWorkshop` 外，先读取当前 `WorkshopAssembly.Manager`、`Courtyard/Sun`、两盏宫灯、展示用 `AssemblyRoot` 和 XR 相机。每次生成替换成功后重绑。按相对路径查找，避免新旧同名参照混淆。重跑覆盖自有对象，禁止复制第二套玩家、总控或面板。
2. 原 `WorkshopLayout` 校验视觉件的组件类型。禁止往 B 的 `PalaceReference`、`TrayRoot`、`Lantern` 源文件写交互脚本。新增逻辑和碰撞加在扩展实例外层。点选必须携带对象所属区域。
3. 三个 UI 锚点方向对准对应玩家落点，局部缩放 1，初始按离眼约 1.5～2 m 调整。A 传入唯一 XR 相机，C 控制面板显隐。`WorkshopSetup` 只为自己的子画布补模拟器射线组件，扩展面板必须另验鼠标点按与手柄射线。
4. **先切换已到位的首轮组件。** `682e704` 已有 `Assets/Workshop/Scripts/`、`Prefabs/BuildSystem.prefab` 和 `Prefabs/UI/WorkshopUI.prefab`，后两项相对 `Assets/Workshop/`。当前 `Workshop.unity` 仍为 `PreviewUI`。让 C 先单测 `RulesTest`，A 检查当前构建目标的脚本定义符号，启用 `WORKSHOP_USE_C` 后等编译完成，退出播放模式执行 `Workshop → Integration → Generate Workshop`。核对日志出现 `provider Workshop.Assembly`、主场景单一总控和正式 UI、无活动的 `PreviewUI`。保留预览源码。先验原三轮，再接第二轮。不要往预览脚本里继续写功能。
5. 由 B 提供门的视觉白模，你只交门交互外层。C 的第二轮面板未交时用测试场景的临时按钮联调，正式生成器不依赖尚未出现的类型。

## 3. 分模块施工

### R2-01 分层尺

复制 `PalaceReference/AssemblyRoot` 下九件纯视觉到观赏台。分层副本启用时暂藏原展示视觉，退出恢复。不移动原物件、home 或 Socket。

| 级数 | ID |
|---:|---|
| 0 | `Base_01` |
| 1 | `Pillar_01`～`Pillar_04` |
| 2 | `Frame_01` |
| 3 | `Bracket_01` |
| 4 | `Roof_01` |
| 5 | `Ridge_01` |

缓存每件原始局部姿态。`localY = y0 + 层级 × 0.06 m × value01`，保留 X、Z、旋转和台基 −20 mm 的前移量。九件分别提供能随层移动的选区，框和斗栱的中心留空。C 点选判题，答对后通过面板反馈，A 让选中的构件短暂显色。原材质需可恢复。

### R2-02 放大样殿与区域切换

- 复制本轮已拼好九件的纯视觉，按已完成槽位的**局部就位姿态**复原，四柱交叉时取实际占用件。也可用已验证等价的完成参照校对。不得克隆刚体、抓取与计分脚本。现版无外观自定义，入殿只在正常完成后开放。
- 先在现有 7.2 × 6.4 m 小院外试放，建议样殿中心 `(0,0,32)`，面向 −Z。只对 `HallVisual` 试用 25 倍。0.60 m 宽、0.40 m 高的展件约变为 15 × 10 m，柱高约 3.30 m，台基顶面约 Y=1.10 m。它是教学样殿，按近看效果校正，不能称实测复原。
- 门可作样殿前的独立院门，门外、门内、柱间、檐下设置落脚位置。门地面按实际地坪定高，柱间点按台基顶面定高。跨高度用传送，不用连续行走。新落点都在扩展根，复用原层与传送服务。
- `Court → Gate` 只在普通通关且玩家主动操作时受理。禁止从小院跨区直达殿内。门未打开时真正禁用门内所有传送组件和射线目标。放开门禁后由玩家自行选点。区域外的远距离射线不能越界。`Gate/Hall → Court` 随时可用，返回原工坊安全落点。移交玩家时不缩放头显、不强制旋转镜头。
- 先落地再切区域表现，不要在脚下撤掉地面。传送失败留在原区，不锁住 UI。返回时无条件恢复原有可玩区域。完成前后的工坊成绩不能变化。

### R2-03 必须亲手推的宫门

**B → A**　`Assets/Workshop/Prefabs/Art/Round2/PalaceGate.prefab`。根在门洞底面中心，玩家从 −Z 向 +Z 看。净洞宽 1.60 m、高 2.60 m。`Frame` 固定，`LeafPivot` 位于局部 `(-0.80,0,0)`，下含 `Leaf`、`HandleAnchor`、`PushAnchor`。门环随扇。下面参数为白模首测值。

1. A 在实例上配置固定框碰撞与门扇简化碰撞，侧轴仅允许绕局部 Y 转。握持区放在门环或推板附近，要求近手触发再选择，拒绝远射线按一下自动开。左右手均可推，同一时刻只跟随一只手。
2. 采用课件 12 的手柄驱动铰链思路。记录抓取时手部局部位置和当前角度，向内推时只取推进分量。可试用 0.35 m 行程对应 75° 的助力映射，便于固定站位。限制开度 0～95°，从左轴往 +Z 开，Unity 局部 Y 为负角。反向手势可回推，松手保持，再抓从原角继续。
3. 开到 65° 发一次 `GatePassable(true)`，回到 55° 或更低再锁并发 false，中间保留前态。转轴与抓取区不能脱离门扇。关闭时不得把已入殿的玩家困住，返回工坊始终可用。玩家返回后再归零。
4. 实测握点可达性。助力推门时手与门环位置可能有偏差，避免因离开初始触发区提前失去选择。无持续移动时以门外落点可完成一次推门为准。

### R2-04 巡殿与 R2-08 找不同

- **巡殿**　先展示正确样殿，收到 C 的故障请求后仅隐藏巡检副本的整圈 `Bracket_01`。在柱身、檐下缺口、屋面分别设置独立等样式标记，返回 `Pillar_01 / Bracket_01 / Roof_01`。缺失件和选区不能是同一棵被停用的子树。C 确认位置和修法后恢复斗栱。
- **找不同**　两份桌面副本并排，左标准、右可点。建议单座用 0.65 倍，中心间距 0.46 m，另用独立对照台或适当加宽，不与真实案台重叠。右样台基绕自己底心转 180°，右前柱 `Pillar_02` 隐藏，正脊 `Ridge_01` 沿局部 +X 移 0.06 m。异常位移按原模型局部米数计算。右侧九个区域都可点，缺柱保留空位选区，正脊选区跟着偏移。左侧不发事件。
- 仅 C 能判定命中。`MarkDifference` 按精确 ID 亮标记，不先公开其他答案。清场时从缓存姿态恢复全部属性。两种玩法不能互相改变模型。鼠标、手柄均需能点中细小目标，检查透明碰撞体是否遮住后排。

### R2-05 时辰与 R2-06 竞速、R2-07 图鉴配合

用原 `Sun` 缓存的中午方向、强度、颜色作为归零值。滑条在 0、0.5、1 三个关键点间插值，晨为暖斜光，午为原值，夜为低亮冷光。进入夜档时两盏宫灯换 B 的 `LanternNight.mat`，离开恢复原材质。样殿复用同一主光，控制同时活动的灯具。不得改 `CompletionLight`、UI 材质或场景全局时间倍率。

看样时 `RaceView` 暂停原件抓取，保留参照，结束或取消后恢复。竞速时 C 要求 `Covered` 隐藏全部成品参照和侧台，保留实际可抓九件、合法槽、找回与主动提示。图鉴由 C 使用 B 静态图，不新增相机。竞速结束、取消、普通重玩都要检查参照与光照恢复。A 只提供技术能力，规则归 C。

**B → A 的其余文件**　`Assets/Workshop/Art/Round2/Lighting/LanternNight.mat` 只替换约定灯罩材质槽。`Assets/Workshop/Art/UI/Round2/MarkerNeutral.png` 用于巡检三个标记。若 B 补交 `EaveLiner.prefab` 或 `RoofUnderlay.prefab`，按原模型尺度放进 `HallVisual`。斗栱的附属补件必须随缺件状态一起隐藏。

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

## 最后交付与验收

- [ ] 第一批回传公共类型、锚点层级、已绑定门白模的交互外层、门外与柱间落点。B 的图和模型未到时先用方块及文字占位。C 的第二轮面板未到时不算正式界面通过。
- [ ] 门没开时逐一瞄准所有内区落点，均不能进入。左右手分别推一次，松手停住、再次推开，跨过阈值才能传送。关门后回程可用。
- [ ] 连续拉尺十次归零，模型不漂移。天色从午到夜再回午，原亮灯不变。巡检恢复后两模型对照的差异仍正确。
- [ ] 连续生成两次、重开场景，仍是单玩家、单总控、生成区九件九槽七落点。扩展预制体引用及太阳、宫灯随新根重绑。跑 `Workshop → Integration → Run Three Rounds`，另测进出各玩法时重置与重玩。
- [ ] `WorkshopInputCheck` 依赖 PreviewUI 路径，`WorkshopPlayCheck` 在正式分支直接调用方法。正式版另做真实按钮、滑条、选区和门环测试，保存 Console 与录像。
- [ ] 用同机同视角记录原场景、放大殿、双模型三处帧时间与三角面变化。整殿九件约 133,492 三角面，优先关闭不在当前模式的副本和阴影。提交实测值，未上机不写头显成绩。
- [ ] 交本人的脚本、预制体、主场景和配套 `.meta`，附操作顺序、日夜对照、门禁和修复录像、遗留项。与 C 核对成绩，向 B 交展板截图。
