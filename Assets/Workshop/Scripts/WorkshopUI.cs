using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Workshop.Round2;

namespace Workshop.Assembly
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster))]
    public sealed class WorkshopUI : MonoBehaviour
    {
        [SerializeField] BuildManager manager;
        [SerializeField] Camera eventCamera;
        [SerializeField] string projectTitle;
        [SerializeField] string[] memberNames;
        [SerializeField] GameObject opening, order, result;
        [SerializeField] Text title, members, stage, progress, instruction, knowledge, summary;
        [SerializeField] Button begin, hint, recall, reset, replay;
        [SerializeField] Image[] dots;
        [SerializeField] Sprite empty, filled;
        Font regular, headline;
        GameObject credits;

        // Round 2 wiring. The first-round Configure signature and events are unchanged.
        enum View { Opening, Order, Result }
        const float SuccessSeconds = 5f;
        R2Flow flow;
        bool flowSubscribed;
        Canvas canvas;
        CanvasGroup group;
        bool beginRaycast = true, replayRaycast = true;
        RectTransform orderCard, replayRect, resultCard;
        Image orderCardImage, resultCardImage;
        Sprite orderCardOriginal, successPlate, resultPlate;
        Texture2D successTexture, resultTexture;
        Text resultTitle, resultNote;
        View view = View.Opening;
        int step = 1, placedInStep, requiredInStep = 1, placedTotal;
        float elapsed;
        bool successShowing;
        int successStage;
        int revealedStage;
        float successUntil;
        int hintStageShown;

        public void Configure(BuildManager manager, Camera eventCamera, string projectTitle, string[] memberNames)
        {
            this.manager = manager;
            this.eventCamera = eventCamera;
            this.projectTitle = projectTitle;
            this.memberNames = memberNames;
        }

        void Awake()
        {
            if (!manager || !eventCamera)
            {
                Debug.LogError("WorkshopUI 缺少 BuildManager 或 XR 主相机", this);
                enabled = false;
                return;
            }
            canvas = GetComponent<Canvas>();
            group = GetComponent<CanvasGroup>();
            if (!group) group = gameObject.AddComponent<CanvasGroup>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            regular = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 54);
            headline = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "Noto Serif CJK SC", "PingFang SC" }, 96);
            foreach (var label in GetComponentsInChildren<Text>(true))
                label.font = label.fontStyle == FontStyle.Bold ? headline : regular;

            var setup = GetComponentInParent<Workshop.Integration.WorkshopSetup>();
            if (setup && setup.memberNames?.Length == 5)
            {
                projectTitle = setup.projectTitle;
                memberNames = setup.memberNames;
            }
            title.text = string.IsNullOrWhiteSpace(projectTitle) ? "紫禁营造师" : projectTitle;
            string names = string.Join("　", (memberNames ?? Array.Empty<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n) && !n.Contains("待填")));
            members.text = names.Length == 0 ? "六步拼成一座殿宇" : names;
            if (setup && memberNames?.Length == 5)
                credits = WorkshopCredits.Create(setup.transform, opening.GetComponent<Image>().sprite,
                    memberNames, regular, headline, eventCamera);

            orderCard = ChildRect(order, "KnowledgeCard");
            if (orderCard)
            {
                orderCardImage = orderCard.GetComponent<Image>();
                if (orderCardImage) orderCardOriginal = orderCardImage.sprite;
            }
            successPlate = MakePlate(1000, 204, 26, out successTexture);
            resultPlate = MakePlate(1000, 164, 24, out resultTexture);
            replayRect = replay ? replay.GetComponent<RectTransform>() : null;
            resultCard = ChildRect(result, "ResultCard");
            if (resultCard)
            {
                resultCardImage = resultCard.GetComponent<Image>();
                if (resultCardImage)
                {
                    resultCardImage.sprite = resultPlate;
                    resultCardImage.type = Image.Type.Simple;
                    resultCardImage.color = Color.white;
                }
            }
            resultTitle = ChildText(result, "Title");
            resultNote = ChildText(result, "Observe");
            if (begin && begin.targetGraphic) beginRaycast = begin.targetGraphic.raycastTarget;
            if (replay && replay.targetGraphic) replayRaycast = replay.targetGraphic.raycastTarget;
        }

        static RectTransform ChildRect(GameObject parent, string child)
        {
            if (!parent) return null;
            var found = parent.transform.Find(child);
            return found ? found.GetComponent<RectTransform>() : null;
        }

        static Text ChildText(GameObject parent, string child)
        {
            if (!parent) return null;
            var found = parent.transform.Find(child);
            return found ? found.GetComponent<Text>() : null;
        }

        void OnEnable()
        {
            manager.ProgressChanged += ShowProgress;
            manager.Completed += ShowResult;
            manager.ResetPerformed += ShowOpening;
            begin.onClick.AddListener(RequestStart);
            hint.onClick.AddListener(RequestHint);
            recall.onClick.AddListener(RequestRecall);
            reset.onClick.AddListener(RequestReset);
            replay.onClick.AddListener(Replay);
            if (!flow)
            {
                var found = FindObjectsByType<R2Flow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (found.Length == 1) flow = found[0];
            }
            SubscribeFlow();
            successShowing = false;
            hintStageShown = 0;
            if (manager.Total == 9) ShowResult(manager.Elapsed);
            else if (manager.Building) RestoreOrder();
            else ShowOpening();
        }

        void OnDisable()
        {
            if (credits) credits.SetActive(false);
            if (!manager) return;
            manager.ProgressChanged -= ShowProgress;
            manager.Completed -= ShowResult;
            manager.ResetPerformed -= ShowOpening;
            manager.DismissHint();
            begin.onClick.RemoveListener(RequestStart);
            hint.onClick.RemoveListener(RequestHint);
            recall.onClick.RemoveListener(RequestRecall);
            reset.onClick.RemoveListener(RequestReset);
            replay.onClick.RemoveListener(Replay);
            UnsubscribeFlow();
        }

        void OnDestroy()
        {
            UnsubscribeFlow();
            if (credits) Destroy(credits);
            if (regular) Destroy(regular);
            if (headline) Destroy(headline);
            if (successPlate) Destroy(successPlate);
            if (resultPlate) Destroy(resultPlate);
            if (successTexture) Destroy(successTexture);
            if (resultTexture) Destroy(resultTexture);
        }

        // Smooth parchment plates for long explanations. The ornate nine-slice stays on the short question/hint card.
        static Sprite MakePlate(int w, int h, float radius, out Texture2D texture)
        {
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = "WorkshopNotePlate", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[w * h];
            float halfW = w * 0.5f, halfH = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                var fill = Color32.Lerp(new Color32(255, 243, 214, 255), new Color32(255, 251, 238, 255), v);
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                    float qy = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    if (distance > 0.7f) { pixels[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    Color32 c = fill;
                    if (distance > -4.8f) c = new Color32(24, 82, 86, 255);
                    else if (distance > -7.2f) c = new Color32(206, 158, 76, 255);
                    else if (distance > -8.6f) c = new Color32(255, 252, 240, 255);
                    c.a = (byte)(Mathf.Clamp01(0.5f - distance) * 255f);
                    pixels[y * w + x] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "WorkshopNotePlate";
            return sprite;
        }

        // ---------- pairing with the optional Round 2 panel ----------
        void SubscribeFlow()
        {
            if (!flow) return;
            flow.AttachUi(this);
            if (flowSubscribed) return;
            flow.ViewChanged += ApplyFlowState;
            flowSubscribed = true;
        }

        void UnsubscribeFlow()
        {
            if (!flowSubscribed) return;
            if (flow) flow.ViewChanged -= ApplyFlowState;
            flowSubscribed = false;
        }

        // R2Flow calls this once in the scene; idempotent so repeated enable/rebind never adds a second listener.
        public void AttachFlow(R2Flow owner)
        {
            if (!owner) return;
            if (flow && flow != owner)
            {
                UnsubscribeFlow();
                flow = owner;
            }
            flow = owner;
            SubscribeFlow();
            if (isActiveAndEnabled) ApplyFlowState();
        }

        public void DetachFlow(R2Flow owner)
        {
            if (!owner || flow != owner) return;
            UnsubscribeFlow();
            flow = null;
            if (isActiveAndEnabled) ApplyFlowState();
        }

        void ApplyFlowState()
        {
            if (!isActiveAndEnabled || !manager) return;
            Render();
        }

        // ---------- first-round events ----------
        // A round 2 page, an accepted trip between areas or the timed race owns the world; the first-round buttons must not mutate it.
        bool BaseInputLocked => flow && (flow.BlocksBaseInput || flow.IsRaceMode);

        void RequestStart()
        {
            if (BaseInputLocked) return;
            manager.StartBuild();
        }

        void RequestRecall()
        {
            if (flow && flow.BlocksBaseInput) return;
            manager.RecallLoosePieces();
        }

        void RequestReset()
        {
            if (BaseInputLocked) return;
            manager.ResetBuild();
        }

        void Replay()
        {
            if (!manager || manager.Total != 9) return;
            // Even a click that was already queued before the panel greyed out cannot reset the finished round while travel is pending or racing.
            if (BaseInputLocked) return;
            manager.ResetBuild();
            manager.StartBuild();
        }

        void RequestHint()
        {
            if (!manager) return;
            if (flow && flow.BlocksBaseInput) return;
            manager.ShowHint();
            if (flow) flow.NotifyHintPressed();      // R2Flow counts only during the timed race and only once per stage
            if (!manager.Building) return;
            hintStageShown = step;
            successShowing = false;
            Render();
        }

        // Restores what the player is looking at after a disable/enable or a late bind. It never replays a first-time reveal.
        void RestoreOrder()
        {
            successShowing = false;
            hintStageShown = 0;
            view = View.Order;
            step = (int)manager.Stage + 1;
            placedInStep = manager.InStep;
            requiredInStep = manager.Required;
            placedTotal = manager.Total;
            elapsed = manager.Elapsed;
            // Stages already finished in this round were revealed when they happened; only later completions may open a new card.
            revealedStage = placedTotal <= 0 ? 0 : placedTotal <= 4 ? 1 : Mathf.Min(5, placedTotal - 3);
            Render();
        }

        void ShowOpening()
        {
            successShowing = false;
            revealedStage = 0;
            hintStageShown = 0;
            view = View.Opening;
            step = 1;
            placedInStep = 0;
            requiredInStep = 1;
            placedTotal = 0;
            elapsed = 0f;
            foreach (var dot in dots) if (dot) dot.sprite = empty;
            progress.text = summary.text = "";
            if (knowledge) knowledge.gameObject.SetActive(false);
            if (instruction) instruction.text = "";
            Render();
        }

        void ShowProgress(int nextStep, int count, int required, int total)
        {
            int previousStep = step;
            step = nextStep;
            placedInStep = count;
            requiredInStep = required;
            placedTotal = total;
            if (step != previousStep) hintStageShown = 0;

            if (flow && flow.IsRaceMode)
            {
                // Racing uses the original BuildManager timer and HUD; answers and intermediate explanations stay hidden.
                successShowing = false;
                Render();
                return;
            }
            view = View.Order;
            int completed = WorkshopKnowledge.CompletedStage(total);
            if (completed >= 1 && completed <= 5)
            {
                // First reveal only. Duplicate or stale progress for a stage already celebrated never reopens its card.
                if (completed > revealedStage)
                {
                    revealedStage = completed;
                    successShowing = true;
                    successStage = completed;
                    successUntil = Time.unscaledTime + SuccessSeconds;
                }
            }
            else
            {
                // Start, the first three pillars: end any success card and immediately show the newest work order.
                successShowing = false;
            }
            Render();
        }

        void ShowResult(float seconds)
        {
            if (flow && flow.IsRaceMode) return;     // racing results belong to R2Flow; never open the ordinary result popup
            successShowing = false;
            hintStageShown = 0;
            view = View.Result;
            elapsed = seconds;
            Render();
        }

        void Update()
        {
            if (!successShowing) return;
            if (Time.unscaledTime < successUntil) return;
            successShowing = false;
            if (view == View.Order && isActiveAndEnabled && !(flow && flow.IsRaceMode)) Render();
        }

        // ---------- rendering ----------
        void Render()
        {
            if (!manager || !canvas) return;
            if (credits) credits.SetActive(view == View.Opening && !BaseInputLocked);
            if (flow && flow.IsRaceMode)
            {
                SetBlocked(false);
                if (flow.IsRaceTiming)
                {
                    canvas.enabled = true;
                    RenderRaceOrder();
                }
                else
                {
                    canvas.enabled = false;
                }
                return;
            }
            canvas.enabled = true;
            SetBlocked(flow && flow.BlocksBaseInput);
            switch (view)
            {
                case View.Opening:
                    RenderOpening();
                    break;
                case View.Order:
                    if (successShowing && successStage >= 1 && successStage <= 5) RenderSuccess();
                    else RenderQuestion();
                    break;
                case View.Result:
                    RenderResult();
                    break;
            }
        }

        void SetBlocked(bool blocked)
        {
            if (group) group.blocksRaycasts = !blocked;
            if (begin && begin.targetGraphic) begin.targetGraphic.raycastTarget = blocked ? false : beginRaycast;
            if (replay && replay.targetGraphic) replay.targetGraphic.raycastTarget = blocked ? false : replayRaycast;
        }

        void Show(GameObject page)
        {
            opening.SetActive(page == opening);
            order.SetActive(page == order);
            result.SetActive(page == result);
        }

        void RenderOpening()
        {
            reset.gameObject.SetActive(true);
            Show(opening);
        }

        void RenderQuestion()
        {
            reset.gameObject.SetActive(true);
            Show(order);
            var entry = WorkshopKnowledge.Entries[Mathf.Clamp(step, 1, WorkshopKnowledge.StageCount) - 1];
            stage.text = entry.Title;
            progress.text = $"第 {step}/6 步　 本步 {placedInStep}/{requiredInStep}　 已装 {placedTotal}/9";
            SetDots();
            bool hintOn = hintStageShown == step;
            LayoutCard(false, hintOn);
            instruction.text = entry.Question;
            knowledge.gameObject.SetActive(hintOn);
            knowledge.text = hintOn ? "提示：" + entry.Hint : "";
        }

        void RenderSuccess()
        {
            reset.gameObject.SetActive(true);
            Show(order);
            // The card celebrates the stage that just finished, not the work order that has already advanced past it.
            progress.text = $"已完成 {successStage}/6 步　 已装 {placedTotal}/9";
            SetDots();
            var entry = WorkshopKnowledge.Entries[successStage - 1];
            stage.text = WorkshopKnowledge.SuccessHeading;
            LayoutCard(true, false);
            instruction.text = entry.Explanation;
            knowledge.gameObject.SetActive(true);
            knowledge.text = $"当前进度 {successStage}/6";
        }

        void RenderRaceOrder()
        {
            reset.gameObject.SetActive(false);       // withdrawal is R2Flow's timed "退赛", never the ordinary reset
            Show(order);
            var entry = WorkshopKnowledge.Entries[Mathf.Clamp(step, 1, WorkshopKnowledge.StageCount) - 1];
            stage.text = "工匠竞速";                  // component names stay hidden until the race is over
            progress.text = $"竞速中　 第 {step}/6 步　 已装 {placedTotal}/9";
            SetDots();
            bool hintOn = hintStageShown == step;
            LayoutCard(false, hintOn);
            // During a race the stage prompt is redrawn without any component name; the stage number, counts and requested hint stay available.
            instruction.text = entry.RacePrompt;
            knowledge.gameObject.SetActive(hintOn);
            knowledge.text = hintOn ? "提示：" + entry.Hint : "";
        }

        void SetDots()
        {
            for (int i = 0; i < dots.Length; i++) dots[i].sprite = i < placedTotal ? filled : empty;
        }

        void LayoutCard(bool success, bool withHint)
        {
            bool tall = success || withHint;
            if (orderCard)
            {
                orderCard.anchoredPosition = new Vector2(0, tall ? -86f : -75f);
                orderCard.sizeDelta = new Vector2(1000, tall ? 204f : 172f);
            }
            if (orderCardImage && successPlate)
            {
                orderCardImage.sprite = success ? successPlate : orderCardOriginal;
                orderCardImage.type = success ? Image.Type.Simple : Image.Type.Sliced;
                orderCardImage.color = Color.white;
            }
            var task = instruction.rectTransform;
            var note = knowledge.rectTransform;
            if (success)
            {
                task.anchoredPosition = new Vector2(0, -72f);
                task.sizeDelta = new Vector2(940, 140);
                Style(instruction, 27, 40);
                note.anchoredPosition = new Vector2(0, -155f);
                note.sizeDelta = new Vector2(930, 44);
                Style(knowledge, 24, 34);
            }
            else if (withHint)
            {
                task.anchoredPosition = new Vector2(0, -53f);
                task.sizeDelta = new Vector2(930, 86);
                Style(instruction, 25, 36);
                note.anchoredPosition = new Vector2(0, -131f);
                note.sizeDelta = new Vector2(930, 90);
                Style(knowledge, 24, 35);
            }
            else
            {
                task.anchoredPosition = new Vector2(0, -75f);
                task.sizeDelta = new Vector2(930, 150);
                Style(instruction, 26, 40);
                note.anchoredPosition = new Vector2(0, -105f);
                note.sizeDelta = new Vector2(904, 50.75f);
                Style(knowledge, 21, 35);
            }
        }

        void RenderResult()
        {
            reset.gameObject.SetActive(true);
            Show(result);
            int time = Mathf.FloorToInt(elapsed);
            if (resultTitle) resultTitle.text = WorkshopKnowledge.SuccessHeading;
            summary.text = $"已装 9/9　用时 {time / 60:00}:{time % 60:00}　当前进度 6/6";
            if (resultNote) resultNote.text = WorkshopKnowledge.Entries[5].Explanation;
            // Complete page carries the sixth knowledge card together with 9/9 and the elapsed time.
            if (resultTitle)
            {
                var rt = resultTitle.rectTransform;
                rt.anchoredPosition = new Vector2(0, 72f);
                rt.sizeDelta = new Vector2(900, 124);
                Style(resultTitle, 56, 88);
            }
            var sum = summary.rectTransform;
            sum.anchoredPosition = new Vector2(0, -8f);
            sum.sizeDelta = new Vector2(930, 54);
            Style(summary, 26, 42);
            if (resultCard)
            {
                resultCard.anchoredPosition = new Vector2(0, -118f);
                resultCard.sizeDelta = new Vector2(1000, 164);
            }
            if (resultNote)
            {
                var rt = resultNote.rectTransform;
                rt.anchoredPosition = new Vector2(0, -118f);
                rt.sizeDelta = new Vector2(940, 146);
                Style(resultNote, 26, 40);
            }
            if (replayRect)
            {
                replayRect.anchoredPosition = new Vector2(0, -292f);
                replayRect.sizeDelta = new Vector2(580, 144);
            }
        }

        static void Style(Text label, int min, int max)
        {
            label.resizeTextForBestFit = true;
            label.fontSize = max;
            label.resizeTextMaxSize = max;
            label.resizeTextMinSize = min;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.supportRichText = false;
            label.lineSpacing = 1f;
        }
    }
}
