using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Workshop.Assembly;

namespace Workshop.Round2
{
    // Round 2 rules and world-space panel. One instance lives on the always-enabled R2Panel root.
    // World actions go only through A's R2World (or the offline sandbox port in R2RulesTest); progress, completion and reset come only from its forwarded events.
    [DisallowMultipleComponent]
    public sealed class R2Flow : MonoBehaviour
    {
        public enum R2Mode { None, Study, Codex, Compare, Race }
        enum BaseView { Opening, Building, Result }
        enum RacePhase { None, Confirm, AwaitingReset, Preview, Timing, Result, Leaving }
        enum InspectPhase { None, Overview, Locate, Method, Passed }

        public const float PreviewSeconds = 10f;
        public const float Noon = 0.5f;

        // ---------- serialized configuration written by A's generator or the sandbox ----------
        [SerializeField] R2World world;
        [SerializeField] Camera xrCamera;
        [SerializeField] Transform courtUI, gateUI, hallUI;

        // ---------- serialized view, built by R2PanelBuilder ----------
        [SerializeField] GameObject pageOpening, pageResult, pageMore, pageStudy, pageCodexList, pageCodexDetail,
            pageCompare, pageRaceConfirm, pageRacePreview, pageRaceResult, pageGate, pageHall, timeBar;

        [Header("Opening entries")]
        [SerializeField] Button openingStudy, openingCodex, openingRace, openingCompare, openingSwitchPlayer;
        [SerializeField] Text openingHint;

        [Header("Result entries")]
        [SerializeField] Button resultEnterHall, resultMore;
        [SerializeField] Text resultHint;

        [Header("More menu")]
        [SerializeField] Button moreStudy, moreCodex, moreRace, moreCompare, moreClose;

        [Header("Study")]
        [SerializeField] Slider studySlider;
        [SerializeField] Text studyFeedback, studyStatus;
        [SerializeField] Button studyExit;

        [Header("Codex")]
        [SerializeField] Button codexBack;
        [SerializeField] Text codexCount;
        [SerializeField] Button[] codexCells;
        [SerializeField] Image[] codexThumbs;
        [SerializeField] Image[] codexLocks;
        [SerializeField] Text[] codexLabels;
        [SerializeField] Button codexPrev, codexNext, codexDetailBack;
        [SerializeField] Image codexDetailThumb;
        [SerializeField] Text codexDetailTitle, codexDetailBody;

        [Header("Compare")]
        [SerializeField] Text comparePrompt, compareProgress, compareFeedback, compareRevealLabel;
        [SerializeField] Button compareReveal, compareAgain, compareExit;

        [Header("Race")]
        [SerializeField] Button raceConfirmStart, raceConfirmCancel;
        [SerializeField] Text raceCountdown;
        [SerializeField] Button racePreviewCancel;
        [SerializeField] Text raceResultTime, raceResultHints, raceResultBest, raceResultBadge;
        [SerializeField] Button raceAgain, raceToWorkshop;

        [Header("Gate")]
        [SerializeField] Text gateInstruction, gateSubtext, gateStatus;
        [SerializeField] Button gateReturn;

        [Header("Hall")]
        [SerializeField] Text hallTitle, hallPrompt, hallFeedback, hallHoldNote;
        [SerializeField] Button hallClaim, hallReturn, hallHold, repairFrame, repairRidge, repairBracket;
        [SerializeField] Image hallSeal;

        [Header("Time of day")]
        [SerializeField] Image timeIcon;
        [SerializeField] Sprite[] timeIcons;
        [SerializeField] Text timeState;
        [SerializeField] Slider timeSlider;
        [SerializeField] Button timeNoon, raceQuit;

        // ---------- runtime ----------
        IR2WorldPort offlinePort;
        IR2WorldPort port;
        WorkshopUI baseUI;
        Canvas canvas;
        Font regular, headline;
        bool viewBound, bound, suppressEvents;

        readonly R2Codex codex = new R2Codex();
        readonly R2RaceLedger ledger = new R2RaceLedger();
        readonly HashSet<string> compareFound = new HashSet<string>(StringComparer.Ordinal);

        R2Area area = R2Area.Court;
        R2Mode mode = R2Mode.None;
        BaseView baseView = BaseView.Opening;
        bool firstClear, moreOpen;

        // study
        bool studySolved;
        float separation;
        string studyMessage = "";

        // codex
        bool codexDetail;
        int codexSelected;

        // compare
        bool compareRevealed;
        string compareMessage = "";

        // race
        RacePhase racePhase = RacePhase.None;
        float savedTime = Noon;
        float previewDeadline;
        int previewSecond = -1;
        int raceHints, hintCountedStage, raceStage = 1;
        float raceElapsed;
        int raceTicks, raceHintsFinal;
        bool raceNewRecord;

        // time of day
        float timeValue = Noon;

        // travel & inspection
        bool gateOpen, travelPending, holdComparing;
        R2Area travelDestination;
        string travelNotice = "", resultMessage = "", gateNotice = "", hallMessage = "";
        InspectPhase inspection = InspectPhase.None;

        const string CompareTask = "左边是原样，右边有三处变化。请在右边逐一点出。";
        const string CompareStart = "请在右侧模型上，逐一点出与原样不同的地方。";
        const string StudyTask = "请拉开各层，点出托住外伸屋檐的那一层。";
        const string StudyStart = "拖动滑条分开各层，观察它们如何叠合，再点选你的答案。";
        static readonly string[] DifferenceIds = { "Base_01", "Pillar_02", "Ridge_01" };
        static readonly string[] DifferenceHits =
        {
            "台基转了半圈。“看看前阶，它转到背面去了。”",
            "右前柱缺失。“这里的柱位空了。”",
            "正脊沿横向偏移。“脊端与座的位置没有对齐。”"
        };
        static readonly string[] DifferenceLines =
        {
            "台基转了半圈：前阶转到背面去了。",
            "右前柱缺失：这里的柱位空了。",
            "正脊沿横向偏移：脊端与座的位置没有对齐。"
        };

