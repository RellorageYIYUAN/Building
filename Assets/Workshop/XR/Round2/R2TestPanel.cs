using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Workshop.Round2
{
    // Editor-only controls, created exclusively in R2WorldTest. No gameplay verdicts.
    public sealed class R2TestPanel : MonoBehaviour
    {
        [SerializeField] R2World world;
        [SerializeField] Camera xrCamera;
        [SerializeField] Transform court, gate, hall;
        RectTransform panel;
        Text status;
        GameObject desks, fault, reset, back, landing;
        Slider separation, time;
        Font font;

        public void Configure(R2World api, Camera camera, Transform courtUI, Transform gateUI, Transform hallUI)
        {
            gameObject.tag = "EditorOnly";
            world = api;
            xrCamera = camera;
            court = courtUI;
            gate = gateUI;
            hall = hallUI;
        }

        void Start()
        {
            font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 36);
            panel = new GameObject("World controls", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(transform, false);
            panel.localScale = Vector3.one * .001f;
            panel.sizeDelta = new(980, 600);
            var canvas = panel.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = xrCamera;
            panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            panel.gameObject.AddComponent<GraphicRaycaster>();
            panel.gameObject.AddComponent<Image>().color = new Color32(22, 49, 55, 245);
            status = Label(panel, "A · 场景联调", 0, 232, 934, 35);
            Label(panel, "时辰", -371, -208, 155);
            time = Scale(panel, "Time", -208, world.SetTimeOfDay);
            time.SetValueWithoutNotify(.5f);
            desks = Rect(panel, "Models", 0, 0, 980, 400).gameObject;
            Button(desks.transform, "Study", "分层", -307, 119, () => Desk(R2Desk.Study));
            Button(desks.transform, "Compare", "找不同", 0, 119, () => Desk(R2Desk.Compare));
            Button(desks.transform, "Normal", "还原", 307, 119, () => Desk(R2Desk.Normal));
            Label(desks.transform, "层距", -371, 0, 155);
            separation = Scale(desks.transform, "Separation", 0, world.SetSeparation);
            Button(desks.transform, "Gate", "通关后入殿", -307, -107, () => Travel(R2Area.Gate));
            Button(desks.transform, "Preview", "看样", 0, -107, () => Desk(R2Desk.RaceView));
            Button(desks.transform, "Covered", "遮样", 307, -107, () => Desk(R2Desk.Covered));
            back = Button(panel, "Back", "返回工坊", 0, -68, () => Travel(R2Area.Court));
            landing = Button(panel, "Inside", "门内落点", 0, 68, () => Travel(R2Area.Hall));
            fault = Button(panel, "Fault", "缺斗栱", -160, 68, () => world.SetInspectionFault(true));
            reset = Button(panel, "Repair", "复原", 160, 68, () => world.SetInspectionFault(false));
            Show(R2Area.Court);
        }

        void OnEnable()
        {
            world.Arrived += Show;
            world.TravelFailed += Failure;
            world.GatePassable += Passable;
            world.Selected += Pick;
            world.ResetPerformed += Clear;
        }

        void OnDisable()
        {
            if (!world) return;
            world.Arrived -= Show;
            world.TravelFailed -= Failure;
            world.GatePassable -= Passable;
            world.Selected -= Pick;
            world.ResetPerformed -= Clear;
        }

        void Desk(R2Desk mode)
        {
            world.SetDesk(mode);
            separation.SetValueWithoutNotify(0);
        }

        void Travel(R2Area area)
        {
            if (!world.TryTravel(area)) status.text = "未开放，检查通关、展台模式及门角";
        }

        void Show(R2Area area)
        {
            var at = area == R2Area.Court ? court : area == R2Area.Gate ? gate : hall;
            panel.SetPositionAndRotation(at.position, at.rotation);
            desks.SetActive(area == R2Area.Court);
            back.SetActive(area != R2Area.Court);
            landing.SetActive(area == R2Area.Gate);
            fault.SetActive(area == R2Area.Hall);
            reset.SetActive(area == R2Area.Hall);
            status.text = area == R2Area.Gate ? "近手握门环，向前推开" : "A · 场景联调   /   " + area;
        }

        void LateUpdate()
        {
            if (world.Area == R2Area.Hall) panel.SetPositionAndRotation(hall.position, hall.rotation);
        }

        void Clear()
        {
            separation.SetValueWithoutNotify(0);
            time.SetValueWithoutNotify(.5f);
        }

        void Pick(R2Station station, string id) => status.text = station + "   /   " + id;
        void Failure(R2Area area) => status.text = "未抵达 " + area + "，请重试";
        void Passable(bool open) => status.text = open ? "已开门，可步行或选择落点" : "门已关闭";

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.sizeDelta = new(w, h);
            r.anchoredPosition = new(x, y);
            return r;
        }

        Text Label(Transform parent, string value, float x, float y, float width, int size = 32)
        {
            var label = Rect(parent, "Caption", x, y, width, 78).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        GameObject Button(Transform parent, string name, string text, int x, int y, UnityEngine.Events.UnityAction action)
        {
            var go = Rect(parent, name, x, y, 284, 80).gameObject;
            var image = go.AddComponent<Image>();
            image.color = new Color32(37, 119, 109, 255);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Label(go.transform, text, 0, 0, 278);
            return go;
        }

        static Slider Scale(Transform parent, string name, int y, UnityEngine.Events.UnityAction<float> action)
        {
            var r = Rect(parent, name, 80, y, 690, 52);
            r.gameObject.AddComponent<Image>().color = new Color32(65, 87, 89, 255);
            var thumb = Rect(r, "Handle", 0, 0, 44, 0);
            var image = thumb.gameObject.AddComponent<Image>();
            image.color = new Color32(245, 190, 87, 255);
            var slider = r.gameObject.AddComponent<Slider>();
            slider.handleRect = thumb;
            slider.targetGraphic = image;
            slider.onValueChanged.AddListener(action);
            return slider;
        }
    }
}
