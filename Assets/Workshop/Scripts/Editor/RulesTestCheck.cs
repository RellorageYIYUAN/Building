using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Workshop.Assembly.Editor
{
    // Only drive the dedicated sandbox. Leave the production scene and the player's inputs alone.
    public static class RulesTestCheck
    {
        const string Menu = "Workshop/Rules/Check RulesTest";
        public const string Path = "Assets/Workshop/Scenes/RulesTest.unity";

        [MenuItem(Menu, true)]
        static bool Available() => Application.isPlaying && SceneManager.sceneCount == 1 &&
            SceneManager.GetActiveScene().path == Path;

        [MenuItem(Menu)]
        static async void RunMenu()
        {
            try { await Run(); }
            catch (Exception error) { Debug.LogException(error); }
        }

        public static async Task Run()
        {
            Check(Available(), "Open RulesTest alone and enter Play.");
            await Wait();
            var manager = Object.FindAnyObjectByType<BuildManager>();
            var ui = Object.FindAnyObjectByType<WorkshopUI>();
            var lamp = (Light)new SerializedObject(manager).FindProperty("testLight").objectReferenceValue;
            var pieces = Object.FindObjectsByType<BuildPiece>().ToDictionary(p => p.Id);
            var slots = Object.FindObjectsByType<BuildSocket>().ToDictionary(s => s.Id);
            var canvas = ui.GetComponent<Canvas>();
            Check(pieces.Count == 9 && slots.Count == 9 && lamp && !lamp.enabled, "Expected a fresh nine-piece workshop.");
            Check(canvas.worldCamera == Camera.main && canvas.renderMode == RenderMode.WorldSpace &&
                  ui.GetComponent<TrackedDeviceGraphicRaycaster>() &&
                  Object.FindObjectsByType<EventSystem>().Length == 1, "XR UI wiring");
            var glyphs = "斗栱额枋正脊正吻";
            foreach (var font in ui.GetComponentsInChildren<Text>(true).Select(t => t.font).Distinct())
            {
                font.RequestCharactersInTexture(glyphs, 48);
                Check(glyphs.All(c => font.HasCharacter(c)), "Missing Chinese glyph in " + font.name);
                Debug.Log("C_GLYPH_PASS " + font.name + " " + glyphs);
            }
            var ids = new[] { "Base_01", "Pillar_01", "Pillar_02", "Pillar_03", "Pillar_04",
                              "Frame_01", "Bracket_01", "Roof_01", "Ridge_01" };
            int completions = 0, resets = 0, events = 0, total = 0;
            void Progress(int step, int count, int required, int placed) { events++; total = placed; }
            void Done(float duration) { Check(total == 9 && duration > 0, "Completion order/timer"); completions++; }
            void Reset() { resets++; manager.StartBuild(); } // Must be ignored until reset returns.
            manager.ProgressChanged += Progress;
            manager.Completed += Done;
            manager.ResetPerformed += Reset;
            try
            {
                Check(!manager.CanPlace(null, ids[0]) && !manager.CanPlace(ids[0], ids[0]), "Before start");
                for (int round = 0; round < 3; round++)
                {
                    events = 0;
                    Click(round == 0 ? "Start" : "Replay");
                    await Wait();
                    Check(resets == round && events == 1 && total == 0 && !lamp.enabled, "Replay");
                    Check(!manager.CanPlace("base_01", ids[0]) && !manager.CanPlace(ids[0], "bad") &&
                          !manager.OnPlaced(ids[0], ids[0]), "Unknown ID or fabricated event");
                    Check(!manager.CanPlace(ids[0], ids[7]), "Roof in base socket");
                    ui.enabled = false;
                    ui.enabled = true;
                    for (int i = 0; i < 9; i++)
                    {
                        if (i == 1) { Click("Hint"); Click("Hint"); }
                        if (i is >= 1 and <= 4)
                        {
                            Check(slots.Values.Count(s => s.Hint.activeSelf) == 5 - i, "Pillar highlights");
                            Check(!manager.CanPlace(ids[5], ids[5]), "Frame too early");
                        }
                        string id = i is >= 1 and <= 4 ? ids[1 + (i + 2 + round) % 4] : ids[i];
                        var piece = pieces[id];
                        var socket = slots[ids[i]].Socket;
                        Check(manager.CanPlace(ids[i], id), "Wrong stage " + id);
                        var body = piece.GetComponent<Rigidbody>();
                        body.linearVelocity = body.angularVelocity = Vector3.zero;
                        body.position = socket.attachTransform.position + Vector3.up * .012f;
                        body.rotation = socket.attachTransform.rotation;
                        Physics.SyncTransforms();
                        await Wait();
                        Check(socket.IsSelecting(piece.Grab) && !manager.OnPlaced(ids[i], id) &&
                              events == i + 2 && total == i + 1, "Selection or event count " + id);
                        Check(lamp.enabled == (i == 8) && completions == round + (i == 8 ? 1 : 0), "Light or completion");
                        if (i == 1)
                        {
                            var rival = pieces[ids[1 + (i + 3 + round) % 4]];
                            Check(!manager.CanPlace(ids[i], rival.Id) && !manager.CanPlace(ids[i + 1], id) &&
                                  !socket.interactionManager.IsSelectPossible(socket, rival.Grab), "Double occupancy");
                            var loose = pieces["Roof_01"];
                            loose.GetComponent<Rigidbody>().position = new Vector3(0, .1f, -2);
                            Click("Recall");
                            await Wait();
                            Check(Vector3.Distance(loose.transform.position, loose.Home.position) < .004f &&
                                  socket.IsSelecting(piece.Grab) && total == 2, "Recall moved a seated piece or missed roof");
                        }
                    }
                    Check(ui.GetComponentsInChildren<Text>().Any(t => t.text.Contains("9/9") && t.text.Contains("用时")), "Result");
                }
                manager.ResetBuild();
                await Wait();
                Check(resets == 3 && !lamp.enabled && !manager.CanPlace(ids[0], ids[0]) &&
                      pieces.Values.All(p => !p.Grab.isSelected && Vector3.Distance(p.transform.position, p.Home.position) < .004f)
                      && slots.Values.All(s => !s.Hint.activeSelf && !s.Socket.hasSelection), "Reset cleanup");
                Debug.Log("C_RULES_PASS rounds=3 placements=27 completed=3 replay=2 reset=3 UI=5 buttons");
            }
            finally
            {
                manager.ProgressChanged -= Progress;
                manager.Completed -= Done;
                manager.ResetPerformed -= Reset;
            }

            void Click(string key) => ui.GetComponentsInChildren<Button>().Single(b => b.name == key).onClick.Invoke();
        }

        static async Task Wait()
        {
            float end = Time.time + .35f;
            do { await Awaitable.NextFrameAsync(); Check(Available(), "Test scene closed"); } while (Time.time < end);
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("[RulesTest] " + message);
        }
    }
}
