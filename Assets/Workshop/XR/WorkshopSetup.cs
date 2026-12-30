using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Feedback;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.UI;
#endif

namespace Workshop.Integration
{
    // Lives outside the generated area. Edit these fields once and regenerate to rebind the UI.
    [DisallowMultipleComponent]
    public sealed class WorkshopSetup : MonoBehaviour
    {
        public string projectTitle = "紫禁营造师";
        [Tooltip("按汇报首页顺序填写。分工牌按此顺序引用五名成员。")]
        public string[] memberNames = { "姚远", "何承烨", "王重惟", "朱文博", "李智仁" };

#if UNITY_EDITOR
        void Awake()
        {
            // Simulated controllers do not have haptic hardware. Leave physical devices untouched.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.GetComponentInChildren<XRInteractionSimulator>() is { isActiveAndEnabled: true })
                    foreach (var feedback in root.GetComponentsInChildren<SimpleHapticFeedback>(true))
                        feedback.enabled = false;
        }

        void Start()
        {
            // The simulator first queries the screen with PointerEventData to choose trigger vs grip.
            // The XR raycaster handles only TrackedDeviceEventData. Keep both on the same canvas.
            if (XRInteractionSimulator.instance is not { isActiveAndEnabled: true, usePointAndClick: true }) return;
            foreach (var xr in GetComponentsInChildren<TrackedDeviceGraphicRaycaster>(true))
                if (!xr.TryGetComponent<GraphicRaycaster>(out _))
                    xr.gameObject.AddComponent<GraphicRaycaster>();
        }
#endif
    }
}
