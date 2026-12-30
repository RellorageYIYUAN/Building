# 《紫禁营造师》第三轮联调与验收

Unity 6000.7.1f1 · [正式工坊](../../../Assets/Workshop/Scenes/Workshop.unity) · [独立验收场景](../../../Assets/Workshop/Scenes/R2WorldTest.unity) · [步行入殿录像](Gate-walk.mp4) · [推门专项日志](Gate-walk.txt) · [早期回归记录](Results.txt)

本轮以第二轮验收的八条反馈为准。正式场景已保存，可以直接打开进入 Play。模拟输入、玩法规则、主场景重开均通过。实机舒适度和独立构建仍待验证。

## 开场信息牌

[玩家初始视角](FirstLook.png) · [录屏全景](Opening.png) · [作品与成员](Sign.png) · [两块分工牌](Team.png)

主牌写明《紫禁营造师》和五名成员的姓名。右侧两块分工牌按《紫禁营造师》项目思路汇报第 5 页列出职责与产出。打开图鉴或开始营造后，两块分工牌自动收起，回到开场恢复显示。它们没有碰撞体，也不接收鼠标或手柄射线。

| 分工 | 成员 | 负责内容 | 产出 |
|---|---|---|---|
| 场景与美术 | 朱文博、李智仁 | 场景搭建、构件模型、材质灯光、UI 视觉 | 可运行场景、统一风格素材包 |
| 交互开发 | 姚远、王重惟 | XR Origin 配置、传送、抓取、插槽、铰链 | 核心拼搭玩法跑通 |
| 系统与 UI | 何承烨、王重惟 | UI 面板、进度逻辑、滑条、音效与结算 | 完整流程闭环 |
| 文档与测试 | 姚远、何承烨 | 方案与报告撰写、功能测试、bug 修复、录屏 | 说明文档、演示视频、测试记录 |

## 按玩家路径复验

1. 进入正式工坊，聚焦 Game 视窗。模拟器默认使用第一人称模式，WASD 带动头显和双手。若只移动了手柄，按 Tab 切回行走。若按过 H 单独控制头显，再按一次 H 恢复上一模式。看地上的脚印，普通射线悬停后按 T，或在 Point and Click 模式用鼠标左键点脚印。原有的按住 I 瞄准、松开传送仍可用。
2. 射线抓取远处积木并保持 G，向下滚拉近，向上滚推远。松开鼠标右键再滚动，以免模拟器正处于视角控制。点提示，检查金线是否只包住目标轮廓。换到黄昏、夜晚，观察宫灯照到的地面和构件。
3. 打开“观察结构”，等展台到达前排，点斗栱。切到“找不同”，依次找出三处差异。退出时观察两台复位，成品和槽位应一起移动。
4. 普通营造完成后点“入殿验收”。抵达后保持默认朝向，右手靠近铜环或推板，按住 G 再轻按 W。门扇开始转开就可松开 G，持续按 W 穿过门洞，沿中央石阶到亭内。用 S 下台阶。门内脚印仍可传送。完成巡检后返回，桌面应仍是 9/9。

## 宫门专项复验

原门环转动幅度大于手柄行程，原地松手后很难再抓住。门前落点到阻挡线仅有 12 厘米，旧开门行程却约需 30 厘米。原测试每次都会把模拟手重新放到转动后的门环，入殿又直接使用了传送。

现在按手柄相对 XR 原点的位移计算推进量。近握时，前推不足约 4 厘米，门环随手小幅移动，可在原位重新握住。推足后约 0.62 秒转到 95°，松手不再卡在半途。65° 放行、55° 重新锁定，关门时仍不能通过门侧或脚印绕行。石阶按连续高度过渡，巡检面板会随步行分段更新位置。

正式场景的专项用例在默认出生点使用模拟器的真实输入绑定，直接按 G 和 W，不重设手柄位置。另在独立场景检查微推松手再握、推板回拉和贴门推开。见[门扇控制](../../../Assets/Workshop/XR/Round2/R2Gate.cs)、[步行边界](../../../Assets/Workshop/XR/Round2/R2WalkBounds.cs)和[输入用例](../../../Assets/Workshop/Editor/Round2/R2InputCheck.cs)。

## 八项反馈和验证证据