        // ---------- public read-only state for the first-round UI and checks ----------
        public bool IsRaceMode => mode == R2Mode.Race && racePhase != RacePhase.None && racePhase != RacePhase.Confirm;
        public bool IsRaceTiming => mode == R2Mode.Race && racePhase == RacePhase.Timing;
        public int RaceHintCount => raceHints;
        public float TimeValue => timeValue;
        public R2Area CurrentArea => area;
        public R2Mode Mode => mode;
        public int UnlockedCards => codex.Count;
        public bool FirstClear => firstClear;
        public bool HasBest => ledger.HasBest;
        public int BestTicks => ledger.BestTicks;
        public int BestHints => ledger.BestHints;

        // True while an extra page (anything other than the court's own entry cards and the racing HUD) owns the panel.
        public bool BlocksBaseInput
        {
            get
            {
                // An accepted trip owns the round until it lands or fails, including a click that was already queued.
                if (travelPending || (bound && port != null && port.TravelBusy)) return true;
                if (area != R2Area.Court) return true;
                if (mode == R2Mode.None) return moreOpen;
                if (mode == R2Mode.Race) return racePhase != RacePhase.Timing;
                return true;
            }
        }

        public event Action ViewChanged;

        // ---------- lifecycle & binding ----------
        public void Configure(R2World r2World, Camera camera, Transform court, Transform gate, Transform hall)
        {
            world = r2World;
            offlinePort = null;
            xrCamera = camera;
            courtUI = court;
            gateUI = gate;
            hallUI = hall;
            if (Application.isPlaying && isActiveAndEnabled && viewBound) RebindLive();
        }

        // Sandbox entry. Only R2RulesTest calls this; R2Panel.prefab never serializes an offline port.
        public void ConfigureOffline(IR2WorldPort sandbox, Camera camera, Transform court, Transform gate, Transform hall)
        {
            offlinePort = sandbox ?? throw new ArgumentNullException(nameof(sandbox));
            world = null;
            xrCamera = camera;
            courtUI = court;
            gateUI = gate;
            hallUI = hall;
            if (Application.isPlaying && isActiveAndEnabled && viewBound) RebindLive();
        }

        Sprite cellSprite;
        Texture2D cellTexture;

