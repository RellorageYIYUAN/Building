# 紫禁营造师 · A 第二轮联调记录

2026-12-28，Unity 6000.7.1f1，URP 17.7.0，XRI 3.7.0，Windows Standalone，启用 `WORKSHOP_USE_C`。基线为 `682e704` 和本机首轮集成改动。本页记录 A 的场景复验，尚未创建交接提交。

## 入口和操作

单独打开 [Workshop.unity](../../../../Assets/Workshop/Scenes/Workshop.unity)，按 Play，聚焦 Game 视图。左前方为体验入口，原工单仍可单独开始。右手鼠标对准后等射线稳定再单击。下表按推荐演示顺序排列。

| 过程 | 操作与检查 |
| --- | --- |
| 分层 | 进入「观察结构」，拖动层距，点选右侧展台斗栱，再合拢退出。实物与槽位保持原姿态。 |
| 营造 | 在原工单开始，从台基、四柱、额枋、斗栱、屋顶至正脊。结算后从体验面板入殿。 |
| 宫门 | 利用模拟器的手柄位姿控制，将右手移到铜环或推板前，按住 G 向门内推约 31 cm 后松手。左手用 Shift + G。远处点门不会开。松开会保持角度，再握当前握点可续推。 |
| 入殿 | 开至 65° 开放内区，回到 55° 重新上锁。按住 I 瞄准青色地垫，松开传送。门内可看全貌，柱间和檐下可仰看。J、L 每次转向 45°。 |
| 巡检 | 建议先在门内点领取工单，观察三处圆环。选缺斗栱区域，试一次错误修法，再补斗栱。面板在右侧，点返回工坊，核对 9/9、用时及成品灯。 |
| 再体验 | 从更多体验或首通后的开场页查看图鉴、对比右样和竞速。竞速会重置九件，先看样 10 秒再计时。退出回到普通开场。 |
| 时辰 | 拖动时辰尺到夜，观察 Sun 和两盏宫灯，再点回到正午。仅主光和灯罩随时辰变化，沿用原场景天空和环境光。 |

## 工程交接

- [R2World.cs](../../../../Assets/Workshop/XR/Round2/R2World.cs) 提供 R2 v1 枚举、八个操作入口及七个事件。首轮进度、用时和重置只来自 `WorkshopAssembly.Manager`。分层、对照、巡检分别用独立副本，图鉴和判题仍由 C 维护。
- `WorkshopExtensions` 与 `GeneratedWorkshop` 同级。重新生成保留原玩家、UI、手摆根与扩展根，重建 A 管理的子树。跨区落地后通知 C，殿内换地垫只移动显示锚点，保留巡检。拒绝请求返回 false，受理后失败会恢复原区。
- B 的 `PalaceGate.prefab`、`LanternNight.mat`、`MarkerNeutral.png` 和可选檐下补件到位后，在编辑模式执行 **Workshop → Integration → Generate Workshop**。宫门、灯和标记按任务单路径自动替换。复查握点、门扇碰撞、近景穿模及灯罩遮罩。C 更新 `R2Panel.prefab` 后也应重生成并重开。
- [R2WorldTest.unity](../../../../Assets/Workshop/Scenes/R2WorldTest.unity) 仅供世界联调，含临时按钮，不计入正式面板验收。用 **Workshop → Round 2 → Generate R2WorldTest** 更新。开场进入 Play 后，**Workshop → Round 2 → Check World in Play** 提供基础动作检查。完整模拟输入和正式面板检查使用下方批处理。

## 复验

保存改动并退出同一工程的编辑器。以下命令会在播放检查结束时自动退出，无需加 `-quit`。交接时优先用 `CheckSavedWorkshop` 验证磁盘上的主场景，保留当前场景与预制体。需要验证重新生成时再执行后两条 Unity 命令。`CheckWorkshop` 连续生成两次并重开，随后执行原三轮与新增联调。`CheckTest` 只写入独立测试场景和对应的生成资源。

```powershell
$editor = 'D:\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$root = (Get-Location).Path
& $editor -batchmode -projectPath $root -executeMethod Workshop.Integration.Editor.R2Batch.CheckSavedWorkshop -logFile "$root\Logs\A-R2-Saved.log" | Out-Null

# 以下两条命令会重新生成对应场景
& $editor -batchmode -projectPath $root -executeMethod Workshop.Integration.Editor.R2Batch.CheckWorkshop -logFile "$root\Logs\A-R2-Final.log" | Out-Null
& $editor -batchmode -projectPath $root -executeMethod Workshop.Integration.Editor.R2Batch.CheckTest -logFile "$root\Logs\A-R2-WorldTest.log" | Out-Null
Select-String -Path 'Logs\A-R2-*.log' -Pattern '_PASS|SAMPLE|Exception:|error CS'
```

## 验证范围

- 当前机器主工程完成三轮回归与正式面板主流程。因 C 同时生成和测试面板，最后一次完整输入复验使用本机同版本的同步工程副本，保留 C 的正式面板、规则与绑定。摘要见 [Results.txt](Results.txt)。
- 摘要中 `A-R2-Final` 为连续重生成的记录，`A-R2-Ray` 为直接打开已保存主场景的复验，`A-R2-RayTest` 为测试场景复验。最后一轮启动后 C 又更新了 `WorkshopUI.cs` 的工单、结算卡片外观和 `R2BaseUiCheck.cs`。这批结果未覆盖该次修改，合并后可用 `CheckSavedWorkshop` 重测。
- 直接重开曾发现临时宫灯只在生成当次发光。已按本项目 URP 的材质校验逻辑改用 `RealtimeDirectEmission`，保存 `_EMISSION`。退出编辑器再启动，不执行生成也能通过夜档及回午检查。后续 B 交灯罩材质时同样要验证重开。
- 九件由测试脚本移动刚体，经真实 XRI 吸附和首轮规则结算。虚拟鼠标点选分层与三处差异，虚拟键盘驱动模拟器的扳机、握持和传送。批处理脚本指定瞄准方向和近手移动轨迹，模拟左手从门内以远射线点选柱身、缺口、屋面，逐次核对一次有效事件和构件 ID。日志里的 `failures=1` 是主动中断传送后检查恢复与重试。全程真人操作、实际头显和打包性能仍需复验。
- [白模推门及巡检录像](Workshop-R2.mp4) 为 Unity 自动测试的固定机位录制，含定格展示，无音轨。模拟手柄使用测试轨迹，不是头显实拍。截图有 [分层](Workshop-R2-Study.png)、[左右对照](Workshop-R2-Compare.png)、[三处反馈](Workshop-R2-Found.png)、[门关闭](Workshop-R2-Closed.png)、[门打开](Workshop-R2-Open.png)、[样殿](Workshop-R2-Hall.png)、[缺件](Workshop-R2-Fault.png)、[修复](Workshop-R2-Repaired.png)、[正午](Workshop-R2-Noon.png) 和 [夜档](Workshop-R2-Night.png)。
- 每个场合预热 8 帧，采样 45 个批处理 Play 帧，记录 `Time.unscaledDeltaTime` 的中位值和 P95。工坊和双模型同一机位，样殿为门内落点，保持玩家朝向和相机参数。三角面统计仅含当前激活的展示副本 MeshFilter，不含原积木、院落、UI 和实际 GPU 绘制开销。批处理无正常 Game 视窗显示成本，数据仅供同机回归比较，不能换算成头显帧率。
- 沿用 B 的首轮宫殿、灯笼和现有材质，A 使用几何白模门、临时发光材质和金色圆环。C 的部分图标仍为占位。没有新增第三方素材，未改 B 的源资产或来源表。
