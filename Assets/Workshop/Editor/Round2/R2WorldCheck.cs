using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Workshop.Round2;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    public static class R2WorldCheck
    {
        [MenuItem("Workshop/Round 2/Check World in Play")]
        static async void Check()
        {
            try { await Run(); }
            catch (Exception error) { Debug.LogException(error); }
        }

        public static async Task Run()
        {
            var scene = SceneManager.GetActiveScene();
            Require(Application.isPlaying && (scene.path == R2WorldBuilder.TestPath || scene.path == WorkshopGenerator.Path),
                "Enter Play with a fresh R2WorldTest or Workshop.");
            await Frames(10);
            var extension = WorkshopGenerator.Root(scene, R2WorldBuilder.RootName);
            var api = extension.GetComponentInChildren<R2World>();
            var flow = Application.isBatchMode ? extension.Find("R2Panel")?.GetComponents<MonoBehaviour>()
                .SingleOrDefault(c => c && c.GetType().Name == "R2Flow") : null;
            Task Press(string key) => R2InputCheck.Press(flow, key);
            var assembly = WorkshopGenerator.Root(scene, "GeneratedWorkshop").GetComponent<WorkshopAssembly>();
            var player = WorkshopGenerator.Root(scene, "WorkshopPlayer");
            var provider = player.GetComponentInChildren<TeleportationProvider>();
            var hands = player.GetComponentsInChildren<NearFarInteractor>(true);
            var gate = extension.GetComponentInChildren<R2Gate>(true);
            var pads = extension.GetComponentsInChildren<R2Landing>(true);
            var yard = assembly.transform.Find("Courtyard");
            var sun = yard.Find("Sun").GetComponent<Light>();
            var original = assembly.GetComponentsInChildren<Transform>().Single(t => t.name == "AssemblyRoot");
            var study = extension.Find("Desk/Study");
            var right = extension.Find("Desk/CompareRight");
            var hall = extension.Find("Visit/HallVisual");
            var markers = extension.Find("Visit/WalkAndInspect/Inspection");
            var grabs = assembly.GetComponentsInChildren<XRGrabInteractable>();
            var events = new List<bool>();
            var arrivals = new List<R2Area>();
            var picks = new List<(R2Station, string)>();
            int failures = 0, completed = 0, resets = 0, progress = 0;
            bool prepare = false;
            void Selected(R2Station station, string id) => picks.Add((station, id));
            void Complete(float elapsed) => completed++;
            void Failed(R2Area area) => failures++;
            void Progress(int a, int b, int c, int d) => progress++;
            void Reset()
            {
                resets++;
                if (prepare) api.SetDesk(R2Desk.RaceView);
            }
            api.Selected += Selected;
            api.TravelFailed += Failed;
            api.GatePassable += events.Add;
            api.Arrived += arrivals.Add;
            api.Completed += Complete;
            api.ResetPerformed += Reset;
            api.ProgressChanged += Progress;
            try
            {
                api.enabled = false;
                api.enabled = true;
                Require(!api.TryTravel(R2Area.Gate) && !api.TryTravel(R2Area.Hall), "Visit unlocked before completion.");
                Require(hands.Length == 2 && hands.All(h => h.isActiveAndEnabled) && pads.Length == 3 && grabs.Length == 9,
                    $"Active hands={hands.Count(h => h.isActiveAndEnabled)}, pads={pads.Length}, grabs={grabs.Length}.");
                var noon = (sun.transform.rotation, sun.color, sun.intensity);
                var lamps = yard.Cast<Transform>().Where(t => t.name == "Lantern")
                    .Select(t => t.Find("Visual").GetComponent<Renderer>()).ToArray();
                var day = lamps.Select(l => l.sharedMaterial).ToArray();
                await Measure("Court", original);
                Shot("Noon", new(0, 1.72f, -2.95f), new(-.14f, 1.12f, .64f), 63);
                if (flow) await R2InputCheck.Controls(extension, hands, flow, true);
                else api.SetTimeOfDay(1);
                Require(lamps.Select((l, i) => l.sharedMaterial != day[i]).All(b => b) &&
                    lamps.All(l => l.sharedMaterial.IsKeywordEnabled("_EMISSION")) &&
                    !assembly.FinishLight.enabled && sun.intensity < noon.intensity, "Night lighting.");
                Shot("Night", new(0, 1.72f, -2.95f), new(-.14f, 1.12f, .64f), 63);
                if (flow) await Press("timeNoon");
                else api.SetTimeOfDay(.5f);
                Require(lamps.Select((l, i) => l.sharedMaterial == day[i]).All(b => b) &&
                    (sun.transform.rotation, sun.color, sun.intensity) == noon, "Noon restoration.");
                var poses = grabs.Select(g => g.transform.position).ToArray();
                if (flow)
                {
                    await Press("openingCodex");
                    await Press("codexCells");
                    await Press("codexDetailBack");
                    await Press("codexBack");
                }
                await R2InputCheck.Controls(extension, hands, flow);
                api.SetDesk(R2Desk.Study);
                for (int n = 0; n < 10; n++)
                {
                    api.SetSeparation(2);
                    Require(Mathf.Abs(study.Find("Ridge_01").localPosition.y - .66f) < .001f, "Incorrect separation.");
                    api.SetSeparation(-1);
                    foreach (var part in Parts)
                        Require(study.Find(part.Id).localPosition == original.Find(part.Id).localPosition, "Study drift " + part.Id);
                }
                api.SetSeparation(.85f);
                Physics.SyncTransforms();
                Shot("Study", new(.18f, 1.58f, -.48f), study.position + Vector3.up * .31f, 34);
                await Pick(study.Find("Bracket_01"), R2Station.Study);
                if (flow)
                {
                    await Press("studyExit");
                    await Press("openingCompare");
                }
                else api.SetDesk(R2Desk.Compare);
                Require(!original.gameObject.activeSelf && !right.Find("Pillar_02/Model").gameObject.activeSelf &&
                    right.Find("Pillar_02").GetComponent<Collider>().enabled &&
                    Mathf.Abs(right.Find("Ridge_01").localPosition.x - .06f) < .001f &&
                    Quaternion.Angle(right.Find("Base_01").localRotation, Quaternion.identity) > 179 &&
                    !extension.Find("Desk/CompareLeft").GetComponentInChildren<XRSimpleInteractable>(), "Compare layout.");
                await Measure("Compare", right.parent);
                Shot("Compare", new(.33f, 1.43f, -.38f), right.parent.position + Vector3.up * .12f, 26);
                await Pick(right.Find("Pillar_02"), R2Station.Difference);
                if (flow)
                {
                    foreach (string id in new[] { "Base_01", "Ridge_01" })
                    {
                        await Pick(right.Find(id), R2Station.Difference);
                        Require(right.Find(id + "/Mark").gameObject.activeSelf, "No confirmed mark " + id);
                    }
                    Shot("Found", new(.33f, 1.43f, -.38f), right.parent.position + Vector3.up * .12f, 26);
                }
                else api.MarkDifference("Pillar_02");
                Require(right.Find("Pillar_02/Mark").gameObject.activeSelf, "Missing difference feedback.");
                if (flow) await Press("compareExit");
                else api.SetDesk(R2Desk.Normal);
                Require(!right.Find("Pillar_02/Mark").gameObject.activeSelf &&
                    right.Find("Pillar_02/Model").gameObject.activeSelf && original.gameObject.activeSelf &&
                    grabs.Select((g, i) => Vector3.Distance(g.transform.position, poses[i]) < .004f).All(b => b),
                    "Stale mark or moved actual parts.");
                Debug.Log("[R2] DESK_PASS study=10 compare=3 night/noon restored.");

                await Build(false);
                Require(completed == 1 && progress == 10 && assembly.FinishLight.enabled, "Incorrect ordinary event count.");
                api.SetTimeOfDay(1);
                Require(api.TryTravel(R2Area.Gate), "Gate travel refused.");
                provider.enabled = false;
                await Frames(3);
                Require(failures == 1 && api.Area == R2Area.Court && yard.Find("Travel").gameObject.activeSelf,
                    "Failed request cleanup.");
                provider.enabled = true;
                await Frames(6);
                if (flow)
                {
                    await Press("resultEnterHall");
                    await Wait(() => api.Area == R2Area.Gate);
                }
                else await Travel(R2Area.Gate);
                Require(!api.TryTravel(R2Area.Hall) && !yard.Find("Travel").gameObject.activeSelf, "Closed gate bypass.");
                foreach (var pad in pads)
                {
                    Require(!pad.isActiveAndEnabled && !pad.gameObject.activeInHierarchy, "Live locked pad " + pad.name);
                    if (Application.isBatchMode) await R2InputCheck.Pad(player, pad, true);
                    pad.RequestTeleport();
                }
                Require(!api.GetComponent<R2Travel>().Busy, "Locked pad accepted.");
                using var clip = Application.isBatchMode && scene.path == WorkshopGenerator.Path ? new R2Recording() : null;
                clip?.Gate(28);
                Shot("Closed", new(0, 1.6f, 17.6f), new(0, 1.34f, 21), 52);
                await Push(hands.Single(h => h.handedness == InteractorHandedness.Left), clip, 36);
                await Frames(3);
                Require(Mathf.Abs(gate.Angle - 36) < .01f && events.Count == 0, "Release did not hold.");
                await Push(hands.Single(h => h.handedness == InteractorHandedness.Right), clip, 29, -5, -5, 65);
                Require(gate.Angle == 95 && events.SequenceEqual(new[] { true, false, true }) &&
                    pads.All(p => p.isActiveAndEnabled), "Gate thresholds, clamping or pads.");
                Shot("Open", new(0, 1.6f, 17.6f), new(0, 1.34f, 21), 52);
                Debug.Log("[R2] GATE_PASS left/right contact, release, re-grip, 65/60/55/95 degrees, failure/retry.");
                if (Application.isBatchMode)
                {
                    await R2InputCheck.Pad(player, pads.Single(p => p.name == "Inside"), false);
                    Require(api.Area == R2Area.Hall && arrivals.SequenceEqual(new[] { R2Area.Gate, R2Area.Hall }),
                        "Hall crossing should report one arrival.");
                }
                else await Travel(R2Area.Hall);
                api.SetTimeOfDay(.5f);
                await Measure("Hall", hall);
                clip?.Record(new(.76f, 2.25f, 21.92f), new(0, 4.5f, 32), 79, 36);
                clip?.Inspect(24);
                Shot("Hall", new(.76f, 2.25f, 21.92f), new(0, 4.5f, 32), 79);
                if (flow) await Press("hallClaim");
                else api.SetInspectionFault(true);
                Require(!hall.Find("Bracket_01").gameObject.activeSelf && markers.gameObject.activeInHierarchy &&
                    original.Find("Bracket_01").gameObject.activeInHierarchy && assembly.FinishLight.enabled, "Inspection leak.");
                foreach (Transform marker in markers) await Pick(marker, R2Station.Inspection);
                await Frames(3);
                Shot("Fault", new(0, 1.67f, 23.5f), new(0, 4.6f, 29), 68);
                clip?.Inspect(54);
                if (flow)
                {
                    await Press("repairFrame");
                    Require(!hall.Find("Bracket_01").gameObject.activeSelf, "Wrong repair fixed the hall.");
                    await Press("repairBracket");
                    Require(hall.Find("Bracket_01").gameObject.activeSelf, "Correct repair did not restore the hall.");
                }
                else api.SetInspectionFault(false);
                Shot("Repaired", new(0, 1.67f, 23.5f), new(0, 4.6f, 29), 68);
                clip?.Inspect(50);
                api.SetInspectionFault(true);
                foreach (string key in new[] { "Pillars", "Eaves" })
                {
                    int count = arrivals.Count;
                    var pad = pads.Single(p => p.name == key);
                    if (Application.isBatchMode) await R2InputCheck.Pad(player, pad, false);
                    else pad.RequestTeleport();
                    await Wait(() => !api.GetComponent<R2Travel>().Busy);
                    var feet = Camera.main.transform.position;
                    feet.y = pad.transform.position.y;
                    Require(arrivals.Count == count && api.Area == R2Area.Hall && markers.gameObject.activeInHierarchy &&
                        Vector3.Distance(feet, pad.transform.position) < .10f, "Hall pad or inspection reset " + key);
                    await Frames(3);
                }
                if (flow)
                {
                    await Press("hallReturn");
                    await Wait(() => api.Area == R2Area.Court);
                }
                else await Travel(R2Area.Court);
                Require(!gate.IsPassable && gate.Angle == 0 && events.Count == 4 &&
                    !hall.gameObject.activeInHierarchy && hall.Find("Bracket_01").gameObject.activeSelf &&
                    !markers.gameObject.activeSelf && assembly.FinishLight.enabled && grabs.All(g => g.isSelected) &&
                    completed == 1 && resets == 0 && failures == 1, "Travel changed result or left fault.");
                if (flow)
                {
                    await Press("resultMore");
                    await Press("moreRace");
                    await Press("raceConfirmStart");
                }
                else
                {
                    prepare = true;
                    api.ResetForRace();
                }
                Require(resets == 1 && grabs.All(g => !g.enabled) && original.gameObject.activeSelf, "RaceView.");
                if (flow) await Press("racePreviewCancel");
                else api.SetDesk(R2Desk.Normal);
                Require(grabs.All(g => g.enabled), "Preview cancellation.");
                if (flow)
                {
                    await Press("openingRace");
                    await Press("raceConfirmStart");
                    await Wait(() => !original.gameObject.activeSelf, 12);
                    Require(progress == 11, "Race timer did not start once.");
                }
                else
                {
                    api.ResetForRace();
                    prepare = false;
                    api.SetDesk(R2Desk.Covered);
                }
                Require(grabs.All(g => g.enabled) && !original.gameObject.activeSelf, "Covered.");
                await Build(true);
                Require(!api.TryTravel(R2Area.Gate) && completed == 2 && progress == 20 && resets == 2, "Race completion.");
                if (flow) await Press("raceToWorkshop");
                else api.ResetForRace();
                Require(resets == 3 && original.gameObject.activeSelf && !assembly.FinishLight.enabled, "Race exit.");
                Debug.Log("[R2] WORLD_PASS ordinary=9 race=9 visits=1 landings=" + arrivals.Count +
                          " failures=1 resets=3 inspection=3.");
            }
            finally
            {
                if (provider) provider.enabled = true;
                api.Selected -= Selected;
                api.TravelFailed -= Failed;
                api.GatePassable -= events.Add;
                api.Arrived -= arrivals.Add;
                api.Completed -= Complete;
                api.ResetPerformed -= Reset;
                api.ProgressChanged -= Progress;
            }

            async Task Pick(Transform part, R2Station station)
            {
                var pick = part.GetComponent<XRSimpleInteractable>();
                int count = picks.Count;
                if (Application.isBatchMode)
                {
                    if (station == R2Station.Inspection)
                        await R2InputCheck.Inspect(hands.Single(h => h.handedness == InteractorHandedness.Left), pick);
                    else await R2InputCheck.MousePick(part);
                }
                else
                {
                    var hand = hands[0];
                    hand.interactionManager.SelectEnter(hand, (IXRSelectInteractable)pick);
                    hand.interactionManager.SelectExit(hand, (IXRSelectInteractable)pick);
                }
                Require(picks.Count == count + 1 && picks[count] == (station, part.name), "Selection " + part.name);
            }

            async Task Build(bool race)
            {
                if (!race) assembly.Manager.StartBuild();
                else if (!flow) api.BeginRaceBuild();
                // A real grip wakes the body and allows XRI to consume the reset target.
                // After a 10-second preview several rendered frames can precede a physics tick.
                await Awaitable.FixedUpdateAsync();
                await Frames(4);
                foreach (var part in Parts)
                {
                    var grab = grabs.Single(g => g.name == part.Id);
                    var slot = assembly.transform.Find("Sockets/" + part.Id).GetComponent<XRSocketInteractor>();
                    var body = grab.GetComponent<Rigidbody>();
                    Require(assembly.Manager.CanPlace(part.Id, part.Id), "Rules rejected " + part.Id);
                    body.WakeUp();
                    if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
                    body.position = slot.attachTransform.position + Vector3.up * .012f;
                    body.rotation = slot.attachTransform.rotation;
                    Physics.SyncTransforms();
                    await Wait(() => slot.IsSelecting(grab), 4, () => $"Missed {part.Id}: race={race}, " +
                        $"pos={body.position}, slot={slot.transform.position}, selected={grab.isSelected}, " +
                        $"hover={slot.hasHover}, kinematic={body.isKinematic}, sleeping={body.IsSleeping()}.");
                    await Frames(3);
                }
            }

            async Task Push(NearFarInteractor hand, R2Recording recording, params float[] angles)
            {
                if (Application.isBatchMode)
                {
                    await R2InputCheck.Push(hand, gate, recording, angles);
                    return;
                }
                var start = hand.transform.position;
                var point = hand.nearInteractionCaster.effectiveCastOrigin;
                var plate = gate.transform.Find("PalaceGate/LeafPivot/PushAnchor");
                hand.transform.position += plate.position - point.position - gate.transform.forward;
                Require(!gate.IsSelectableBy((IXRSelectInteractor)hand), "Far ray accepted.");
                hand.transform.position += gate.transform.forward;
                Require(gate.IsSelectableBy((IXRSelectInteractor)hand), "Cannot grip at plate.");
                hand.interactionManager.SelectEnter(hand, (IXRSelectInteractable)gate);
                Require(hand.IsSelecting(gate) && !gate.IsSelectableBy((IXRSelectInteractor)hands.Single(h => h != hand)), "Grip ownership.");
                foreach (float delta in angles)
                {
                    hand.transform.position += gate.transform.forward * (delta * .35f / 75f);
                    gate.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.Dynamic);
                }
                hand.interactionManager.SelectExit(hand, (IXRSelectInteractable)gate);
                hand.transform.position = start;
            }

            async Task Travel(R2Area area)
            {
                int count = arrivals.Count;
                Require(api.TryTravel(area) && !api.TryTravel(area), "Travel not accepted exactly once " + area);
                await Wait(() => arrivals.Count > count);
                Require(api.Area == area && arrivals.Count == count + 1 && arrivals[count] == area, "Arrival " + area);
                await Frames(3);
            }
        }

        static void Shot(string name, Vector3 position, Vector3 target, float fov)
        {
            if (!Application.isBatchMode) return;
            var prefix = SceneManager.GetActiveScene().path == WorkshopGenerator.Path ? "R2-" : "R2-Test-";
            WorkshopCapture.Shot(prefix + name, position, target, fov);
        }

        static async Task Measure(string view, Transform model)
        {
            if (!Application.isBatchMode) return;
            await Frames(8);
            var times = new float[45];
            for (int i = 0; i < times.Length; i++)
            {
                await Awaitable.NextFrameAsync();
                times[i] = Time.unscaledDeltaTime * 1000;
            }
            Array.Sort(times);
            long triangles = model.GetComponentsInChildren<MeshFilter>().Sum(filter =>
            {
                var mesh = filter.sharedMesh;
                long indices = 0;
                for (int i = 0; i < mesh.subMeshCount; ++i) indices += mesh.GetIndexCount(i);
                return indices / 3;
            });
            Debug.Log($"[R2] SAMPLE {view} frames=45 medianMs={times[22]:F2} p95Ms={times[42]:F2} modelTriangles={triangles}");
        }

        static async Task Wait(Func<bool> condition, float timeout = 4, Func<string> details = null)
        {
            float until = Time.unscaledTime + timeout;
            while (!condition())
            {
                if (!Application.isPlaying || Time.unscaledTime >= until)
                    throw new InvalidOperationException(details?.Invoke() ?? "Timeout waiting for arrival or race preview.");
                await Awaitable.NextFrameAsync();
            }
        }

        static async Task Frames(int count)
        {
            for (int i = 0; i < count; ++i) await Awaitable.NextFrameAsync();
        }
    }
}
