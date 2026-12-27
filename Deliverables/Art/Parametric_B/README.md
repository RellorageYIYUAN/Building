# 紫禁营造师 · 参数化斗栱

在当前工程用 Unity 6000.7.1f1 打开 [BracketPreview.unity](../../../Assets/Workshop/Scenes/BracketPreview.unity)，切到 Game 视图即可查看。交给其他使用 URP 17.7 的工程时，导入 [Bracket_URP.unitypackage](Bracket_URP.unitypackage)。包内七个文件包括 FBX、两张贴图、斗栱材质、预制体、预览场景与地面材质，均附 .meta。

![Unity 参数化斗栱](Unity/Bracket.png)

[转角近看](Unity/Detail.png) · [正视](Unity/Front.png) · [侧视](Unity/Side.png) · [俯视](Unity/Top.png) · [上方旧版和下方新版](Unity/Compare.png) · [配重檐顶](Unity/Together.png) · [组合正视](Unity/Together_Front.png)

## 交付给组长

- 使用 [Bracket.prefab](../../../Assets/Workshop/Prefabs/Art/Bracket.prefab)。根节点 Bracket 保持单位缩放、零旋转，底面中心为原点，网格放在 Visual 下。实例名 Bracket_01，装配局部坐标 (0, 0.206, 0) 米，托盘坐标 (1.345, 0.925, 0.24) 米。原 Meshy 预制体 Bracket_01.prefab 与原 ArtPreview 场景保持原样。
- 长边各五攒，短边各三攒，含角位，三层出挑。外包宽、高、深为 507 × 48 × 355 毫米。按任务单把制图原始宽深约 506.714 × 354.714 毫米归一到交付尺寸，高度不变。合为一个可整体拿取的视觉件，未加碰撞、脚本、刚体和 XR 交互。
- 斗栱使用单一网格、一个渲染器和一份 URP Lit 材质，29,154 个三角面，Unity 导入后 53,280 个顶点。两张 2048 × 2048 贴图分别为基础色和线性打包贴图，后者 R 通道为金属度，G 为环境遮蔽，A 为光滑度。倒角由网格表现。
- 与原有重檐顶的组合图按 48 毫米底面高度差在内存中试放。独立场景和资源包仅含斗栱及预览环境。确认采用后可由 A 将视觉件接入正式装配流程，未在头显上验证。
- [独立 GLB](Bracket.glb) 内嵌基础色与 ORM 贴图，适合直接预览。[FBX 和 Unity 贴图](Bracket_FBX.zip) 使用上面的通道定义。Unity 工程优先用已配好材质的预制体。[制作来源](sources.csv) · [原始代码压缩包](Bracket_Source.zip)

## 验证与修改

原始几何直接来自 [palace.py](../Tripo_B/source/palace.py) 的 bracket()。对 548 个制图图元逐个校正面朝向，调整部分金边和倒角以避免同面重叠，合并相交体并去掉内部面，恢复上下接触面。按原来的六种颜色分配 UV，使用 88 个方向烘焙遮蔽，输出描金和漆面材质。没有调用外部模型生成服务。

[几何检查](checks.json) 对导出 GLB 按相同 XYZ 合并接缝顶点，确认一个连通体、零未配对边。Unity 独立重开预览场景后也在 FBX 网格上验证了面朝向、根节点、尺寸、材质绑定和开孔。检测高度为 13 和 34 毫米，每层检查正面四处和侧面两处，共 12 处均贯通。中央沿两条中心线的净宽约 350.31 毫米，净深约 198.25 毫米。

## 重建方式

源代码包按工程相对路径放置。常规使用无需重建。执行下列命令将在工作副本中重新生成模型与贴图。采用 Python 3.12、NumPy、manifold3d 4.0.0、MSYS2 UCRT64 g++ 与 zlib。从工程根目录运行，使用项目隔离的 Python 环境。

~~~powershell
$env:PYTHONDONTWRITEBYTECODE = '1'
$env:PYTHONPATH = '.local/BracketTools/packages'
python -m pip install --target .local/BracketTools/packages numpy manifold3d==4.0.0
New-Item -ItemType Directory -Force -Path Assets/Workshop/Art/Parametric/Bracket
python Deliverables/Art/Parametric_B/source/solid.py
python Deliverables/Art/Parametric_B/source/atlas.py
g++.exe -std=c++17 -O3 -fopenmp Deliverables/Art/Parametric_B/source/bake.cpp -o .local/BracketTools/bake.exe -lz
$env:OMP_NUM_THREADS = '8'
& .local/BracketTools/bake.exe .local/BracketTools/cache Assets/Workshop/Art/Parametric/Bracket
python Deliverables/Art/Parametric_B/source/export.py
python Deliverables/Art/Parametric_B/source/verify.py
~~~

如需从头构建预制体，将 [BracketPreviewBuilder.cs](source/BracketPreviewBuilder.cs) 临时复制到工程的 Editor 目录。在有 Assets/Workshop/Scenes 和 Assets/Workshop/Prefabs/Art 目录的空白副本用 Unity 批处理调用 Workshop.Art.BracketPreviewBuilder.Build。已存在成品时用 VerifyAndPack 复核并渲染，Build 会拒绝覆盖场景和预制体。修改几何后，应按实测结果复查脚本里的三角面数断言。
