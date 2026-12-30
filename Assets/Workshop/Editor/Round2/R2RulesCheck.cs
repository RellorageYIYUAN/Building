using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Workshop.Round2.Testing;

namespace Workshop.Round2.Editor
{
    // Drives R2RulesTest.unity through simulated A-side events. No production scene is loaded or saved here.
    public static class R2RulesCheck
    {
        static R2Flow flow;
        static R2MockWorld mock;
        static Transform root, court, gate, hall;
        static int checks;

        public static async Task Run()
        {
            Check(Application.isPlaying && SceneManager.sceneCount == 1 &&
                  SceneManager.GetActiveScene().path == R2RulesTestScene.ScenePath, "Open R2RulesTest alone in Play Mode.");
            await Frames(4);
            flow = UnityEngine.Object.FindAnyObjectByType<R2Flow>();
            mock = UnityEngine.Object.FindAnyObjectByType<R2MockWorld>();
            Check(flow && flow.isActiveAndEnabled && mock, "Sandbox objects missing");
            root = flow.transform;
            var anchors = GameObject.Find("Anchors").transform;
            court = anchors.Find("CourtUI"); gate = anchors.Find("GateUI"); hall = anchors.Find("HallUI");
            UnitRules();
            await StartupAndLifecycle();
            await TimeAndStudy();
            await OrdinaryProgressAndCodex();
            await Differences();
            await GateHallInspection();
            await RaceJourney();
            await FinalExchange();
            await SecondRoundGuards();
            Debug.Log($"[R2] RULES_PASS checks={checks} ledger best=652/1 codex=6 resetReload=ok");
        }

        // ---------- pure rule tables ----------
        static void UnitRules()
        {
            int[] expected = { 0, 1, 1, 1, 1, 2, 3, 4, 5, 6 };
            var book = new R2Codex();
            for (int total = 0; total <= 9; total++)
            {
                book.Reach(total);
                Check(book.Count == expected[total], $"Codex threshold at {total}: {book.Count} != {expected[total]}");
            }
            Check(book.Reach(9) == 0 && book.Count == 6, "Codex dedupes");
            Check(book.UnlockedIndices().SequenceEqual(new[] { 0, 1, 2, 3, 4, 5 }), "Codex order");
            book.Clear();
            Check(book.Count == 0 && book.UnlockedIndices().Count == 0, "Codex clear for new player");

            Check(R2RaceLedger.ToTicks(65.2f) == 652, "65.2 -> 652");
            Check(R2RaceLedger.ToTicks(65.25f) == 653, "65.25 rounds half up at tenths");
            Check(R2RaceLedger.FormatTicks(652) == "65.2" && R2RaceLedger.FormatTicks(5) == "0.5", "tenths format");
            var ledger = new R2RaceLedger();
            Check(!ledger.HasBest, "No best initially");
            Check(ledger.Submit(65.2f, 2) && ledger.BestTicks == 652 && ledger.BestHints == 2, "First race is best");
            Check(ledger.Submit(65.2f, 1) && ledger.BestTicks == 652 && ledger.BestHints == 1, "Same time fewer hints wins");
            Check(!ledger.Submit(65.2f, 1) && ledger.BestTicks == 652 && ledger.BestHints == 1, "Exact tie keeps old record");
            Check(!ledger.Submit(66.0f, 0) && ledger.BestTicks == 652 && ledger.BestHints == 1, "Slower with zero hints does not win");
            Check(!ledger.Submit(65.24f, 1) && ledger.BestTicks == 652, "Same tenth with same hints keeps old");
            Check(ledger.Submit(65.1f, 1) && ledger.BestTicks == 651, "65.1 improves to 651");
            ledger.Clear();
            Check(!ledger.HasBest && ledger.BestTicks == 0 && ledger.BestHints == 0, "Ledger clear");

            Check(R2Flow.BandIndex(0f) == 0 && R2Flow.BandIndex(0.33f) == 0, "Morning range");
            Check(R2Flow.BandIndex(1f / 3f) == 1 && R2Flow.BandIndex(0.5f) == 1 && R2Flow.BandIndex(0.666f) == 1, "Noon range includes 1/3");
            Check(R2Flow.BandIndex(2f / 3f) == 2 && R2Flow.BandIndex(1f) == 2, "Night range includes 2/3 and 1");

            Check(WorkshopKnowledge.Entries.Length == 6, "Six knowledge entries");
            for (int i = 0; i < 6; i++)
            {
                var e = WorkshopKnowledge.Entries[i];
                Check(e.Stage == i + 1 && !string.IsNullOrWhiteSpace(e.Title) && !string.IsNullOrWhiteSpace(e.Question) &&
                      !string.IsNullOrWhiteSpace(e.Hint) && !string.IsNullOrWhiteSpace(e.Explanation) &&
                      e.Thumbnail == "Codex_" + new[] { "Base", "Pillar", "Frame", "Bracket", "Roof", "Ridge" }[i] + ".png",
                    "Knowledge entry " + (i + 1));
            }
            Check(WorkshopKnowledge.SuccessHeading == "营造成功！", "Unified success heading");
            Check(WorkshopKnowledge.CompletedStage(1) == 1 && WorkshopKnowledge.CompletedStage(4) == 0 &&
                  WorkshopKnowledge.CompletedStage(5) == 2 && WorkshopKnowledge.CompletedStage(9) == 6, "Completion thresholds");
            // Timed-race prompts keep the ordinary questions intact but never name the component the player must recall.
            string[] hiddenNames = { "台基", "立柱", "柱础", "额枋", "斗栱", "重檐", "屋顶", "正脊", "正吻" };
            for (int i = 0; i < 6; i++)
            {
                var prompt = WorkshopKnowledge.Entries[i].RacePrompt;
                Check(!string.IsNullOrWhiteSpace(prompt) && prompt.Length > 8, "Race prompt " + (i + 1) + " is written");
                foreach (string name in hiddenNames)
                    Check(!prompt.Contains(name, StringComparison.Ordinal), $"Race prompt {i + 1} must not name {name}: {prompt}");
                Check(!prompt.Contains(WorkshopKnowledge.Entries[i].Title, StringComparison.Ordinal) &&
                      !prompt.Contains(WorkshopKnowledge.Entries[i].CodexName, StringComparison.Ordinal), "Race prompt " + (i + 1) + " hides the stage title and codex name");
                Check(!string.IsNullOrWhiteSpace(WorkshopKnowledge.Entries[i].Hint) && !string.IsNullOrWhiteSpace(WorkshopKnowledge.Entries[i].Explanation),
                    "Active hint and explanation stay available for stage " + (i + 1));
            }
            Check(WorkshopKnowledge.Entries[0].Question == "雨后院子里积了水。先放哪一件，能让殿内地面高出庭院？" &&
                  WorkshopKnowledge.Entries[1].Question.StartsWith("台基上有四个圆印", StringComparison.Ordinal) &&
                  WorkshopKnowledge.Entries[5].Explanation.StartsWith("两片屋面在最高处相交，形成正脊", StringComparison.Ordinal), "Ordinary questions and explanations keep the original wording for the codex");
            Pass("unit: race prompts hide component names while ordinary knowledge text is unchanged");
            Pass("unit: codex thresholds, race ledger, time bands, shared knowledge");
        }

        // ---------- startup, fonts, raycasters, enable/disable/rebind ----------
        static async Task StartupAndLifecycle()
        {
            var canvas = flow.GetComponent<Canvas>();
            Check(canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == Camera.main, "World-space canvas bound to camera");
            Check(flow.GetComponent<TrackedDeviceGraphicRaycaster>() && flow.GetComponent<GraphicRaycaster>(), "Both raycasters present");
            Check(Mathf.Approximately(root.localScale.x, 0.001f) && root.GetComponent<RectTransform>().sizeDelta == new Vector2(1100, 800), "1100x800 at 0.001");
            Check(UnityEngine.Object.FindObjectsByType<EventSystem>().Length == 1, "Single EventSystem");
            Check(UnityEngine.Object.FindAnyObjectByType<Workshop.Assembly.WorkshopUI>() == null, "Sandbox has no production UI");

            string glyphs = "斗栱额枋正脊正吻柱础重檐验讫晨午夜竞速退赛";
            foreach (var font in root.GetComponentsInChildren<Text>(true).Select(t => t.font).Where(f => f).Distinct())
            {
                font.RequestCharactersInTexture(glyphs, 48);
                foreach (char c in glyphs) Check(font.HasCharacter(c), $"Missing glyph {c} in {font.name}");
            }

            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && !flow.BlocksBaseInput && flow.UnlockedCards == 0 && !flow.FirstClear, "Fresh flow state");
            Only("OpeningPage", "TimeBar");
            Check(Btn("OpeningStudy").interactable && Btn("OpeningCodex").interactable, "Study and codex open at start");
            Check(!Btn("OpeningRace").interactable && !Btn("OpeningCompare").interactable, "Race and compare locked at start");
            // P2/P3: SpriteSwap buttons must show a dedicated greyed plate when unavailable, not their Normal artwork again.
            var swapButtons = root.GetComponentsInChildren<Button>(true).Where(b => b.transition == Selectable.Transition.SpriteSwap && b.targetGraphic is Image).ToArray();
            Check(swapButtons.Length > 0 && swapButtons.All(b =>
            {
                var plate = (Image)b.targetGraphic;
                var sprites = b.spriteState;
                return plate.sprite && sprites.disabledSprite && sprites.disabledSprite != plate.sprite &&
                       sprites.disabledSprite != sprites.highlightedSprite && sprites.disabledSprite != sprites.pressedSprite &&
                       sprites.disabledSprite.name.EndsWith("_Disabled", StringComparison.Ordinal);
            }), "Every SpriteSwap button uses its own dedicated disabled plate");
            Check(!Btn("OpeningRace").interactable && ((Image)Btn("OpeningRace").targetGraphic).overrideSprite == Btn("OpeningRace").spriteState.disabledSprite,
                "A locked entry currently renders the greyed disabled plate");
            Check(Btn("OpeningStudy").interactable && ((Image)Btn("OpeningStudy").targetGraphic).overrideSprite != Btn("OpeningStudy").spriteState.disabledSprite ||
                  ((Image)Btn("OpeningStudy").targetGraphic).overrideSprite == null,
                "An available entry never renders the disabled plate");
            Check(LabelIn("OpeningPage", "OpeningHint").text.Contains("先完成一次营造"), "Locked explanation shown");
            Check(Mathf.Approximately(TimeSlider().value, 0.5f) && LabelIn("TimeBar", "TimeState").text == "时辰 · 午", "Initial noon");
            Check(mock.Area == R2Area.Court && mock.Desk == R2Desk.Normal && mock.ResetEvents == 0, "Mock at rest");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 0, "Hint ignored outside race timing");

