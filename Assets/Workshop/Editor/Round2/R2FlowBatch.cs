using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Workshop.Assembly.Editor;

namespace Workshop.Round2.Editor
{
    // Explicit batch entries for C's Round 2 checks. Never leave off -quit when a Play Mode run is requested.
    public static class R2FlowBatch
    {
        const string Key = "Workshop.Round2.FlowCheck";
        const string KeyBase = "Workshop.Round2.BaseCheck";
        const string KeyBaseUi = "Workshop.Round2.BaseUiCheck";
        const string KeyCapture = "Workshop.Round2.PanelCapture";

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        [MenuItem("Workshop/Round 2/Build R2Panel")]
        public static void BuildPanel()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode first.");
            R2PanelBuilder.Build();
        }

        public static void GenerateSandbox()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode first.");
            R2RulesTestScene.Generate();
        }

        public static void CheckSandbox()
        {
            Require(Application.isBatchMode, "Batch only.");
            R2PanelBuilder.Build();
            R2RulesTestScene.Generate();
            SessionState.SetBool(Key, true);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        // Regression of the untouched first-round RulesTest: no R2Flow anywhere, original five buttons and three rounds.
        public static void CheckLegacyRules()
        {
            Require(Application.isBatchMode, "Batch only.");
            var scene = EditorSceneManager.OpenScene(RulesTestCheck.Path, OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded, "Cannot open RulesTest.");
            SessionState.SetBool(KeyBase, true);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        // New six-step work-order behaviour inside the real first-round RulesTest scene, still without R2Flow.
        public static void CheckBaseKnowledge()
        {
            Require(Application.isBatchMode, "Batch only.");
            var scene = EditorSceneManager.OpenScene(RulesTestCheck.Path, OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded, "Cannot open RulesTest.");
            SessionState.SetBool(KeyBaseUi, true);
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }

        // Visual evidence for the panel pages. Opens the existing sandbox only; rebuilds nothing in the main scene.
        public static void CaptureSandbox()
        {
            Require(Application.isBatchMode, "Batch only.");
            var scene = EditorSceneManager.OpenScene(R2RulesTestScene.ScenePath, OpenSceneMode.Single);
            Require(scene.IsValid() && scene.isLoaded, "R2RulesTest.unity is missing. Generate it first.");
            SessionState.SetBool(KeyCapture, true);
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
            if (!Application.isBatchMode || state != PlayModeStateChange.EnteredPlayMode) return;
            try
            {
                if (SessionState.GetBool(Key, false))
                {
                    SessionState.EraseBool(Key);
                    await R2RulesCheck.Run();
                    EditorApplication.Exit(0);
                }
                else if (SessionState.GetBool(KeyBase, false))
                {
                    SessionState.EraseBool(KeyBase);
                    await RulesTestCheck.Run();
                    Debug.Log("[R2] BASE_RULES_REGRESSION_PASS original C_RULES_PASS path with extension absent");
                    EditorApplication.Exit(0);
                }
                else if (SessionState.GetBool(KeyBaseUi, false))
                {
                    SessionState.EraseBool(KeyBaseUi);
                    await R2BaseUiCheck.Run();
                    EditorApplication.Exit(0);
                }
                else if (SessionState.GetBool(KeyCapture, false))
                {
                    SessionState.EraseBool(KeyCapture);
                    await R2PanelCapture.Run();
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
