# 紫禁营造师 · B 组交接

**先填展板**　用电脑端 Edge 或 Chrome 打开[签名与导出](签名与导出.html)，填写组号和全组姓名。署名会显示在页面底部。下载 JPG 或 SVG，或选“打印或另存为 PDF”。输入内容只在当前页面使用，关闭前请导出。组号和姓名已留空，排版依照组内的竖幅尺寸与既有美术风格，教师样式待组长核对。

**再填美术署名**　展板的全组姓名与美术来源表中的制作责任人分开填写。将下面的引号内容换为 B 的真实署名，在工程根目录执行。第一行同步更新总表和压缩包内的同一份表，第二行只做比对。已有程序化制作、AI 参与和样件记录均保留。

```powershell
python -B -X utf8 Deliverables/Art/Board_B/source/pack_art.py --author "B 的真实署名"
python -B -X utf8 Deliverables/Art/Board_B/source/pack_art.py --check
```

## 文件取用

| 用途 | 文件 | 说明 |
|---|---|---|
| 展板预览 | [小图](Board-preview.jpg) | 1170 × 2080，仅供快速查看 |
| 展板输出 | [印刷 PDF](Board.pdf) · [高分辨率 JPG](Board.jpg) | 90 × 160 cm，RGB，成品尺寸无出血。PDF 为单页，文字、引线与装饰为矢量，JPG 为 5400 × 9600 像素、每厘米 60 像素。送印前核对成品尺寸及印厂出血要求 |
| 后续改版 | [分组 SVG](Board.svg) | 六个层次的模型图、两张截图均已内嵌，文字可编辑。用支持 SVG 的软件打开，按标题、构件、标注和署名分组调整。中文字体选 Noto Serif SC 和 Noto Sans SC |
| 美术源文件 | [独立美术包](../OriginalArt_B.zip) · [来源总表](../sources.csv) | 源包 249 个文件。表中列明 33 项交付资产、展板、概念图、四项未采用的试模。整套展板与美术包分开交付 |
| A 录屏与 C 设计说明 | [素材声明及重建说明](美术来源说明.md) | 包含片尾短版、设计说明文字、生成题花及试模的使用范围 |
| 拼装与取件 | [整殿正面](../Palace_B/Unity/Front.png) · [侧面](../Palace_B/Unity/Side.png) · [架位俯视](../Palace_B/Unity/TrayTop.png) · [坐标表](../Palace_B/placement.csv) | 正式美术预览请打开 [PalaceArtPreview.unity](../../../Assets/Workshop/Scenes/PalaceArtPreview.unity)。早期 ArtPreview 保留试模对照 |
| 界面 | [UI 取用说明](../UI_B/README.md) · [三态预览](../UI_B/Unity/Overview.png) | 工单文字由 C 实时排版。旧预览用于看款式，正式第三步按[知识工单](../../../docs/增量任务-古建知识工单.md)先读题再揭示名称 |

## 模型验收与边界

本轮未改变工程内的尺寸、枢轴、材质、GUID、碰撞或抓取逻辑。展板按装配坐标保持各构件的水平位置，沿高度方向分层展开。下方左图来自小院美术预览，右图来自 A 的工坊完成近景。中间的工单是题面排版，界面交互由 C 实现、A 联调。

| 检查 | 结果 |
|---|---|
| 引用与装配 | 13 套模型、26 张贴图、15 个纯视觉预制体、4 个锚点、两组九点。整殿外包 600 × 400 × 420 mm，九件合计 133,492 个三角面 |
| 接触与间隙 | 额枋和斗栱中心通空，斗栱 12 处采样均贯通。正脊与脊座沿 X、Z 每侧最小余量分别为 2.00、1.83 mm |
| 陈列架 | 屋顶无旋转竖直上提时，前后与架面上方几何的最窄间隔约 11.98、12.00 mm。A 应在正式工程实测斜向抓取、手柄空间和可达性 |
| 源包复现 | 独立解压后编译烘焙程序并重建模型和界面。13 个 FBX、13 个 GLB、26 张贴图和 18 张 UI 导出图与工程文件逐字节一致 |
| 展板输出 | 核对单页尺寸、四组中文字形嵌入、SVG 图层和 JPG 密度。离线浏览器已用测试署名验证 SVG、JPG 与打印输出 |

静态检查不覆盖真机帧率、XR 按钮、手柄旋转取件或完整游玩。可从工程根目录复查下列项目。该界面检查需要 Node.js 和 sharp。

```powershell
python -B -X utf8 Deliverables/Art/Board_B/source/check_art.py
node Deliverables/Art/UI_B/source/check.cjs --require-meta
python -B -X utf8 Deliverables/Art/Board_B/source/pack_art.py --check
```

## 从模型重绘展板

仅修改姓名可直接用离线填写页。需要改变分层角度或主版式时，再使用以下流程。在完整工程的工作副本内运行，生成文件会覆盖副本中的同名输出。保留手改过的 SVG。独立美术包保留建模与烘焙源文件，展板重绘还需要工程里的 GLB、两张原图和本目录的展板源码。

1. 准备 Node.js 24、sharp 0.35.5、支持 C++17 的 g++、Python 3.12、fonttools、reportlab 和 Poppler 的 pdftoppm。Windows 字体目录下使用 `NotoSerifSC-VF.ttf`、`NotoSansSC-VF.ttf`，也可用 `--fonts` 指定两份字体所在目录。
2. 在工程根目录执行第一行读取 `Palace_B/Models` 和 `placement.csv`，中间渲染保存在 `.local/board/`。第二行生成展板、预览及离线填写页。只改排版时可复用现有渲染。加 `--proof` 可先在缓存目录出小样。

```powershell
node Deliverables/Art/Board_B/source/render.cjs
python -B -X utf8 Deliverables/Art/Board_B/source/board.py
```

如需精确单页尺寸的署名 PDF，可在第二行附加 `--team "组号" --members "全组姓名"`。图层名以 `component-`、`step-` 开头，署名位于 `credits` 组。嵌入的字体子集覆盖本页文字，新录入的姓名使用本机字体。
