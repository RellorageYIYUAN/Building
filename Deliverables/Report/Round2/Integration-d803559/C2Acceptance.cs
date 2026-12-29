// Local acceptance probe. In an isolated copy only, put under Assets/Workshop/Editor/Round2/.
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Workshop.Assembly;
using Workshop.Round2;
using Workshop.Round2.Editor;
using Workshop.Round2.Testing;
using Obj = UnityEngine.Object;

namespace Workshop.Integration.Editor
{
    public static class C2Acceptance
    {
        const string Key = "Local.Acceptance.C2";
        const string Leaving = Key + ".Exit";
        static void Begin(string scene)
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            SessionState.SetString(Key, scene);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }
        public static void Sandbox() => Begin("Assets/Workshop/Scenes/R2RulesTest.unity");
        public static void MainScene() => Begin(WorkshopGenerator.Path);
        public static void Regenerate()
        {
            WorkshopBatch.Generate();
            MainScene();
        }
        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged -= Run;
            EditorApplication.playModeStateChanged += Run;
        }
        static async void Run(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && Application.isBatchMode &&
                SessionState.GetBool(Leaving, false))
            {
                SessionState.EraseBool(Leaving);
                EditorApplication.delayCall += () =>
                {
                    Log("EDITMODE_RETURN_PASS");
                    EditorApplication.Exit(0);
                };
                return;
            }
            if (state != PlayModeStateChange.EnteredPlayMode || !Application.isBatchMode) return;
            string path = SessionState.GetString(Key,"");
            if (path == "") return;
            SessionState.EraseString(Key);
            try
            {
                var scene = SceneManager.GetActiveScene();
                Check(scene.path == path, path);
                if (path == WorkshopGenerator.Path)
                {
                    await WorkshopInputCheck.Run(WorkshopGenerator.Root(scene, "WorkshopPlayer"), async () =>
                    {
                        await WorkshopPlayCheck.Run();
                        var afterRounds = Obj.FindAnyObjectByType<R2Flow>();
                        Check(afterRounds && afterRounds.FirstClear && afterRounds.UnlockedCards == 6 &&
                            !afterRounds.IsRaceMode && !afterRounds.BlocksBaseInput &&
                            afterRounds.CurrentArea == R2Area.Court, "unlocks after ordinary rounds");
                        Log("FIRST_CLEAR_PASS first=True codex=6 area=Court input=ready");
                        await R2WorldCheck.Run();
                        await MainProbes();
                    });
                }
                else
                {
                    await R2RulesCheck.Run();
                    await SandboxProbes();
                }
                Log("INDEPENDENT_PASS " + path);
                // Stop play at the actual landing, with all nine pieces still installed.
                // Let Unity restore the edit-time scene before closing the batch editor.
                SessionState.SetBool(Leaving, true);
                EditorApplication.delayCall += EditorApplication.ExitPlaymode;
            }
            catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        }
        static void Log(string msg) => Debug.Log("[C2-QA] " + msg);
        static void Check(bool pass, string step) { if (!pass) throw new Exception("Probe stopped at " + step); }
        static async Task Pause(float time = 0)
        {
            var stop = Time.realtimeSinceStartup + time;
            do { await Awaitable.NextFrameAsync(); } while (Time.realtimeSinceStartup < stop);
            await Awaitable.NextFrameAsync();
        }
        static async Task Wait(Func<bool> ready, string step)
        {
            float start = Time.realtimeSinceStartup;
            while (!ready()) { Check(Time.realtimeSinceStartup - start < 14f,step); await Awaitable.NextFrameAsync(); }
            await Pause();
        }
        static Button ButtonOf(MonoBehaviour owner, string key)
        {
            using (var obj = new SerializedObject(owner))
                return (Button)obj.FindProperty(key).objectReferenceValue;
        }
        static void Click(Button button)
        {
            Check(button.isActiveAndEnabled && button.IsInteractable(),button.name);
            button.onClick.Invoke();
        }
        static async Task SandboxProbes()
        {
            var mock = Obj.FindAnyObjectByType<R2MockWorld>();
            var flow = Obj.FindAnyObjectByType<R2Flow>();
            Transform Node(string name) => flow.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
            Button Btn(string name) => Node(name).GetComponent<Button>();
            string Label(string page,string key) => Node(page).Find(key).GetComponent<Text>().text;
            if (mock.PlacedTotal != 0) Check(mock.OrdinaryReset(),"reset for independent replay"); await Pause(); Check(mock.StartOrdinary(),"start");
            for (int i = 0; i < 9; i++) Check(mock.PlaceNext(),"place");
            await Pause();
            Click(Btn("ResultEnterHall"));
            await Wait(() => !mock.Busy && mock.Area == R2Area.Gate, "gate");
            mock.RaiseGate(true);
            await Pause();
            string before = Label("GatePage","Instruction");
            flow.enabled = false;
            flow.enabled = true;
            await Pause();
            Log($"GATE worldOpen={mock.GateOpen}, before={before}, after={Label("GatePage","Instruction")}");
            Check(mock.GateOpen && before == Label("GatePage","Instruction") && before.Contains("门已开"),"gate rebind");
            Check(mock.StepOnHallLanding(),"landing");
            await Wait(() => !mock.Busy && mock.Area == R2Area.Hall,"hall");
            Click(Btn("HallClaim"));
            mock.RaiseSelected(R2Station.Inspection, "Bracket_01");
            await Pause();
            mock.FailNextTravel = true;
            Click(Btn("HallReturn"));
            await Wait(() => !mock.Busy,"failed return");
            string failed = Label("HallPage","Feedback");
            Click(Btn("RepairFrame"));
            Log($"HALL afterFailure={failed}, afterWrongAnswer={Label("HallPage","Feedback")}");
            Check(!string.IsNullOrWhiteSpace(failed) && failed != Label("HallPage","Feedback") && !Label("HallPage","Feedback").Contains("返回失败"),"answer after failure");
            Click(Btn("RepairBracket"));
            var hold = Btn("HallHold").GetComponent<R2HoldButton>();
            var left = new PointerEventData(EventSystem.current) {pointerId=1};
            var right = new PointerEventData(EventSystem.current) {pointerId=2};
            hold.OnPointerDown(left);
            bool pressed = mock.FaultVisible;
            hold.OnPointerExit(right);
            Log($"HOLD pointer1Down={pressed}, afterPointer2Exit={mock.FaultVisible}");
            Check(pressed && mock.FaultVisible,"second pointer displaced the first");
            hold.OnPointerUp(left); Check(!mock.FaultVisible,"owner release");
        }
        static async Task MainProbes()
        {
            var flow = Obj.FindAnyObjectByType<R2Flow>();
            var ui = Obj.FindAnyObjectByType<WorkshopUI>();
            var api = Obj.FindAnyObjectByType<R2World>();
            var travel = api.GetComponent<R2Travel>();
            var manager = Obj.FindAnyObjectByType<BuildManager>();
            Check(flow && ui && travel && manager && flow.FirstClear && flow.HasBest,"after race");
            var pieces = Obj.FindObjectsByType<BuildPiece>().ToDictionary(p => p.Id);
            var slots = Obj.FindObjectsByType<BuildSocket>().ToDictionary(p => p.Id);
            string ScreenText() => string.Join(" | ",ui.GetComponentsInChildren<Text>().Where(t => t.enabled).Select(t => t.text.Replace('\n',' ')));
            string Lights() => string.Join(",",slots.Values.Where(s => s.Hint.activeInHierarchy).Select(s => s.Id).OrderBy(k=>k));
            string Visual(BuildPiece p) => string.Join(",",p.GetComponentsInChildren<Renderer>().Select(r =>
                $"{r.GetHashCode()}/{r.enabled}/{r.HasPropertyBlock()}/" + string.Join("/",r.sharedMaterials.Select(v=>v ? v.GetHashCode().ToString() : "-"))));
            async Task Drop(string piece, string slot)
            {
                var grab = pieces[piece].Grab;
                var target = slots[slot].Socket;
                Check(manager.CanPlace(slot,piece),piece+"->"+slot);
                var body = grab.GetComponent<Rigidbody>();
                body.WakeUp();
                if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.position = target.attachTransform.position + Vector3.up * .012f;
                body.rotation = target.attachTransform.rotation;
                Physics.SyncTransforms();
                await Wait(()=>target.IsSelecting(grab),piece);
            }
            int reset = 0, total = -1, completed = 0;
            manager.ResetPerformed += () => ++reset;
            manager.ProgressChanged += (s,n,d,t) => total = t;
            manager.Completed += t => ++completed;
            int best = flow.BestTicks;
            await R2InputCheck.Press(flow,"openingRace");
            await R2InputCheck.Press(flow,"raceConfirmStart");
            await Wait(()=>flow.IsRaceTiming,"race timing");
            await Awaitable.FixedUpdateAsync();
            await R2InputCheck.Press(ui,"hint");
            await R2InputCheck.Press(ui,"hint");
            int first = flow.RaceHintCount;
            await Drop("Base_01","Base_01");
            Check(!ScreenText().Contains("台基") && !ScreenText().Contains("朱柱"),"race gave answer"); Log("RACE before stage2 hint = " + ScreenText());
            await R2InputCheck.Press(ui,"hint");
            await Drop("Pillar_04","Pillar_01");
            await R2InputCheck.Press(ui,"hint");
            Log($"RACE firstTwice={first} afterTwoPillarHints={flow.RaceHintCount} total={total}");
            Check(first == 1 && flow.RaceHintCount == 2,"race hint dedup");
            await R2InputCheck.Press(flow,"raceQuit");
            Log($"RACE quit bestPreserved={best==flow.BestTicks} race={flow.IsRaceMode} lights={Lights()}");
            await R2InputCheck.Press(ui,"begin");
            await Awaitable.FixedUpdateAsync();
            await Pause();
            await Drop("Base_01","Base_01");
            Check(ScreenText().Contains("已完成 1/6 步") && !ScreenText().Contains("第 2/6 步"),"first reveal");
            Log("ORDINARY after race base = " + ScreenText());
            await Pause(5.3f);
            bool expired = !ScreenText().Contains("营造成功");
            ui.enabled = false;
            ui.enabled = true;
            await Pause();
            Check(expired && !ScreenText().Contains("营造成功"),"repeated reveal");
            Log($"RESTORE expired={expired}, successAfterEnable={ScreenText().Contains("营造成功")}");
            await Drop("Pillar_04","Pillar_01");
            var before = pieces.Values.ToDictionary(p=>p.Id,Visual);
            await R2InputCheck.Press(ui,"hint");
            var changed = pieces.Values.Where(p=>before[p.Id]!=Visual(p)).Select(p=>p.Id);
            Check(Lights()=="Pillar_02,Pillar_03,Pillar_04" && changed.OrderBy(k=>k).SequenceEqual(new[]{"Pillar_01","Pillar_02","Pillar_03"}),"mispaired hint");
            Log($"HINT p04In01, litSlots={Lights()}, changedPieceRenderers=[{string.Join(",",changed)}], ui={ScreenText()}");
            ui.enabled = false;
            await Pause();
            Check(Lights()=="" && pieces.Values.All(p=>before[p.Id]==Visual(p)),"disable cleanup");
            Log("HINT while disabled, litSlots=" + Lights());
            ui.enabled = true;
            await Pause();
            await Drop("Pillar_01","Pillar_02");
            await Drop("Pillar_02","Pillar_03");
            await Drop("Pillar_03","Pillar_04");
            int shown = ScreenText().Contains("已完成 2/6 步") ? 1 : 0;
            foreach (string id in new [] {"Frame_01","Bracket_01","Roof_01","Ridge_01"})
            {
                await Drop(id,id);
                if (ScreenText().Contains("营造成功") || ScreenText().Contains("9/9")) shown++;
            }
            Check(total==9 && completed==1 && flow.UnlockedCards==6 && best==flow.BestTicks,"normal after race");
            Log($"ORDINARY after race total={total} completed={completed} cards2to6={shown} codex={flow.UnlockedCards} bestPreserved={best==flow.BestTicks} ui={ScreenText()}");
            var replay = ButtonOf(ui,"replay");
            int prior = reset;
            Click(ButtonOf(flow,"resultEnterHall"));
            bool active = replay.isActiveAndEnabled && replay.IsInteractable() && replay.targetGraphic.raycastTarget &&
                ui.GetComponent<Canvas>().enabled && replay.GetComponentsInParent<CanvasGroup>().All(g => g.blocksRaycasts);
            Log($"PENDING busy={travel.Busy} blocked={flow.BlocksBaseInput} replayInteractable={active} total={total}");
            if (travel.Busy && active) Click(replay);
            Check(travel.Busy && !active && flow.BlocksBaseInput,"pending replay click allowed"); replay.onClick.Invoke(); Check(prior==reset && total==9 && slots.Values.Count(s=>s.Socket.hasSelection)==9,"queued replay reset");
            Log($"PENDING sameFrameCallback resets={reset-prior} total={total} occupied={slots.Values.Count(s=>s.Socket.hasSelection)}");
            await Pause(1f);
            Check(flow.CurrentArea==R2Area.Gate && !travel.Busy && total==9 && slots.Values.Count(s=>s.Socket.hasSelection)==9,"landing lost progress");
            Log($"PENDING after1s area={flow.CurrentArea} busy={travel.Busy} total={total} occupied={slots.Values.Count(s=>s.Socket.hasSelection)}");
        }
    }
}

