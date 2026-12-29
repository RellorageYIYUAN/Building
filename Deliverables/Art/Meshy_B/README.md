# 分工 B · 重檐顶与斗栱 Unity 试模

在当前工程用 Unity 6000.7.1f1 打开 [ArtPreview.unity](../../../Assets/Workshop/Scenes/ArtPreview.unity)，切换到 Game 视图即可查看。工程已包含全部资产。向另一个已启用 URP 的项目交付时，可使用 [Meshy_B_URP.unitypackage](Meshy_B_URP.unitypackage)。包内有 14 项资产，含预览场景、两个预制体、两个 FBX、三份材质和六张贴图，无脚本和项目设置。

[分开展示](Unity/Exploded.png) · [组合斜视](Unity/Together.png) · [组合正视](Unity/Together_Front.png) · [重檐顶](Unity/Roof_01.png) · [斗栱](Unity/Bracket_01.png) · [斗栱正面](Unity/Bracket_Front.png)

![Unity URP 组合预览](Unity/Together.png)

## 模型和来源

| 构件 | Unity 预制体 | 宽 × 高 × 深（毫米） | 三角面 | 原始文件 | 任务与输入图 |
| --- | --- | --- | ---: | --- | --- |
| 重檐顶 | [Roof_01](../../../Assets/Workshop/Prefabs/Art/Roof_01.prefab) | 600 × 106 × 420 | 32,000 | [GLB](Roof_01/Roof_01.glb) · [FBX 与原贴图](Roof_01/Roof_01.fbx.zip) | [任务记录](Roof_01/task.json) |
| 斗栱整圈 | [Bracket_01](../../../Assets/Workshop/Prefabs/Art/Bracket_01.prefab) | 507 × 48 × 355 | 24,000 | [GLB](Bracket_01/Bracket_01.glb) · [FBX 与原贴图](Bracket_01/Bracket_01.fbx.zip) | [任务记录](Bracket_01/task.json) |

沿用分工 B 的 [05_Roof](../Tripo_B/models/05_Roof/) 和 [04_Bracket](../Tripo_B/models/04_Bracket/) 参考图。每件输入正、右、背、顶四图，使用 Meshy 国内版 7.5 多图生成，开启三角形重拓扑、纹理与 PBR。各生成一次，每件 30 积分。详见 [来源记录](sources.csv)。

## 装配和材质

- 两个根节点的缩放均为 1，原点在包围盒底面中心。按方案在 Visual 子节点分别调整三轴尺寸。原始 GLB 和 FBX 压缩包保留 Meshy 导出的比例，装配请使用预制体。
- 预览场景将斗栱放在原点，将重檐顶抬到 Y = 0.159 米，保留间距方便检查。要看叠放效果，把 Roof_01 的 Y 改为 0.048 米。按[完整装配表](../Tripo_B/placement.csv)摆放时，斗栱 Y = 0.206 米，屋顶 Y = 0.254 米，两件 X 和 Z 均为 0。
- 每件使用一份 URP Lit 材质，接入 2048 像素的基础色、法线和金属度光滑度贴图。金属度在 R 通道，A 通道为 1 减粗糙度。原始金属度与粗糙度分别保存在 FBX 压缩包内。

## 验证和待修项

Unity 批处理重新打开场景，检查了两个预制体的根节点、底面中心高度、外形尺寸、面数、着色器和贴图引用，实际渲染了六张预览。资源包中每份资产和对应的 .meta 均与工程一致，两个原始 FBX 压缩包已通过 CRC 校验。复检入口为 [MeshyArtPreview.cs](../../../Assets/Workshop/Art/Meshy/Editor/MeshyArtPreview.cs) 中的 VerifyAndPack，仅供批处理显式调用，使用本地文件。

1. 优先修整斗栱。中心开孔保留，局部小栱臂连成一片，金边在转角处不够齐。需要近看时建议先分清构件边界。
2. 重檐顶的两层檐口、黄瓦和翘角清晰，部分瓦端略不齐。组合图按包围盒对齐，正式装配前还需近看屋顶底面与斗栱之间的细缝。
3. 此次只验证美术外观。预制体没有碰撞体、抓取逻辑或吸附点，未在头显上测试交互和帧率。
