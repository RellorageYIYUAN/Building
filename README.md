# 紫禁营造师 · 工坊开工包

当前交付为三人组技术验证工程。进入后先用两件积木确认环境，等组长下派后再做九件古建。开场、小院和正式关卡尚未制作。

| 要做什么 | 看哪里 |
|---|---|
| 确认六个步骤、九件资产和课程提交要求 | [项目计划书](docs/紫禁营造师-项目计划书.md) |
| 领取任务、核对交接节点和预制体名字 | [三人分工单](docs/三人分工单.md) |
| 看实测截图、复跑吸附、连接 AI 工具 | [环境复验](docs/环境复验.md) |

## 第一次运行

1. 如果收到压缩包，完整解压。Unity Hub 中添加包含这个文件的工程目录，选择 Unity `6000.7.1f1`。等 Package Manager 还原依赖、编译结束。
2. 在 Project 窗口双击 `Assets/TechValidation/PlacementProbe.unity`，单独打开这张场景。若只看到模板天空，先确认场景名。
3. 按 Play，先别移动积木。选菜单 `Workshop → Validation → Run Socket Check`。约两秒后，两件应各自落在同色轮廓内，Console 显示 `PLAY_PASS`。停止播放还原。
4. 要复验场景生成，在编辑状态保存修改，执行 `Workshop → Validation → Generate Placement Probe`。它会替换验证场景里的 `GeneratedProbe`，保留同级的 `ManualKeep`。

## 协作提醒

给组长回传负责目录及配对的 `.meta`，附测试过程、截图和素材来源。请勿覆盖其他同学的场景或共享本机 AI 配置。验证场景、模拟器与技术截图只供开发检查，课程提交内容按计划书末尾清单制作。
