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

namespace Workshop.Integration.Editor
{
    public static class WorkshopPlayCheck
    {
        const string Menu = "Workshop/Integration/Run Three Rounds";

        [MenuItem(Menu, true)]
        static bool Available() => Application.isPlaying && SceneManager.sceneCount == 1 &&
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
                if (Application.isBatchMode) WorkshopCapture.Opening();
                Drop("Base_01", "Base_01");
                await Settle();
                Require(!slots["Base_01"].hasSelection && progress == 0, "Accepted before start.");
                manager.RecallLoosePieces();
                await Settle();
                Click("Start", manager.StartBuild);
                Require(last == (1,0,1,0) && progress == 1, "Opening button did not start exactly once.");
                Require(!manager.OnPlaced("Base_01", "Base_01"), "Accepted a fabricated event.");
                Drop("Roof_01", "Roof_01");
                await Settle();
                Require(!pieces["Roof_01"].isSelected && progress == 1, "Accepted early roof.");
                Click("Recall", manager.RecallLoosePieces);
                await Settle();
                CheckHome("Roof_01");

                // A held piece must survive recall, but be released by reset.
                var hand = hands.First(h => h.isActiveAndEnabled);
                var other = hands.First(h => h != hand);
                var held = pieces["Pillar_01"];
                hand.StartManualInteraction((IXRSelectInteractable)held);
                Require(hand.IsSelecting(held) && !held.interactionManager.IsSelectPossible(other, held),
                    "Second hand could steal the piece.");
                manager.RecallLoosePieces();
                Require(hand.IsSelecting(held), "Recall released the held piece.");
                Click("Reset", manager.ResetBuild);
                await Settle();
                CheckReset(1);

                for (int round = 1; round <= 3; round++)
                {
                    progress = 0;
                    // Preview reuses the opening button for replay. With C, test only the agreed API.
                    Click("Start", () =>
                    {
                        if (round > 1) manager.ResetBuild();
                        manager.StartBuild();
                    });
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
                            Click("Hint", manager.ShowHint);
                            manager.ShowHint();
                            Require(slots.Values.Count(s => s.transform.Find("Hint").gameObject.activeSelf) == 4,
                                "Pillar hint count.");
                        }
                        if (i == 4)
                            Require(!manager.CanPlace("Frame_01", "Frame_01"), "Frame allowed with only three pillars.");
                        Drop(piece, slot);
                        await Settle();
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
                            Require(s.IsSelecting(g) && Vector3.Distance(g.transform.position, s.attachTransform.position) < .003f &&
                                    Quaternion.Angle(g.transform.rotation, s.attachTransform.rotation) < .5f,
                                $"Bad seat {g.name} in {s.name} at {g.transform.position:F4}, expected {s.transform.position:F4}");
                        }
                    }
                    if (round == 1 && Application.isBatchMode) WorkshopCapture.Finished();
                }
                manager.ResetBuild();
                await Settle();
                CheckReset(4);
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

        static void Click(string button, Action fallback)
        {
#if WORKSHOP_USE_C
            fallback(); // C's button hierarchy is intentionally outside the contract.
#else
            var target = GameObject.Find("WorkshopUI/PreviewUI/" + button);
            Require(target, "Missing active preview button " + button);
            target.GetComponent<Button>().onClick.Invoke();
#endif
        }

        static async Task Settle()
        {
            float until = Time.time + .32f;
            do
            {
                await Awaitable.NextFrameAsync();
                Require(Application.isPlaying, "Play mode stopped during check.");
            } while (Time.time < until);
        }
    }
}
