using UnityEngine;
using UnityEngine.UI;

namespace Workshop.Assembly
{
    // A pair of non-interactive signs beside the display model. No collider or raycaster.
    internal static class WorkshopCredits
    {
        internal static GameObject Create(Transform parent, Sprite paper, string[] team, Font body, Font title, Camera camera)
        {
            var root = new GameObject("OpeningCredits", typeof(RectTransform), typeof(Canvas));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var frame = (RectTransform)root.transform;
            frame.SetParent(parent, false);
            frame.sizeDelta = new Vector2(1660, 1300);
            frame.SetPositionAndRotation(new Vector3(1.86f, 1.69f, .57f), Quaternion.Euler(0, 33.4f, 0));
            frame.localScale = Vector3.one * .00087f;

            Color32 ink = new(20, 65, 64, 255), red = new(147, 49, 29, 255);
            Color32 gold = new(188, 137, 62, 255), brown = new(85, 54, 32, 255);
            // The project presentation lists the team once, then assigns pairs in this order.
            var first = Board("ArtAndInteraction", -430);
            Entry(first, 276, "场景与美术", 3, 4, "场景搭建、构件模型\n材质灯光、UI 视觉", "可运行场景、统一风格素材包");
            Entry(first, -276, "交互开发", 0, 2, "XR Origin 配置、传送\n抓取、插槽、铰链", "核心拼搭玩法跑通");
            var second = Board("SystemsAndTesting", 430);
            Entry(second, 276, "系统与 UI", 1, 2, "UI 面板、进度逻辑\n滑条、音效与结算", "完整流程闭环");
            Entry(second, -276, "文档与测试", 0, 1, "方案与报告撰写、功能测试\nbug 修复、录屏", "说明文档、演示视频、测试记录");
            return root;

            RectTransform Board(string name, int x)
            {
                var page = Box(frame, name, x, 0, 800, 1300, Color.white);
                page.sprite = paper;
                page.type = Image.Type.Sliced;
                page.pixelsPerUnitMultiplier = 1.65f;
                var sheet = page.rectTransform;
                foreach (int side in new[] { -1, 1 })
                {
                    Box(sheet, "Rule", side * 156, 0, 250, 5, gold);
                    Box(sheet, "Dot", side * 298, 0, 12, 12, gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
                }
                Box(sheet, "Diamond", 0, 0, 26, 26, gold).transform.localRotation = Quaternion.Euler(0, 0, 45);
                Box(sheet, "Inlay", 0, 0, 14, 14, ink).transform.localRotation = Quaternion.Euler(0, 0, 45);
                return sheet;
            }

            void Entry(Transform sheet, int y, string role, int a, int b, string duties, string output)
            {
                var row = Node(sheet, role, 0, y, 700, 536);
                Label("Role", 161, 94, 68, role, ink, true);
                Label("Members", 68, 78, 56, team[a] + "　" + team[b], red);
                Label("Responsibilities", -44, 142, 46, duties, brown);
                Box(row, "Line", 0, -130, 512, 4, gold);
                Label("Output", -184, 72, 43, output, ink);

                void Label(string key, int top, int height, int size, string value, Color color, bool bold = false)
                {
                    var label = Node(row, key, 0, top, 676, height).gameObject.AddComponent<Text>();
                    label.raycastTarget = false;
                    label.font = bold ? title : body;
                    label.fontSize = size;
                    label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.supportRichText = false;
                    label.color = color;
                    label.text = value;
                }
            }
        }

        static RectTransform Node(Transform parent, string name, int x, int y, int width, int height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        static Image Box(Transform parent, string key, int x, int y, int w, int h, Color color)
        {
            var image = Node(parent, key, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }
    }
}
