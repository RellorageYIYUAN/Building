using System;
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
            Debug.Log($"[R2] BASE_UI_PASS checks={checks} six stages, success cards 1..6, no stale timers, reset cleanup");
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