| 编号 / 优先级 | 修改与边界 | 本轮核验 |
|---|---|---|
| 1 · P0 穿墙、坠落、绕门 | 启用半径 0.18 米的角色碰撞体，按头显脚下投影纠正 XR 原点，限制庭院、桌架、门前和亭台范围，越界恢复地面高度。门两侧补墙，65° 放行，回到 55° 重新锁定，最大 95°。玩家实体采用碰撞体，没有新增可见全身模型。 | `BODY_PASS`、`CLEARANCE_PASS`、`GATE_PASS`，锁门时三个内区落点均禁用。[关门](Closed.png) · [推开](Open.png) |
| 2 · P0 落点难点 | 地垫显示脚印，区分常态、悬停和按下。普通射线、鼠标、原传送操作共用门禁。庭院和殿内命中直径分别约 0.76、0.92 米，不能穿过桌墙点击。 | `DIRECT_PAD_PASS`、`MOUSE_PAD_PASS` 命中外圈，`INPUT_PASS` 验证原传送。[门内落点](Hall.png) |
| 3 · P1 展台难接近 | 约 1.15 秒错位交换，交会时短暂缩到 55% 避让，两端恢复原尺寸。退出复位，槽、成品和灯随工作台移动。 | 前排能点斗栱及三处差异，换位和复位均保持 9/9。[观察](Study.png) · [找不同](Compare.png) · [找齐](Found.png) |
| 4 · P1 悬空外景 | 将约 48 × 48 米的庭院、游廊、门楼、荷塘和远山接入场景。外围为固定布景，活动区仍限工坊、门前和亭台。外景来自 [3DAssets.dev 的 CC0 素材](https://3dassets.dev/packs/imperial-china-palace-and-garden)，来源页标注 AI 生成。 | [外围全景](Grounds.png) · [来源、加工和重建说明](../../Art/Round3/README.md)。已有离线网格，正常游玩无须下载。 |
| 5 · P1 昼夜差异 | 时辰同步驱动主光、环境光、天空、窗纸和近处暖光。两盏工坊灯、两盏门灯补光，夜间保留工作面照明。 | 调节时辰滑条，检查三档实际渲染和夜间门前可见性。[正午](Noon.png) · [黄昏](Dusk.png) · [夜晚](Night.png) |
| 6 · P1 提示遮盖材质 | 用独立描边着色器和 URP 相机渲染回调绘制金色边缘。仅提示未安装的目标件，保留原贴图。 | [四柱轮廓](Outline.png)，另验证六阶段提示、共享材质和重置清理。 |
| 7 · P1 远抓调距 | 只对模拟器的远抓锚点应用滚轮偏移，每格约 0.12 米，范围 0.24 至 5 米。 | `WHEEL_PASS` 实测 2.269 → 2.149 → 2.269 米，随后连续三轮完成 27 次安装。 |
| 8 · P0 入殿和进度 | 首次成功抵达宫门时，让放大的亭子覆盖工坊中心，撤去旧院墙与铺地。工作台、九件积木、槽位和成绩沿用原对象。抵达失败不切换。返回、重玩、竞速保留本次运行的亭内布局。退出 Play 或重启后不会恢复这次布局。 | [亭子](Pavilion.png) · [故障](Fault.png) · [修复后](Repaired.png) · [返回新工坊](NewHome.png)。`RESULT_PASS` 核对换台、失败、重试、返回时的 9/9、计时和重置次数。 |

## 可复现的检查

使用独立项目副本运行 Unity 批处理。最终比对 `Assets`、`Packages`、`ProjectSettings` 共 1,187 个文件，内容与工作区一致。最后一次检查直接打开磁盘上的正式场景，未重新生成。以下方法均由 Unity 的 `-batchmode -projectPath` 和 `-executeMethod` 执行，进入 Play 后自行退出。录屏与截图需要图形设备，运行时不要加 `-nographics` 或 `-quit`。

| 日志段 | 执行入口 | 通过依据 |
|---|---|---|
| run5 | `Workshop.Integration.Editor.R2Batch.CheckWorkshop` | 重建并重开主场景，普通营造、巡检和竞速完成 |
| sandbox | `Workshop.Integration.Editor.R2Batch.CheckTest` | 生成并重开独立验收场景，完成世界交互检查 |
| rules | `Workshop.Round2.Editor.R2FlowBatch.CheckSandbox` | 玩法、图鉴、竞速记录、重置与重新加载通过 |
| final-knowledge | `Workshop.Round2.Editor.R2FlowBatch.CheckBaseKnowledge` | 281 项断言通过，覆盖六阶段知识、成功卡、提示与清理 |
| saved | `Workshop.Integration.Editor.R2Batch.CheckSavedWorkshop` | 已保存场景直接运行，普通与竞速均为 9 件，巡检 3 处 |

`WORLD_PASS` 中的 `failures=1` 是用例主动注入的一次抵达失败，随后的重试、门禁与返回均通过。[早期巡检录像](Gate-and-inspection.mp4)走的是传送路线。新版录像含实际模拟步行路径，画面按 24 fps 采样，播放时长不代表真实行走用时。自动拼装的计时不能作为玩家竞速成绩。编辑器帧耗时也不能作为头显性能数据。

## 代码定位与剩余风险

- [移动边界](../../../Assets/Workshop/XR/Round2/R2WalkBounds.cs)、[射线和滚轮](../../../Assets/Workshop/XR/Round2/R2RayControls.cs)、[入殿与场地切换](../../../Assets/Workshop/XR/Round2/R2Travel.cs)、[换台](../../../Assets/Workshop/XR/Round2/R2DeskSwap.cs)
- [时辰照明](../../../Assets/Workshop/XR/Round2/R2Lighting.cs)、[轮廓控制](../../../Assets/Workshop/Scripts/PartOutline.cs)、[轮廓着色器](../../../Assets/Workshop/Scripts/Resources/WorkshopPartOutline.shader)、[宫苑导入](../../../Assets/Workshop/Editor/Round2/PalaceGroundsBuilder.cs)
- [场景生成](../../../Assets/Workshop/Editor/Round2/R2WorldBuilder.cs)、[回归入口](../../../Assets/Workshop/Editor/Round2/R2Batch.cs)、[输入用例](../../../Assets/Workshop/Editor/Round2/R2RayControlsCheck.cs)、[世界交互用例](../../../Assets/Workshop/Editor/Round2/R2WorldCheck.cs)
- 模拟器已覆盖步行和传送两条路线，尚未测试真实头显及独立构建。实机复验重点为贴墙探身和上下台阶时的视角舒适度、双眼描边、夜间文字可读性和外围建筑的 GPU 开销。
- 修改过的脚本通过 Git 空白检查。两份 Unity 场景的空字段保留 Unity 自动生成的行尾空格，未手工改写已验收的序列化结果。
