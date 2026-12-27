# 紫禁营造师 · A 工程集成与场景联调

本页对应[三人分工单](三人分工单.md)。Unity 6000.7.1f1，URP 17.7.0，XRI 3.7.0。入口是 [Workshop.unity](../Assets/Workshop/Scenes/Workshop.unity)，已列为首个启用的构建场景。两件测试留在原来的 [PlacementProbe](环境复验.md)。

本次保存的场景使用 B 的 [PalaceReference](../Assets/Workshop/Prefabs/Art/PalaceReference.prefab)、[TrayRoot](../Assets/Workshop/Prefabs/Art/TrayRoot.prefab) 和全部 13 类视觉件。同步给组员时请一并带上 `Assets/Workshop/Art/Parametric/`、`Assets/Workshop/Prefabs/Art/` 及其 `.meta`。缺少这些资源的副本需要重新生成，才会改用白模。C 的规则、工单和姓名仍用临时版本。

## 开始一轮

只打开 Workshop，按 Play，点一下 Game 视窗。用射线点开场牌的“开始营造”。先放左架前排台基，再取任意四柱。额枋、斗栱、重檐顶和正脊从右架取。靠近合法槽时松开握持。第八件仍显示工单，安好正脊后亮灯结算。

| 模拟器操作 | 本机绑定 |
|---|---|
| 鼠标操作右手 | 开场默认右手。鼠标移到按钮上，等射线对准后左键单击。对准积木时按住左键抓取，松开释放。 |
| 头显、左手、右手姿态 | `H`、`[`、`]` 切换，按模拟器当前模式移动或旋转 |
| 右手握持、扳机 | `G`、`T`，松开握持后入槽 |
| 左手握持、扳机 | 按住 `Shift` 再按 `G`、`T` |
| 传送、分段转身 | 主轴模式下按住 `I` 指向地垫，松开传送。`J`、`L` 转向，单次 45° |

左键依赖模拟器的 Point and Click 模式。若刚用 `H` 切到头显，按 `]` 切回右手控制器。操作按钮时松开鼠标右键。右手也可以用 `T` 直接按扳机。

模拟器设为 `EditorOnly`。本机沿用 PC 模拟器配置，未开启 OpenXR 自动初始化。直接构建 Windows 播放器不会携带编辑器模拟器。

| 开场与左右取件区 | 正脊落位后 |
|---|---|
| ![开场](Workshop-Opening.png) | ![完成](Workshop-Result.png) |

[成品近景](Workshop-Finished.png)和上图均由批处理 Play Mode 内的临时相机拍摄。用时来自自动测试，不能作为玩家体验时长或成片。临时面板使用系统中文字体，三名成员显示待填。录屏前在 `WorkshopUI → WorkshopSetup` 填写实际姓名并重新生成。

## A 维护的边界

| 场景节点 | 改动方式 |
|---|---|
| `WorkshopPlayer` | 首次创建 XR Origin、左右手、Interaction Manager、EventSystem、XR UI Input Module、模拟器。重跑只校验，不重建。 |
| `ManualDecor` | 手工布置放这里，生成器保留整个根。 |
| `WorkshopUI` | 保留界面，按 SignAnchor 对齐并重新传入总控、XR 相机、作品名、成员。 |
| `GeneratedWorkshop` | 仅此根及子树会整体替换。含小院、工作台、左右架、参照、托盘、九件九槽、七块传送地垫、BuildSystem 和成品灯。 |

先停止播放、保存手工修改。执行 `Workshop → Integration → Generate Workshop`。生成器先检查交付数据，在暂存节点创建九件九槽，校验后替换带 `WorkshopAssembly` 标记的旧根，统一记录 Undo 并保存。场景已修改、标记缺失、重名或输入非法时先排除报错再运行。撤销后需手动保存。需要保留的对象放在生成区外。

## B 交接

[视觉资产与坐标](B-古建资产与展板任务单.md)放在 `Assets/Workshop/Prefabs/Art/`。带上模型、材质、贴图和配对的 `.meta`。

- `PalaceReference.prefab/AssemblyRoot` 对齐工作台的 `AssemblyAnchor`。按精确 ID 读取九个直属子件的局部位置与旋转。展示用整殿挂在 `DisplayAnchor` 下，仅复制子件视觉到抓取根。
- `TrayRoot.prefab` 原点位于桌面中心正下方的地面。九个直属空物体是独立的回位点。每个抓取件的 home 都来自这里，托盘坐标不会再加一次架子偏移。
- 两套数据可以分别到货。整套缺席时使用 [WorkshopLayout.cs](../Assets/Workshop/Editor/WorkshopLayout.cs) 中的毫米表，视觉依次找标准名、`_01` 试模和 [A 的白模](../Assets/Workshop/Editor/WorkshopBlockout.cs)。已提供的点表若缺 ID、重复或根缩放错误会中止生成。
- 环境件按文件名独立替换。工作台、展台、信息牌和宫灯分别保留 `AssemblyAnchor`、`DisplayAnchor`、`SignAnchor` 和 `HangAnchor`。尺寸变更时同步调整 A 的简化碰撞体并检查手柄可达性。

