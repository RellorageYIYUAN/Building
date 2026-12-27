# 重新制图

直接使用图包无需执行以下命令。修改后请在工作副本生成，以免覆盖已经编辑过的提示词或登记表。渲染用几何按视觉投影构造，含叠放的装饰和相交表面。它们没有绑定、展开 UV 或为游戏做减面。

## 环境

Windows，PowerShell 7，Python 3.12 及 NumPy，Pillow 仅供只读检查，Node 24，MSYS2 UCRT64 的 g++、OpenMP 和 zlib。图板字体为 Microsoft YaHei 与 Georgia。可选的图录回归测试使用 Playwright、Microsoft Edge 与模拟剪贴板，全程仅访问本地文件。

在图包根目录运行，临时编译文件和渲染中间文件应保存在输出目录之外。这里沿用项目的 `.local`，也可指定独立的路径。

~~~powershell
$env:PYTHONDONTWRITEBYTECODE='1'
$work=(New-Item -ItemType Directory -Force -Path '../../../.local/TripoB').FullName
g++ -O3 -std=c++17 -fopenmp source/render.cpp -o "$work/render.exe" -lz
python source/draw.py --tmp "$work"
python source/handoff.py --tmp "$work"
./source/plates.ps1
node source/catalog.mjs
python source/verify.py
node source/check-catalog.cjs
~~~

- `geometry.py` 提供基础体、材质和毫米坐标变换。`palace.py` 定义六种构件和九个装配位置，`court.py` 定义七种小院资产。输出的临时二进制记录为三点 XYZ 共九个 float32 与一个 uint32 材质色值，均为小端。
- `draw.py` 缺省生成全部 13 组视图和合体参照。只重画某件可在命令末尾指定数字，例如 `5 14` 为屋顶及完整参照。更改构件后还应运行 `handoff.py` 更新两侧架位。
- `render.cpp` 做正交投影、深度缓冲、多方向遮挡采样和抗锯齿。默认每幅 1536 像素见方。每一件的正面、右面、顶面分别从 −Z、+X、+Y 观察。
- `assets.json` 是图录、尺寸与双语提示词的数据源。`handoff.py` 会重建 TXT、合集、来源表、摆放表以及参照图。若已登记个人修改，先保留已填来源表。`plates.ps1` 排版三视图与总览，`catalog.mjs` 嵌入数据并生成离线 HTML。
- `reference/Concept.png` 是独立的 AI 氛围参考，不参与投影制图，也不由上述流程重建。
