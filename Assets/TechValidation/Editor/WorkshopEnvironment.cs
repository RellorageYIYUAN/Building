using System;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Workshop.Validation
{
    // Deliberately explicit: importing this project never edits a scene or starts Play Mode.
    public static class WorkshopEnvironment
    {
        const BuildTargetGroup Desktop = BuildTargetGroup.Standalone;
        const string AssetsRoot = "Assets/TechValidation";
        const string SettingsPath = AssetsRoot + "/Settings";

        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(SettingsPath))
                AssetDatabase.CreateFolder(AssetsRoot, "Settings");
            ConfigureUrp();
            ConfigureOpenXR();
            SetLayer(27, "ProbeSquare");
            SetLayer(28, "ProbeRound");
            SetLayer(31, "Teleport");
            AssetDatabase.SaveAssets();
            Debug.Log("[Workshop] PC simulator configured. OpenXR is registered, not auto-started.");
        }

        static void ConfigureUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;
            if (GraphicsSettings.defaultRenderPipeline != null)
                throw new InvalidOperationException("Existing render pipeline must be reviewed.");
            const string dataPath = SettingsPath + "/ProbeRenderer.asset";
            const string pipelinePath = SettingsPath + "/ProbeURP.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(dataPath);
            if (!data)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!urp)
            {
                urp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(urp, pipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = urp;
        }

        static void ConfigureOpenXR()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                    out XRGeneralSettingsPerBuildTarget settings) || settings == null)
            {
                const string path = SettingsPath + "/XRGeneralSettingsPerBuildTarget.asset";
                settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(settings, path);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
            }
            if (!settings.HasSettingsForBuildTarget(Desktop))
                settings.CreateDefaultSettingsForBuildTarget(Desktop);
            if (!settings.HasManagerSettingsForBuildTarget(Desktop))
                settings.CreateDefaultManagerSettingsForBuildTarget(Desktop);
            var pc = settings.SettingsForBuildTarget(Desktop);
            pc.InitManagerOnStart = false;
            if (!pc.Manager.activeLoaders.Any(x => x is OpenXRLoader)
                && !XRPackageMetadataStore.AssignLoader(pc.Manager, typeof(OpenXRLoader).FullName, Desktop))
                throw new InvalidOperationException("Unable to register OpenXR.");
            FeatureHelpers.RefreshFeatures(Desktop);
            var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(Desktop);
            var touch = xr.GetFeature<OculusTouchControllerProfile>();
            if (touch == null) throw new InvalidOperationException("OpenXR Touch profile unavailable.");
            touch.enabled = true;
            foreach (UnityEngine.Object item in new UnityEngine.Object[] { settings, pc, pc.Manager, xr, touch })
                EditorUtility.SetDirty(item);
        }

        // XRI exposes the lookup publicly but keeps the Inspector's layer editing method internal.
        static void SetLayer(int index, string name)
        {
            string old = InteractionLayerMask.LayerToName(index);
            if (old == name) return;
            if (!string.IsNullOrEmpty(old) || InteractionLayerMask.NameToLayer(name) >= 0)
                throw new InvalidOperationException($"XRI layer conflict at {index} ({old} / {name}).");
            var path = AssetDatabase.FindAssets("t:InteractionLayerSettings")
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.StartsWith("Assets/"));
            var obj = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path));
            obj.FindProperty("m_LayerNames").GetArrayElementAtIndex(index).stringValue = name;
            obj.ApplyModifiedProperties();
            if (InteractionLayerMask.NameToLayer(name) != index)
                throw new InvalidOperationException("Failed to set layer " + name);
        }

        public static void Verify()
        {
            var pc = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(Desktop);
            if (pc == null || pc.InitManagerOnStart || !pc.Manager.activeLoaders.Any(x => x is OpenXRLoader)
                || OpenXRSettings.GetSettingsForBuildTargetGroup(Desktop)?.GetFeature<OculusTouchControllerProfile>()?.enabled != true
                || !(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)
                || InteractionLayerMask.NameToLayer("Teleport") != 31)
                throw new InvalidOperationException("Check desktop OpenXR, URP and XRI settings.");
        }
    }
}
