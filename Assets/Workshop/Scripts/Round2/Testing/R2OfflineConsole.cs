using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Workshop.Round2.Testing
{
    // Test-scene-only control strip. It lives beside R2RulesTest's panel and is never part of R2Panel.prefab.
    public sealed class R2OfflineConsole : MonoBehaviour
    {
        [SerializeField] R2MockWorld mock;
        [SerializeField] R2Flow flow;

        Font font, bold;
        Text status, failCaption;
        Button failLabel;
        string last = "就绪：可直接点左侧面板入口，或用本台模拟首轮进度与世界事件。";

        public void Configure(R2MockWorld world, R2Flow owner)
        {
            mock = world;
            flow = owner;
        }

        void Start()
        {
            var canvas = GetComponent<Canvas>();
            if (!canvas) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            if (!canvas.worldCamera && Camera.main) canvas.worldCamera = Camera.main;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 40);
            bold = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC" }, 40);
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(900, 800);

            var bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.15f, 0.18f, 0.94f);
            bg.raycastTarget = true;

            Label("离线联调台 · 仅测试场景", 0, 360, 860, 56, 40, true, new Color(1f, 0.88f, 0.62f));
            Label("模拟 A 的进度、选中、门与传送事件；不属于正式世界实现。", 0, 320, 860, 40, 24, false, new Color(0.78f, 0.86f, 0.84f));
            Label("首轮进度 / 竞速", -300, 286, 270, 36, 25, true, new Color(1f, 0.86f, 0.58f));
            Label("模拟点选（按当前模式）", 0, 286, 270, 36, 25, true, new Color(1f, 0.86f, 0.58f));
            Label("门 · 传送 · 巡检", 300, 286, 270, 36, 25, true, new Color(1f, 0.86f, 0.58f));

            int row = 0;
            Btn(-300, 240 - 58 * row++, "开始营造", () => Report(mock.StartOrdinary() ? "普通: 已发 (1,0,1,0)" : "普通: 当前不能开始"));
            Btn(-300, 240 - 58 * row++, "放一件 (+1)", () => Report(mock.PlaceNext() ? "普通/竞速: 已放一件" : "当前不能放件"));
            Btn(-300, 240 - 58 * row++, "普通重置", () => Report(mock.OrdinaryReset() ? "普通: 已重置回开场" : "重置被忽略"));
            Btn(-300, 240 - 58 * row++, "普通重玩", () => Report(mock.ReplayOrdinary() ? "普通: 重置并再次开始" : "当前不能重玩"));
            Btn(-300, 240 - 58 * row++, "竞速完成 65.2s", () => FinishAt(65.2f));
            Btn(-300, 240 - 58 * row++, "竞速完成 66.0s", () => FinishAt(66.0f));
            Btn(-300, 240 - 58 * row++, "主动提示 +1", () => { int before = flow ? flow.RaceHintCount : 0; if (flow) flow.NotifyHintPressed(); Report("有效提示请求: " + before + " → " + (flow ? flow.RaceHintCount : 0)); });

            row = 0;
            Btn(0, 240 - 58 * row++, "点 台基 Base_01", () => Pick("Base_01"));
            Btn(0, 240 - 58 * row++, "点 立柱 Pillar_01", () => Pick("Pillar_01"));
            Btn(0, 240 - 58 * row++, "点 前柱 Pillar_02", () => Pick("Pillar_02"));
            Btn(0, 240 - 58 * row++, "点 额枋 Frame_01", () => Pick("Frame_01"));
            Btn(0, 240 - 58 * row++, "点 斗栱 Bracket_01", () => Pick("Bracket_01"));
            Btn(0, 240 - 58 * row++, "点 屋顶 Roof_01", () => Pick("Roof_01"));
            Btn(0, 240 - 58 * row++, "点 正脊 Ridge_01", () => Pick("Ridge_01"));

            row = 0;
            Btn(300, 240 - 58 * row++, "推开到 65°", () => { mock.RaiseGate(true); Report("门: GatePassable(true)"); });
            Btn(300, 240 - 58 * row++, "关门回 55° 以下", () => { mock.RaiseGate(false); Report("门: GatePassable(false)"); });
            Btn(300, 240 - 58 * row++, "踩门内落点进殿", () => Report(mock.StepOnHallLanding() ? "已到 Hall" : "门未开或不在门前"));
            failLabel = Btn(300, 240 - 58 * row++, "下次传送失败: 关", ToggleFail);
            failCaption = failLabel.GetComponentInChildren<Text>(true);
            Btn(300, 240 - 58 * row++, "清空调试计数", () => { mock.ClearLog(); Report("已清空调试调用记录（不影响图鉴、最佳与首轮标记）"); });

            status = Label("", 0, -340, 860, 96, 25, false, new Color(0.92f, 0.95f, 0.90f));
            status.alignment = TextAnchor.UpperLeft;
        }

        void Update()
        {
            if (!status || !mock) return;
            string state = $"区域 {mock.Area} · 展台 {mock.Desk} · 光照 {mock.AppliedTime:0.00} · 已装 {mock.PlacedTotal}/9 · 重置 {mock.ResetEvents} · 计时开始 {mock.BeginRaceApplied}";
            if (flow) state += $" · 流模式 {flow.Mode} · 计时中 {flow.IsRaceTiming} · 提示 {flow.RaceHintCount} · 图鉴 {flow.UnlockedCards}/6";
            status.text = last + "\n" + state + (mock.Busy ? "\n传送进行中…" : "");
            if (failCaption) failCaption.text = "下次传送失败: " + (mock.FailNextTravel ? "开" : "关");
        }

        void Pick(string id)
        {
            if (!flow || !mock) return;
            R2Station station = flow.Mode == R2Flow.R2Mode.Compare ? R2Station.Difference
                : mock.Area == R2Area.Hall ? R2Station.Inspection : R2Station.Study;
            mock.RaiseSelected(station, id);
            Report("模拟点选 " + station + " / " + id);
        }

        void ToggleFail()
        {
            if (!mock) return;
            mock.FailNextTravel = !mock.FailNextTravel;
            Report("下一次被受理的传送将" + (mock.FailNextTravel ? "失败" : "正常抵达"));
        }

        void FinishAt(float seconds)
        {
            if (!flow || !mock) return;
            if (!flow.IsRaceTiming) { Report("不在竞速计时中，忽略完成"); return; }
            mock.NextFinishElapsed = seconds;
            int guard = 0;
            while (mock.IsBuilding && guard++ < 12) mock.PlaceNext();
            Report("竞速按 " + seconds.ToString("0.0") + " 秒完成余下件数");
        }

        void Report(string message)
        {
            last = message;
            if (status) status.text = last;
        }

        Button Btn(float x, float y, string caption, UnityAction action)
        {
            var go = new GameObject(caption, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(270, 50);
            rt.localScale = Vector3.one;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.16f, 0.36f, 0.40f, 1f);
            image.raycastTarget = true;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.85f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            var text = Label(caption, 0, 0, 262, 46, 26, false, Color.white, rt);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return button;
        }

        Text Label(string content, float x, float y, float w, float h, int size, bool isBold, Color color, Transform parent = null)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent ? parent : transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            var text = go.AddComponent<Text>();
            text.font = isBold ? bold : font;
            text.fontStyle = isBold ? FontStyle.Bold : FontStyle.Normal;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size - 8);
            text.resizeTextMaxSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
            if (bold) Destroy(bold);
        }
    }
}
