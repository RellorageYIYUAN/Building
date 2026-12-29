using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Workshop.Round2.Testing;

namespace Workshop.Round2.Editor
{
    // Batch-only visual evidence for C's R2Panel using the offline sandbox. Images go straight to the report folder.
    public static class R2PanelCapture
    {
        static R2Flow flow;
        static R2MockWorld mock;
        static Transform root;
        static string folder;
        static int shots;

        public static async Task Run()
        {
            await Frames(6);
            flow = UnityEngine.Object.FindAnyObjectByType<R2Flow>();
            mock = UnityEngine.Object.FindAnyObjectByType<R2MockWorld>();
            if (!flow || !mock) throw new InvalidOperationException("Capture requires R2RulesTest in Play Mode.");
            root = flow.transform;
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Deliverables", "Report", "Round2", "Evidence"));
            Directory.CreateDirectory(folder);

            Shot("01-opening");
            Click("OpeningStudy");
            StudySlider().value = 0.85f;
            mock.RaiseSelected(R2Station.Study, "Frame_01");
            await Frames(2);
            Shot("02-study-feedback");
            mock.RaiseSelected(R2Station.Study, "Bracket_01");
            await Frames(2);
            Shot("03-study-solved");
            Click("StudyExit");

            await CompleteOrdinary();
            Shot("04-result-actions");
            Click("ResultMore");
            await Frames(2);
            Shot("05-more-menu");
            Click("MoreCodex");
            await Frames(2);
            Shot("06-codex-list");
            Click("CodexCell_Bracket");
            await Frames(2);
            Shot("07-codex-detail");
            Click("CodexDetailBack");
            await Frames(1);
            Click("CodexBack");
            await Frames(1);

            Click("ResultMore");
            Click("MoreCompare");
            await Frames(2);
            Shot("08-compare-start");
            mock.RaiseSelected(R2Station.Difference, "Pillar_01");
            await Frames(2);
            Shot("09-compare-wrong");
            mock.RaiseSelected(R2Station.Difference, "Base_01");
            mock.RaiseSelected(R2Station.Difference, "Pillar_02");
            await Frames(2);
            Shot("10-compare-two-of-three");
            mock.RaiseSelected(R2Station.Difference, "Ridge_01");
            Click("CompareReveal");
            await Frames(2);
            Shot("11-compare-full");
            Click("CompareAgain");
            await Frames(1);
            Click("CompareExit");
            await Frames(2);

            TimeSlider().value = 0.95f;
            await Frames(2);
            Shot("12-result-night");
            Click("ResultEnterHall");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f);
            await Frames(3);
            Shot("13-gate-closed");
            mock.FailNextTravel = true;
            Click("GateReturn");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f);
            await Frames(3);
            Shot("14-gate-return-failed");
            Click("GateReturn");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Court, 2f);
            await Frames(2);
            Click("ResultEnterHall");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Gate, 2f);
            await Frames(3);
            mock.RaiseGate(true);
            await Frames(2);
            Shot("15-gate-open");
            mock.StepOnHallLanding();
            await Frames(3);
            Shot("16-hall-overview");
            Click("HallClaim");
            mock.RaiseSelected(R2Station.Inspection, "Pillar_01");
            await Frames(2);
            Shot("17-inspection-locate");
            mock.RaiseSelected(R2Station.Inspection, "Bracket_01");
            await Frames(1);
            Click("RepairFrame");
            await Frames(2);
            Shot("18-inspection-method");
            Click("RepairBracket");
            await Frames(2);
            Shot("19-inspection-passed");
            Click("HallReturn");
            await WaitFor(() => !mock.Busy && mock.Area == R2Area.Court, 2f);
            await Frames(2);

            Click("ResultMore");
            Click("MoreRace");
            await Frames(2);
            Shot("20-race-confirm");
            Click("RaceConfirmStart");
            await Frames(3);
            Shot("21-race-preview");
            await WaitFor(() => flow.IsRaceTiming, 13f);
            await Frames(2);
            flow.NotifyHintPressed();
            mock.NextFinishElapsed = 65.2f;
            while (mock.IsBuilding) mock.PlaceNext();
            await Frames(3);
            Shot("22-race-result");
            Debug.Log($"[R2] CAPTURE_PASS shots={shots} dir={folder}");
        }

        static async Task CompleteOrdinary()
        {
            if (!mock.StartOrdinary()) throw new InvalidOperationException("Cannot start ordinary build for capture.");
            int guard = 0;
            while (mock.IsBuilding && guard++ < 12) mock.PlaceNext();
            await Frames(3);
        }

        static async Task WaitFor(Func<bool> condition, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Capture wait timed out.");
                await Awaitable.NextFrameAsync();
            }
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await Awaitable.NextFrameAsync();
        }

        static Transform Node(string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (!t) throw new InvalidOperationException("Missing node " + name);
            return t;
        }

        static Button Btn(string name) => Node(name).GetComponent<Button>();
        static Slider StudySlider() => Node("StudySlider").GetComponent<Slider>();
        static Slider TimeSlider() => Node("TimeSlider").GetComponent<Slider>();

        static void Click(string name)
        {
            var b = Btn(name);
            if (!b.gameObject.activeInHierarchy || !b.interactable) throw new InvalidOperationException("Button unavailable for capture: " + name);
            b.onClick.Invoke();
        }

        static void Shot(string name)
        {
            const int w = 1200, h = 900;
            var camera = new GameObject("R2 panel capture camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetPositionAndRotation(new Vector3(0, 1.5f, -0.15f), Quaternion.identity);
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
                shots++;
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
    }
}
