# 宫殿外围场景来源与制作记录

工坊、九件积木、宫门、宫灯和可交互的放大殿沿用小组原有资产。外景引用 3DAssets.dev 的 [Imperial China Palace and Garden](https://3dassets.dev/packs/imperial-china-palace-and-garden) 组合场景，原作者与资源页标注为 3DAssets.dev，页面标注使用 AI 生成。课程报告中请把这部分列在外部素材及 AI 使用记录内，不列入小组原创建模。

| 项目 | 记录 |
|---|---|
| 具体素材 | [Walled palace courtyard and lotus garden](https://3dassets.dev/assets/imperial-china-palace-and-garden-walled--b51639b8-starter-scene) |
| 下载文件 | [36222 v1，GLB](https://cdn.3dassets.dev/assets/36222/v1/model.glb) · 2,876,988 字节 |
| 来源标注 | [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/) · 素材站清单标记 AI 参与，Claude Opus 5 |
| 原文件 SHA-256 | `e493f805d664588df64ca784bc545d94a250d5469cb2d60bf32527a697031f33` |
| 本轮加工 | 展开原场景中轴，调整门楼、侧廊、树木和池塘位置，保留中央营造与门前落点。合并远景网格，改制铺地，添加远山，窗纸按时辰发光。处理脚本及联调由 Codex 辅助完成 |
| 工程文件 | `Assets/Workshop/Art/Round2/PalaceGrounds.palace`，约 3.9 MB。由 `Assets/Workshop/Editor/Round2/PalaceGroundsBuilder.cs` 导入 |
| 用途边界 | 约 48 × 48 米的外景场地，另有远山。虚构教学环境，非测绘复原，游廊、花园和外殿是背景 |

## 复现

工程已附转换结果。打开场景、打包和游玩均无需联网，也不需安装 glTF 插件。仅当需要重新制作外景时，在仓库根目录执行以下命令，传入已下载的原始 GLB 文件。

```powershell
python Deliverables/Art/Round3/bake_palace.py "D:\Assets\model.glb"
```

脚本仅依赖 Python 标准库，省略路径会向上述 CDN 请求指定版本。脚本核对文件哈希后读取已知节点索引，写出 Unity 使用的静态网格。请勿将其他 GLB 直接改名替换。变更源版本时需重新核对节点、材质、授权和坐标，再重生成主场景。
