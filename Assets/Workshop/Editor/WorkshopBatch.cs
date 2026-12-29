using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Workshop.Validation;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Explicit -executeMethod entries only. Leave off -quit so Play Mode can finish.
    public static class WorkshopBatch
    {
        const string Pending = "Workshop.Integration.Pending";

        public static void Probe()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only.");
            EditorSceneManager.OpenScene(PlacementProbe.Path);
            PlacementProbe.VerifyActive();
            StartTest("probe");
        }

        public static void Generate()
        {
            Require(Application.isBatchMode, "Batch only.");
            CheckBadInputs();
            WorkshopGenerator.Generate();
            var scene = SceneManager.GetActiveScene();
            var keep = WorkshopGenerator.Root(scene, "ManualDecor");
            var player = WorkshopGenerator.Root(scene, "WorkshopPlayer");
            var ui = WorkshopGenerator.Root(scene, "WorkshopUI");
            var before = keep.localToWorldMatrix;
            WorkshopGenerator.Generate();
            Require(keep && player && ui && keep.localToWorldMatrix == before, "Manual roots were replaced.");
            Reload();
        }

        static void CheckBadInputs()
        {
            var tray = Node(null, "TestTray");
            try
            {
                foreach (var part in Parts) Node(tray, part.Id);
                ValidatePoints(tray, true);
                var ridge = tray.Find("Ridge_01");
                ridge.name = "Base_01";
                ExpectRejection("duplicate ID");
                ridge.name = "Ridge_01";
                ridge.localScale *= 2;
                ExpectRejection("non-unit scale");
                UnityEngine.Object.DestroyImmediate(ridge.gameObject);
                ExpectRejection("missing part");
                Debug.Log("[Workshop] PREFLIGHT_PASS duplicate, scale, missing ID rejected.");
            }
            finally { UnityEngine.Object.DestroyImmediate(tray.gameObject); }

            void ExpectRejection(string problem)
            {
                try { ValidatePoints(tray, true); }
                catch (InvalidOperationException) { return; }
                throw new InvalidOperationException("Unexpectedly accepted " + problem);
            }
        }

        static void Reload()
        {
            var scene = EditorSceneManager.OpenScene(WorkshopGenerator.Path);
            WorkshopGenerator.ValidateScene(scene);
            Debug.Log("[Workshop] RELOAD_PASS 9 pieces, 9 slots, persistent UI and player.");
        }

        public static void Check()
        {
            Require(Application.isBatchMode, "Batch only.");
            Reload();
            StartTest("workshop");
        }

        public static void GenerateAndCheck()
        {
            Generate();
            StartTest("workshop");
        }

        static void StartTest(string test)
        {
            SessionState.SetString(Pending, test);
            // Let the editor finish its startup callbacks (including Search indexing) before Play.
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.playModeStateChanged += OnPlay;
        }

        static async void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !Application.isBatchMode) return;
            string test = SessionState.GetString(Pending, "");
            if (test == "") return;
            SessionState.EraseString(Pending);
            try
            {
                if (test == "probe")
                    Debug.Log("[Workshop] " + await ProbePlayCheck.Run());
                else
                    await WorkshopInputCheck.Run(WorkshopGenerator.Root(SceneManager.GetActiveScene(), "WorkshopPlayer"),
                        WorkshopPlayCheck.Run);
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
