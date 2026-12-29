# 斗栱试验 · 先生成高模，再由 Meshy 重拓扑

[拖动对比](index.html) · [正面](Unity/Front_Comparison.png) · [侧面](Unity/Side_Reference_Old_High_Low.png) · [俯视](Unity/Top_Old_High_Low_ClearCenter.png) · [测量数据](openings.json)

**本次重拓扑没有解决粘连。** 高模中已经存在上层遮挡和中央悬空板。直接使用这份高模的任务编号做重拓扑，低模保留了这两个问题。旧版与本次高模来自不同的生成任务，不能把两次生成之间的差异全部归因于面数。

| 版本 | 三角面 | 下层贯通 | 上层贯通 | 中央净宽 × 净深（毫米） |
| --- | ---: | ---: | ---: | --- |
| [制图参考](../../Tripo_B/models/04_Bracket/Sheet.png) | 32,496 | 6/6 | 6/6 | 350 × 198 |
| [旧版](../Bracket_01/Bracket_01.glb) | 24,000 | 0/6 | 6/6 | 349 × 205 |
| [本次高模](Bracket_High/Bracket_High.glb) | 1,895,018 | 6/6 | 0/6 | 中心被挡 |
| [Meshy 重拓扑低模](Bracket_Low24k/Bracket_Low24k.glb) | 24,000 | 6/6 | 0/6 | 中心被挡 |
| [本地去板版](Bracket_Low24k/Bracket_ClearCenter.glb) | 23,412 | 6/6 | 0/6 | 356 × 202 |

## 生成与修整

- [高模任务](Bracket_High/task.json) 沿用上次正、右、背、顶四张图。在 Meshy 国内版使用 7.5 并启用纹理、PBR，关闭自动重拓扑。消耗 30 积分。[高模 FBX 与贴图](Bracket_High/Bracket_High.fbx.zip)
- [低模任务](Bracket_Low24k/task.json) 直接引用本次高模，选择三角形拓扑，目标与实测均为 24,000 面。消耗 5 积分。[低模 FBX 与贴图](Bracket_Low24k/Bracket_Low24k.fbx.zip)
- 额外的去板版只在本地生成。按装配尺寸换算，中央悬空板约 317 × 164 毫米，与外围完全分离。移除 588 个三角面后，核对剩余三角形坐标与原件完全一致，三张嵌入贴图逐字节一致。原始高低模均保留。
- 目前只做外观和几何对照。去板版上层仍然遮挡，部分下层构件与外框分离。保留原工程中的预制体和正式场景，未做 VR 交互或性能验收。

## 检测方法

以项目 [斗栱制图代码](../../Tripo_B/source/palace.py) 的几何为基准。将各模型包围盒按预制体约定统一到 507 × 48 × 355 毫米，底面中心为原点。每层取 6 条水平检测线，正面沿深度方向在 X 为 ±47.5、±142.5 毫米处检查 4 条，侧面沿宽度方向在 Z 为 ±57 毫米处检查 2 条。下层检测高度为 13 毫米，上层为 34 毫米。计算穿过整个模型、覆盖指定位置的连续无遮挡宽度，至少 2 毫米计为通过。另用俯视中心两条正交线测中央净空。该指标用于对照指定开口，不代表所有缝隙或网格质量。

Unity 6000.7.1f1 在内存中载入网格，按相同相机参数渲染。正面与侧面使用统一纯色，俯视与斜视仅接入每版的基础色以降低法线与高光对观察的影响。模型文件保留 PBR。侧视从上到下为原始设计、旧版、高模、低模。俯视从左至右为旧版、高模、低模、去板版。

## 本地复核

在项目根目录使用安装了 NumPy 的 Python 运行以下命令。无需调用 Meshy。

~~~powershell
python Deliverables/Art/Meshy_B/Bracket_Retopo/clear_center.py
python Deliverables/Art/Meshy_B/Bracket_Retopo/measure.py
~~~

若需复拍，运行同目录下的 prepare_preview.py，在 .local/MeshyMcpCheck/Retopo 生成临时二进制数据。将 BracketCompare.cs 暂时复制到项目 Editor 目录，用 Unity 批处理调用 Workshop.Art.BracketCompare.Compare。该入口只在内存中读取现有 ArtPreview 场景并输出截图，无场景保存操作。高模仅供复核，不必导入运行时资源目录。

后续优先按制图参考拆分三层栱臂、枋和角部构件，用单攒实例沿长短边排列。建议在贴图前先复测两层开口，再检查转角和下层连接。