            // Enable / disable / live reconfiguration twice. One slider change must reach the world exactly once.
            for (int i = 0; i < 2; i++)
            {
                flow.enabled = false;
                await Frames(2);
                Check(!Node("OpeningPage").gameObject.activeSelf && !Node("TimeBar").gameObject.activeSelf, "Disabled flow hides pages");
                flow.enabled = true;
                await Frames(2);
                flow.ConfigureOffline(mock, Camera.main, court, gate, hall);
                await Frames(2);
                flow.ConfigureOffline(mock, Camera.main, court, gate, hall);
                await Frames(2);
                Only("OpeningPage", "TimeBar");
            }
            int before = Calls("SetTimeOfDay:");
            TimeSlider().value = 0.8f;
            await Frames(2);
            Check(Calls("SetTimeOfDay:") == before + 1, "One slider change = one SetTimeOfDay after re-enable/rebind");
            Check(Mathf.Abs(mock.AppliedTime - 0.8f) < 1e-4f && flow.TimeValue > 0.79f, "World received continuous value");
            TimeSlider().value = 0.5f;
            await Frames(2);
            Check(Calls("SetTimeOfDay:") == before + 2 && Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f, "Returned to noon");
            mock.ClearLog();
            Pass("startup, glyphs, dual raycaster, enable/disable/rebind twice");
        }

        // ---------- R2-05 time of day + R2-01 study ----------
        static async Task TimeAndStudy()
        {
            // Continuous slider: morning, night, icon/text change at band boundaries.
            TimeSlider().value = 0.1f;
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 晨" && Node("TimeIcon").GetComponent<Image>().sprite.name == "TimeMorning", "Morning text/icon");
            Check(Mathf.Abs(mock.AppliedTime - 0.1f) < 1e-4f, "Morning light value forwarded");
            TimeSlider().value = 0.6f;
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 午" && Mathf.Abs(mock.AppliedTime - 0.6f) < 1e-4f, "0.6 still noon, continuous value sent");
            TimeSlider().value = .65f;
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 暮", "Sunset between noon and night.");
            TimeSlider().value = 2f / 3f;
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 夜" && Node("TimeIcon").GetComponent<Image>().sprite.name == "TimeNight", "2/3 is night");
            TimeSlider().value = 0.95f;
            Check(Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f, "Night value sent");
            int calls = mock.Calls.Count;
            TimeSlider().SetValueWithoutNotify(0.2f);
            Check(mock.Calls.Count == calls && flow.TimeValue > 0.94f, "SetValueWithoutNotify does not call the world");
            TimeSlider().value = 0.95f;
            Check(mock.Calls.Count == calls, "Restoring the same value through the slider fires no duplicate world call");
            Click("TimeNoon");
            Check(Mathf.Abs(TimeSlider().value - 0.5f) < 1e-5f && Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 午", "Back to noon button");
            TimeSlider().value = 0.95f;
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Night restored for persistence checks");
            Pass("R2-05 slider morning/noon/night, notify-less sync, one-tap noon");

            // R2-01 study.
            mock.ClearLog();
            Click("OpeningStudy");
            Check(flow.Mode == R2Flow.R2Mode.Study && flow.BlocksBaseInput, "Study mode from opening");
            Only("StudyPage", "TimeBar");
            Check(mock.AcceptedDesk.Last() == R2Desk.Study && mock.Desk == R2Desk.Study, "SetDesk(Study) called");
            Check(Mathf.Approximately(StudySlider().value, 0f) && mock.Separation == 0f, "Study slider starts at 0");
            int deskCalls = Calls("SetDesk:"), separationCalls = Calls("SetSeparation:");
            StudySlider().value = 0.6f;
            await Frames(1);
            Check(Mathf.Abs(mock.Separation - 0.6f) < 1e-4f && Calls("SetSeparation:") == separationCalls + 1, "Slider value calls only SetSeparation");
            Check(Calls("SetDesk:") == deskCalls, "Slider never calls SetDesk again");
            int all = mock.Calls.Count;
            StudySlider().SetValueWithoutNotify(0.2f);
            Check(mock.Calls.Count == all && Mathf.Abs(mock.Separation - 0.6f) < 1e-4f, "Notify-less study fill does not call the world");
            StudySlider().value = 1f;
            Check(Mathf.Abs(mock.Separation - 1f) < 1e-4f, "Study separation continuous to 1");
            string feedback = "StudyFeedback";
            mock.RaiseSelected(R2Station.Study, "Frame_01");
            await Frames(1);
            Check(LabelIn("StudyPage", feedback).text == "这圈额枋横连四柱，再往上一层看看。", "Frame feedback");
            mock.RaiseSelected(R2Station.Study, "Roof_01");
            await Frames(1);
            Check(LabelIn("StudyPage", feedback).text == "你点到了屋顶。看看檐口下面，由谁托住它？", "Roof feedback");
            mock.RaiseSelected(R2Station.Study, "Pillar_01");
            await Frames(1);
            Check(LabelIn("StudyPage", feedback).text == "从柱头往上看，找层层向外伸出的构件。", "Other part feedback");
            Check(string.IsNullOrEmpty(LabelIn("StudyPage", "StudyStatus").text), "Not solved after wrong picks");
            mock.RaiseSelected(R2Station.Study, "Bracket_01");
            await Frames(1);
            Check(LabelIn("StudyPage", feedback).text == "找到了！斗栱层层向外伸，托着屋檐。", "Bracket feedback");
            Check(!string.IsNullOrEmpty(LabelIn("StudyPage", "StudyStatus").text), "Observation recorded once");
            mock.RaiseSelected(R2Station.Study, "Frame_01");
            mock.RaiseSelected(R2Station.Study, "Bracket_01");
            await Frames(1);
            Check(LabelIn("StudyPage", feedback).text == "找到了！斗栱层层向外伸，托着屋檐。", "Wrong choice can be changed to the right one");
            Check(flow.UnlockedCards == 0 && flow.Mode == R2Flow.R2Mode.Study && mock.ProgressEvents == 0, "Study grants no card or build progress");
            // Warm up separation, then leave without answering a fresh visit.
            Click("StudyExit");
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.BlocksBaseInput && mock.Desk == R2Desk.Normal, "Exit restores normal desk");
            Check(Mathf.Approximately(StudySlider().value, 0f) && mock.Separation == 0f, "Exit zeroes slider and separation");
            Only("OpeningPage", "TimeBar");
            Click("OpeningStudy");
            Check(Mathf.Approximately(StudySlider().value, 0f) && flow.Mode == R2Flow.R2Mode.Study, "Re-entry starts from 0");
            StudySlider().value = 0.4f;
            Click("StudyExit");
            Check(string.IsNullOrEmpty(LabelIn("StudyPage", "StudyStatus").text), "Unanswered visit has no completion");
            // Unanswered exit must still allow an ordinary build through the forwarded first-round signals.
            Check(mock.StartOrdinary(), "Ordinary build can start after unanswered study");
            await Frames(1);
            Check(flow.Mode == R2Flow.R2Mode.None && flow.BlocksBaseInput == false, "Ordinary building is not an overlay");
            Only("TimeBar");
            Check(flow.TimeValue > 0.94f && Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f, "Building keeps night");
            Check(mock.OrdinaryReset(), "Ordinary reset");
            await Frames(1);
            Only("OpeningPage", "TimeBar");
            Check(Mathf.Abs(TimeSlider().value - 0.5f) < 1e-5f && Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 午", "Ordinary reset returns noon");
            Pass("R2-01 study wrong/correct, exit zero, unanswered exit still builds, ordinary reset noon");
        }

        // ---------- ordinary progress, work-order card chain, codex ----------
        static async Task OrdinaryProgressAndCodex()
        {
            int[] expected = { 0, 1, 1, 1, 1, 2, 3, 4, 5, 6 };
            mock.ClearLog();
            Check(mock.StartOrdinary(), "Ordinary start");
            await Frames(1);
            Check(flow.UnlockedCards == 0 && flow.Mode == R2Flow.R2Mode.None, "Start event grants nothing");
            Only("TimeBar");
            for (int n = 1; n <= 9; n++)
            {
                Check(mock.PlaceNext(), "Place next piece " + n);
                await Frames(1);
                Check(flow.UnlockedCards == expected[n], $"Codex after total {n}: {flow.UnlockedCards} != {expected[n]}");
                if (n < 9)
                {
                    Check(!flow.FirstClear, "First clear only on ordinary completion");
                    Only("TimeBar");
                }
            }
            await Frames(1);
            Check(mock.OrdinaryComplete && mock.CompletedEvents == 1 && mock.LastElapsed > 0f, "Ordinary completion emitted once");
            Check(flow.FirstClear && flow.UnlockedCards == 6 && flow.Mode == R2Flow.R2Mode.None, "Ordinary clear unlocks race/compare and six cards");
            Check(!flow.IsRaceMode && !flow.BlocksBaseInput, "Ordinary result is not a race");
            Only("ResultPage", "TimeBar");
            Check(Btn("ResultEnterHall").interactable && Btn("ResultMore").interactable, "Result entries available");
            Check(LabelIn("ResultPage", "ResultHint").text.Length > 0, "Result hint present");
            int progress = mock.ProgressEvents;
            Pass("ordinary totals 0..9 -> codex 0,1,1,1,1,2,3,4,5,6; first clear");

            // Codex from the ordinary result page.
            Click("ResultMore");
            Check(flow.BlocksBaseInput && IsActive("MorePage"), "More menu opens as an overlay");
            Check(!IsActive("ResultPage"), "More menu replaces only this panel's result card");
            Click("MoreClose");
            Check(IsActive("ResultPage") && !flow.BlocksBaseInput, "More menu collapses back");
            Click("ResultMore");
            Click("MoreCodex");
            Check(flow.Mode == R2Flow.R2Mode.Codex && IsActive("CodexListPage") && flow.BlocksBaseInput, "Codex opens in place");
            Check(LabelIn("CodexListPage", "CodexCount").text == "已收集 6/6", "Codex shows 6/6");
            string[] keys = { "Base", "Pillar", "Frame", "Bracket", "Roof", "Ridge" };
            for (int i = 0; i < 6; i++)
            {
                var cell = Btn("CodexCell_" + keys[i]);
                Check(cell.interactable, "Unlocked cell interactive " + keys[i]);
                Check(cell.transform.Find("Thumb").gameObject.activeSelf && !cell.transform.Find("Lock").gameObject.activeSelf, "Thumb shown, lock hidden " + keys[i]);
                Check(cell.transform.Find("Thumb").GetComponent<Image>().sprite != null, "Thumbnail assigned " + keys[i]);
                Check(cell.transform.Find("Name").GetComponent<Text>().text == WorkshopKnowledge.Entries[i].CodexName, "Codex name " + keys[i]);
            }
            Click("CodexCell_Base");
            Check(IsActive("CodexDetailPage") && !IsActive("CodexListPage"), "Detail uses the same detail card");
            Check(LabelIn("CodexDetailPage", "CodexTitle").text == "台基" && LabelIn("CodexDetailPage", "CodexBody").text == WorkshopKnowledge.Entries[0].Explanation, "Detail shows shared explanation");
            Sprite firstThumb = Node("CodexThumb").GetComponent<Image>().sprite;
            Check(Btn("CodexPrev").interactable && Btn("CodexNext").interactable, "Paging enabled with six unlocked");
            Click("CodexNext");
            Check(LabelIn("CodexDetailPage", "CodexTitle").text == "立柱与柱础" && LabelIn("CodexDetailPage", "CodexBody").text == WorkshopKnowledge.Entries[1].Explanation, "Next card");
            Click("CodexPrev"); Click("CodexPrev");
            Check(LabelIn("CodexDetailPage", "CodexTitle").text == "正脊与正吻" && Node("CodexThumb").GetComponent<Image>().sprite != null, "Previous wraps and skips nothing");
            Click("CodexNext");
            Check(LabelIn("CodexDetailPage", "CodexTitle").text == "台基" && Node("CodexThumb").GetComponent<Image>().sprite == firstThumb, "Next wraps back");
            Click("CodexDetailBack");
            Check(IsActive("CodexListPage") && flow.Mode == R2Flow.R2Mode.Codex, "Detail back returns to directory");
            Click("CodexBack");
            Check(flow.Mode == R2Flow.R2Mode.None && IsActive("ResultPage") && !flow.BlocksBaseInput, "Codex opened from result returns to result");
            Pass("R2-07 completed codex directory/detail/prev/next/back, shared explanations");

            // Replaying the ordinary build keeps cards. Opening the codex from the opening page returns there.
            Check(mock.OrdinaryReset(), "Ordinary reset after completion");
            await Frames(1);
            Check(IsActive("OpeningPage") && flow.UnlockedCards == 6 && flow.FirstClear, "Ordinary reset keeps codex and first clear");
            Check(Btn("OpeningRace").interactable && Btn("OpeningCompare").interactable, "Race and compare unlocked on opening after first clear");
            Click("OpeningSwitchPlayer");
            Check(!flow.FirstClear && flow.UnlockedCards == 0 && !Btn("OpeningRace").interactable && !Btn("OpeningCompare").interactable, "Switch player clears records");
            Check(LabelIn("OpeningPage", "OpeningHint").text.Contains("先完成一次营造"), "Locked explanation after switch player");
            Click("OpeningCodex");
            Check(flow.Mode == R2Flow.R2Mode.Codex && LabelIn("CodexListPage", "CodexCount").text == "已收集 0/6", "Empty codex allowed");
            string[] lockedNames = { "完成第 1 阶段解锁", "完成第 2 阶段解锁", "完成第 3 阶段解锁", "完成第 4 阶段解锁", "完成第 5 阶段解锁", "完成第 6 阶段解锁" };
            string[] forbidden = { "台基", "立柱", "额枋", "斗栱", "重檐", "正脊", "正吻", "柱础" };
            string visible = "";
            for (int i = 0; i < 6; i++)
            {
                var cell = Btn("CodexCell_" + keys[i]);
                Check(!cell.interactable, "Locked cell disabled " + keys[i]);
                Check(!cell.transform.Find("Thumb").gameObject.activeSelf && cell.transform.Find("Lock").gameObject.activeSelf, "Lock badge without thumbnail " + keys[i]);
                string caption = cell.transform.Find("Name").GetComponent<Text>().text;
                Check(caption == lockedNames[i], "Locked caption " + caption);
                visible += caption;
            }
            foreach (string word in forbidden) Check(!visible.Contains(word), "Locked codex leaks name " + word);
            Check(!Btn("CodexPrev").interactable && !Btn("CodexNext").interactable, "Empty codex disables paging");
            Btn("CodexCell_Base").onClick.Invoke();
            Check(IsActive("CodexListPage") && !IsActive("CodexDetailPage"), "Locked cell cannot open detail");
            Btn("CodexPrev").onClick.Invoke(); Btn("CodexNext").onClick.Invoke();
            Check(IsActive("CodexListPage"), "Disabled paging changes nothing");
            Click("CodexBack");
            Check(IsActive("OpeningPage") && flow.Mode == R2Flow.R2Mode.None, "Codex opened from opening returns to opening");
            Pass("R2-07 replay keeps, switch player clears, empty codex locks without leaking names");

            // Unlock again for compare/race. Ordinary resets never touch the codex.
            CompleteOrdinary();
            await Frames(1);
            Check(flow.FirstClear && flow.UnlockedCards == 6 && IsActive("ResultPage"), "Second ordinary clear");
            Check(mock.OrdinaryReset(), "Reset again");
            await Frames(1);
            Check(flow.UnlockedCards == 6 && flow.FirstClear && IsActive("OpeningPage"), "Reset/replay does not lose unlocks");
            Pass("ordinary replay preserves unlocks");
        }

        // ---------- R2-08 differences ----------
        static async Task Differences()
        {
            mock.ClearLog();
            int progress = mock.ProgressEvents;
            Check(Btn("OpeningCompare").interactable, "Compare entry enabled");
            Click("OpeningCompare");
            Check(flow.Mode == R2Flow.R2Mode.Compare && IsActive("ComparePage") && flow.BlocksBaseInput, "Compare opened");
            Check(mock.AcceptedDesk.Last() == R2Desk.Compare && mock.Desk == R2Desk.Compare, "SetDesk(Compare)");
            Check(LabelIn("ComparePage", "Question").text == "左边是原样，右边有三处变化。请在右边逐一点出。", "Compare task text");
            Check(LabelIn("ComparePage", "Progress").text == "已找到 0/3", "Starts at 0/3");
            Check(!Btn("CompareReveal").interactable && !Btn("CompareAgain").interactable && Btn("CompareExit").interactable, "Reveal/again locked before 3/3, exit open");
            mock.RaiseSelected(R2Station.Difference, "Pillar_01");
            await Frames(1);
            Check(LabelIn("ComparePage", "Feedback").text == "此处与原样一致。", "Wrong spot feedback");
            Check(LabelIn("ComparePage", "Progress").text == "已找到 0/3" && mock.AcceptedMarks.Count == 0, "Wrong spot not counted or marked");
            mock.RaiseSelected(R2Station.Difference, "Base_01");
            await Frames(1);
            Check(LabelIn("ComparePage", "Progress").text == "已找到 1/3", "First correct hit 1/3");
            Check(LabelIn("ComparePage", "Feedback").text.Contains("台基转了半圈") && LabelIn("ComparePage", "Feedback").text.Contains("前阶"), "Base feedback");
            Check(mock.AcceptedMarks.Count == 1 && mock.AcceptedMarks[0] == "Base_01" && mock.Marked.Count == 1, "MarkDifference only for confirmed id");
            mock.RaiseSelected(R2Station.Difference, "Base_01");
            await Frames(1);
            Check(LabelIn("ComparePage", "Progress").text == "已找到 1/3" && LabelIn("ComparePage", "Feedback").text == "这里已找到", "Duplicate says already found");
            Check(mock.AcceptedMarks.Count == 1, "Duplicate does not mark again");
            mock.RaiseSelected(R2Station.Difference, "Ridge_01");
            await Frames(1);
            Check(LabelIn("ComparePage", "Progress").text == "已找到 2/3" && LabelIn("ComparePage", "Feedback").text.Contains("正脊沿横向偏移") && LabelIn("ComparePage", "Feedback").text.Contains("脊端"), "Ridge feedback");
            Check(!Btn("CompareReveal").interactable && !Btn("CompareAgain").interactable, "Still locked at 2/3");
            mock.RaiseSelected(R2Station.Difference, "Pillar_02");
            await Frames(1);
            Check(LabelIn("ComparePage", "Progress").text == "已找到 3/3" && LabelIn("ComparePage", "Feedback").text.Contains("右前柱缺失") && LabelIn("ComparePage", "Feedback").text.Contains("柱位空了"), "Pillar feedback and 3/3");
            Check(mock.Marked.SequenceEqual(new[] { "Base_01", "Ridge_01", "Pillar_02" }), "Three exact marks");
            Check(Btn("CompareReveal").interactable && Btn("CompareAgain").interactable, "Review and restart enabled at 3/3");
            Click("CompareReveal");
            Check(LabelIn("ComparePage", "Question").text == "三处不同 · 完整对照", "Full comparison shown");
            string all = LabelIn("ComparePage", "Feedback").text;
            Check(all.Contains("前阶转到背面") && all.Contains("右前柱缺失") && all.Contains("正脊沿横向偏移"), "Full comparison lists all three");
            Check(Btn("CompareReveal").GetComponentInChildren<Text>(true).text == "收起对照", "Reveal toggles caption");
            Click("CompareReveal");
            Check(LabelIn("ComparePage", "Question").text == "左边是原样，右边有三处变化。请在右边逐一点出。" && LabelIn("ComparePage", "Feedback").text.Contains("三处都找到了"), "Comparison collapses");
            int acceptedBefore = mock.AcceptedDesk.Count;
            Click("CompareAgain");
            Check(mock.AcceptedDesk.Count >= acceptedBefore + 2 && mock.AcceptedDesk[mock.AcceptedDesk.Count - 2] == R2Desk.Normal && mock.AcceptedDesk.Last() == R2Desk.Compare, "Restart switches Normal then Compare");
            Check(LabelIn("ComparePage", "Progress").text == "已找到 0/3" && mock.Marked.Count == 0 && !Btn("CompareReveal").interactable && !Btn("CompareAgain").interactable, "Restart clears hits and marks");
            mock.RaiseSelected(R2Station.Difference, "Base_01");
            await Frames(1);
            Check(LabelIn("ComparePage", "Progress").text == "已找到 1/3" && mock.Marked.Count == 1, "Replay starts a fresh local set");
            Check(flow.UnlockedCards == 6 && flow.FirstClear && mock.ProgressEvents == progress, "Differences never touch progress/codex");
            Click("CompareExit");
            Check(flow.Mode == R2Flow.R2Mode.None && mock.Desk == R2Desk.Normal && mock.AcceptedDesk.Last() == R2Desk.Normal, "Leaving Compare restores Normal");
            Check(IsActive("OpeningPage") && !flow.BlocksBaseInput && flow.UnlockedCards == 6 && flow.FirstClear && mock.Marked.Count == 0, "Exit returns to origin with records intact");
            Pass("R2-08 wrong/duplicate/out-of-order hits, marks dedupe, full comparison, restart Normal->Compare, exit");
        }

        // ---------- gate, hall overview, inspection, evening persistence ----------
        static async Task GateHallInspection()
        {
            mock.ClearLog();
            CompleteOrdinary();
            await Frames(1);
            Check(IsActive("ResultPage") && mock.OrdinaryComplete, "Ordinary result again for visit");
            TimeSlider().value = 0.95f;
            await Frames(1);
            Check(LabelIn("TimeBar", "TimeState").text == "时辰 · 夜" && Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f, "Set night before visiting");
            int resets = mock.ResetEvents;
            int progress = mock.ProgressEvents;

            Click("ResultEnterHall");
            Check(mock.Busy && !Btn("ResultEnterHall").interactable, "Accepted travel pending, entry disabled");
            Check(LabelIn("ResultPage", "ResultHint").text.Contains("正在前往宫门"), "Pending hint");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f, "Arrive Gate");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Gate && flow.BlocksBaseInput, "Arrived at Gate");
            Only("GatePage");
            Check(LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Closed gate instruction");
            Check(Btn("GateReturn").interactable, "Return always available at gate");
            Check(!Node("TimeBar").gameObject.activeSelf, "Time bar hidden at gate");
            Check(mock.ResetEvents == resets && mock.ProgressEvents == progress, "Travel does not reset or score");
            // Accepted return that fails stays in Gate with retry.
            mock.FailNextTravel = true;
            Click("GateReturn");
            Check(mock.Busy, "Return accepted then will fail");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f, "Failed return arrives");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Gate && IsActive("GatePage"), "Failure stays in original area");
            Check(LabelIn("GatePage", "Status").text.Contains("返回失败，请重试"), "Failure feedback");
            Check(Btn("GateReturn").interactable, "Retry available after failure");
            Click("GateReturn");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Court, 2f, "Retry returns Court");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Court && IsActive("ResultPage") && IsActive("TimeBar"), "Back to original result page");
            Check(mock.OrdinaryComplete && mock.ResetEvents == resets && flow.FirstClear && flow.UnlockedCards == 6, "Original 9/9, time and unlocks preserved");
            Check(mock.AppliedTime > 0.94f && TimeSlider().interactable && Mathf.Abs(TimeSlider().value - 0.95f) < 1e-4f, "Night persists across travel");
            Pass("TryTravel(Gate) accepted pending, failure retry, return keeps original result");

            // Re-enter Gate. Door opens only by the pushed angle event.
            Click("ResultEnterHall");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f, "Gate again");
            await Frames(2);
            Check(LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Gate closed on arrival");
            Check(!mock.Calls.Any(c => c == "GatePassable:True"), "No UI action opened the gate");
            mock.RaiseGate(false);
            await Frames(1);
            Check(LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Still closed below threshold");
            mock.RaiseGate(true);
            await Frames(1);
            Check(LabelIn("GatePage", "Instruction").text == "门已开，可步行入殿", "Open threshold updates instruction");
            mock.RaiseGate(false);
            await Frames(1);
            Check(LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Closing reverts instruction");
            mock.RaiseGate(true);
            await Frames(1);
            Check(mock.StepOnHallLanding(), "Hall landing accepted only while open");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Hall && IsActive("HallPage") && IsActive("TimeBar"), "Arrived Hall shows hall UI and clock");
            Check(LabelIn("HallPage", "Title").text == "入殿验收" && Btn("HallClaim").gameObject.activeInHierarchy && Btn("HallClaim").interactable, "Overview with claim entry");
            Check(!Node("RepairFrame").gameObject.activeSelf && !Node("HallHold").gameObject.activeSelf, "No inspection options before claiming");
            Check(!mock.FaultVisible && mock.FaultOnCount == 0, "Complete model shown before claim");
            Pass("gate threshold text and late Hall entry only");

            // Time control works in hall and persists.
            TimeSlider().value = 0.1f;
            await Frames(1);
            Check(Mathf.Abs(mock.AppliedTime - 0.1f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 晨", "Clock usable in hall");
            TimeSlider().value = 0.95f;
            await Frames(1);
            Check(Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Night in hall");

            // R2-04 inspection.
            Click("HallClaim");
            Check(mock.FaultVisible && mock.FaultOnCount == 1, "Claim calls SetInspectionFault(true)");
            Check(LabelIn("HallPage", "Prompt").text == "这是待验副样。檐下有一处承托缺口，请先指出异常位置。", "Fault prompt exact");
            Check(LabelIn("HallPage", "Title").text == "巡殿查错", "Inspection title");
            Check(!Node("RepairFrame").gameObject.activeSelf && !Node("RepairBracket").gameObject.activeSelf && !Btn("HallClaim").gameObject.activeInHierarchy, "Only location selection before repair page");
            Check(mock.ResetEvents == resets && flow.UnlockedCards == 6, "Fault does not reset score or change codex");
            mock.RaiseSelected(R2Station.Inspection, "Pillar_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "柱子还在，往柱头上方看", "Pillar location feedback exact");
            Check(!Node("RepairFrame").gameObject.activeSelf && mock.FaultVisible, "Still locating after pillar");
            mock.RaiseSelected(R2Station.Inspection, "Roof_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "瓦面完好，请看看檐口下面", "Roof location feedback exact");
            Check(!Node("RepairFrame").gameObject.activeSelf, "Still locating after roof");
            mock.RaiseSelected(R2Station.Inspection, "Bracket_01");
            await Frames(1);
            Check(Node("RepairFrame").gameObject.activeInHierarchy && Node("RepairRidge").gameObject.activeInHierarchy && Node("RepairBracket").gameObject.activeInHierarchy, "Location locked, repair options shown");
            Check(LabelIn("HallPage", "Prompt").text.Contains("选择一种修法"), "Method prompt");
            Check(mock.FaultVisible, "Fault still shown while choosing method");
            Check(!LabelIn("HallPage", "Prompt").text.Contains("验收通过"), "Location alone is not acceptance");
            Click("RepairFrame");
            string frameText = LabelIn("HallPage", "Feedback").text;
            Check(frameText.Contains("额枋") && frameText.Contains("并不直接托住"), "Frame explanation");
            Check(Node("RepairFrame").gameObject.activeInHierarchy && Node("HallPage").gameObject.activeInHierarchy && mock.FaultVisible, "Wrong method keeps repair page");
            Click("RepairRidge");
            string ridgeText = LabelIn("HallPage", "Feedback").text;
            Check(ridgeText.Contains("正脊") && ridgeText.Contains("不承托檐下") || ridgeText.Contains("并不承托檐下"), "Ridge explanation");
            Check(LabelIn("HallPage", "Prompt").text.Contains("选择一种修法") && mock.FaultVisible, "Second wrong method can retry");
            mock.RaiseSelected(R2Station.Inspection, "Pillar_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == ridgeText, "Selections ignored after location locked");
            int falseCalls = Calls("SetInspectionFault:False");
            Click("RepairBracket");
            Check(!mock.FaultVisible, "Correct bracket restores sample");
            Check(Calls("SetInspectionFault:False") == falseCalls + 1, "SetInspectionFault(false) called once");
            Check(LabelIn("HallPage", "Prompt").text == "验收通过 · 檐下承托已恢复", "Acceptance exact");
            Check(Node("Seal").gameObject.activeSelf && Node("HallHold").gameObject.activeInHierarchy && Node("HoldNote").gameObject.activeSelf, "Passed seal and before/after hold available");
            Check(!Node("RepairFrame").gameObject.activeSelf && !Node("RepairRidge").gameObject.activeSelf && !Node("RepairBracket").gameObject.activeSelf && !Node("HallClaim").gameObject.activeInHierarchy, "Repair choices closed after pass");
            Btn("RepairBracket").onClick.Invoke();
            await Frames(1);
            Check(Calls("SetInspectionFault:False") == falseCalls + 1 && mock.FaultOnCount == 1, "Acceptance settles only once");
            Pass("R2-04 wrong location, wrong methods retry, correct method passes once");

            // Hold-to-compare: press shows faulty sample, release/cancel/exit/focus restores; selections ignored; no second reward.
            var hold = Btn("HallHold").GetComponent<R2HoldButton>();
            var pointer = new PointerEventData(EventSystem.current);
            int rewardCalls = Calls("SetInspectionFault:False");
            string passedText = LabelIn("HallPage", "Prompt").text;
            hold.OnPointerDown(pointer);
            Check(mock.FaultVisible && Calls("SetInspectionFault:True") == 2, "Hold shows faulty sample again");
            Check(LabelIn("HallPage", "Prompt").text == passedText && Calls("SetInspectionFault:False") == rewardCalls, "Hold does not re-settle");
            string beforeIgnored = LabelIn("HallPage", "Feedback").text;
            mock.RaiseSelected(R2Station.Inspection, "Pillar_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == beforeIgnored, "Selections ignored while holding");
            hold.OnPointerUp(pointer);
            Check(!mock.FaultVisible, "Release restores repaired view");
            hold.OnPointerDown(pointer); hold.OnCancel(pointer);
            Check(!mock.FaultVisible, "Cancel restores repaired view");
            hold.OnPointerDown(pointer); hold.OnPointerExit(pointer);
            Check(!mock.FaultVisible, "Pointer exit restores repaired view");
            hold.OnPointerDown(pointer); hold.OnDeselect(new BaseEventData(EventSystem.current));
            Check(!mock.FaultVisible, "Deselect restores repaired view");
            hold.OnPointerDown(pointer);
            Check(mock.FaultVisible, "Hold again before focus loss");
            flow.SendMessage("OnApplicationFocus", false, SendMessageOptions.DontRequireReceiver);
            Check(!mock.FaultVisible, "Lost focus restores repaired view");
            hold.OnPointerDown(pointer);
            Check(mock.FaultVisible, "Hold again before exiting hall");
            Check(LabelIn("HallPage", "Prompt").text == passedText && Node("HallHold").gameObject.activeInHierarchy, "Hold cycles keep the single passed state");
            Click("HallReturn");
            Check(!mock.FaultVisible && mock.Busy, "Exit while holding restores sample then starts travel");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Court, 2f, "Return from hall while holding");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Court && IsActive("ResultPage") && IsActive("TimeBar"), "Hall return lands back on result page");
            Check(mock.OrdinaryComplete && mock.ResetEvents == resets && flow.FirstClear && flow.UnlockedCards == 6 && mock.ProgressEvents == progress, "Inspection/travel kept original result, codex and timing");
            Check(mock.AppliedTime > 0.94f && TimeSlider().interactable && Mathf.Abs(TimeSlider().value - 0.95f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Night persists Hall -> Court");
            Check(!mock.FaultVisible, "Complete sample restored in court");
            Pass("R2-04 hold compare restores on up/cancel/exit/focus, exit keeps result; night persists across areas");
        }

        // ---------- R2-06 race ----------
        static async Task RaceJourney()
        {
            mock.ClearLog();
            Check(IsActive("ResultPage") && mock.OrdinaryComplete && flow.FirstClear, "Start race journey from ordinary result");
            Check(!flow.HasBest && flow.TimeValue > 0.94f, "No best yet, night before race");
            int resets = mock.ResetEvents;
            Click("ResultMore");
            Click("MoreRace");
            Check(IsActive("RaceConfirmPage") && flow.Mode == R2Flow.R2Mode.Race && !flow.IsRaceMode && flow.BlocksBaseInput, "Race confirmation before any reset");
            Check(LabelIn("RaceConfirmPage", "Message").text.Contains("开始挑战将收回九件积木") && LabelIn("RaceConfirmPage", "Message").text.Contains("取消看样会回到开场"), "Confirmation text");
            Check(mock.ResetEvents == resets && mock.PlacedTotal == 9 && mock.OrdinaryComplete && mock.Desk == R2Desk.Normal, "Confirmation leaves original round untouched");
            Click("RaceConfirmCancel");
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && IsActive("ResultPage") && mock.ResetEvents == resets && mock.PlacedTotal == 9 && mock.OrdinaryComplete, "Cancelling confirmation changes nothing");
            Pass("R2-06 confirmation text; cancel leaves original round intact");

            // Confirm -> synchronous reset -> preview.
            Click("ResultMore"); Click("MoreRace"); Click("RaceConfirmStart");
            int afterFirstReset = resets + 1;
            Check(flow.IsRaceMode && !flow.IsRaceTiming && IsActive("RacePreviewPage") && IsActive("TimeBar"), "Preview after ResetPerformed");
            Check(mock.ResetEvents == afterFirstReset && mock.PlacedTotal == 0 && !mock.OrdinaryComplete && !mock.IsBuilding, "ResetForRace reset the original round");
            Check(mock.AcceptedDesk.Last() == R2Desk.RaceView && mock.Desk == R2Desk.RaceView && mock.GrabsLocked, "RaceView pauses grabs and shows reference");
            Check(Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f && !TimeSlider().interactable && !Node("TimeNoon").gameObject.activeSelf && LabelIn("TimeBar", "TimeState").text == "时辰 · 午", "Race locks noon");
            Check(!Node("RaceQuit").gameObject.activeSelf && Mathf.Approximately(TimeSlider().value, 0.5f), "No quit during preview, slider filled without callback");
            Check(LabelIn("RacePreviewPage", "Countdown").text == "10", "Preview starts at 10");
            Check(flow.RaceHintCount == 0, "Hint count starts at zero");
            flow.NotifyHintPressed(); flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 0, "Hints during preview do not count");
            float previewStart = Time.unscaledTime;
            await WaitFor(() => Time.unscaledTime - previewStart >= 9.0f, 12f, "Preview second 9");
            Check(flow.IsRaceMode && !flow.IsRaceTiming && IsActive("RacePreviewPage") && mock.BeginRaceApplied == 0, "Still previewing at second 9");
            Click("RacePreviewCancel");
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && IsActive("OpeningPage") && IsActive("TimeBar"), "Cancel preview returns to ordinary opening");
            Check(mock.Desk == R2Desk.Normal && !mock.GrabsLocked && !mock.IsBuilding && !mock.OrdinaryComplete && mock.PlacedTotal == 0, "Cancel restores normal desk, no build started");
            Check(mock.ResetEvents == afterFirstReset && mock.BeginRaceApplied == 0, "Cancel does not reset twice or start timing");
            Check(Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f && TimeSlider().interactable && Node("TimeNoon").gameObject.activeSelf, "Cancel restores pre-race night light");
            Check(Mathf.Abs(TimeSlider().value - 0.95f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Slider and label restored without callback");
            Check(!flow.HasBest, "Cancel writes no score");
            float cancelledAt = Time.unscaledTime;
            await WaitFor(() => Time.unscaledTime - cancelledAt >= 2.2f, 4f, "Two seconds after cancel");
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && !flow.IsRaceTiming && mock.BeginRaceApplied == 0 && IsActive("OpeningPage"), "No delayed auto-start 2s after cancel");
            Pass("R2-06 cancel at 9s, restored night, no start after 2s more");

            // Race 1: full 10s preview, hints dedupe per stage, 65.2s with two hints sets the first record.
            Check(Btn("OpeningRace").interactable, "Race unlocked on opening");
            Click("OpeningRace"); Click("RaceConfirmStart");
            Check(flow.IsRaceMode && !flow.IsRaceTiming, "Second preview");
            await WaitFor(() => flow.IsRaceTiming, 13f, "Preview finishes into timing");
            await Frames(1);
            Check(mock.ResetEvents == afterFirstReset + 1, "Second confirmation reset exactly once");
            Check(flow.IsRaceMode && flow.IsRaceTiming && OnlyTimeBar(), "Timing phase hides all pages except clock/quit bar");
            Check(mock.BeginRaceApplied == 1 && mock.Desk == R2Desk.Covered && !mock.GrabsLocked && mock.IsRaceRound && mock.IsBuilding && mock.PlacedTotal == 0, "SetDesk(Covered) then BeginRaceBuild once");
            Check(IsActive("TimeBar") && Node("RaceQuit").gameObject.activeSelf && Btn("RaceQuit").interactable && !Node("TimeNoon").gameObject.activeSelf && !TimeSlider().interactable, "Timing bar offers withdraw and still locks noon");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 1, "First hint in stage 1 counts");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 1, "Repeat in same stage ignored");
            Check(mock.PlaceNext(), "Place base during race");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 2, "Hint count reopens for the pillar stage");
            Check(mock.PlaceNext(), "Place first pillar during race");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 2, "All four pillars share one stage for hint counting");
            int completionsBefore = mock.CompletedEvents;
            mock.NextFinishElapsed = 65.2f;
            while (mock.IsBuilding) Check(mock.PlaceNext(), "Finish race pieces");
            await Frames(1);
            Check(flow.IsRaceMode && !flow.IsRaceTiming && IsActive("RaceResultPage") && IsActive("TimeBar"), "Race result page");
            Check(mock.CompletedEvents == completionsBefore + 1 && Mathf.Approximately(mock.LastElapsed, 65.2f), "Original timer value 65.2 reached flow");
            Check(LabelIn("RaceResultPage", "Time").text == "本次用时 65.2 秒" && LabelIn("RaceResultPage", "Hints").text == "主动提示 2 次", "Result shows raw-tenth time and hints");
            Check(LabelIn("RaceResultPage", "Best").text == "个人最佳 65.2 秒 · 2 次提示" && LabelIn("RaceResultPage", "Badge").text.Contains("新纪录"), "First record stored");
            Check(flow.HasBest && flow.BestTicks == 652 && flow.BestHints == 2, "Ledger 652/2");
            Check(flow.UnlockedCards == 6 && flow.FirstClear, "Race does not alter codex or first-clear");
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 2, "No hint counting on result page");
            Pass("R2-06 full preview->Covered->BeginRaceBuild, hint dedupe per stage, 65.2s with 2 hints");

            // Race 2 via 再赛: same 65.2s with one hint replaces the best.
            int resetsBeforeAgain = mock.ResetEvents;
            Click("RaceAgain");
            Check(flow.IsRaceMode && !flow.IsRaceTiming && IsActive("RacePreviewPage") && mock.ResetEvents == resetsBeforeAgain + 1 && mock.PlacedTotal == 0,
                $"Again resets exactly once: race={flow.IsRaceMode} timing={flow.IsRaceTiming} preview={IsActive("RacePreviewPage")} resets={mock.ResetEvents} expected={resetsBeforeAgain + 1} placed={mock.PlacedTotal} desk={mock.Desk}");
            Check(flow.BestTicks == 652 && flow.BestHints == 2 && mock.Desk == R2Desk.RaceView && Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f, "Old record kept while previewing again");
            await WaitFor(() => flow.IsRaceTiming, 13f, "Second preview finishes");
            await Frames(1);
            Check(mock.BeginRaceApplied == 2 && mock.PlacedTotal == 0 && flow.RaceHintCount == 0, "Second attempt fresh counters");
            flow.NotifyHintPressed();
            mock.NextFinishElapsed = 65.2f;
            while (mock.IsBuilding) mock.PlaceNext();
            await Frames(1);
            Check(LabelIn("RaceResultPage", "Time").text == "本次用时 65.2 秒" && LabelIn("RaceResultPage", "Hints").text == "主动提示 1 次", "Second result time/hints");
            Check(flow.BestTicks == 652 && flow.BestHints == 1 && LabelIn("RaceResultPage", "Best").text == "个人最佳 65.2 秒 · 1 次提示" && LabelIn("RaceResultPage", "Badge").text.Contains("新纪录"), "Same time with fewer hints replaces best");
            Pass("R2-06 again -> second preview; equal time with fewer hints updates best");

            // Race 3: 66.0s with zero hints does not overwrite.
            int resetsBeforeThird = mock.ResetEvents;
            Click("RaceAgain");
            Check(mock.ResetEvents == resetsBeforeThird + 1, "Third attempt reset once");
            await WaitFor(() => flow.IsRaceTiming, 13f, "Third preview finishes");
            await Frames(1);
            mock.NextFinishElapsed = 66.0f;
            while (mock.IsBuilding) mock.PlaceNext();
            await Frames(1);
            Check(LabelIn("RaceResultPage", "Time").text == "本次用时 66.0 秒" && LabelIn("RaceResultPage", "Hints").text == "主动提示 0 次", "Third result displayed");
            Check(flow.BestTicks == 652 && flow.BestHints == 1, "Best remains 652/1");
            Check(LabelIn("RaceResultPage", "Best").text == "个人最佳 65.2 秒 · 1 次提示" && !LabelIn("RaceResultPage", "Badge").text.Contains("新纪录"), "Slower zero-hint run does not override");
            Pass("R2-06 slower 66.0s/0 hints does not overwrite best");

            // Result -> 回工坊: same reset entry, ordinary opening, night light and records restored.
            int returnReset = mock.ResetEvents;
            Click("RaceToWorkshop");
            await Frames(1);
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && !flow.IsRaceTiming && IsActive("OpeningPage") && IsActive("TimeBar"), "Race result -> back to workshop returns to ordinary opening");
            Check(mock.ResetEvents == returnReset + 1 && mock.PlacedTotal == 0 && !mock.IsBuilding && !mock.IsRaceRound && mock.Desk == R2Desk.Normal && !mock.GrabsLocked, "Back to workshop resets the race round once");
            Check(flow.BestTicks == 652 && flow.BestHints == 1 && flow.HasBest && flow.UnlockedCards == 6 && flow.FirstClear && flow.RaceHintCount == 0, "Completed record and unlocks survive back to workshop");
            Check(Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f && TimeSlider().interactable && Node("TimeNoon").gameObject.activeSelf && Mathf.Abs(TimeSlider().value - 0.95f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Back to workshop restores saved night light and slider");
            Pass("R2-06 result -> 回工坊 restores opening, night clock, best and codex");

            // Race 4: withdraw mid-timing revokes eligibility and restores ordinary workshop, night and records.
            int withdrawReset = mock.ResetEvents;
            Click("OpeningRace");
            Check(IsActive("RaceConfirmPage") && flow.Mode == R2Flow.R2Mode.Race, "Race can be entered again from opening");
            Click("RaceConfirmStart");
            Check(mock.ResetEvents == withdrawReset + 1, "Fourth attempt reset once");
            withdrawReset = mock.ResetEvents;
            await WaitFor(() => flow.IsRaceTiming, 13f, "Fourth preview finishes");
            await Frames(1);
            flow.NotifyHintPressed();
            Check(flow.RaceHintCount == 1, "Hint counted before withdrawal");
            Check(mock.PlaceNext(), "Partial build before withdrawal");
            Check(mock.Desk == R2Desk.Covered && mock.IsBuilding && Node("RaceQuit").gameObject.activeInHierarchy, "Withdraw available mid-race");
            Click("RaceQuit");
            await Frames(1);
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && !flow.IsRaceTiming && IsActive("OpeningPage") && IsActive("TimeBar"), "Withdraw returns to ordinary opening");
            Check(mock.ResetEvents == withdrawReset + 1 && mock.PlacedTotal == 0 && !mock.IsBuilding && !mock.IsRaceRound && mock.Desk == R2Desk.Normal && !mock.GrabsLocked, "Withdraw calls the same reset once and clears race state");
            Check(flow.BestTicks == 652 && flow.BestHints == 1 && flow.HasBest && flow.RaceHintCount == 0, "Withdraw does not touch best or leave temporary hints");
            Check(Mathf.Abs(mock.AppliedTime - 0.95f) < 1e-4f && TimeSlider().interactable && Node("TimeNoon").gameObject.activeSelf && Mathf.Abs(TimeSlider().value - 0.95f) < 1e-4f && LabelIn("TimeBar", "TimeState").text == "时辰 · 夜", "Withdraw restores saved night light and slider");
            Check(!Node("RaceQuit").gameObject.activeSelf && flow.UnlockedCards == 6 && flow.FirstClear, "Quit hidden outside timing; unlocks kept");
            Pass("R2-06 withdraw revokes score eligibility, single reset, restores time/clock/records");

            // Ordinary replay after racing still works exactly through first-round events.
            Check(mock.StartOrdinary(), "Ordinary replay after race");
            await Frames(1);
            Check(flow.Mode == R2Flow.R2Mode.None && !flow.IsRaceMode && OnlyTimeBar(), "Ordinary building visible again");
            for (int i = 0; i < 4; i++) Check(mock.PlaceNext(), "Replay piece");
            await Frames(1);
            Check(mock.PlacedTotal == 4 && flow.UnlockedCards == 6 && flow.Mode == R2Flow.R2Mode.None, "Ordinary progress after race");
            while (mock.IsBuilding) mock.PlaceNext();
            await Frames(1);
            Check(mock.OrdinaryComplete && flow.FirstClear && flow.UnlockedCards == 6 && IsActive("ResultPage") && !flow.IsRaceMode && flow.BestTicks == 652 && flow.BestHints == 1, "Ordinary completion after race leaves best untouched");
            Pass("ordinary replay after racing completes; best and codex retained");
        }

        static async Task FinalExchange()
        {
            Check(mock.OrdinaryReset(), "Reset to opening for switch player");
            await Frames(1);
            Check(IsActive("OpeningPage") && flow.TimeValue < 0.51f && Mathf.Abs(mock.AppliedTime - 0.5f) < 1e-4f, "Ordinary reset after night returns noon");
            Check(flow.UnlockedCards == 6 && flow.FirstClear && flow.HasBest && flow.BestTicks == 652 && flow.BestHints == 1, "Records survive ordinary reset/replay");
            Click("OpeningSwitchPlayer");
            Check(!flow.FirstClear && flow.UnlockedCards == 0 && !flow.HasBest && flow.BestTicks == 0 && flow.BestHints == 0, "Switch player clears codes, first clear and best");
            Check(!Btn("OpeningRace").interactable && !Btn("OpeningCompare").interactable && LabelIn("OpeningPage", "OpeningHint").text.Contains("先完成一次营造"), "After switch race/compare locked again");
            Pass("switch player clears codex, first clear, best; ordinary reset returns noon");
        }

        // ---------- second round: accepted travel, rebind, feedback, multi-pointer hold ----------
        static async Task SecondRoundGuards()
        {
            mock.ClearLog();
            mock.TravelDelay = .28f;
            CompleteOrdinary();
            await Frames(1);
            Check(IsActive("ResultPage") && !flow.BlocksBaseInput && !flow.IsRaceMode, "Ordinary result with no extra page: base input is free");
            int resets = mock.ResetEvents, progress = mock.ProgressEvents, completions = mock.CompletedEvents;
            float elapsed = mock.LastElapsed;

            // Accepted entry that later fails: blocked from the same frame, cannot be reset or re-requested, then retries from the original page.
            mock.FailNextTravel = true;
            Click("ResultEnterHall");
            Check(mock.Busy && mock.LastTravelResult, "Gate entry accepted");
            Check(flow.BlocksBaseInput, "BlocksBaseInput is already true in the frame travel is accepted");
            Check(!Btn("ResultEnterHall").interactable && !Btn("ResultMore").interactable, "Round 2 result entries are disabled while pending");
            Check(LabelIn("ResultPage", "ResultHint").text.Contains("正在前往宫门"), "Pending gate notice is shown");
            for (int i = 0; i < 3; i++)
            {
                Btn("ResultEnterHall").onClick.Invoke();
                Btn("ResultMore").onClick.Invoke();
            }
            Check(mock.Busy && Calls("TryTravel:Gate") == 1, "Repeated or interleaved entry clicks during pending never reach the world twice");
            Check(IsActive("ResultPage") && !IsActive("MorePage") && flow.Mode == R2Flow.R2Mode.None, "Interleaved clicks cannot open another page while pending");
            Check(mock.PlacedTotal == 9 && mock.OrdinaryComplete && mock.ResetEvents == resets && mock.ProgressEvents == progress &&
                  mock.CompletedEvents == completions && Mathf.Approximately(mock.LastElapsed, elapsed), "Pending entry keeps 9/9 and the original elapsed time");
            await WaitFor(() => !mock.Busy, 2f, "failed gate entry");
            await Frames(1);
            Check(flow.CurrentArea == R2Area.Court && IsActive("ResultPage") && !flow.BlocksBaseInput, "Failed entry stays on the result page and releases base input");
            Check(LabelIn("ResultPage", "ResultHint").text == "前往宫门失败，请留在原处重试。", "Entry failure notice");
            Check(Btn("ResultEnterHall").interactable && Btn("ResultMore").interactable, "Result entries are ready to retry after failure");
            Pass("P1-1 accepted travel blocks base input same frame; interleaved clicks ignored; failure restores retry with score intact");

            Click("ResultEnterHall");
            Check(mock.Busy && flow.BlocksBaseInput, "Retry is accepted and blocks again");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f, "gate arrival after retry");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Gate && IsActive("GatePage") && flow.BlocksBaseInput && Btn("GateReturn").interactable,
                "Gate reached with base input blocked and return available");

            // Rebind reads the live world state instead of assuming the gate closed again.
            flow.enabled = false;
            await Frames(2);
            flow.enabled = true;
            await Frames(2);
            Check(IsActive("GatePage") && LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推" && flow.BlocksBaseInput,
                "Re-enabled panel with a closed gate keeps the closed instruction and stays locked");
            flow.ConfigureOffline(mock, Camera.main, court, gate, hall);
            await Frames(2);
            Check(IsActive("GatePage") && LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Live rebind with a closed gate keeps the closed instruction");
            mock.RaiseGate(false);
            await Frames(1);
            Check(LabelIn("GatePage", "Instruction").text == "靠近门环，握住向前推", "Still below the opening threshold");
            mock.RaiseGate(true);
            await Frames(1);
            Check(LabelIn("GatePage", "Instruction").text == "门已开，可步行入殿", "Pushed gate opens and updates the instruction");
            flow.enabled = false;
            await Frames(2);
            flow.enabled = true;
            await Frames(2);
            Check(mock.GateOpen && flow.CurrentArea == R2Area.Gate && IsActive("GatePage") &&
                  LabelIn("GatePage", "Instruction").text == "门已开，可步行入殿" && LabelIn("GatePage", "Subtext").text.Contains("脚印") &&
                  Btn("GateReturn").interactable, "Re-enabled panel reads the already open gate and keeps the open instruction");
            flow.ConfigureOffline(mock, Camera.main, court, gate, hall);
            await Frames(2);
            Check(mock.GateOpen && IsActive("GatePage") && LabelIn("GatePage", "Instruction").text == "门已开，可步行入殿",
                "Live rebind with an open gate keeps the open instruction without closing it again");
            Check(mock.StepOnHallLanding(), "Open gate still accepts the hall landing after rebinds");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Hall && IsActive("HallPage") && flow.BlocksBaseInput && IsActive("TimeBar"), "Hall reached after open-gate rebinds");
            Pass("P2 gate rebind keeps the open instruction from live world state; open gate still enters the hall");

            // Inspection feedback: a new answer replaces a stale travel error, while the return entry stays available.
            Click("HallClaim");
            Check(mock.FaultVisible && LabelIn("HallPage", "Prompt").text == "这是待验副样。檐下有一处承托缺口，请先指出异常位置。", "Claim opens fault inspection");
            mock.FailNextTravel = true;
            Click("HallReturn");
            Check(mock.Busy && flow.BlocksBaseInput && !Btn("HallReturn").interactable, "Return accepted then pending: blocked");
            await WaitFor(() => !mock.Busy, 2f, "failed return while locating");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "返回失败，请重试。", "Failed return notice is shown");
            Check(Btn("HallReturn").interactable && flow.CurrentArea == R2Area.Hall && IsActive("HallPage") && flow.BlocksBaseInput, "Failed return keeps the hall page and its return entry");
            mock.RaiseSelected(R2Station.Inspection, "Pillar_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "柱子还在，往柱头上方看", "New pillar feedback replaces the stale travel error");
            mock.FailNextTravel = true;
            Click("HallReturn");
            await WaitFor(() => !mock.Busy, 2f, "second failed return");
            await Frames(1);
            mock.RaiseSelected(R2Station.Inspection, "Roof_01");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "瓦面完好，请看看檐口下面", "New roof feedback replaces the second stale travel error");
            mock.FailNextTravel = true;
            Click("HallReturn");
            await WaitFor(() => !mock.Busy, 2f, "third failed return");
            await Frames(1);
            mock.RaiseSelected(R2Station.Inspection, "Bracket_01");
            await Frames(1);
            Check(Node("RepairFrame").gameObject.activeInHierarchy && LabelIn("HallPage", "Prompt").text.Contains("选择一种修法") && LabelIn("HallPage", "Feedback").text == "",
                "Correct location opens the method page with empty feedback");
            mock.FailNextTravel = true;
            Click("HallReturn");
            Check(mock.Busy && !Btn("HallReturn").interactable, "Return accepted while choosing a method");
            await WaitFor(() => !mock.Busy, 2f, "failed return while choosing method");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "返回失败，请重试。" && Btn("HallReturn").interactable, "Travel error shown on the method page with return available");
            Click("RepairFrame");
            string frameAnswer = LabelIn("HallPage", "Feedback").text;
            Check(frameAnswer.Contains("额枋") && frameAnswer.Contains("并不直接托住") && frameAnswer != "返回失败，请重试。", "Wrong frame answer is visible instead of the stale travel error");
            Check(Btn("HallReturn").interactable && IsActive("HallPage") && mock.FaultVisible && LabelIn("HallPage", "Prompt").text.Contains("选择一种修法"),
                "Frame answer keeps the method page and the return entry");
            mock.FailNextTravel = true;
            Click("HallReturn");
            await WaitFor(() => !mock.Busy, 2f, "failed return before ridge answer");
            await Frames(1);
            Check(LabelIn("HallPage", "Feedback").text == "返回失败，请重试。", "Travel error returns after the frame answer was cleared by a new failed trip");
            Click("RepairRidge");
            string ridgeAnswer = LabelIn("HallPage", "Feedback").text;
            Check(ridgeAnswer.Contains("正脊") && ridgeAnswer != "返回失败，请重试。" && Btn("HallReturn").interactable, "Wrong ridge answer replaces the travel error and keeps the return entry");
            Click("RepairBracket");
            Check(!mock.FaultVisible && LabelIn("HallPage", "Prompt").text == "验收通过 · 檐下承托已恢复" && Node("HallHold").gameObject.activeInHierarchy,
                "Correct bracket still passes inspection after feedback retries");
            Pass("P2 stale travel error no longer hides new inspection/repair feedback; return stays enabled");

            // Multi-pointer hold comparison: only the owning pointer's exit/up ends it; cancel, deselect, focus loss, pause and disable still restore.
            var hold = Btn("HallHold").GetComponent<R2HoldButton>();
            var p1 = new PointerEventData(EventSystem.current) { pointerId = 1 };
            var p2 = new PointerEventData(EventSystem.current) { pointerId = 2 };
            int trueCalls = Calls("SetInspectionFault:True");
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible && hold.IsHolding && Calls("SetInspectionFault:True") == trueCalls + 1, "Pointer 1 starts the before-view once");
            hold.OnPointerExit(p2);
            Check(mock.FaultVisible && hold.IsHolding && Calls("SetInspectionFault:True") == trueCalls + 1, "Pointer 2 moving out does not end pointer 1's comparison");
            hold.OnPointerDown(p2);
            Check(mock.FaultVisible && hold.IsHolding && Calls("SetInspectionFault:True") == trueCalls + 1, "Pointer 2 pressing down does not steal or restart the comparison");
            hold.OnPointerUp(p2);
            Check(mock.FaultVisible && hold.IsHolding && Calls("SetInspectionFault:True") == trueCalls + 1, "Pointer 2 lifting does not end pointer 1's comparison");
            hold.OnPointerExit(p1);
            Check(!mock.FaultVisible && !hold.IsHolding, "Owning pointer 1 leaving restores the repaired view");
            hold.OnPointerUp(p2);
            Check(!mock.FaultVisible && !hold.IsHolding, "Late events from pointer 2 after release change nothing");
            hold.OnPointerDown(p1);
            hold.OnPointerDown(p2);
            hold.OnPointerUp(p1);
            Check(!mock.FaultVisible && !hold.IsHolding, "Owning pointer 1 lifting restores even while pointer 2 is still down");
            hold.OnPointerExit(p2);
            Check(!mock.FaultVisible, "After the owner released, pointer 2 leaving does not re-enter the before-view");
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible && hold.IsHolding, "Pointer 1 can hold again");
            hold.OnCancel(p2);
            Check(!mock.FaultVisible && !hold.IsHolding, "Cancel restores the repaired view");
            hold.OnPointerDown(p2);
            Check(mock.FaultVisible && hold.IsHolding, "Pointer 2 owns a fresh hold");
            hold.OnDeselect(new BaseEventData(EventSystem.current));
            Check(!mock.FaultVisible && !hold.IsHolding, "Deselect restores the repaired view");
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible, "Hold before pause");
            flow.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver);
            Check(!mock.FaultVisible, "Pause restores the repaired view even with a pointer down");
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible && hold.IsHolding, "A fresh press after pause starts a new comparison");
            hold.OnPointerDown(p2);
            hold.OnPointerExit(p2);
            Check(mock.FaultVisible && hold.IsHolding, "Pointer 2 still cannot end the owner's new comparison");
            hold.OnPointerUp(p1);
            Check(!mock.FaultVisible && !hold.IsHolding, "Owner release after pause restores");
            hold.OnPointerDown(p1);
            int beforeFocus = Calls("SetInspectionFault:True");
            flow.SendMessage("OnApplicationFocus", false, SendMessageOptions.DontRequireReceiver);
            Check(!mock.FaultVisible, "Lost focus restores the repaired view");
            hold.OnPointerDown(p2);
            Check(mock.FaultVisible && hold.IsHolding && Calls("SetInspectionFault:True") == beforeFocus + 1, "After lost focus a new pointer can start the comparison again");
            hold.OnPointerUp(p2);
            Check(!mock.FaultVisible && !hold.IsHolding, "New owner release restores");
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible && hold.IsHolding, "Hold before disabling the control");
            hold.enabled = false;
            Check(!mock.FaultVisible && !hold.IsHolding, "Disabling the hold control restores the repaired view");
            hold.enabled = true;
            hold.OnPointerDown(p1);
            Check(mock.FaultVisible && hold.IsHolding, "Re-enabled control can hold again");
            hold.OnPointerUp(p1);
            Check(!mock.FaultVisible && !hold.IsHolding, "Repaired view restored before leaving");
            Pass("P2 multi-pointer hold ignores other pointers' exit/up/down; cancel, deselect, pause, focus loss and disable restore");

            // Return to court: a queued pointer cannot reset while pending, and a rebind during the trip reads live TravelBusy.
            mock.TravelDelay = 1.2f;
            Click("HallReturn");
            Check(mock.Busy && flow.BlocksBaseInput && !Btn("HallReturn").interactable, "Return from hall accepted: base input blocked immediately");
            flow.enabled = false;
            await Frames(3);
            Check(mock.Busy, "Trip still pending across the rebind window");
            flow.enabled = true;
            await Frames(2);
            Check(mock.Busy && flow.BlocksBaseInput && !Btn("HallReturn").interactable && LabelIn("HallPage", "Feedback").text == "正在返回工坊…",
                "Rebound panel reads live TravelBusy and keeps blocking until the trip settles");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Court, 4f, "return to court after rebind");
            await Frames(2);
            Check(flow.CurrentArea == R2Area.Court && IsActive("ResultPage") && IsActive("TimeBar") && !flow.BlocksBaseInput,
                "Landed in court: original result page restored and base input usable again");
            Check(mock.PlacedTotal == 9 && mock.OrdinaryComplete && mock.ResetEvents == resets && mock.ProgressEvents == progress &&
                  mock.CompletedEvents == completions && Mathf.Approximately(mock.LastElapsed, elapsed), "Round trip kept 9/9 and the original elapsed time");
            Check(mock.Desk == R2Desk.Normal && !mock.FaultVisible && !mock.Busy, "World is clean after the round trip");
            mock.TravelDelay = .12f;
            Pass("P1-1 round trip after rebind keeps 9/9 and elapsed; base input returns only after landing");
        }

        // ---------- helpers ----------
        static void CompleteOrdinary()
        {
            Check(mock.StartOrdinary(), "Simulated ordinary start");
            int guard = 0;
            while (mock.IsBuilding && guard++ < 12) Check(mock.PlaceNext(), "Simulated ordinary placement");
            Check(!mock.IsBuilding && mock.OrdinaryComplete, "Simulated ordinary completion");
        }

        static async Task WaitFor(Func<bool> condition, float timeout, string what)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Check(false, "Timeout waiting for " + what);
                await Awaitable.NextFrameAsync();
                Check(Application.isPlaying && SceneManager.GetActiveScene().path == R2RulesTestScene.ScenePath, "Sandbox closed");
            }
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await Awaitable.NextFrameAsync();
        }

        static Transform Node(string name)
        {
            var found = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Check(found != null, "Missing node " + name);
            return found;
        }

        static Button Btn(string name) => Node(name).GetComponent<Button>();
        static bool IsActive(string name) => Node(name).gameObject.activeSelf;
        static Text LabelIn(string page, string child)
        {
            var found = Node(page).Find(child);
            Check(found != null, "Missing text " + page + "/" + child);
            return found.GetComponent<Text>();
        }
        static Slider TimeSlider() => Node("TimeSlider").GetComponent<Slider>();
        static Slider StudySlider() => Node("StudySlider").GetComponent<Slider>();

        static bool OnlyTimeBar()
        {
            foreach (string page in new[] { "OpeningPage", "ResultPage", "MorePage", "StudyPage", "CodexListPage", "CodexDetailPage", "ComparePage",
                         "RaceConfirmPage", "RacePreviewPage", "RaceResultPage", "GatePage", "HallPage" })
                if (IsActive(page)) return false;
            return IsActive("TimeBar");
        }

        static readonly HashSet<string> activePages = new HashSet<string>();
        static readonly string[] Pages = { "OpeningPage", "ResultPage", "MorePage", "StudyPage", "CodexListPage", "CodexDetailPage", "ComparePage",
            "RaceConfirmPage", "RacePreviewPage", "RaceResultPage", "GatePage", "HallPage", "TimeBar" };

        static void Only(params string[] expected)
        {
            activePages.Clear();
            foreach (string name in expected) activePages.Add(name);
            var active = Pages.Where(IsActive).ToArray();
            Check(active.OrderBy(x => x).SequenceEqual(expected.OrderBy(x => x)),
                "Active pages [" + string.Join(",", active) + "] expected [" + string.Join(",", expected) + "]");
        }

        static void Click(string name)
        {
            var b = Btn(name);
            Check(b.gameObject.activeInHierarchy && b.isActiveAndEnabled, "Button not on active page: " + name);
            Check(b.interactable, "Button disabled: " + name);
            b.onClick.Invoke();
        }

        static int Calls(string prefix) => mock.Calls.Count(c => c.StartsWith(prefix, StringComparison.Ordinal));
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[R2Check] " + message);
            checks++;
        }
        static void Pass(string label) => Debug.Log("[R2Check] PASS " + label);
    }
}
