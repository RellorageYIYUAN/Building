# 紫禁营造师 · 营造工坊

Unity `6000.7.1f1`。打开 [Workshop.unity](Assets/Workshop/Scenes/Workshop.unity) 进入九件工坊。Standalone 已启用 `WORKSHOP_USE_C`，主场景使用 C 的正式拼装规则和世界空间界面。

**第二轮联调中。** 六阶段知识工单和八项扩展玩法已接入主场景。[验收记录](docs/第二轮/C-第二轮验收记录-20261229.md)列出了传送期间重玩、提示高亮等待修问题。宫门、夜灯和部分图标仍用临时资源。正式交付前还需补齐署名并完成头显验证。

| 要做什么 | 看哪里 |
|---|---|
| 运行九件场景、重建、复验 XR 交互 | [A 工程集成与场景联调](docs/A-工程集成与场景联调.md) |
| 查第二轮分工与接口 | [开工总纲](docs/第二轮/00-第二轮增量开发总纲.md) · [A 场景与 XR](docs/第二轮/A-场景集成与XR交互.md) · [B 美术](docs/第二轮/B-宫门与场景美术资产.md) · [C 规则与 UI](docs/第二轮/C-玩法规则与UI.md) |
| 查看第二轮实测与交付材料 | [场景复验与录像](Deliverables/Report/Evidence/Round2-A/README.md) · [展板与美术源包](Deliverables/Art/Board_B/README.md) · [规则和界面](Deliverables/Report/Round2/README.md) |
| 单独验证 C 的规则和界面 | [RulesTest.unity](Assets/Workshop/Scenes/RulesTest.unity) 进入 Play 后选择 `Workshop → Rules → Check RulesTest` |
| 确认六个步骤、九件资产和课程提交要求 | [项目计划书](docs/紫禁营造师-项目计划书.md) |
| 领取任务、核对交接节点和预制体名字 | [三人分工单](docs/三人分工单.md) |
| 看实测截图、复跑吸附、连接 AI 工具 | [环境复验](docs/环境复验.md) |

## 运行工坊

1. 在 Unity Hub 添加工程根目录，打开 `Assets/Workshop/Scenes/Workshop.unity`，按 Play，聚焦 Game 窗口。
2. 用模拟器对准信息牌，按扳机开始。按工单依次放台基、四柱、额枋、斗栱、重檐顶和正脊。需要定位时点“提示”。
3. 想自动复验时，重新进入 Play，保持开场状态，选择 `Workshop → Integration → Run Three Rounds`。在 Console 检查 `ROUNDS_PASS`。
4. 更新参照、托盘、成员或规则后，退出 Play，先保存手工修改，再选择 `Workshop → Integration → Generate Workshop`。手摆内容放在 `ManualDecor`，生成器会替换 `GeneratedWorkshop` 内的所有对象。

## 两件环境复验

1. 如果收到压缩包，完整解压。Unity Hub 中添加包含这个文件的工程目录，选择 Unity `6000.7.1f1`。等 Package Manager 还原依赖、编译结束。
2. 在 Project 窗口双击 `Assets/TechValidation/PlacementProbe.unity`，单独打开这张场景。若只看到模板天空，先确认场景名。
3. 按 Play，先别移动积木。选菜单 `Workshop → Validation → Run Socket Check`。约两秒后，两件应各自落在同色轮廓内，Console 显示 `PLAY_PASS`。停止播放还原。
4. 要复验场景生成，在编辑状态保存修改，执行 `Workshop → Validation → Generate Placement Probe`。它会替换验证场景里的 `GeneratedProbe`，保留同级的 `ManualKeep`。

## 协作提醒

给组长回传负责目录及配对的 `.meta`，附测试过程、截图和素材来源。请勿覆盖其他同学的场景或共享本机 AI 配置。验证场景、模拟器与技术截图只供开发检查，课程提交内容按计划书末尾清单制作。
