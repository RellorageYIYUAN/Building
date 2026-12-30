using UnityEngine;
using UnityEngine.Rendering;

namespace Workshop.Round2
{
    [DisallowMultipleComponent]
    public sealed class R2Lighting : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Renderer[] lanterns;
        [SerializeField] Renderer[] gateLamps, windows;
        Material windowGlow, originalPaper;
        [SerializeField] Material night;
        const float Dusk = 2f / 3f;
        Quaternion noonRotation;
        Color noonColor, noonAmbient, noonFog;
        float noonIntensity, noonReflection;
        AmbientMode noonMode;
        Material noonSky, sky, silk;
        Material[] original;
        Light[] pools;
        Light workLight;

        public void Configure(Light source, Renderer[] shades, Material nightMaterial)
        {
            sun = source;
            lanterns = shades;
            night = nightMaterial;
        }

        public void ConfigureExterior(Renderer[] gate, Renderer[] paperWindows)
        {
            gateLamps = gate;
            windows = paperWindows;
        }

        void SetWindows(float glow)
        {
            if (windows == null || windows.Length == 0 || !windows[0]) return;
            if (!windowGlow)
            {
                originalPaper = windows[0].sharedMaterial;
                windowGlow = new Material(originalPaper) { hideFlags = HideFlags.DontSave };
                windowGlow.EnableKeyword("_EMISSION");
                windowGlow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            }
            windowGlow.SetColor("_EmissionColor", new Color(.58f, .22f, .052f) * glow);
            var target = glow > 0 ? windowGlow : originalPaper;
            foreach (var window in windows)
                if (window && window.sharedMaterial != target) window.sharedMaterial = target;
        }

        void Awake() => CacheNoon();

        void CacheNoon()
        {
            if (original != null) return;
            noonRotation = sun.transform.rotation;
            noonColor = sun.color;
            noonIntensity = sun.intensity;
            // The workshop normally uses very bright, fixed, flat ambient light.
            // Rotating only Sun leaves most of the courtyard just as bright.
            noonAmbient = RenderSettings.ambientLight;
            noonMode = RenderSettings.ambientMode;
            noonReflection = RenderSettings.reflectionIntensity;
            noonFog = RenderSettings.fogColor;
            noonSky = RenderSettings.skybox;
            if (noonSky) sky = new Material(noonSky) { hideFlags = HideFlags.DontSave };
            silk = new Material(night) { hideFlags = HideFlags.DontSave };
            if (gateLamps is { Length: > 0 })
            {
                int count = lanterns.Length;
                System.Array.Resize(ref lanterns, count + gateLamps.Length);
                gateLamps.CopyTo(lanterns, count);
            }
            original = new Material[lanterns.Length];
            pools = new Light[lanterns.Length];
            for (int i = 0; i < lanterns.Length; i++)
            {
                var shade = lanterns[i];
                original[i] = shade.sharedMaterial;
                pools[i] = Pool(shade.transform, "Silk glow", 3.45f);
                pools[i].transform.localPosition = shade.localBounds.center;
                if (i >= 2)
                {
                    pools[i].transform.position += new Vector3(i == 2 ? .46f : -.46f, -.5f, -.38f);
                    pools[i].range = 4.4f;
                }
            }
            // A small warm pool keeps the workpieces readable as the court darkens.
            // Two lanterns + this light + the independent completion lamp fit the
            // four additional lights per object on the project's mobile profile.
            workLight = Pool(sun.transform.parent, "Workbench glow", 3.6f);
            workLight.transform.localPosition = new Vector3(0, 2.18f, -.46f);
        }

