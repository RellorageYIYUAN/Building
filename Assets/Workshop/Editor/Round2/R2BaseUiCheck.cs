using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Workshop.Assembly;

namespace Workshop.Round2.Editor
{
    // Six-stage work-order UI checks inside the real first-round RulesTest scene. R2Flow is deliberately absent.
    public static class R2BaseUiCheck
    {
        static int checks;
        static Transform order, result, opening;
        static WorkshopUI uiRef;
        static string folder;

        public static async Task Run()
        {
            Check(Application.isPlaying && SceneManager.sceneCount == 1 &&
                  SceneManager.GetActiveScene().path == "Assets/Workshop/Scenes/RulesTest.unity", "Open RulesTest alone in Play Mode.");
            await Wait(.25f);
            var manager = UnityEngine.Object.FindAnyObjectByType<BuildManager>();
            var ui = UnityEngine.Object.FindAnyObjectByType<WorkshopUI>();
            uiRef = ui;
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Deliverables", "Report", "Round2", "Evidence"));
            Directory.CreateDirectory(folder);
            Check(manager && ui && ui.isActiveAndEnabled, "First-round manager/UI missing");
            Check(UnityEngine.Object.FindAnyObjectByType<R2Flow>() == null, "RulesTest must run without the extension");
            order = ui.transform.Find("PanelOrder");
            result = ui.transform.Find("PanelComplete");
            opening = ui.transform.Find("PanelOpening");
            Check(order && result && opening, "WorkshopUI pages missing");
            var pieces = UnityEngine.Object.FindObjectsByType<BuildPiece>().ToDictionary(p => p.Id);
            var slots = UnityEngine.Object.FindObjectsByType<BuildSocket>().ToDictionary(s => s.Id);
            Check(pieces.Count == 9 && slots.Count == 9, "Nine pieces and sockets expected");

            var stage = T(order, "Stage");
            var task = T(order, "Task");
            var note = T(order, "Knowledge");
            var progress = T(order, "Progress");
            Click(ui, "Start");
            await Frames(2);
            Check(order.gameObject.activeSelf && !opening.gameObject.activeSelf && !result.gameObject.activeSelf, "Start shows the order page");
            Check(stage.text == WorkshopKnowledge.Entries[0].Title && task.text == WorkshopKnowledge.Entries[0].Question, "Stage 1 question shown before any hint");
            Check(!note.gameObject.activeSelf && progress.text.Contains("第 1/6 步") && progress.text.Contains("已装 0/9"), "No hint text before clicking; progress 0/9");
            Shot("base-01-question");

            Click(ui, "Hint");
            await Frames(1);
            Check(note.gameObject.activeSelf && note.text == "提示：" + WorkshopKnowledge.Entries[0].Hint, "Active hint click reveals the stage-1 hint");
            Check(task.text == WorkshopKnowledge.Entries[0].Question && stage.text == WorkshopKnowledge.Entries[0].Title, "Question stays while the hint is shown");
            Check(slots["Base_01"].Hint.activeSelf, "Hint also lit the legal socket through ShowHint");
            Click(ui, "Hint");
            await Frames(1);
            Check(note.text == "提示：" + WorkshopKnowledge.Entries[0].Hint, "Repeated hint click is stable");
            Shot("base-02-hint");

            await Drop(pieces["Base_01"], slots["Base_01"]);
            Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[0].Explanation, "Base reveals its name and explanation only after installation");
            Check(note.gameObject.activeSelf && note.text == "当前进度 1/6" && progress.text.Contains("已装 1/9"), "Success card 1/6 with 1/9");
            Shot("base-03-success-card");
            float tBase = Time.unscaledTime;
            Check(manager.CanPlace("Pillar_01", "Pillar_01"), "Round advanced to pillars");