## C 交接

当前临时组件仅在 `Assets/Workshop/XR/Preview/`，命名空间 `Workshop.Integration.Preview`。C 按[接口任务单](C-拼装逻辑与UI接口任务单.md)交付 `Workshop.Assembly`，不需要覆盖或重命名预览脚本。

1. C 交枚举、四个同名组件、`Assets/Workshop/Prefabs/BuildSystem.prefab` 和 `Assets/Workshop/Prefabs/UI/WorkshopUI.prefab`。两个预制体根分别挂 BuildManager 和 WorkshopUI。组件的 Configure 应写入可序列化字段。
2. 在 Player Settings 的 Scripting Define Symbols 增加 `WORKSHOP_USE_C`，等编译结束，先执行生成菜单再进 Play。切换时保留并停用 PreviewUI，复用 C 的界面实例。四处强类型 Configure 均在 [WorkshopGenerator.cs](../Assets/Workshop/Editor/WorkshopGenerator.cs)，签名变动会直接报编译错误。
3. 检查两个数组各九个、相机与成员信息、槽的独立 Hint 和积木的 home。保存重开再测。手和积木使用 Default，传送单独使用 Teleport（31）。C 的选择过滤器控制阶段和锁定。
4. 只有 C 的 BuildSocket 监听落位并计分。A 的 [WorkshopAssembly](../Assets/Workshop/XR/WorkshopAssembly.cs) 订阅 Completed 和 ResetPerformed 开关灯。重置时先释放手和槽，需同步刷新抓取目标、Transform 与刚体，避免 XRI 在后续更新中写回旧姿态。
5. 世界空间 Canvas 保留 `TrackedDeviceGraphicRaycaster` 并指定 XR 主相机。编辑器模拟器启用 Point and Click 时，`WorkshopSetup` 在 Start 为其补齐 `GraphicRaycaster`，让鼠标能区分 UI 和可抓件。无需另建 EventSystem 或为左键重复注册按钮回调。

## 复验与范围

2026-12-28 在 Windows 编辑器批处理复验。若只测三轮，重新进入 Play 后保持开场，执行 `Workshop → Integration → Run Three Rounds`，查看 Console。测试会移动物体和操作 UI，退出 Play 后还原。完整检查应关闭同一工程的其他 Unity 实例，再从项目根运行以下 PowerShell。

```powershell
$editor = 'D:\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$root = (Get-Location).Path
& $editor -batchmode -projectPath $root -executeMethod Workshop.Integration.Editor.WorkshopBatch.GenerateAndCheck -logFile "$root\Logs\A-Check.log" | Out-Null
Select-String -Path 'Logs\A-Check.log' -Pattern 'PASS|Exception:|error CS'
```

批处理会自行退出，勿加 `-quit`。只读已保存场景时将方法名换成 `WorkshopBatch.Check`，复跑独立两件基线用 `WorkshopBatch.Probe`，保留命名空间。取景文件在 `Logs/Workshop-*.png`。

| 检查 | 本轮结果 |
|---|---|
| PLAY_PASS | 1 个模拟头显、2 只手柄，错件拒绝 2 次，吸附 2 件。 |
| PREFLIGHT_PASS | 临时构造重名、缩放错误、缺件三种非法托盘，均在生成前拒绝。 |
| RELOAD_PASS | 连续生成两次并重开，九件九槽，原玩家、UI、手摆根保留。 |
| MOUSE_PASS | 在工程副本中使用虚拟鼠标，经模拟器右手依次单击开始、提示、找回、重置，四个按钮各触发一次。修复前右手命中开场按钮但点击数为 0。 |
| SIGN_PASS、INPUT_PASS | 虚拟键盘驱动 XR 模拟器，左手扳机点击实际开场按钮，双手各抓放一次，点击和抓取期间无传送。转向 45°、传送 1 次。用脚本指定瞄准方向和待抓物位置。 |
| ROUNDS_PASS | 以刚体送件驱动真实 XRI 选中。检查未开始、越级、重复计数、交叉换柱、缺柱、锁定、双手争抢过滤、找回、手持重置、提示和重玩。三轮 27 次落位，误差小于 3 mm，结算 3 次，三轮测试内重置 4 次。 |

白模阶段和接入 B 全套预制体后都通过了三轮测试。输入复验临时调整批处理焦点路由并在测试结束后复原。三轮测试会调用临时按钮，其中两次用“再来一轮”重开。另用 C 任务单公开签名做过 `WORKSHOP_USE_C` 分支编译检查。接入 C 后通过约定接口测试规则，C 的正式界面要另测。尚未完成全程手动键鼠体验、头显、帧率、正式署名和录屏验收。
