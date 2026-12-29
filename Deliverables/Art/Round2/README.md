# 紫禁营造师 · B 线第二轮美术交接

工作基线 `d803559`。本轮包含 1 套可转宫门、1 份夜灯材质与遮罩、6 张图鉴缩略图、3 张通用图标，另附独立预览场景与证据。使用项目既有 Unity 6000.7.1f1 和 URP 17.7.0，在独立工程副本完成渲染与检查。

![院门与样殿，左灯为日间，右灯为夜间材质](Courtyard.png)

## 进入预览

打开 `Assets/Workshop/Scenes/R2ArtPreview.unity`，在 Game 视图查看 [门前](Entry.png)。左侧保持日间材质，右侧示范夜间材质。场景只有美术用相机和一盏方向光，未接入 XR。切至 Scene 视图，选中 `B_Review/PalaceGate/LeafPivot`，将本地 Y 从 0° 改至 −65°、−95°，完成后恢复到 0°。院门位于 (0, 0, 21)，整殿位于 (0, 0, 32)。预览没有改动 Workshop 或加入构建列表。

| 交接给 | 工程位置 | 接线要点 |
| --- | --- | --- |
| A · 门 | `Assets/Workshop/Prefabs/Art/Round2/PalaceGate.prefab` | 保持原始比例。外层负责抓取、推门、碰撞和 65° 门禁 |
| A · 模型和材质 | `Assets/Workshop/Art/Round2/Gate/` | 三份 Unity Mesh 共用 Gate.mat。Lacquer 为颜色图，Fittings 红通道为金属度、透明通道为光滑度，均为 1024 方图 |
| A · 灯 | `Assets/Workshop/Art/Round2/Lighting/LanternNight.mat` | 对应原 Lantern/Visual 的 MeshRenderer 第 0 槽，依赖同目录 SilkEmission.png |
| A、C · 图标 | `Assets/Workshop/Art/UI/Round2/` | 按文件名接 Sprite。锁定时隐藏构件图，装饰 Image 关闭 Raycast Target |

## 宫门旋转和可达性

[白模关门](DraftClosed.png) · [白模 −65°](DraftOpen65.png) · [白模 −95°](DraftOpen95.png)  
[精模正视](GateClosed.png) · [−65°](GateOpen65.png) · [−95°](GateOpen95.png) · [俯视扫掠](GatePlan.png) · [推板与门环](Contact.png) · [握点标记](ContactAnchors.png)

- 门洞 1.60 × 2.60 m，门板 1.56 × 2.54 × 0.08 m，门楣与地面各留 30 mm。左柱朝殿内的半段让位 64 mm。Frame 固定，LeafPivot 在根局部 (−0.80, 0, 0)，Leaf 下含 Ring。根与交接节点关闭时旋转归零、缩放为 1。无碰撞体、灯、脚本、刚体或相机。
- 门环外径 0.16 m，HandleAnchor 在轴局部 (1.32, 1.12, −0.10)，PushAnchor 在 (1.10, 1.12, −0.05)。两个锚点都只含 Transform。门框 10,380，门扇 9,800，门环 1,344，合计 21,524 个三角面。
- 对每个三角形核验包围区域，按 0.1° 检查 951 个角度。门框静止，门环中心相对握点的测量偏差为 0 mm。门柱与活动部分保守包围区域的最小投影间距 14.661 mm，扣除半步最大位移 1.396 mm 后仍超过 13 mm。此结果仅覆盖视觉网格。青色锚点和扫掠线只放在检查图中。

| 本地 Y | 握点在宫门根下的位置，单位 m | 门柱保守间距 |
| --- | --- | --- |
| 0° | (0.52000, 1.12000, −0.10000) | 20.00 mm |
| −65° | (−0.15151, 1.12000, 1.15407) | 20.00 mm |
| −95° | (−0.81543, 1.12000, 1.32369) | 15.91 mm |

[门前近看](Reach.png) · [开门后视野](ThroughGate.png) · [门内](Inside.png) · [全部采样](sweep.csv)

## 样殿与找不同

[柱间](Pillars.png) · [檐下](Eaves.png) · [仰视屋底](Ceiling.png) · [上视分层](LayersBelow.png) · [俯视分层](LayersTop.png)

