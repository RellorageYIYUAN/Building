using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    public static class R2Batch
    {
        const string Key = "Workshop.Round2.Check";

        [MenuItem("Workshop/Round 2/Generate R2WorldTest")]
        public static void GenerateTest()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode first.");
            Require(Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo(),
                "Generation cancelled.");
            var scene = EditorSceneManager.OpenScene(WorkshopGenerator.Path);
            var assembly = WorkshopGenerator.ValidateScene(scene);
            var reference = assembly.GetComponentsInChildren<Transform>(true).Single(t => t.name == "AssemblyRoot");
            var camera = WorkshopGenerator.Root(scene, "WorkshopPlayer").GetComponentInChildren<Camera>();
            R2WorldBuilder.Rebind(assembly, reference, camera, true);
            Require(EditorSceneManager.SaveScene(scene, R2WorldBuilder.TestPath, true), "Cannot save R2WorldTest.");
            var test = EditorSceneManager.OpenScene(R2WorldBuilder.TestPath);
            WorkshopGenerator.ValidateScene(test);
            R2WorldBuilder.Validate(test, true);
            Debug.Log("[R2] SANDBOX_PASS generated and reopened R2WorldTest.");
        }

        public static void CheckTest()
        {
            Require(Application.isBatchMode, "Batch only.");
            GenerateTest();
            SessionState.SetBool(Key, true);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        public static void CheckWorkshop()
        {
            Require(Application.isBatchMode, "Batch only.");
            WorkshopBatch.Generate();
            CheckSavedWorkshop();
        }

        // Verify the exact scene on disk without regenerating assets during handoff.
        public static void CheckSavedWorkshop()
        {
            Require(Application.isBatchMode, "Batch only.");
            var scene = EditorSceneManager.OpenScene(WorkshopGenerator.Path, OpenSceneMode.Single);
            WorkshopGenerator.ValidateScene(scene);
            R2WorldBuilder.Validate(scene, false);
            Debug.Log("[R2] SAVED_SCENE_PASS opened and validated Workshop from disk.");
            SessionState.SetBool(Key, true);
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
            if (!Application.isBatchMode || state != PlayModeStateChange.EnteredPlayMode ||
                !SessionState.GetBool(Key, false)) return;
            SessionState.EraseBool(Key);
            try
            {
                var scene = SceneManager.GetActiveScene();
                await WorkshopInputCheck.Run(WorkshopGenerator.Root(scene, "WorkshopPlayer"), async () =>
                {
                    await R2RayControlsCheck.Run();
                    if (scene.path == WorkshopGenerator.Path) await WorkshopPlayCheck.Run();
                    await R2WorldCheck.Run();
                });
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
