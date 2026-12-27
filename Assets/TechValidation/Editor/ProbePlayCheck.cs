using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Workshop.Validation
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ProbePlayCheck
    {
        const string CheckMenu = "Workshop/Validation/Run Socket Check";
        static bool running;

        [MenuItem(CheckMenu, true)]
        static bool CanRun() => !running && Application.isPlaying && SceneManager.sceneCount == 1
            && SceneManager.GetActiveScene().path == PlacementProbe.Path;

        [MenuItem(CheckMenu)]
        static async void CheckFromMenu()
        {
            try { Debug.Log("[Workshop] " + await Run()); }
            catch (Exception error) { Debug.LogError("[Workshop] " + error.Message); }
        }

        // The menu and both MCP clients share the same Play Mode check.
        public static async Task<string> Run()
        {
            if (running) throw new InvalidOperationException("A socket check is already running.");
            running = true;
            try { return await CheckSockets(); }
            finally { running = false; }
        }

        static async Task<string> CheckSockets()
        {
            var scene = SceneManager.GetActiveScene();
            if (!Application.isPlaying || scene.path != PlacementProbe.Path || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Use Play Mode with only PlacementProbe open.");
            var root = scene.GetRootGameObjects().Single(g => g.GetComponent<ProbeRoot>());
            var manager = root.GetComponentInChildren<XRInteractionManager>();
            var blocks = root.GetComponentsInChildren<XRGrabInteractable>().OrderBy(b => b.name).ToArray();
            var slots = root.GetComponentsInChildren<XRSocketInteractor>().OrderBy(s => s.name).ToArray();
            if (blocks.Length != 2 || slots.Length != 2 || blocks.Any(b => b.isSelected))
                throw new InvalidOperationException("Start a fresh run with both blocks free.");
            await Settle();
            var devices = InputSystem.devices;
            int controllers = devices.Count(d => d is XRSimulatedController);
            if (devices.Count(d => d is XRSimulatedHMD) != 1 || controllers != 2)
                throw new InvalidOperationException("Simulator needs one HMD and two controllers. Found: "
                    + string.Join(", ", devices.Select(d => d.layout)));
            for (int i = 0; i < 2; ++i)
            {
                if (manager.IsSelectPossible(slots[i], blocks[1-i]) || !manager.IsSelectPossible(slots[i], blocks[i]))
                    throw new InvalidOperationException("Incorrect selection filters.");
                Move(blocks[i], slots[1-i]);
            }
            await Settle();
            if (slots.Any(s => s.hasSelection)) throw new InvalidOperationException("Wrong shape accepted.");
            for (int i = 0; i < 2; ++i) Move(blocks[i], slots[i]);
            await Settle();
            for (int i = 0; i < 2; ++i)
            {
                if (!slots[i].IsSelecting(blocks[i]) ||
                    Vector3.Distance(blocks[i].transform.position, slots[i].attachTransform.position) > .003f)
                    throw new InvalidOperationException("Socket failed to seat " + blocks[i].name);
            }
            return "PLAY_PASS: HMD=1 controllers=2 rejected=2 seated=2";
        }

        static void Move(XRGrabInteractable item, XRSocketInteractor target)
        {
            item.GetComponent<Rigidbody>().position = target.transform.position + Vector3.right * .025f;
            Physics.SyncTransforms();
        }

        static async Task Settle()
        {
            float until = Time.realtimeSinceStartup + .6f;
            while (Application.isPlaying && Time.realtimeSinceStartup < until)
                await Task.Yield();
            if (!Application.isPlaying) throw new InvalidOperationException("Play mode ended during test.");
        }
    }
}
