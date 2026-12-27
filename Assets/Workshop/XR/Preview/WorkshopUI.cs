using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Workshop.Integration.Preview
{
    // Temporary PC sign. No bundled typeface, event system, player or scoring listeners.
    public sealed class WorkshopUI : MonoBehaviour
    {
        [SerializeField] BuildManager manager;
        [SerializeField] Camera eventCamera;
        [SerializeField] string projectTitle;
        [SerializeField] string[] memberNames;

        static readonly string[] Stages = { "安台基", "立柱", "连额枋", "架斗栱", "盖屋顶", "安正脊" };
        static readonly string[] Tips =
        {
            "在左架找到石座，放在案心。",
            "四柱可互换，各立于台基一角。",
            "哪一件能把四根柱子横向连起来？",
            "额枋连起四柱，斗栱托住出檐。",
            "取右架的重檐顶，给正脊留出位置。",
            "把正脊与两端正吻安在屋顶。"
        };

        Font font;
        Text heading, detail, message, primaryLabel;
        Button primary, hint, recall, reset;
        bool finished;
        readonly Color ink = new Color32(25, 63, 65, 255);
        readonly Color seal = new Color32(169, 53, 36, 255);

        public void Configure(BuildManager manager, Camera eventCamera, string projectTitle, string[] memberNames)
        {
            this.manager = manager;
            this.eventCamera = eventCamera;
            this.projectTitle = projectTitle;
            this.memberNames = memberNames;
        }

        void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[]
                { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, 72);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(1100, 800);
            rect.localScale = Vector3.one * .001f;
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            Label(transform, "Kicker", "宫 廷 营 造 工 坊     /     联 调 版", 313, 38, seal);
            heading = Label(transform, "Heading", "", 176, 100, ink);
            detail = Label(transform, "Detail", "", 30, 57, seal);
            message = Label(transform, "Message", "", -103, 48, ink);
            primary = ActionButton("Start", "", 0, 580, seal, StartOrReplay);
            primaryLabel = primary.GetComponentInChildren<Text>();
            hint = ActionButton("Hint", "提示", -330, 286, ink, manager.ShowHint);
            recall = ActionButton("Recall", "找回", 0, 286, ink, manager.RecallLoosePieces);
            reset = ActionButton("Reset", "重置", 330, 286, seal, manager.ResetBuild);
            Opening();
        }

        void OnEnable()
        {
            manager.ProgressChanged += Progress;
            manager.Completed += Complete;
            manager.ResetPerformed += Opening;
        }

        void OnDisable()
        {
            if (!manager) return;
            manager.ProgressChanged -= Progress;
            manager.Completed -= Complete;
            manager.ResetPerformed -= Opening;
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
        }

        void Opening()
        {
            finished = false;
            heading.text = projectTitle;
            detail.text = string.Join("   ·   ", memberNames);
            message.text = "握持取件，松手入槽，扳机点选";
            primaryLabel.text = "开始营造";
            Controls(false);
        }

        void StartOrReplay()
        {
            if (finished) manager.ResetBuild();
            manager.StartBuild();
        }

        void Progress(int step, int placed, int required, int total)
        {
            heading.text = Stages[step - 1] + (required > 1 ? $"  {placed}/{required}" : "");
            detail.text = $"第 {step}/6 步     ·     已装 {total}/9";
            message.text = Tips[step - 1];
            Controls(true);
        }

        void Complete(float seconds)
        {
            finished = true;
            heading.text = "营造完成";
            detail.text = $"已装 9/9     ·     用时 {seconds:F1} 秒";
            message.text = "正脊就位，绕到另一侧看看吧。";
            primaryLabel.text = "再来一轮";
            Controls(false);
        }

        void Controls(bool building)
        {
            primary.gameObject.SetActive(!building);
            hint.gameObject.SetActive(building);
            recall.gameObject.SetActive(building);
            reset.gameObject.SetActive(building);
        }

        static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            rect.gameObject.layer = 5;
            return rect;
        }

        Text Label(Transform parent, string name, string value, float y, int size, Color color)
        {
            var text = Panel(parent, name, 0, y, ((RectTransform)parent).rect.width - 30, size * 1.6f)
                .gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 26;
            text.resizeTextMaxSize = size;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        Button ActionButton(string name, string caption, float x, float width, Color color, UnityAction action)
        {
            var panel = Panel(transform, name, x, -263, width, 148);
            var image = panel.gameObject.AddComponent<Image>();
            image.color = color;
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.4f, 1.5f, 1.45f);
            colors.pressedColor = new Color(.65f, .65f, .65f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Label(panel, "Caption", caption, 0, 65, Color.white);
            return button;
        }
    }
}
