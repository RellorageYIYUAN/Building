# 紫禁营造师 · B 组模型与材质

本批交付 6 类拼装件、7 类环境件，共 13 套模型和材质。四根朱柱共用一个预制体。整殿、托盘分别另有一份组合预制体。所有尺寸、节点 ID 与 [B 任务单](../../../docs/B-古建资产与展板任务单.md) 一致。

## 看效果

- 在工程中打开 [PalaceArtPreview.unity](../../../Assets/Workshop/Scenes/PalaceArtPreview.unity)，切到 Game 视图，选择 16∶9。原来的 ArtPreview 保留 Meshy 对比样件，正式场景交由 A 维护。
- 直接打开 [离线图录](index.html) 也能看 [整殿](Unity/Palace.png)、[九件分层](Unity/Exploded.png)、[正面](Unity/Front.png)、[侧面](Unity/Side.png)、[小院](Unity/Courtyard.png)、[架位](Unity/Racks.png) 和 [俯视](Unity/TrayTop.png)。另有 [左架](Unity/RackLeft.png)、[右架](Unity/RackRight.png) 近景和 13 张单件图。22 张图片均由 Unity 相机在 URP 中渲染。
- 本工程已导入，无需重复导包。其他 Unity 6000.7.1f1、URP 17.7.0 工程可用 Assets → Import Package → Custom Package 导入 [Unity 资源包](Palace_B_URP.unitypackage)。包内有 13 个 FBX、26 张 PNG、13 个材质、15 个预制体和 1 个预览场景。导入已有同路径资源的工程前请核对导入列表。

## 项目对接

[预制体目录](../../../Assets/Workshop/Prefabs/Art/) 中使用 Base、Pillar、Frame、Bracket、Roof、Ridge 六种积木和 Paving、Wall、Workbench、Rack、Lantern、Sign、Stand 七种环境件。名称中带编号的旧 Meshy 样件不参与本套拼合。预制体根节点缩放为 1，朝玩家一侧为 −Z，模型从底面中心起算。预制体只含 Transform、MeshFilter 和 MeshRenderer。照明和相机只在预览场景里。

- `PalaceReference/AssemblyRoot` 下有九个独立嵌套实例。对齐工作台的 AssemblyAnchor 后，最高点离地 1.200 m。台基向前偏移 20 mm，四根柱子的中心仍以 AssemblyRoot 为准。
- `TrayRoot` 对齐工作台正下方的地面。九个直属空物体与拼装件 ID 一一对应。左右架中心相对该点各偏移 1.6 m。详见 [定位表](placement.csv)。
- 工作台 AssemblyAnchor 高 0.800 m，观赏台 DisplayAnchor 高 0.760 m。宫灯提环内 HangAnchor 高 0.690 m。信息牌 SignAnchor 在本地 (0, 1.149, −0.072) m。正面保留 1116 × 816 mm 留白，C 可在前方叠字。[色板与高亮建议](index.html#palette) 可供界面配色参考。

## 文件与材质

[GLB](Models/) 每件内嵌 PBR 纹理。[FBX 包](Palace_B_FBX.zip) 按构件分目录，每件有一个网格和两张外置贴图。FBX 在其他软件里需要按通道绑定贴图。在本工程请拖预制体，已绑定 [URP/Lit 材质](../../../Assets/Workshop/Art/Parametric/)。同一构件的复用实例共享材质。每件一套 1024 或 2048 像素图集。

| 文件 | 导入和用途 |
| --- | --- |
| *_BaseColor.png | sRGB 开，赋给 Base Map，颜色白 |
| *_Mask.png | sRGB 关，保留 Alpha，同时给 Metallic 和 Occlusion。R 为金属度，G 为环境遮蔽，A 为光滑度。粗糙度取 1 − A |

[来源表](sources.csv) 已按构件登记。项目原三视图代码提供几何基础，Codex 辅助编写转换、材质烘焙、导入和检测代码。斗栱沿用已有参数化版本。本批没有使用第三方生成模型或提交付费任务。署名栏待 B 本人确认。

## 自检结果和边界

1. [几何报告](checks.json) 按相同 XYZ 焊接检测点。13 个 GLB 各有一个连通体，未配对边和面朝向错误均为零。额枋内孔约 329.7 × 177.75 mm。斗栱中部通空约 350.31 × 198.25 mm，13 mm 和 34 mm 高度上的 12 处采样均贯通。
2. 屋顶平座 284 × 24 mm，正脊接触面约 280 × 20.35 mm。整殿宽 600、高 400、深 420 mm，九件共 133,492 个三角面。九件按表放置后外包盒无体积重叠。前层净深 442 mm，屋顶前后各余 11 mm。
3. Unity 主工程已执行 VerifyAndPack，复检尺寸、网格、贴图、预制体链接、两组九点、四个定位点和架上高度。WorkshopLayout.ValidateInputs() 通过。校验和渲染的摘要见 [Unity 记录](UnityChecks.txt)。
4. 本批范围限模型、材质、定位和静态预览。VR 抓取、碰撞余量、实际可达性和头显性能需在集成阶段实测。尤其注意屋顶从右架取出时的手柄间距。另见 [B 组界面底图及三态预览](../UI_B/index.html)。

## 在工作副本重建

[源码包](Palace_B_Source.zip) 保留工程相对目录，含原三视图绘图函数、原斗栱源文件与已验收的斗栱基线、其余 12 件的模型与烘焙源码、几何检测器、Unity 编辑器构建器。工作环境为 Windows、Python 3.12、NumPy、manifold3d 4.0.0、带 OpenMP 和 zlib 的 UCRT64 g++。在副本根目录按顺序运行。脚本会重写同路径的 FBX、PNG 和 GLB。

~~~powershell
python -m pip install numpy manifold3d==4.0.0
python Deliverables/Art/Palace_B/source/generate.py
python Deliverables/Art/Palace_B/source/uv.py
g++.exe -std=c++17 -O3 -fopenmp Deliverables/Art/Palace_B/source/bake.cpp -o .local/PalaceTools/bake.exe -lz
python Deliverables/Art/Palace_B/source/bake.py
python Deliverables/Art/Palace_B/source/export.py
python Deliverables/Art/Palace_B/source/verify.py
~~~

单独重建斗栱见 [原流程](../Parametric_B/README.md)。如需从头生成 Unity 预制体，先在含斗栱基线的 URP 副本中准备好 Assets/Workshop/Scenes，再将 [PalaceArtBuilder.cs](source/PalaceArtBuilder.cs) 临时复制到 Assets/Editor，用有图形设备的 Unity 批处理执行 `-executeMethod Workshop.Art.PalaceArtBuilder.Build`。它会保留已有预制体和场景。只需复检与出图时使用 `-executeMethod Workshop.Art.PalaceArtBuilder.VerifyAndPack`。改变细分后需要根据实测值更新脚本的面数断言。