        static Light Pool(Transform parent, string name, float range)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = new Color(1f, .64f, .30f);
            light.range = range;
            light.enabled = false;
            return light;
        }

        void OnDisable()
        {
            if (original != null) RestoreNoon();
        }

        void OnDestroy()
        {
            if (pools != null)
                foreach (var light in pools) if (light) Destroy(light.gameObject);
            if (workLight) Destroy(workLight.gameObject);
            if (silk) Destroy(silk);
            if (windowGlow) Destroy(windowGlow);
            if (sky) Destroy(sky);
        }

        void RestoreNoon()
        {
            if (sun)
            {
                sun.transform.rotation = noonRotation;
                sun.color = noonColor;
                sun.intensity = noonIntensity;
            }
            RenderSettings.ambientMode = noonMode;
            RenderSettings.ambientLight = noonAmbient;
            RenderSettings.reflectionIntensity = noonReflection;
            RenderSettings.fogColor = noonFog;
            if (RenderSettings.skybox == sky) RenderSettings.skybox = noonSky;
            for (int i = 0; i < lanterns.Length; i++)
            {
                if (lanterns[i]) lanterns[i].sharedMaterial = original[i];
                if (pools[i]) pools[i].enabled = false;
            }
            if (workLight) workLight.enabled = false;
            SetWindows(0);
        }

        public void Apply(float value)
        {
            CacheNoon();
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, .5f))
            {
                RestoreNoon();
                return;
            }

            // Dawn -> noon -> sunset -> moonlight. Crossfade the light on the
            // silk and the surfaces it illuminates without touching the artwork.
            bool morning = value < .5f;
            float low = morning ? Mathf.InverseLerp(.5f, 0, value) : Mathf.InverseLerp(.5f, Dusk, value);
            float moon = Mathf.InverseLerp(Dusk, .88f, value);
            var horizon = morning ? Quaternion.Euler(15, -78, 0) : Quaternion.Euler(9, 55, 0);
            var twilight = morning ? new Color(.59f, .52f, .48f) : new Color(.43f, .31f, .34f);
            var ambient = Color.Lerp(Color.Lerp(noonAmbient, twilight, low), new Color(.15f, .21f, .34f), moon);
            var warm = morning ? new Color(1f, .78f, .52f) : new Color(1f, .45f, .19f);
            sun.transform.rotation = Quaternion.Slerp(Quaternion.Slerp(noonRotation, horizon, low),
                Quaternion.Euler(33, 74, 0), moon);
            sun.color = Color.Lerp(Color.Lerp(noonColor, warm, low), new Color(.41f, .61f, 1f), moon);
            sun.intensity = noonIntensity * Mathf.Lerp(Mathf.Lerp(1, morning ? .72f : .42f, low), .14f, moon);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.reflectionIntensity = noonReflection * Mathf.Lerp(Mathf.Lerp(1, morning ? .7f : .42f, low), .10f, moon);
            if (RenderSettings.fog) RenderSettings.fogColor = Color.Lerp(noonFog, ambient, low);
            if (sky)
            {
                float exposure = Mathf.Lerp(Mathf.Lerp(1, morning ? .72f : .34f, low), .055f, moon);
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", noonSky.GetFloat("_Exposure") * exposure);
                if (sky.HasProperty("_SkyTint"))
                    sky.SetColor("_SkyTint", Color.Lerp(noonSky.GetColor("_SkyTint"), ambient, low * .7f));
                if (RenderSettings.skybox != sky) RenderSettings.skybox = sky;
            }

            float glow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.59f, .80f, value));
            SetWindows(glow);
            silk.SetColor("_EmissionColor", new Color(3.1f, 1.05f, .21f) * glow);
            for (int i = 0; i < lanterns.Length; i++)
            {
                var shade = lanterns[i];
                var target = glow > 0 ? silk : original[i];
                if (shade.sharedMaterial != target) shade.sharedMaterial = target;
                pools[i].intensity = (i < 2 ? 2.8f : 1.25f) * glow;
                pools[i].enabled = glow > 0;
            }
            workLight.intensity = 1.18f * glow;
            workLight.enabled = glow > 0;
        }
    }
}