直接引用正式 PalaceReference/AssemblyRoot 九件，整殿 133,492 个三角面。25 倍下从门外 (0.34, 0, 20.52)、门内 (0, 0, 23.5)、柱间 (0, 1.10, 30.7) 和檐下 (1.7, 1.10, 28.35) 上方取景。六种网格按顶点位置合并 UV 缝再检查反向边配对，开边数均为 0。检查了柱头和额枋交界、斗栱底部和屋底，未见缺面。分层每级拉开 0.06 m 后，上下表面均可见。**无需补件**，保留斗栱之间的结构开口。

[找不同正面](Compare.png) · [站立视角模拟](CompareEye.png)

两殿中心在桌面局部 X ±0.23 m，均缩放至 0.65，偏航 −16°。右侧台基转 180° 后前阶消失，Pillar_02 隐藏后前右柱位空出，正脊局部 X 增加 0.06 m 后右端伸出。没有提前高亮。台基旋转还会带动原有柱位圆纹，建议在讲解中归入台基朝向这同一处差异。较高视角会挡住部分后柱，略低视角更易对照。

## 灯与图鉴

[日间](LanternDay.png) · [夜间](LanternNight.png)

保留首轮的日间色图与金属度贴图，按灯罩六个面在原 UV 上生成 2048 × 2048 线性灰阶遮罩。选中 1,116 个三角面，排除 18,688 个。扩边前灯罩亮区 159,840 像素。扩边后 627,206 个非灯罩覆盖像素保持黑色。此计数针对导入压缩前的基础层。检查了日间、夜间和恢复日间的材质切换，未给灯笼添加实时光源。A 的时辰控制器在值达到 2/3 时切入夜灯。

![图鉴与三种状态的浅色底检查](Codex.png)

[深色底检查](CodexDark.png) · [逐图像素记录](sprites.json)

按图中顺序为 Codex_Base、Codex_Pillar、Codex_Frame、Codex_Bracket、Codex_Roof、Codex_Ridge，每张 512 × 512。使用正式单件预制体重拍，按最长边等比留白，台阶向前，柱础保留，额枋与斗栱中心透明，重檐不含正脊。下排同时检查 108 px 缩略图及 BadgeLocked、MarkerNeutral、SealPassed 的 72、76、112 px 显示。三张图标原尺寸依次为 128、128、256 px。全部为单张居中 Sprite，sRGB、透明边界、无 mipmap。锁图标带浅金描边，定位圈中空，验讫印无字。

## 验证边界与归档

- **优先联调**　A 重建后核验外层左柱两段碰撞、握点可达性、门禁和室内落点。C 检查正式面板六图对应、锁定遮盖与悬停射线。头显、手柄、最终场景的点击和运行帧率均未在 B 副本验证。展板应使用经实机验收的截图。
- [来源与可用范围](sources.csv) · [Unity 批处理摘要](UnityChecks.txt)。作者沿用 B 的待确认署名。未调用付费模型生成服务。
- B_Art_Round2.zip 保存本轮工程增量和配套 .meta，依赖原项目的正式资产与 URP。B_Source.zip 保存 [源文件](source/) 及来源表。B_Evidence.zip 保存 25 张检查图与验证记录。路径均相对项目根目录。

### 在隔离副本复现

1. 在独立 Unity 项目副本保留同版本 Packages、ProjectSettings、Assets/Settings 和首轮正式素材及 .meta。确保有 Assets/Workshop/Scenes 和 Assets/Editor 文件夹。在副本根建空文件 `B-art-sandbox`，将本目录 source 下的七个 .cs 文件复制到副本 Assets/Editor。所有生成器仅在标记过的副本中运行。
2. 使用可解析 sharp 0.35.5 的 Node.js，在副本根执行 `node Deliverables/Art/Round2/source/icons.cjs .`。三张 SVG 的编辑源为 icons.cjs 中的路径定义。
3. 按下列 PowerShell 示例分次启动。只在需要从空白重制时执行 First、Build 和 Preview，它们会重写副本资产。已有本轮交付文件时只运行 Check 即可重开场景验证并导出检查图。

```powershell
$editor = 'D:\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
$copy = (Get-Location).Path
if (!(Test-Path -LiteralPath '.\B-art-sandbox' -PathType Leaf)) { throw 'Use the disposable copy' }
foreach ($stage in @('Check')) {
    $argsList = "-batchmode -force-d3d11 -projectPath `"$copy`" -executeMethod Workshop.BArt.R2Studio.$stage -quit -logFile `"$copy\$stage.log`""
    $run = Start-Process -WindowStyle Hidden -FilePath $editor -ArgumentList $argsList -Wait -PassThru
    if ($run.ExitCode -ne 0) { throw "Check $stage.log" }
}
node Deliverables/Art/Round2/source/proof.cjs .
```
