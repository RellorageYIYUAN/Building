# 紫禁营造师 C 交接说明

## 试玩与复验

用 Unity 6000.7.1f1 打开 Building，单独打开 [RulesTest.unity](../../Assets/Workshop/Scenes/RulesTest.unity)，进入 Play 后聚焦 Game 视窗。这个场景在默认配置下就能运行。用鼠标对准牌面并单击“开始营造”，或用模拟器右手扳机 T。按住左键取件，靠近正确位置后松开。按 H 操作头显后，按 ] 切回右手。按 I 指向地垫并松开传送，J、L 分段转向。

自动复验时重新进入 Play，停留在开场，执行 **Workshop → Rules → Check RulesTest**。测试会移动刚体并调用五个按钮，约十几秒后在 Console 查找 `C_RULES_PASS`。测试结束后退出 Play。菜单只允许在单独运行 RulesTest 时使用。[检查脚本](../../Assets/Workshop/Scripts/Editor/RulesTestCheck.cs)和[通过记录](Evidence/Results.txt)随附。

## 给 A 的接线说明

- 四个组件沿用原任务单签名与命名空间 `Workshop.Assembly`。BuildPiece、BuildSocket 沿用了 A 的临时实现中已验证的 XRI 筛选、释放和回位方式。规则和事件由 BuildManager 管理。不要再给插槽另加计分回调。
- [BuildSystem](../../Assets/Workshop/Prefabs/BuildSystem.prefab) 和 [WorkshopUI](../../Assets/Workshop/Prefabs/UI/WorkshopUI.prefab) 的外部引用在场景实例上绑定。见[按序列化数据绘制的 Inspector 绑定示例](Evidence/Bindings.png)与[重开后的字段原值](Evidence/Bindings.txt)。未取得编辑器窗口原始截图。
- 交接包依赖原工程的 A 玩家、脚本、B 的模型、材质、UI 底图以及配套 .meta。以 Building 为根目录合入。默认的 Workshop 仍使用 A 的临时规则。正式切换由 A 在 Player Settings 增加 WORKSHOP_USE_C，等脚本编译完，执行 **Workshop → Integration → Generate Workshop** 并保存重开。首次切换时旧预览总控可能提示类型不匹配，先生成再 Play。请勿将测试场景覆盖到正式场景。
- 测试灯只绑定在 RulesTest，正式场景由 WorkshopAssembly 切换灯光。UI 沿用 XR 主相机、一个 EventSystem 和 WorkshopSetup 的鼠标适配。没有姓名时开场显示“六步拼成一座殿宇”，仍支持 Configure 传入姓名。按要求未填姓名和学号。

## 联调记录

| 检查 | 结果与证据 |
| --- | --- |
| 保存和重开 | 在独立副本启用 C，使用 A 生成器连续生成两次。B 的参照和托盘均加载成功，重开后保留九件九槽、玩家与界面。默认配置另开 RulesTest，九件九槽、灯、音效、相机和五个按钮引用有效。 |
| 射线与移动 | 副本中的测试驱动改为寻找 C 的按钮。右手虚拟鼠标依次点击开始、提示、找回、重置，各一次。左手模拟扳机点击开始。两手分别抓放，点击和抓取无误传送，另测 45° 转向和一次传送。 |
| 阶段与防重 | 未开局放台基、[提前放屋顶](Evidence/WrongRoof.png)、无选中上报、重复上报和错误 ID 均被拒绝。三柱时额枋未解锁。04 柱进 01 槽后，已装件和已占槽都拒绝复用，04 槽可接其他柱。 |
| 锁定与恢复 | 已装件保持选中，另一只手不能抢走手持件。连续提示仅点亮剩余合法槽。找回保留手持件和已装件，掉落件回架。重置后手与槽解除选择，九件归架，灯和提示清除。 |
| 进度和重玩 | 联调副本三轮 27 次真实 XRI 落位，位置误差小于 3 mm，三次完成、四次重置（含持物重置）。独立场景另测三轮，使用不同柱序，重玩两次、结算三次。8/9 可继续，9/9 只结算一次。 |
| 截图 | [开场](Evidence/Opening.png)、[开场牌](Evidence/Welcome.png)、[四柱齐](Evidence/Question.png)、[额枋知识卡](Evidence/Card.png)、[8/9](Evidence/Roof.png)、[完成牌](Evidence/Complete.png)、[点灯](Evidence/Result.png)、[成品近景](Evidence/Finished.png)。均为集成副本 Play 模式取景，显示的是自动测试用时。 |

首次导入撞上分批写入脚本，曾报告缺少 BuildManager，完整编译已通过。早期批处理在 UnityEditor.Search.SearchDatabase 初始化时出现索引越界，最后一次重开先等编辑器完成初始化再进 Play，未复现该异常。最终独立复验进程退出码 0。没有修改 A 的正式工程设置、依赖清单或验证脚本。

测试用模拟输入和脚本送件，未做头显实机、Android 构建、性能、完整人工通关或实际听感验收。Word 与打印 PDF 按现有任务单内容排版，未套教师模板或附评分表，未送印。

## 素材及 AI 参与

- 程序调用本机宋体与微软雅黑，不分发字体。两套字形检查均覆盖“斗栱额枋正脊正吻”。其他平台须复核中文字体。
- Joint.wav 是衰减木击声，Seal.wav 是单次金属鸣响。两段单声道 44.1 kHz 声音由 C 用正弦分量和短噪声合成，无外部录音。随附 [合成源文件](Synthesize.py)，从 Building 根目录运行，输出至 Prefabs/UI/Audio。
- B 提供 [建筑](../Art/Palace_B/sources.csv)、[斗栱](../Art/Parametric_B/sources.csv)和[界面素材](../Art/UI_B/sources.csv)。屋檐题花由 ImageGen 生成，其余底图为程序绘图。A 提供场景生成、XR 玩家与交互检查。项目沿用 Unity XR Interaction Toolkit 3.7.0 示例。C 的实现、音效脚本、自动测试、说明文档及图表由 Codex 协助制作。
- 建议视频片尾注明“模型与界面由小组参数化制作，屋檐题花由 ImageGen 生成。Codex 辅助资产处理、规则开发、验证和文档编排。XR 交互采用 Unity XRI 示例，反馈音效由程序合成。”
