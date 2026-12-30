using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using static Workshop.Integration.Editor.WorkshopLayout;
#if WORKSHOP_USE_C
using Workshop.Assembly;
#else
using Workshop.Integration.Preview;
#endif

namespace Workshop.Integration.Editor
{
    public static class WorkshopPlayCheck
    {
        const string Menu = "Workshop/Integration/Run Three Rounds";

        [MenuItem(Menu, true)]
        static bool Available() => Application.isPlaying && !EditorApplication.isCompiling && SceneManager.sceneCount == 1 &&
                                    SceneManager.GetActiveScene().path == WorkshopGenerator.Path;

        [MenuItem(Menu)]
        static async void FromMenu()
        {
            try { await Run(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        // Only move a loose rigidbody. Selection, locking, callbacks and the final light must all be real.
        public static async Task Run()
        {
            Require(Available(), "Play Workshop alone.");
            await Settle();
            var marker = GameObject.Find("GeneratedWorkshop").GetComponent<WorkshopAssembly>();
            var manager = marker.Manager;
#if WORKSHOP_USE_C
            var ui = UnityEngine.Object.FindObjectsByType<WorkshopUI>().Single();
            var canvas = ui.GetComponent<Canvas>();
            Require(!UnityEngine.Object.FindAnyObjectByType<Preview.WorkshopUI>() &&
                    !UnityEngine.Object.FindAnyObjectByType<Preview.BuildManager>() &&
                    canvas && canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == Camera.main &&
                    UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1,
                "Check for active Preview objects, duplicate event systems or an unbound world-space UI.");
#endif
            var pieces = marker.GetComponentsInChildren<XRGrabInteractable>().ToDictionary(g => g.name);
            var slots = marker.GetComponentsInChildren<XRSocketInteractor>().ToDictionary(s => s.name);
            var tray = marker.transform.Find("TrayRoot");
            var ids = Parts.Select(p => p.Id).ToArray();
            var order = new[] { "Base_01", "Pillar_04", "Pillar_01", "Pillar_02", "Pillar_03",
                "Frame_01", "Bracket_01", "Roof_01", "Ridge_01" };
            Require(pieces.Count == 9 && slots.Count == 9 && pieces.Values.All(g => !g.isSelected) &&
                    !manager.CanPlace("Base_01", "Base_01"), "Start from a fresh opening screen.");
            var hands = GameObject.Find("WorkshopPlayer").GetComponentsInChildren<NearFarInteractor>(true);
            int progress = 0, completions = 0, resets = 0;
            (int, int, int, int) last = default;
            void Progress(int step, int placed, int required, int total)
            {
                last = (step, placed, required, total);
                progress++;
            }
            void Completed(float seconds)
            {
                Require(seconds >= 0 && last == (6,1,1,9), "Completion order or time.");
                completions++;
            }
            void Reset() => resets++;
            manager.ProgressChanged += Progress;
            manager.Completed += Completed;
            manager.ResetPerformed += Reset;
            try
            {
#if WORKSHOP_USE_C
                var credits = GameObject.Find("WorkshopUI/OpeningCredits");
                Require(credits && credits.transform.childCount == 2 &&
                    !credits.GetComponentInChildren<Collider>() &&
                    !credits.GetComponentInChildren<UnityEngine.EventSystems.BaseRaycaster>() &&
                    credits.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget),
                    "Missing opening credits or an input-blocking board.");
                var roster = new[] { "姚远", "何承烨", "王重惟", "朱文博", "李智仁" };
                Require(ui.transform.Find("PanelOpening/Title").GetComponent<Text>().text == "紫禁营造师" &&
                    ui.transform.Find("PanelOpening/Team").GetComponent<Text>().text == string.Join("　", roster),
                    "The start sign must credit all five members.");
                var rows = credits.GetComponentsInChildren<Text>().Where(t => t.name == "Members").ToArray();
                Require(rows.Select(t => t.transform.parent.name + "/" + t.text).SequenceEqual(new[] {
                    "场景与美术/朱文博　李智仁", "交互开发/姚远　王重惟", "系统与 UI/何承烨　王重惟", "文档与测试/姚远　何承烨" }),
                    "Check the role assignments against the presentation.");
                Canvas.ForceUpdateCanvases();
                foreach (var t in credits.GetComponentsInChildren<Text>())
                    Require(t.preferredHeight <= t.rectTransform.rect.height + 1 && t.preferredWidth <= t.rectTransform.rect.width + 1 &&
                        t.text.All(c => char.IsWhiteSpace(c) || t.font.HasCharacter(c)), "Clipped or missing glyphs in " + t.text);
#endif
                if (Application.isBatchMode) WorkshopCapture.Opening();
                Drop("Base_01", "Base_01");
                await Settle();
                Require(!slots["Base_01"].hasSelection && progress == 0, "Accepted before start.");
                manager.RecallLoosePieces();
                await Settle();
                Click("Start");
#if WORKSHOP_USE_C
                Require(!credits.activeInHierarchy, "Credits remained over the parts after starting.");
                Debug.Log("[Workshop] CREDITS_PASS title, 5 members, 4 teams, 2 signs, glyphs, layout and input.");
#endif
                Require(last == (1,0,1,0) && progress == 1, "Opening button did not start exactly once.");
                Require(!manager.OnPlaced("Base_01", "Base_01"), "Accepted a fabricated event.");
                Drop("Roof_01", "Roof_01");
                await Settle();
                Require(!pieces["Roof_01"].isSelected && progress == 1, "Accepted early roof.");
                Click("Recall");
                await Settle();
                CheckHome("Roof_01");

                // A held piece must survive recall, but be released by reset.
                var hand = hands.First(h => h.isActiveAndEnabled);
                var other = hands.First(h => h != hand);
                var held = pieces["Pillar_01"];
                // Select and reset in the same frame without leaving the simulated grip latched.
                hand.interactionManager.SelectEnter(hand, (IXRSelectInteractable)held);
                Require(hand.IsSelecting(held) && !held.interactionManager.IsSelectPossible(other, held),
                    "Second hand could steal the piece.");
                manager.RecallLoosePieces();
                Require(hand.IsSelecting(held), "Recall released the held piece.");
                Click("Reset");
                Require(!hand.hasSelection && !hand.isPerformingManualInteraction, "Reset did not release the hand.");
                await Settle();
                CheckReset(1);

                for (int round = 1; round <= 3; round++)
                {
                    progress = 0;
                    Click(round == 1 ? "Start" : "Replay");
                    await Settle();
                    CheckReset(round);
                    manager.StartBuild();
                    Require(progress == 1 && last == (1,0,1,0), "Repeated start or stale progress.");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        string slot = ids[i], piece = order[i];
                        Require(manager.CanPlace(slot, piece), $"Cannot place {piece} into {slot}.");
                        if (i == 1)
                        {
                            Click("Hint");
                            manager.ShowHint();
                            Require(slots.Values.Count(s => s.transform.Find("Hint").gameObject.activeSelf) == 4,
                                "Pillar hint count.");
                            if (round == 1 && Application.isBatchMode)
                            {
                                await Awaitable.NextFrameAsync();
                                await Awaitable.NextFrameAsync();
                                WorkshopCapture.Shot("R2-Outline", new(-1.60f, 1.18f, -.68f), new(-1.60f, .98f, .25f), 38);
                            }
                        }
                        if (i == 4)
                            Require(!manager.CanPlace("Frame_01", "Frame_01"), "Frame allowed with only three pillars.");
                        Drop(piece, slot);
                        await Settle(pieces[piece], slots[slot]);
                        int n = i + 1;
                        var expected = n switch
                        {
                            <= 4 => (2, n-1, 4, n),
                            9 => (6, 1, 1, 9),
                            _ => (n-2, 0, 1, n)
                        };
                        Require(progress == n+1 && last == expected,
                            $"Progress after {piece}: {last}, expected {expected} ({progress} events).");
                        Require(!manager.OnPlaced(slot, piece) && !manager.CanPlace(slot, piece) &&
                                !held.interactionManager.IsSelectPossible(hand, pieces[piece]), "Repeat or grab after lock.");
                        Require(completions == (n == 9 ? round : round-1) && marker.FinishLight.enabled == (n == 9),
                            "Incorrect completion or lighting at " + piece);
                        for (int j = 0; j <= i; j++)
                        {
                            var g = pieces[order[j]];
                            var s = slots[ids[j]];
                            Require(IsSeated(g, s),
                                $"Bad seat {g.name} in {s.name} at {g.transform.position:F4}, expected {s.transform.position:F4}");
                        }
                    }
#if WORKSHOP_USE_C
                    Require(ui.GetComponentsInChildren<Text>().Any(t => t.text.Contains("9/9") && t.text.Contains("用时")),
                        "Missing completion count or elapsed time.");
#endif
                    if (round == 1 && Application.isBatchMode) WorkshopCapture.Finished();
                }
                manager.ResetBuild();
                await Settle();
                CheckReset(4);
#if WORKSHOP_USE_C
                Require(credits.activeInHierarchy, "Returning to the opening did not restore team credits.");
#endif
                Debug.Log("[Workshop] ROUNDS_PASS rounds=3 placements=27 completed=3 resets=4 poseTolerance=3mm");
            }
            finally
            {
                manager.ProgressChanged -= Progress;
                manager.Completed -= Completed;
                manager.ResetPerformed -= Reset;
            }

            void Drop(string id, string slot)
            {
                var body = pieces[id].GetComponent<Rigidbody>();
                var target = slots[slot].attachTransform;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.position = target.position + new Vector3(.01f, .012f, 0);
                body.rotation = Quaternion.Euler(0, 7, 0) * target.rotation;
                Physics.SyncTransforms();
            }
            void CheckHome(string id)
            {
                var home = tray.Find(id);
                Require(Vector3.Distance(pieces[id].transform.position, home.position) < .004f &&
                        Quaternion.Angle(pieces[id].transform.rotation, home.rotation) < 1f,
                    $"Bad home {id} at {pieces[id].transform.position:F4} expected {home.position:F4}");
            }
            void CheckReset(int count)
            {
                Require(resets == count && !marker.FinishLight.enabled &&
                        pieces.Values.All(g => !g.isSelected) && slots.Values.All(s =>
                        !s.hasSelection && !s.transform.Find("Hint").gameObject.activeSelf), "Reset left stale state.");
                foreach (var id in ids) CheckHome(id);
            }
        }

        internal static Button ActiveButton(string name)
        {
#if !WORKSHOP_USE_C
            if (name == "Replay") name = "Start";
#endif
            var root = WorkshopGenerator.Root(SceneManager.GetActiveScene(), "WorkshopUI");
            var ui = root.GetComponentInChildren<WorkshopUI>();
            Require(ui && ui.isActiveAndEnabled, "Missing active workshop UI.");
            var button = ui.GetComponentsInChildren<Button>().SingleOrDefault(b => b.name == name);
            Require(button && button.isActiveAndEnabled && button.IsInteractable(), "Unavailable button " + name);
            return button;
        }

        static void Click(string name) => ActiveButton(name).onClick.Invoke();

        static bool IsSeated(XRGrabInteractable piece, XRSocketInteractor slot) =>
            slot.IsSelecting(piece) && Vector3.Distance(piece.transform.position, slot.attachTransform.position) < .003f &&
            Quaternion.Angle(piece.transform.rotation, slot.attachTransform.rotation) < .5f;

        static async Task Settle(XRGrabInteractable piece = null, XRSocketInteractor slot = null)
        {
            float until = Time.time + .32f;
            // A long editor frame can consume the usual wait before XRI has finished easing into the socket.
            float deadline = Time.time + 1.5f;
            do
            {
                await Awaitable.NextFrameAsync();
                Require(Application.isPlaying, "Play mode stopped during check.");
            } while (Time.time < until || (piece && Time.time < deadline && !IsSeated(piece, slot)));
        }
    }
}
