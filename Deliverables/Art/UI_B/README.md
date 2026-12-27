# 紫禁营造师 · B 组界面底图

本套交付 18 张透明 PNG。原图不含文字，标题、姓名、进度、用时、说明和按钮文案留给 C 动态排版。所有截图里的文字和进度仅用于排版检查。

[打开离线图录](index.html) · [Unity 总览](Unity/Overview.png) · [开场信息牌](Unity/SignOpening.png) · [工单信息牌](Unity/Sign.png) · [地面标记](Unity/Floor.png)

## 取用

- 工程内已有 [Assets/Workshop/Art/UI](../../../Assets/Workshop/Art/UI/)，每张图都带 Unity 配置。保留同名 .meta 即可保留引用。
- 另一个工程可导入 [UI_B_URP.unitypackage](UI_B_URP.unitypackage) 或解压 [UI_B_Sprites.zip](UI_B_Sprites.zip) 中的 Assets 文件夹。两个包提供同一批资源，任选其一。工程默认忽略 .unitypackage，离线整包里另附该文件。
- [可编辑源文件](UI_B_Source.zip) 含 17 张 SVG、对应生成代码、重檐题花原始透明 PNG 与提示词、校验工具。完整下载目录另有 [逐件来源](sources.csv)、[尺寸和边框清单](sprites.json)、[Unity 复检摘要](UnityChecks.txt)。
- 正式场景、原信息牌预制体、XR 组件和交互代码均由原分工人维护。本次不自动替换临时 UI，不附带角色、摄像机、字体或事件系统。

## C 的 uGUI 接入

同一份素材可供世界空间 Canvas、开场、拼装与完成页复用。预览对齐 SignAnchor，Canvas 为 1100 × 800，缩放 0.001，朝向局部 −Z。牌面留白 1116 × 816 mm，四周各剩 8 mm。预览中画布位于锚点前 1.5 mm。位置和文字建议按头显效果调整。

| 用途与名称 | 文件数 | PNG 尺寸 | 左 / 下 / 右 / 上边距 | Image 类型 |
| --- | ---: | --- | --- | --- |
| PanelOpening、PanelOrder、PanelComplete | 3 | 1100 × 800 | 320 / 167 / 320 / 186 | Sliced |
| ButtonRed_*、ButtonJade_* | 6 | 580 × 148 | 96 / 51 / 96 / 51 | Sliced |
| HintBox | 1 | 1000 × 120 | 76 / 47 / 76 / 47 | Sliced |
| KnowledgeCard | 1 | 1000 × 248 | 76 / 47 / 76 / 47 | Sliced |
| StepEmpty、StepFilled | 2 | 48 × 48 | 0 | Simple |
| Auspice | 1 | 320 × 64 | 0 | Simple |
| PalaceCloud | 1 | 2172 × 724 | 0 | Simple，保持 3∶1 |
| Floor_Normal、Floor_Highlighted、Floor_Pressed | 3 | 512 × 512 | 0 | Simple，保持正方形 |

**按钮**　Image.color 设为白色，保留 Fill Center。Button 的 Target Graphic 指向同一 Image，Transition 选 Sprite Swap。Normal 用作 Image 的 Source Image，Highlighted 同时用于 Highlighted 和 Selected，Pressed 用于 Pressed。保持按钮节点的 Raycast Target，关闭装饰层、文字、进度点和背景的射线检测。预着色图不再叠加临时版的 Color Tint。按钮文字推荐白色，正文深青 `#193F41`，进度朱红 `#983722`，悬停亮青 `#97FFEC`。

**预览坐标**　以画布左上角为原点，向右向下为正，表中均为中心点。转成居中锚点时使用 `(x − 550, 400 − y)`。

| 元素 | 中心位置 | 尺寸或字号 |
| --- | --- | --- |
| 开场和完成页屋檐云纹 | (550, 156) | 690 × 230，单独叠加 |
| 标题、姓名或计时、说明 | (550, 341 / 452 / 533) | 106、46、43，姓名由 C 替换 |
| 开始或重玩 | (550, 663) | 580 × 148，朱漆，字号 62 |
| 工单眉题、阶段、进度 | (550, 87 / 201 / 315) | 39、99、47 |
| 左右如意云肩 | (234 / 866, 87) | 225 × 45，右侧水平镜像 |
| 9 枚拼装进度点 | (322 至 778, 389) | 34 × 34，中心间隔 57 |
| 工单提示 | (550, 503) | 1000 × 120，字号 48，正文宽 900 以内 |
| 提示、找回、重置 | (220 / 550 / 880, 663) | 各 286 × 148，青绿、青绿、朱漆，字号 60 |

长文请在 [知识卡](Unity/Knowledge.png) 内换行或增高。按钮两侧各留约 68 像素，避免字压住高亮箭头。开场示意中的工坊副标题可由实际组员姓名替换。[开场](Unity/Opening.png) · [工单](Unity/Order.png) · [完成](Unity/Complete.png)

## A 的地面标记

沿用现有 0.40 m 传送盘，普通为足印，悬停为亮青双环，确认为金色勾。示例以 400 × 400 的世界空间 Image 旋转 X 轴 90°，实际边长 0.40 m，离地 0.006 m。换成水平 Quad 时可以复用 PNG 的透明通道。视觉层无需自身碰撞和射线检测，原有 TeleportationArea、碰撞体及交互层维持原样。具体切换逻辑由集成端接入。

## 验证与复现

Unity 6000.7.1f1、URP 17.7.0、uGUI 2.7.0。独立副本加载 B 的 PalaceArtPreview，信息牌在内存按正式布局的台座抬高 0.28 m。Canvas 与文字仅为临时预览，未保存场景。检查了尺寸、Sprite 引用、中心锚点、透明通道、三态和两种宽度。示例采用本机宋体及微软雅黑，未分发字体文件。未执行 VR 手柄点击与真机性能测试。

SVG 和 PNG 导出采用 Node.js 24、sharp 0.35.5。在工程副本根目录使用下列命令，确保 sharp 可由 Node 解析。build 会覆盖对应美术文件，保留已有 .meta。重绘建议修改 build.cjs 或另存单张 SVG，避免重建时覆盖手工修改。单独检查可直接运行第二条。

~~~powershell
node Deliverables/Art/UI_B/source/build.cjs
node Deliverables/Art/UI_B/source/check.cjs --require-meta
~~~

Unity 重建时，把 [UISkinCheck.cs](source/UISkinCheck.cs) 临时复制到副本的 Assets/Editor 目录。带图形设备的 Unity 批处理调用 `-executeMethod Workshop.Art.UISkinCheck.Build` 完成导入、截图与打包，再以 `Workshop.Art.UISkinCheck.VerifyAndPack` 独立重开校验。只有副本包含 B 的 PalaceArtPreview 时才拍摄实体信息牌与地面。全部资源均为 Sprite / Single / Full Rect，100 PPU，sRGB、透明、Clamp，开启 mipmap，关闭读写和自动物理轮廓。为保留细线先用 RGBA32，移动头显可评估平台压缩后再复核。

[屋檐题花提示词](source/PalaceCloud.prompt.txt) 使用内置 ImageGen，透明原图未裁切。其余 17 张按项目已有的参数化纹样、色板和 uGUI 尺寸用矢量程序绘制。来源表如实记录工具与 AI 参与范围，B 的真实署名待填。