            await Drop(pieces["Pillar_01"], slots["Pillar_01"]);
            Check(Time.unscaledTime - tBase < 4.5f, "Early placement test must occur inside the five-second card");
            Check(stage.text == WorkshopKnowledge.Entries[1].Title && task.text == WorkshopKnowledge.Entries[1].Question, "Early placement immediately switches to the newest work order");
            Check(!note.gameObject.activeSelf && progress.text.Contains("本步 1/4") && progress.text.Contains("已装 2/9"), "Partial pillar progress only updates the subtotal");
            Check(progress.text.Contains("第 2/6 步"), "Step 2 of 6 with one pillar placed");

            await Drop(pieces["Pillar_02"], slots["Pillar_02"]);
            Check(stage.text == WorkshopKnowledge.Entries[1].Title && !note.gameObject.activeSelf && progress.text.Contains("已装 3/9"), "Second pillar keeps the question");
            await Drop(pieces["Pillar_03"], slots["Pillar_03"]);
            Check(stage.text == WorkshopKnowledge.Entries[1].Title && !note.gameObject.activeSelf && progress.text.Contains("已装 4/9"), "Third pillar keeps the question");
            await Drop(pieces["Pillar_04"], slots["Pillar_04"]);
            Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[1].Explanation && note.gameObject.activeSelf && note.text == "当前进度 2/6", "Fourth pillar completes stage 2 and reveals the pillar explanation");
            Check(progress.text.Contains("已装 5/9") && note.gameObject.activeSelf, "Success card 2/6 at 5/9");

            Click(ui, "Hint");
            await Frames(1);
            Check(stage.text == WorkshopKnowledge.Entries[2].Title && task.text == WorkshopKnowledge.Entries[2].Question, "Hint during a success card jumps to the newest work order");
            Check(note.gameObject.activeSelf && note.text == "提示：" + WorkshopKnowledge.Entries[2].Hint && slots["Frame_01"].Hint.activeSelf, "Next-stage hint text and frame lights appear");