        void Awake()
        {
            canvas = GetComponent<Canvas>();
            regular = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 54);
            headline = Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "Noto Serif CJK SC", "PingFang SC" }, 96);
            foreach (var label in GetComponentsInChildren<Text>(true))
                label.font = label.fontStyle == FontStyle.Bold ? headline : regular;
            StyleView();
        }

        // Readability polish applied at runtime so the already-generated main scene keeps its prefab overrides intact.
        void StyleView()
        {
            CompactCaption(timeNoon, 28, 16);
            CompactCaption(raceQuit, 28, 16);
            if (codexCells == null || codexCells.Length == 0) return;
            cellTexture = new Texture2D(280, 176, TextureFormat.RGBA32, false, false)
            {
                name = "R2CellPlate", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            const int w = 280, h = 176;
            var pixels = new Color32[w * h];
            float halfW = w * 0.5f, halfH = h * 0.5f, radius = 22f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                var fill = Color32.Lerp(new Color32(255, 240, 208, 255), new Color32(255, 251, 238, 255), v);
                for (int x = 0; x < w; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                    float qy = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    if (distance > 0.6f) { pixels[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    Color32 c = fill;
                    if (distance > -4.2f) c = new Color32(24, 82, 86, 255);
                    else if (distance > -6.2f) c = new Color32(206, 158, 76, 255);
                    else if (distance > -7.4f) c = new Color32(255, 252, 240, 255);
                    c.a = (byte)(Mathf.Clamp01(0.5f - distance) * 255f);
                    pixels[y * w + x] = c;
                }
            }
            cellTexture.SetPixels32(pixels);
            cellTexture.Apply(false, false);
            cellSprite = Sprite.Create(cellTexture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            cellSprite.name = "R2CellPlate";
            foreach (var cell in codexCells)
            {
                if (!cell || !(cell.targetGraphic is Image plate)) continue;
                plate.sprite = cellSprite;
                plate.type = Image.Type.Simple;
                plate.color = Color.white;
                plate.pixelsPerUnitMultiplier = 1f;
            }
        }

        static void CompactCaption(Button button, int max, int min)
        {
            if (!button) return;
            var caption = button.GetComponentInChildren<Text>(true);
            if (!caption) return;
            caption.resizeTextForBestFit = true;
            caption.fontSize = max;
            caption.resizeTextMaxSize = max;
            caption.resizeTextMinSize = min;
        }

        void OnEnable()
        {
            BindView();
            TryBindPort();
            ApplyCamera();
            PairBaseUI();
            Refresh();
        }

        void Start()
        {
            // A runtime Configure may arrive after OnEnable in a sandbox; retry once everything has woken up.
            if (!bound) TryBindPort();
            PairBaseUI();
            ApplyCamera();
            Refresh();
        }

        void OnDisable()
        {
            suppressEvents = true;
            try { CleanupInteractive(); }
            finally { suppressEvents = false; }
            UnbindPort();
            UnbindView();
            if (baseUI)
            {
                var ui = baseUI;
                baseUI = null;
                ui.DetachFlow(this);
            }
        }

        void OnDestroy()
        {
            if (regular) Destroy(regular);
            if (headline) Destroy(headline);
            if (cellSprite) Destroy(cellSprite);
            if (cellTexture) Destroy(cellTexture);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseCompareHold();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseCompareHold();
        }

        void RebindLive()
        {
            suppressEvents = true;
            try { CleanupInteractive(); }
            finally { suppressEvents = false; }
            UnbindPort();
            TryBindPort();
            ApplyCamera();
            PairBaseUI();
            Refresh();
        }

        void ApplyCamera()
        {
            if (canvas && xrCamera) canvas.worldCamera = xrCamera;
        }

        void TryBindPort()
        {
            IR2WorldPort next = offlinePort ?? (world ? new R2WorldPort(world) : null);
            if (next == null) return;
            if (bound && ReferenceEquals(port, next)) return;
            UnbindPort();
            port = next;
            port.Arrived += OnArrived;
            port.TravelFailed += OnTravelFailed;
            port.GatePassable += OnGatePassable;
            port.Selected += OnSelected;
            port.ProgressChanged += OnProgress;
            port.Completed += OnCompleted;
            port.ResetPerformed += OnResetPerformed;
            bound = true;
            area = port.Area;
            if (area == R2Area.Hall && inspection == InspectPhase.None) inspection = InspectPhase.Overview;
            // Bind and rebind read the world's live state instead of assuming a closed gate or an idle trip.
            gateOpen = port.GateOpen;
            travelPending = port.TravelBusy;
            if (travelPending) ShowPendingTravel();
        }

        void ShowPendingTravel()
        {
            if (travelDestination == R2Area.Gate) resultMessage = "正在前往宫门…";
            else if (area == R2Area.Gate) gateNotice = "正在返回工坊…";
            else if (area == R2Area.Hall) travelNotice = "正在返回工坊…";
        }

        void UnbindPort()
        {
            if (!bound || port == null)
            {
                bound = false;
                return;
            }
            port.Arrived -= OnArrived;
            port.TravelFailed -= OnTravelFailed;
            port.GatePassable -= OnGatePassable;
            port.Selected -= OnSelected;
            port.ProgressChanged -= OnProgress;
            port.Completed -= OnCompleted;
            port.ResetPerformed -= OnResetPerformed;
            bound = false;
        }

        void PairBaseUI()
        {
            if (!isActiveAndEnabled) return;
            if (!baseUI)
            {
                var found = FindObjectsByType<WorkshopUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (found.Length == 1) baseUI = found[0];
            }
            if (baseUI && baseUI.isActiveAndEnabled) baseUI.AttachFlow(this);
        }

        internal void AttachUi(WorkshopUI ui)
        {
            if (ui) baseUI = ui;
        }

        // Stop everything that owns the world without writing any record. Called on disable and live rebind.
        void CleanupInteractive()
        {
            var p = port;
            if (p != null)
            {
                if (area == R2Area.Hall) p.SetInspectionFault(false);
                if (mode == R2Mode.Study || mode == R2Mode.Compare) p.SetDesk(R2Desk.Normal);
                if (mode == R2Mode.Race)
                {
                    bool touched = racePhase == RacePhase.AwaitingReset || racePhase == RacePhase.Preview ||
                                   racePhase == RacePhase.Timing || racePhase == RacePhase.Result || racePhase == RacePhase.Leaving;
                    if (touched)
                    {
                        p.ResetForRace();
                        p.SetDesk(R2Desk.Normal);
                        timeValue = savedTime;
                        p.SetTimeOfDay(timeValue);
                    }
                    baseView = touched ? BaseView.Opening : baseView;
                }
            }
            holdComparing = false;
            inspection = InspectPhase.None;
            mode = R2Mode.None;
            racePhase = RacePhase.None;
            raceHints = 0;
            hintCountedStage = 0;
            raceStage = 1;
            moreOpen = false;
            codexDetail = false;
            compareRevealed = false;
            compareFound.Clear();
            travelPending = false;
            travelNotice = resultMessage = gateNotice = hallMessage = "";
            gateOpen = false;
            previewSecond = -1;
        }

        // ---------- view binding ----------
        readonly List<(Button button, UnityAction action)> buttonBindings = new List<(Button, UnityAction)>();

        void BindView()
        {
            if (viewBound) UnbindView();
            buttonBindings.Clear();
            Bind(openingStudy, OnOpeningStudy);
            Bind(openingCodex, OnOpeningCodex);
            Bind(openingRace, OnOpeningRace);
            Bind(openingCompare, OnOpeningCompare);
            Bind(openingSwitchPlayer, OnSwitchPlayer);
            Bind(resultEnterHall, OnEnterHall);
            Bind(resultMore, OnOpenMore);
            Bind(moreStudy, OnMoreStudy);
            Bind(moreCodex, OnMoreCodex);
            Bind(moreRace, OnMoreRace);
            Bind(moreCompare, OnMoreCompare);
            Bind(moreClose, OnCloseMore);
            Bind(studyExit, OnStudyExit);
            Bind(codexBack, OnCodexExit);
            if (codexCells != null)
                for (int i = 0; i < codexCells.Length; i++)
                {
                    int index = i;
                    Bind(codexCells[i], () => OnCodexCell(index));
                }
            Bind(codexPrev, OnCodexPrev);
            Bind(codexNext, OnCodexNext);
            Bind(codexDetailBack, OnCodexDetailBack);
            Bind(compareReveal, OnCompareReveal);
            Bind(compareAgain, OnCompareAgain);
            Bind(compareExit, OnCompareExit);
            Bind(raceConfirmStart, OnRaceConfirmStart);
            Bind(raceConfirmCancel, OnRaceConfirmCancel);
            Bind(racePreviewCancel, OnRacePreviewCancel);
            Bind(raceAgain, OnRaceAgain);
            Bind(raceToWorkshop, OnRaceToWorkshop);
            Bind(gateReturn, OnGateReturn);
            Bind(hallClaim, OnHallClaim);
            Bind(hallReturn, OnReturnToWorkshop);
            Bind(repairFrame, OnRepairFrame);
            Bind(repairRidge, OnRepairRidge);
            Bind(repairBracket, OnRepairBracket);
            Bind(timeNoon, OnReturnNoon);
            Bind(raceQuit, OnRaceQuit);
            if (studySlider) studySlider.onValueChanged.AddListener(OnStudySliderChanged);
            if (timeSlider) timeSlider.onValueChanged.AddListener(OnTimeSliderChanged);
            viewBound = true;
        }

        void Bind(Button button, UnityAction action)
        {
            if (!button) return;
            button.onClick.AddListener(action);
            buttonBindings.Add((button, action));
        }

        void UnbindView()
        {
            foreach (var (button, action) in buttonBindings)
                if (button) button.onClick.RemoveListener(action);
            buttonBindings.Clear();
            if (studySlider) studySlider.onValueChanged.RemoveListener(OnStudySliderChanged);
            if (timeSlider) timeSlider.onValueChanged.RemoveListener(OnTimeSliderChanged);
            viewBound = false;
            if (pageOpening) pageOpening.SetActive(false);
            if (pageResult) pageResult.SetActive(false);
            if (pageMore) pageMore.SetActive(false);
            if (pageStudy) pageStudy.SetActive(false);
            if (pageCodexList) pageCodexList.SetActive(false);
            if (pageCodexDetail) pageCodexDetail.SetActive(false);
            if (pageCompare) pageCompare.SetActive(false);
            if (pageRaceConfirm) pageRaceConfirm.SetActive(false);
            if (pageRacePreview) pageRacePreview.SetActive(false);
            if (pageRaceResult) pageRaceResult.SetActive(false);
            if (pageGate) pageGate.SetActive(false);
            if (pageHall) pageHall.SetActive(false);
            if (timeBar) timeBar.SetActive(false);
        }

        // ---------- frame updates ----------
        void Update()
        {
            if (!viewBound || suppressEvents || mode != R2Mode.Race || racePhase != RacePhase.Preview || !bound) return;
            float remaining = previewDeadline - Time.unscaledTime;
            if (remaining <= 0f)
            {
                BeginRaceTiming();
                return;
            }
            int shown = Mathf.CeilToInt(remaining);
            if (shown != previewSecond)
            {
                previewSecond = shown;
                if (raceCountdown) raceCountdown.text = shown.ToString();
            }
        }

        void LateUpdate()
        {
            if (!viewBound || !isActiveAndEnabled) return;
            var anchor = area == R2Area.Gate ? gateUI : area == R2Area.Hall ? hallUI : courtUI;
            if (anchor) transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        }

        // ---------- R2World forwarded events ----------
        void OnProgress(int step, int placedInStep, int requiredInStep, int placedTotal)
        {
            if (suppressEvents) return;
            if (mode == R2Mode.Race)
            {
                if (racePhase == RacePhase.Timing) raceStage = Mathf.Max(1, step);
                return;
            }
            if (mode != R2Mode.None) return;
            moreOpen = false;
            baseView = BaseView.Building;
            codex.Reach(placedTotal);
            Refresh();
        }

        void OnCompleted(float elapsedSeconds)
        {
            if (suppressEvents) return;
            if (mode == R2Mode.Race)
            {
                if (racePhase == RacePhase.Timing) FinishRace(elapsedSeconds);
                return;
            }
            if (mode != R2Mode.None) return;
            firstClear = true;
            baseView = BaseView.Result;
            resultMessage = "推门入殿，对照放大的样殿找出承托之缺。";
            Refresh();
        }

        void OnResetPerformed()
        {
            if (suppressEvents) return;
            if (mode == R2Mode.Race)
            {
                if (racePhase == RacePhase.AwaitingReset) { BeginRacePreview(); return; }
                if (racePhase == RacePhase.Leaving) { FinishLeavingRace(); return; }
                // An external reset while previewing or timing cancels the race without writing a score.
                mode = R2Mode.None;
                racePhase = RacePhase.None;
                raceHints = 0;
                hintCountedStage = 0;
                timeValue = savedTime;
                if (port != null) port.SetTimeOfDay(timeValue);
                baseView = BaseView.Opening;
                Refresh();
                return;
            }
            OnOrdinaryReset();
        }

        void OnOrdinaryReset()
        {
            baseView = BaseView.Opening;
            moreOpen = false;
            codexDetail = false;
            travelPending = false;
            travelNotice = resultMessage = gateNotice = hallMessage = "";
            if (mode == R2Mode.Study || mode == R2Mode.Codex || mode == R2Mode.Compare) mode = R2Mode.None;
            if (area == R2Area.Hall)
            {
                inspection = InspectPhase.None;
                holdComparing = false;
            }
            timeValue = Noon;
            if (port != null && area != R2Area.Gate) port.SetTimeOfDay(Noon);
            Refresh();
        }

        void OnSelected(R2Station station, string id)
        {
            if (suppressEvents || string.IsNullOrEmpty(id)) return;
            if (area == R2Area.Court && station == R2Station.Study && mode == R2Mode.Study) { PickStudy(id); return; }
            if (area == R2Area.Court && station == R2Station.Difference && mode == R2Mode.Compare) { PickCompare(id); return; }
            if (area == R2Area.Hall && station == R2Station.Inspection && mode == R2Mode.None) PickInspection(id);
        }

        void OnGatePassable(bool open)
        {
            if (suppressEvents) return;
            gateOpen = open;
            if (area == R2Area.Gate) Refresh();
        }

        void OnArrived(R2Area destination)
        {
            if (suppressEvents) return;
            area = destination;
            travelPending = false;
            gateOpen = port != null && port.GateOpen;
            travelNotice = "";
            gateNotice = "";
            hallMessage = "";
            holdComparing = false;
            var previousMode = mode;
            mode = R2Mode.None;
            moreOpen = false;
            codexDetail = false;
            if (destination == R2Area.Gate)
            {
                gateOpen = false;
                inspection = InspectPhase.None;
                baseView = baseView == BaseView.Building ? BaseView.Result : baseView;
            }
            else if (destination == R2Area.Hall)
            {
                inspection = InspectPhase.Overview;
                hallMessage = "现在看到的是完好的样殿。领取工单后，才会出现待验副样。";
            }
            else if (destination == R2Area.Court)
            {
                gateOpen = false;
                inspection = InspectPhase.None;
                if (previousMode == R2Mode.Race) { racePhase = RacePhase.None; }
                resultMessage = "推门入殿，对照放大的样殿找出承托之缺。";
            }
            Refresh();
        }

        void OnTravelFailed(R2Area destination)
        {
            if (suppressEvents) return;
            travelPending = false;
            if (destination == R2Area.Court)
            {
                if (area == R2Area.Hall) travelNotice = "返回失败，请重试。";
                else if (area == R2Area.Gate) gateNotice = "返回失败，请重试。";
                else resultMessage = "返回失败，请重试。";
            }
            else if (destination == R2Area.Gate)
            {
                resultMessage = "前往宫门失败，请留在原处重试。";
            }
            Refresh();
        }

        // ---------- central refresh ----------
        void Refresh()
        {
            if (!viewBound) return;
            UpdatePages();
            if (openingHint) UpdateOpening();
            if (resultHint) UpdateResult();
            UpdateStudy();
            UpdateCodexList();
            UpdateCodexDetail();
            UpdateCompare();
            UpdateRaceResult();
            UpdateGate();
            UpdateHall();
            UpdateTimeBar();
            ViewChanged?.Invoke();
        }

        void UpdatePages()
        {
            GameObject active = null;
            bool showTime = false;
            if (bound)
            {
                if (area == R2Area.Court)
                {
                    showTime = !(mode == R2Mode.Race && racePhase == RacePhase.Confirm);
                    switch (mode)
                    {
                        case R2Mode.None:
                            if (moreOpen) active = pageMore;
                            else if (baseView == BaseView.Opening) active = pageOpening;
                            else if (baseView == BaseView.Result) active = pageResult;
                            break;
                        case R2Mode.Study: active = pageStudy; break;
                        case R2Mode.Codex: active = codexDetail ? pageCodexDetail : pageCodexList; break;
                        case R2Mode.Compare: active = pageCompare; break;
                        case R2Mode.Race:
                            if (racePhase == RacePhase.Confirm) active = pageRaceConfirm;
                            else if (racePhase == RacePhase.Result) active = pageRaceResult;
                            else if (racePhase == RacePhase.Preview || racePhase == RacePhase.AwaitingReset) active = pageRacePreview;
                            break;
                    }
                }
                else if (area == R2Area.Gate) active = pageGate;
                else if (area == R2Area.Hall) { active = pageHall; showTime = true; }
            }
            SetPage(pageOpening, active);
            SetPage(pageResult, active);
            SetPage(pageMore, active);
            SetPage(pageStudy, active);
            SetPage(pageCodexList, active);
            SetPage(pageCodexDetail, active);
            SetPage(pageCompare, active);
            SetPage(pageRaceConfirm, active);
            SetPage(pageRacePreview, active);
            SetPage(pageRaceResult, active);
            SetPage(pageGate, active);
            SetPage(pageHall, active);
            if (timeBar && timeBar.activeSelf != showTime) timeBar.SetActive(showTime);
        }

        static void SetPage(GameObject page, GameObject active)
        {
            if (!page) return;
            bool on = page == active;
            if (page.activeSelf != on) page.SetActive(on);
        }

        // ---------- time of day ----------
        public static int BandIndex(float value01)
        {
            float v = Mathf.Clamp01(value01);
            if (v < 1f / 3f) return 0;   // morning [0, 1/3)
            if (v < 2f / 3f) return 1;   // noon [1/3, 2/3)
            return 2;                    // night [2/3, 1]
        }

        void UpdateTimeBar()
        {
            if (!timeBar) return;
            float shown = IsRaceMode ? Noon : timeValue;
            bool locked = mode == R2Mode.Race || area == R2Area.Gate;
            if (timeSlider)
            {
                timeSlider.interactable = !locked;
                if (!Mathf.Approximately(timeSlider.value, shown)) timeSlider.SetValueWithoutNotify(shown);
            }
            if (timeNoon && timeNoon.gameObject.activeSelf == locked) timeNoon.gameObject.SetActive(!locked);
            bool showQuit = mode == R2Mode.Race && racePhase == RacePhase.Timing;
            if (raceQuit && raceQuit.gameObject.activeSelf != showQuit) raceQuit.gameObject.SetActive(showQuit);
            int band = BandIndex(shown);
            if (timeState) timeState.text = band == 0 ? "时辰 · 晨" : band == 2 ? "时辰 · 夜" :
                shown > .60f ? "时辰 · 暮" : "时辰 · 午";
            if (timeIcon && timeIcons != null && band < timeIcons.Length && timeIcons[band]) timeIcon.sprite = timeIcons[band];
        }

        void OnTimeSliderChanged(float value)
        {
            if (mode == R2Mode.Race || area == R2Area.Gate) { UpdateTimeBar(); return; }
            if (area != R2Area.Court && area != R2Area.Hall) return;
            float next = Mathf.Clamp01(value);
            if (Mathf.Approximately(next, timeValue)) return;
            timeValue = next;
            if (port != null) port.SetTimeOfDay(timeValue);
            UpdateTimeBar();
        }

        void OnReturnNoon()
        {
            if (mode == R2Mode.Race || area == R2Area.Gate) return;
            timeValue = Noon;
            if (port != null) port.SetTimeOfDay(Noon);
            UpdateTimeBar();
        }

        // ---------- opening & result entries ----------
        void UpdateOpening()
        {
            bool unlocked = firstClear;
            if (openingRace) openingRace.interactable = unlocked;
            if (openingCompare) openingCompare.interactable = unlocked;
            openingHint.text = unlocked
                ? "图鉴、竞速、找不同与分层观察均已开放，可随时体验。"
                : "先完成一次营造，解锁工匠竞速与找不同。";
        }

        void UpdateResult()
        {
            if (resultHint) resultHint.text = resultMessage;
            if (resultEnterHall) resultEnterHall.interactable = !travelPending;
            if (resultMore) resultMore.interactable = !travelPending;
        }

        void OnOpeningStudy() => EnterStudy();
        void OnOpeningCodex() => EnterCodex();
        void OnOpeningRace() { if (firstClear) EnterRaceConfirm(); }
        void OnOpeningCompare() { if (firstClear) EnterCompare(); }

        void OnSwitchPlayer()
        {
            if (area != R2Area.Court || mode != R2Mode.None || baseView != BaseView.Opening) return;
            firstClear = false;
            codex.Clear();
            ledger.Clear();
            Refresh();
        }

        void OnEnterHall()
        {
            if (area != R2Area.Court || mode != R2Mode.None || baseView != BaseView.Result) return;
            RequestTravel(R2Area.Gate);
        }

        void OnOpenMore()
        {
            if (area != R2Area.Court || mode != R2Mode.None || baseView != BaseView.Result || travelPending) return;
            moreOpen = true;
            Refresh();
        }

        void OnCloseMore() { moreOpen = false; Refresh(); }
        void OnMoreStudy() { moreOpen = false; EnterStudy(); }
        void OnMoreCodex() { moreOpen = false; EnterCodex(); }
        void OnMoreRace() { moreOpen = false; if (firstClear) EnterRaceConfirm(); else Refresh(); }
        void OnMoreCompare() { moreOpen = false; if (firstClear) EnterCompare(); else Refresh(); }

        // ---------- travel ----------
        void RequestTravel(R2Area destination)
        {
            if (travelPending || port == null) return;
            if (area == R2Area.Hall && holdComparing) ReleaseCompareHold();
            bool accepted = port.TryTravel(destination);
            if (!accepted)
            {
                if (destination == R2Area.Gate) resultMessage = "暂时无法前往宫门，请稍后重试。";
                else if (area == R2Area.Gate) gateNotice = "暂时无法返回，请重试。";
                else if (area == R2Area.Hall) travelNotice = "暂时无法返回，请重试。";
                Refresh();
                return;
            }
            travelPending = true;
            travelDestination = destination;
            ShowPendingTravel();
            Refresh();
        }

        void OnGateReturn() => RequestTravel(R2Area.Court);
        void OnReturnToWorkshop() => RequestTravel(R2Area.Court);

        // ---------- R2-01 study ----------
        void EnterStudy()
        {
            if (area != R2Area.Court || baseView == BaseView.Building || port == null) return;
            mode = R2Mode.Study;
            moreOpen = false;
            studySolved = false;
            separation = 0f;
            studyMessage = StudyStart;
            if (studySlider) studySlider.SetValueWithoutNotify(0f);
            port.SetDesk(R2Desk.Study);
            Refresh();
        }

        void OnStudyExit()
        {
            if (mode != R2Mode.Study) return;
            separation = 0f;
            if (studySlider) studySlider.SetValueWithoutNotify(0f);
            mode = R2Mode.None;
            if (port != null) port.SetDesk(R2Desk.Normal);
            Refresh();
        }

        void OnStudySliderChanged(float value)
        {
            if (mode != R2Mode.Study) return;
            separation = Mathf.Clamp01(value);       // changes only forward to the world; never re-triggers SetDesk
            if (port != null) port.SetSeparation(separation);
        }

        void PickStudy(string id)
        {
            if (id == "Bracket_01")
            {
                studySolved = true;
                studyMessage = "找到了！斗栱层层向外伸，托着屋檐。";
            }
            else if (id == "Frame_01") studyMessage = "这圈额枋横连四柱，再往上一层看看。";
            else if (id == "Roof_01") studyMessage = "你点到了屋顶。看看檐口下面，由谁托住它？";
            else studyMessage = "从柱头往上看，找层层向外伸出的构件。";
            Refresh();
        }

        void UpdateStudy()
        {
            if (studyFeedback) studyFeedback.text = studyMessage;
            if (studyStatus) studyStatus.text = studySolved ? "本次观察已完成 · 斗栱出挑承托屋檐" : "";
        }

        // ---------- R2-07 codex ----------
        void EnterCodex()
        {
            if (area != R2Area.Court || baseView == BaseView.Building) return;
            mode = R2Mode.Codex;
            moreOpen = false;
            codexDetail = false;
            Refresh();
        }

        void OnCodexExit()
        {
            if (mode != R2Mode.Codex || codexDetail) return;
            mode = R2Mode.None;
            Refresh();
        }

        void OnCodexCell(int index)
        {
            if (mode != R2Mode.Codex || codexDetail || !codex.IsUnlocked(index)) return;
            codexSelected = index;
            codexDetail = true;
            Refresh();
        }

        void OnCodexDetailBack()
        {
            if (mode != R2Mode.Codex || !codexDetail) return;
            codexDetail = false;
            Refresh();
        }

        void StepCodex(int direction)
        {
            if (mode != R2Mode.Codex || !codexDetail) return;
            var open = codex.UnlockedIndices();
            if (open.Count <= 1) return;
            int at = open.IndexOf(codexSelected);
            if (at < 0) at = 0;
            codexSelected = open[(at + direction + open.Count) % open.Count];
            Refresh();
        }

        void OnCodexPrev() => StepCodex(-1);
        void OnCodexNext() => StepCodex(1);

        void UpdateCodexList()
        {
            if (!codexCount) return;
            int open = codex.Count;
            codexCount.text = $"已收集 {open}/6";
            for (int i = 0; i < codexCells.Length; i++)
            {
                bool unlocked = codex.IsUnlocked(i);
                var entry = WorkshopKnowledge.Entries[i];
                if (codexCells[i]) codexCells[i].interactable = unlocked;
                if (codexThumbs[i])
                {
                    codexThumbs[i].gameObject.SetActive(unlocked);
                    if (unlocked) codexThumbs[i].color = Color.white;
                }
                if (codexLocks[i]) codexLocks[i].gameObject.SetActive(!unlocked);
                if (codexLabels[i])
                {
                    codexLabels[i].text = unlocked ? entry.CodexName : $"完成第 {entry.Stage} 阶段解锁";
                    codexLabels[i].color = unlocked ? new Color(0.098f, 0.247f, 0.255f, 1f) : new Color(0.55f, 0.47f, 0.39f, 1f);
                }
            }
        }

        void UpdateCodexDetail()
        {
            if (!codexDetailTitle) return;
            var open = codex.UnlockedIndices();
            bool paging = open.Count > 1;
            if (codexPrev) codexPrev.interactable = paging;
            if (codexNext) codexNext.interactable = paging;
            if (!codex.IsUnlocked(codexSelected) && open.Count > 0) codexSelected = open[0];
            if (open.Count == 0) { codexDetailTitle.text = ""; codexDetailBody.text = ""; return; }
            var entry = WorkshopKnowledge.Entries[codexSelected];
            codexDetailTitle.text = entry.CodexName;
            codexDetailBody.text = entry.Explanation;
            if (codexDetailThumb && codexThumbs != null && codexSelected < codexThumbs.Length && codexThumbs[codexSelected])
                codexDetailThumb.sprite = codexThumbs[codexSelected].sprite;
        }

        // ---------- R2-08 differences ----------
        void EnterCompare()
        {
            if (area != R2Area.Court || baseView == BaseView.Building || !firstClear || port == null) return;
            mode = R2Mode.Compare;
            moreOpen = false;
            compareFound.Clear();
            compareRevealed = false;
            compareMessage = CompareStart;
            port.SetDesk(R2Desk.Compare);
            Refresh();
        }

        int DifferenceIndex(string id)
        {
            for (int i = 0; i < DifferenceIds.Length; i++)
                if (DifferenceIds[i] == id) return i;
            return -1;
        }

        void PickCompare(string id)
        {
            if (compareRevealed) compareRevealed = false;
            int hit = DifferenceIndex(id);
            if (hit < 0)
            {
                compareMessage = "此处与原样一致。";
                Refresh();
                return;
            }
            if (!compareFound.Add(id))
            {
                compareMessage = "这里已找到";
                Refresh();
                return;
            }
            if (port != null) port.MarkDifference(id);
            compareMessage = compareFound.Count >= DifferenceIds.Length
                ? DifferenceHits[hit] + "\n三处都找到了！可以查看完整对照，或再来一次。"
                : DifferenceHits[hit];
            Refresh();
        }

        void OnCompareRestart()
        {
            if (mode != R2Mode.Compare || port == null) return;
            compareFound.Clear();
            compareRevealed = false;
            compareMessage = CompareStart;
            port.SetDesk(R2Desk.Normal);
            port.SetDesk(R2Desk.Compare);
            Refresh();
        }

        void OnCompareAgain() { if (compareFound.Count >= DifferenceIds.Length) OnCompareRestart(); }
        void OnCompareReveal() { if (mode == R2Mode.Compare && compareFound.Count >= DifferenceIds.Length) { compareRevealed = !compareRevealed; Refresh(); } }

        void OnCompareExit()
        {
            if (mode != R2Mode.Compare) return;
            mode = R2Mode.None;
            compareRevealed = false;
            compareFound.Clear();
            if (port != null) port.SetDesk(R2Desk.Normal);
            Refresh();
        }

        void UpdateCompare()
        {
            if (!compareProgress) return;
            int count = compareFound.Count;
            compareProgress.text = $"已找到 {count}/3";
            bool complete = count >= DifferenceIds.Length;
            if (compareReveal) compareReveal.interactable = complete;
            if (compareAgain) compareAgain.interactable = complete;
            if (compareRevealLabel) compareRevealLabel.text = compareRevealed ? "收起对照" : "查看对照";
            if (comparePrompt) comparePrompt.text = compareRevealed ? "三处不同 · 完整对照" : CompareTask;
            if (compareFeedback)
                compareFeedback.text = compareRevealed ? string.Join("\n", DifferenceLines) : compareMessage;
        }

        // ---------- R2-06 race ----------
        void EnterRaceConfirm()
        {
            if (area != R2Area.Court || !firstClear || port == null) return;
            mode = R2Mode.Race;
            racePhase = RacePhase.Confirm;
            moreOpen = false;
            Refresh();
        }

        void OnRaceConfirmCancel()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Confirm) return;
            mode = R2Mode.None;
            racePhase = RacePhase.None;
            Refresh();
        }

        void OnRaceConfirmStart()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Confirm || port == null) return;
            savedTime = timeValue;
            raceHints = 0;
            hintCountedStage = 0;
            raceStage = 1;
            racePhase = RacePhase.AwaitingReset;
            Refresh();
            port.ResetForRace();     // R2World resets synchronously and reports ResetPerformed; the preview starts in that handler.
        }

        void BeginRacePreview()
        {
            racePhase = RacePhase.Preview;
            previewSecond = Mathf.CeilToInt(PreviewSeconds);
            previewDeadline = Time.unscaledTime + PreviewSeconds;
            raceHints = 0;
            hintCountedStage = 0;
            raceStage = 1;
            if (port != null) port.SetDesk(R2Desk.RaceView);
            Refresh();
        }

        void OnRacePreviewCancel()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Preview) return;
            racePhase = RacePhase.None;
            mode = R2Mode.None;
            if (port != null)
            {
                port.SetDesk(R2Desk.Normal);
                timeValue = savedTime;
                port.SetTimeOfDay(timeValue);
            }
            baseView = BaseView.Opening;
            Refresh();
        }

        void BeginRaceTiming()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Preview || port == null) return;
            port.SetDesk(R2Desk.Covered);
            racePhase = RacePhase.Timing;
            raceHints = 0;
            hintCountedStage = 0;
            raceStage = 1;
            port.BeginRaceBuild();   // A marks the round as a race and calls the original StartBuild once.
            Refresh();
        }

        // Called by the first-round hint button only after ShowHint() actually lit a new stage hint.
        public void NotifyHintPressed()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Timing) return;
            if (hintCountedStage == raceStage) return;
            hintCountedStage = raceStage;
            raceHints++;
        }

        void FinishRace(float elapsedSeconds)
        {
            raceElapsed = elapsedSeconds;
            raceHintsFinal = raceHints;
            raceTicks = R2RaceLedger.ToTicks(elapsedSeconds);
            raceNewRecord = ledger.Submit(elapsedSeconds, raceHintsFinal);
            racePhase = RacePhase.Result;
            Refresh();
        }

        void OnRaceQuit()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Timing || port == null) return;
            raceHints = 0;
            hintCountedStage = 0;
            racePhase = RacePhase.Leaving;
            Refresh();
            port.ResetForRace();     // revokes score eligibility; ResetPerformed finishes the exit.
        }

        void OnRaceAgain()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Result || port == null) return;
            raceHints = 0;
            hintCountedStage = 0;
            raceStage = 1;
            racePhase = RacePhase.AwaitingReset;
            Refresh();
            port.ResetForRace();     // exactly one reset; the next preview starts on ResetPerformed.
        }

        void OnRaceToWorkshop()
        {
            if (mode != R2Mode.Race || racePhase != RacePhase.Result || port == null) return;
            raceHints = 0;
            hintCountedStage = 0;
            racePhase = RacePhase.Leaving;
            Refresh();
            port.ResetForRace();
        }

        void FinishLeavingRace()
        {
            racePhase = RacePhase.None;
            mode = R2Mode.None;
            if (port != null)
            {
                port.SetDesk(R2Desk.Normal);
                timeValue = savedTime;
                port.SetTimeOfDay(timeValue);
            }
            baseView = BaseView.Opening;
            moreOpen = false;
            resultMessage = "";
            Refresh();
        }

        void UpdateRaceResult()
        {
            if (!raceResultTime) return;
            if (racePhase == RacePhase.Preview || racePhase == RacePhase.AwaitingReset)
            {
                if (raceCountdown)
                    raceCountdown.text = racePhase == RacePhase.AwaitingReset ? "·" : Mathf.Max(1, previewSecond == -1 ? Mathf.CeilToInt(PreviewSeconds) : previewSecond).ToString();
                return;
            }
            raceResultTime.text = $"本次用时 {R2RaceLedger.FormatTicks(raceTicks)} 秒";
            raceResultHints.text = $"主动提示 {raceHintsFinal} 次";
            raceResultBest.text = ledger.HasBest
                ? $"个人最佳 {R2RaceLedger.FormatTicks(ledger.BestTicks)} 秒 · {ledger.BestHints} 次提示"
                : "个人最佳 暂无";
            raceResultBadge.text = raceNewRecord ? "新纪录！" : "已完成挑战";
        }

        // ---------- gate & hall ----------
        void OnHallClaim()
        {
            if (area != R2Area.Hall || inspection != InspectPhase.Overview || travelPending || port == null) return;
            port.SetInspectionFault(true);
            inspection = InspectPhase.Locate;
            hallMessage = "在殿内点选你认为异常的位置。";
            travelNotice = "";
            Refresh();
        }

        // True while the passed inspection is temporarily showing its faulty sample; the hold button uses it to ignore stale releases.
        public bool IsCompareHeld => holdComparing;

        public void PressCompareHold()
        {
            if (area != R2Area.Hall || inspection != InspectPhase.Passed || holdComparing || travelPending || port == null) return;
            holdComparing = true;
            port.SetInspectionFault(true);      // shows the faulty sample again; never changes the verdict or the reward
        }

        public void ReleaseCompareHold()
        {
            if (!holdComparing) return;
            holdComparing = false;
            if (port != null && area == R2Area.Hall) port.SetInspectionFault(false);
        }

        void OnRepairFrame()
        {
            if (area != R2Area.Hall || inspection != InspectPhase.Method || holdComparing || travelPending) return;
            travelNotice = "";      // a new answer replaces an older travel error instead of being hidden behind it
            hallMessage = "额枋横连柱头，位于斗栱之下，并不直接托住外伸的屋檐。";
            Refresh();
        }

        void OnRepairRidge()
        {
            if (area != R2Area.Hall || inspection != InspectPhase.Method || holdComparing || travelPending) return;
            travelNotice = "";
            hallMessage = "正脊在屋顶最高处封护两坡交汇，并不承托檐下。";
            Refresh();
        }

        void OnRepairBracket()
        {
            if (area != R2Area.Hall || inspection != InspectPhase.Method || holdComparing || travelPending || port == null) return;
            port.SetInspectionFault(false);
            inspection = InspectPhase.Passed;
            hallMessage = "斗栱层层向外伸，托住屋檐。斗栱复位后，檐下重新得到承托。";
            travelNotice = "";
            Refresh();
        }

        void PickInspection(string id)
        {
            if (holdComparing || inspection != InspectPhase.Locate || travelPending) return;
            if (id == "Pillar_01") { travelNotice = ""; hallMessage = "柱子还在，往柱头上方看"; Refresh(); }
            else if (id == "Roof_01") { travelNotice = ""; hallMessage = "瓦面完好，请看看檐口下面"; Refresh(); }
            else if (id == "Bracket_01") { inspection = InspectPhase.Method; hallMessage = ""; travelNotice = ""; Refresh(); }
        }

        void UpdateGate()
        {
            if (!gateInstruction) return;
            gateInstruction.text = gateOpen ? "门已开，可步行入殿" : "靠近门环，握住向前推";
            if (gateSubtext)
                gateSubtext.text = gateOpen
                    ? "沿正中的石阶登台，也可瞄准脚印按扳机传送。"
                    : "握住门环或推板，向前轻推约 4 厘米即可松手。";
#if UNITY_EDITOR
            if (gateSubtext && UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator.instance)
                gateSubtext.text = gateOpen
                    ? "松开 G，按 W 过门上石阶，也可点脚印。只动手时按 Tab 切回行走。"
                    : "右手靠近门环，按住 G 再轻按 W。门扇转开后即可松手。";
#endif
            if (gateStatus)
                gateStatus.text = travelPending && travelDestination == R2Area.Court ? "正在返回工坊…" : gateNotice;
            if (gateReturn) gateReturn.interactable = !travelPending;
        }

        void UpdateHall()
        {
            if (!hallTitle) return;
            bool overview = inspection == InspectPhase.Overview;
            bool locate = inspection == InspectPhase.Locate;
            bool method = inspection == InspectPhase.Method;
            bool passed = inspection == InspectPhase.Passed;
            hallTitle.text = overview ? "入殿验收" : "巡殿查错";
            if (hallPrompt)
                hallPrompt.text = overview ? "这是完好的样殿，请先对照小模型仔细观赏。"
                    : locate ? "这是待验副样。檐下有一处承托缺口，请先指出异常位置。"
                    : method ? "位置找对了！请选择一种修法，补回檐下的承托。"
                    : "验收通过 · 檐下承托已恢复";
            // Travel status and answer feedback share this caption. Each new answer clears a stale travel error above, so the newest feedback always wins.
            if (hallFeedback) hallFeedback.text = string.IsNullOrEmpty(travelNotice) ? hallMessage : travelNotice;
            SetActive(repairFrame, method);
            SetActive(repairRidge, method);
            SetActive(repairBracket, method);
            SetActive(hallClaim, overview);
            SetActive(hallHold, passed);
            if (hallHoldNote) hallHoldNote.gameObject.SetActive(passed);
            if (hallSeal) hallSeal.gameObject.SetActive(passed);
            bool free = !travelPending && !holdComparing;
            if (hallClaim) hallClaim.interactable = free;
            if (repairFrame) repairFrame.interactable = free;
            if (repairRidge) repairRidge.interactable = free;
            if (repairBracket) repairBracket.interactable = free;
            if (hallHold) hallHold.interactable = !travelPending;
            if (hallReturn) hallReturn.interactable = !travelPending;
        }

        static void SetActive(Component component, bool active)
        {
            if (component && component.gameObject.activeSelf != active) component.gameObject.SetActive(active);
        }
    }
}