            await Drop(pieces["Frame_01"], slots["Frame_01"]);
            Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[2].Explanation && note.gameObject.activeSelf && note.text == "当前进度 3/6", "Frame completes stage 3");
            float tFrame = Time.unscaledTime;
            Check(manager.CanPlace("Bracket_01", "Bracket_01"), "Round advanced to brackets");
            await Drop(pieces["Bracket_01"], slots["Bracket_01"]);
            float tBracket = Time.unscaledTime;
            Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[3].Explanation && note.gameObject.activeSelf && note.text == "当前进度 4/6", "Bracket immediately replaces the frame card with stage 4");
            Check(progress.text.Contains("已装 7/9"), "Card 4/6 at 7/9");
            // The newer bracket card owns its own five seconds; the frame card's older expiry must not end it early.
            float oldExpiry = tFrame + 5f + 0.02f;
            if (oldExpiry < tBracket + 4.8f)
            {
                await Wait(oldExpiry - Time.unscaledTime);
                Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[3].Explanation && note.text == "当前进度 4/6", "Old timer callback cannot overwrite the newer card or move backwards");
            }
            float deadline = tBracket + 5.8f;
            while (stage.text == "营造成功！" && Time.unscaledTime < deadline) await Awaitable.NextFrameAsync();
            float shownFor = Time.unscaledTime - tBracket;
            Check(shownFor >= 4.5f && shownFor <= 5.8f, $"Bracket card stays for its own five seconds, was {shownFor:0.00}s");
            Check(stage.text == WorkshopKnowledge.Entries[4].Title && task.text == WorkshopKnowledge.Entries[4].Question && !note.gameObject.activeSelf, "After five seconds the newest card gives way to the next question");

            await Drop(pieces["Roof_01"], slots["Roof_01"]);
            Check(stage.text == "营造成功！" && task.text == WorkshopKnowledge.Entries[4].Explanation && note.text == "当前进度 5/6", "Roof completes stage 5");
            float tRoof = Time.unscaledTime;
            await Drop(pieces["Ridge_01"], slots["Ridge_01"]);
            await Frames(2);
            Check(result.gameObject.activeSelf && !order.gameObject.activeSelf, "Ridge installation opens the ordinary completion page");
            Check(T(result, "Title").text == "营造成功！" && T(result, "Observe").text == WorkshopKnowledge.Entries[5].Explanation, "Completion page carries the sixth explanation and heading");
            var summary = T(result, "Summary");
            Check(summary.text.Contains("已装 9/9") && summary.text.Contains("用时") && summary.text.Contains("当前进度 6/6"), "9/9, elapsed time and 6/6 are readable together");
            Check(T(result, "Observe").gameObject.activeSelf, "Sixth knowledge card visible on result");
            await Frames(2);
            Shot("base-04-result");
            float roofExpiry = tRoof + 5f + 0.1f;
            if (Time.unscaledTime < roofExpiry) await Wait(roofExpiry - Time.unscaledTime);
            Check(result.gameObject.activeSelf && !order.gameObject.activeSelf && T(result, "Observe").text == WorkshopKnowledge.Entries[5].Explanation, "Stale order timer cannot cover or revert the result page");

            // Reset from result then hint and reset from the order page leaves no stale hint or timer.
            Click(ui, "Replay");
            await Frames(2);
            Check(order.gameObject.activeSelf && stage.text == WorkshopKnowledge.Entries[0].Title && task.text == WorkshopKnowledge.Entries[0].Question && !note.gameObject.activeSelf, "Replay starts the next round cleanly at question 1");
            Click(ui, "Hint");
            await Frames(1);
            Check(note.gameObject.activeSelf && note.text.StartsWith("提示："), "Hint visible before reset");
            Click(ui, "Reset");
            await Frames(2);
            Check(opening.gameObject.activeSelf && !order.gameObject.activeSelf && !note.gameObject.activeSelf, "Reset from a hint clears back to opening");
            Click(ui, "Start");
            await Frames(1);
            Check(order.gameObject.activeSelf && stage.text == WorkshopKnowledge.Entries[0].Title && !note.gameObject.activeSelf, "Fresh start after reset shows the question without stale hint text");

            // ---------- second-round P1/P2 regression: active hint on loose pieces, per-instance cleanup, one reveal per completed stage ----------
            var all = pieces.Values.OrderBy(p => p.Id).ToArray();
            var renderers = all.ToDictionary(p => p.Id, p => p.GetComponentsInChildren<Renderer>(true));
            Check(renderers.Values.All(list => list.Length > 0), "Each build piece needs at least one renderer for the body-hint check");
            var pieceRenderers = new HashSet<Renderer>(renderers.Values.SelectMany(list => list).Cast<Renderer>());
            Check(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
                      .Where(r => !pieceRenderers.Contains(r)).All(r => !r.HasPropertyBlock()),
                "No exhibit, hint outline or environment renderer starts with a property block");
            var sharedRefs = renderers.ToDictionary(kv => kv.Key, kv => kv.Value.Select(r => r.sharedMaterials.ToArray()).ToArray());
            var sharedColors = sharedRefs.Values.SelectMany(rows => rows).SelectMany(mats => mats)
                .Where(m => m && m.HasProperty("_BaseColor")).Distinct().Select(m => (mat: m, color: m.GetColor("_BaseColor"))).ToArray();
            var block = new MaterialPropertyBlock();
            var hintColor = new Color(1.8f, 0.95f, 0.13f, 1f);
            bool IsHintBlock(Renderer r)
            {
                if (!r || !r.HasPropertyBlock()) return false;
                r.GetPropertyBlock(block);
                var c = block.GetColor("_BaseColor");
                return !block.isEmpty && Mathf.Abs(c.r - hintColor.r) < .001f && Mathf.Abs(c.g - hintColor.g) < .001f &&
                       Mathf.Abs(c.b - hintColor.b) < .001f && block.GetTexture("_BaseMap") == Texture2D.whiteTexture;
            }
            bool PieceLit(BuildPiece p) => p.GetComponentsInChildren<Renderer>(true).All(IsHintBlock);
            string LitSlots() => string.Join(",", slots.Values.Where(s => s.Hint.activeSelf).Select(s => s.Id).OrderBy(id => id, StringComparer.Ordinal));
            string LitPieces() => string.Join(",", all.Where(PieceLit).Select(p => p.Id));
            int LitRendererCount() => UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Count(IsHintBlock);
            int ExpectedLitRenderers(params string[] ids) => ids.Sum(id => renderers[id].Length);
            void CheckSharedUntouched()
            {
                foreach (var kv in sharedRefs)
                {
                    var now = pieces[kv.Key].GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterials).ToArray();
                    Check(now.Length == kv.Value.Length, "Renderer set changed for " + kv.Key);
                    for (int ri = 0; ri < now.Length; ri++)
                    {
                        Check(now[ri].Length == kv.Value[ri].Length, "Shared material count changed for " + kv.Key);
                        for (int mi = 0; mi < now[ri].Length; mi++)
                            Check(ReferenceEquals(now[ri][mi], kv.Value[ri][mi]), "Shared material reference changed for " + kv.Key);
                    }
                }
                foreach (var (mat, color) in sharedColors)
                    Check(mat && mat.GetColor("_BaseColor") == color, "Shared material colour changed: " + mat);
            }
            var reveals = new List<int>();
            void RecordReveal()
            {
                if (!order.gameObject.activeSelf || !note.gameObject.activeSelf || stage.text != "营造成功！") return;
                for (int n = 1; n <= 5; n++)
                    if (note.text == $"当前进度 {n}/6") reveals.Add(n);
            }

            // 1 piece: the success card speaks of the stage that just finished, expires, and is never popped again by a UI disable/enable.
            await Drop(pieces["Base_01"], slots["Base_01"]);
            RecordReveal();
            Check(stage.text == "营造成功！" && note.gameObject.activeSelf && note.text == "当前进度 1/6", "Base card reveals once");
            Check(progress.text.Contains("已完成 1/6 步") && progress.text.Contains("已装 1/9") && !progress.text.Contains("本步") && !progress.text.Contains("第 2/6 步"),
                "Base success card shows only the completed stage and piece count, got: " + progress.text);
            float baseExpiry = Time.unscaledTime + 5.9f;
            while (stage.text == "营造成功！" && Time.unscaledTime < baseExpiry) await Awaitable.NextFrameAsync();
            Check(stage.text == WorkshopKnowledge.Entries[1].Title && task.text == WorkshopKnowledge.Entries[1].Question && !note.gameObject.activeSelf,
                "Base card expires into the pillar work order");
            Check(progress.text.Contains("第 2/6 步") && progress.text.Contains("本步 0/4") && progress.text.Contains("已装 1/9") && !progress.text.Contains("已完成"),
                "Live pillar work order shows its own untouched subtotal");
            ui.enabled = false;
            await Frames(2);
            ui.enabled = true;
            await Frames(2);
            Check(order.gameObject.activeSelf && stage.text == WorkshopKnowledge.Entries[1].Title && task.text == WorkshopKnowledge.Entries[1].Question && !note.gameObject.activeSelf,
                "Re-enabling UI restores the current work order; the dismissed base card does not pop again");
            Check(progress.text.Contains("第 2/6 步") && progress.text.Contains("本步 0/4") && progress.text.Contains("已装 1/9") && !progress.text.Contains("已完成"),
                "Restored pillar work order is not mistaken for a fresh reveal");
            RecordReveal();

            // Pillar 04 in slot 01: only loose pillars 01-03 and empty slots 02-04 light.
            await Drop(pieces["Pillar_04"], slots["Pillar_01"]);
            Check(stage.text == WorkshopKnowledge.Entries[1].Title && !note.gameObject.activeSelf && progress.text.Contains("本步 1/4") && progress.text.Contains("已装 2/9"),
                "Pillar 04 in slot 01 advances only the subtotal");
            Check(LitSlots() == "" && LitPieces() == "" && LitRendererCount() == 0, "No hint is lit before the player asks");
            Click(ui, "Hint");
            await Frames(1);
            Check(note.gameObject.activeSelf && note.text == "提示：" + WorkshopKnowledge.Entries[1].Hint, "Pillar hint text is shown");
            Check(LitSlots() == "Pillar_02,Pillar_03,Pillar_04", "Hint lights only the legal empty sockets, got: " + LitSlots());
            Check(LitPieces() == "Pillar_01,Pillar_02,Pillar_03", "Hint lights only the loose grabbable pieces of this stage, got: " + LitPieces());
            Check(LitRendererCount() == ExpectedLitRenderers("Pillar_01", "Pillar_02", "Pillar_03"), "Only those three loose pieces carry the hint block");
            CheckSharedUntouched();

            // A moving or recalled loose piece keeps its own renderer block and therefore keeps its highlight.
            // Hold the test piece kinematic (no gravity, contact response or interpolation) so its displacement is exact,
            // then step real physics frames; the highlight must stay on the same renderers wherever they travel.
            var moving = pieces["Pillar_02"];
            var body = moving.GetComponent<Rigidbody>();
            var movingRenderer = renderers["Pillar_02"][0];
            bool wasKinematic = body.isKinematic;
            var interpolation = body.interpolation;
            Vector3 startPos = moving.transform.position;
            Vector3 startCenter = movingRenderer.bounds.center;
            Vector3 offset = new Vector3(.05f, .03f, -.02f);
            Vector3 expected = startPos + offset;
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            body.position = expected;
            moving.transform.position = expected;
            Physics.SyncTransforms();
            await Awaitable.FixedUpdateAsync();
            await Awaitable.FixedUpdateAsync();
            await Awaitable.NextFrameAsync();
            Vector3 movedBy = moving.transform.position - startPos;
            Vector3 boundsMovedBy = movingRenderer.bounds.center - startCenter;
            Check(Vector3.Distance(moving.transform.position, expected) < .005f && Vector3.Distance(movedBy, offset) < .005f,
                $"Kinematic test pillar 02 stayed at the requested pose, moved {movedBy} expected {offset}");
            Check(Vector3.Distance(boundsMovedBy, offset) < .01f, $"Moved renderer bounds followed the piece, moved {boundsMovedBy} expected {offset}");
            Check(PieceLit(moving) && LitPieces() == "Pillar_01,Pillar_02,Pillar_03" && LitSlots() == "Pillar_02,Pillar_03,Pillar_04",
                "Highlight stays on the moving renderers and the other pieces and slots stay unchanged");
            Click(ui, "Recall");
            await Awaitable.FixedUpdateAsync();
            await Awaitable.NextFrameAsync();
            Vector3 homeGap = moving.transform.position - moving.Home.position;
            Check(homeGap.magnitude < .005f, $"Recall returned loose pillar 02 exactly home, gap {homeGap}");
            Check(PieceLit(moving) && LitPieces() == "Pillar_01,Pillar_02,Pillar_03" && LitSlots() == "Pillar_02,Pillar_03,Pillar_04",
                "Highlight follows a recalled piece back to its tray spot");
            CheckSharedUntouched();
            body.isKinematic = wasKinematic;
            body.interpolation = interpolation;
            if (!wasKinematic) body.WakeUp();

            // Disabling the UI withdraws the active hint everywhere; re-enabling restores the order page without resurrecting it.
            ui.enabled = false;
            await Frames(2);
            Check(LitSlots() == "" && LitPieces() == "" && LitRendererCount() == 0, "Disabling WorkshopUI withdraws both socket and loose-piece hints");
            ui.enabled = true;
            await Frames(2);
            Check(LitSlots() == "" && LitPieces() == "" && LitRendererCount() == 0, "Re-enabled UI does not resurrect old hints");
            Check(order.gameObject.activeSelf && stage.text == WorkshopKnowledge.Entries[1].Title && !note.gameObject.activeSelf && !progress.text.Contains("已完成") &&
                  progress.text.Contains("本步 1/4") && progress.text.Contains("已装 2/9"),
                "Re-enable mid-pillar restores partial progress without a card or stale hint");
            RecordReveal();

            // Each placed pillar clears only its own piece and the occupied socket; the last pillar also changes stage and clears everything.
            Click(ui, "Hint");
            await Frames(1);
            Check(LitPieces() == "Pillar_01,Pillar_02,Pillar_03" && LitSlots() == "Pillar_02,Pillar_03,Pillar_04", "Hint can be requested again after re-enable");
            await Drop(pieces["Pillar_01"], slots["Pillar_02"]);
            Check(LitPieces() == "Pillar_02,Pillar_03", "Placing pillar 01 darkens only that piece, got: " + LitPieces());
            Check(LitSlots() == "Pillar_03,Pillar_04", "Placing in socket 02 darkens only that socket, got: " + LitSlots());
            Check(LitRendererCount() == ExpectedLitRenderers("Pillar_02", "Pillar_03"), "Only the two remaining loose pillars carry the hint block");
            await Drop(pieces["Pillar_02"], slots["Pillar_03"]);
            Check(LitPieces() == "Pillar_03" && LitSlots() == "Pillar_04", "Placing pillar 02 leaves only pillar 03 and socket 04 lit");
            await Drop(pieces["Pillar_03"], slots["Pillar_04"]);
            Check(LitPieces() == "" && LitSlots() == "" && LitRendererCount() == 0, "Completing the pillar stage clears every piece and socket hint");
            RecordReveal();
            Check(stage.text == "营造成功！" && note.gameObject.activeSelf && note.text == "当前进度 2/6" && task.text == WorkshopKnowledge.Entries[1].Explanation,
                "Fourth pillar reveals stage 2 explanation once");
            Check(progress.text.Contains("已完成 2/6 步") && progress.text.Contains("已装 5/9") && !progress.text.Contains("本步") && !progress.text.Contains("第 3/6 步"),
                "Pillar success card shows completed stage 2 and 5/9 only, got: " + progress.text);

            // Asking for the next hint during the card moves to the new stage; the new stage lights only its own piece and socket.
            Click(ui, "Hint");
            await Frames(1);
            Check(stage.text == WorkshopKnowledge.Entries[2].Title && task.text == WorkshopKnowledge.Entries[2].Question && note.text == "提示：" + WorkshopKnowledge.Entries[2].Hint,
                "Hint during the pillar card opens the frame work order");
            Check(LitPieces() == "Frame_01" && LitSlots() == "Frame_01" && LitRendererCount() == ExpectedLitRenderers("Frame_01"),
                "Frame stage lights only its loose piece and legal empty socket");
            await Drop(pieces["Frame_01"], slots["Frame_01"]);
            RecordReveal();
            Check(LitPieces() == "" && LitSlots() == "" && LitRendererCount() == 0, "Placing frame clears the hint at the stage change");
            Check(stage.text == "营造成功！" && note.text == "当前进度 3/6" && progress.text.Contains("已完成 3/6 步") && progress.text.Contains("已装 6/9") && !progress.text.Contains("本步"),
                "6 pieces reveal stage 3 once with the completed-stage wording");

            await Drop(pieces["Bracket_01"], slots["Bracket_01"]);
            RecordReveal();
            Check(stage.text == "营造成功！" && note.text == "当前进度 4/6" && progress.text.Contains("已完成 4/6 步") && progress.text.Contains("已装 7/9") && !progress.text.Contains("本步"),
                "7 pieces reveal stage 4 once with the completed-stage wording");
            await Drop(pieces["Roof_01"], slots["Roof_01"]);
            RecordReveal();
            Check(stage.text == "营造成功！" && note.text == "当前进度 5/6" && progress.text.Contains("已完成 5/6 步") && progress.text.Contains("已装 8/9") && !progress.text.Contains("本步"),
                "8 pieces reveal stage 5 once with the completed-stage wording");
            await Drop(pieces["Ridge_01"], slots["Ridge_01"]);
            await Frames(2);
            RecordReveal();
            Check(result.gameObject.activeSelf && !order.gameObject.activeSelf && T(result, "Observe").text == WorkshopKnowledge.Entries[5].Explanation &&
                  summary.text.Contains("已装 9/9") && summary.text.Contains("当前进度 6/6"), "9 pieces show the sixth explanation and final result");
            Check(LitPieces() == "" && LitSlots() == "" && LitRendererCount() == 0, "Finished round leaves no hint blocks or socket hints");
            Check(reveals.SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "Stages at 1, 5, 6, 7 and 8 pieces each reveal exactly once, got: " + string.Join(",", reveals));
            CheckSharedUntouched();

            // Reset while a hint is active also clears both kinds of feedback.
            Click(ui, "Replay");
            await Frames(2);
            Check(order.gameObject.activeSelf && stage.text == WorkshopKnowledge.Entries[0].Title && !note.gameObject.activeSelf, "Replay from the result starts the next round at stage 1");
            Click(ui, "Hint");
            await Frames(1);
            Check(LitPieces() == "Base_01" && LitSlots() == "Base_01" && LitRendererCount() == ExpectedLitRenderers("Base_01"), "Fresh round hint lights the loose base piece and its socket");
            Click(ui, "Reset");
            await Frames(2);
            Check(opening.gameObject.activeSelf && !order.gameObject.activeSelf && LitPieces() == "" && LitSlots() == "" && LitRendererCount() == 0,
                "Reset clears active piece and socket hints");
            CheckSharedUntouched();
            Debug.Log($"[R2] BASE_UI_PASS checks={checks} six stages, success cards 1..5 once each, hints on loose pieces, shared materials intact, reset cleanup");
        }

        static void Shot(string name)
        {
            const int w = 1200, h = 900;
            var camera = new GameObject("Base UI capture camera").AddComponent<Camera>();
            camera.enabled = false;
            var canvasRoot = uiRef.transform;
            camera.transform.SetPositionAndRotation(canvasRoot.position - canvasRoot.forward * 1.32f, canvasRoot.rotation);
            camera.cullingMask = 1 << uiRef.gameObject.layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.10f, 0.12f, 1f);
            camera.nearClipPlane = 0.025f;
            camera.farClipPlane = 20f;
            camera.fieldOfView = 36.6f;
            camera.aspect = (float)w / h;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            bool async = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Canvas.ForceUpdateCanvases();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(camera.gameObject);
            }
        }

        static Text T(Transform page, string child)
        {
            var t = page.Find(child);
            Check(t != null, "Missing " + page.name + "/" + child);
            return t.GetComponent<Text>();
        }

        static void Click(WorkshopUI ui, string name)
        {
            var b = ui.GetComponentsInChildren<Button>(true).Single(x => x.name == name);
            Check(b.gameObject.activeInHierarchy && b.interactable, "Button unavailable " + name);
            b.onClick.Invoke();
        }

        static async Task Drop(BuildPiece piece, BuildSocket slot)
        {
            Check(piece && slot, "Missing piece/socket");
            var body = piece.GetComponent<Rigidbody>();
            var target = slot.Socket.attachTransform;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = target.position + Vector3.up * 0.012f;
            body.rotation = target.rotation;
            Physics.SyncTransforms();
            float deadline = Time.time + 1.5f;
            do { await Awaitable.NextFrameAsync(); } while (Time.time < deadline && !slot.Socket.IsSelecting(piece.Grab));
            Check(slot.Socket.IsSelecting(piece.Grab), "Socket did not select " + piece.Id);
            await Frames(1);
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await Awaitable.NextFrameAsync();
        }

        static async Task Wait(float seconds)
        {
            float end = Time.unscaledTime + Mathf.Max(0f, seconds);
            do { await Awaitable.NextFrameAsync(); } while (Time.unscaledTime < end);
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[R2BaseUiCheck] " + message);
            checks++;
        }
    }
}
