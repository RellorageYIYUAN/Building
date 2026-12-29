using UnityEngine;

namespace Workshop.Round2
{
    [DisallowMultipleComponent]
    public sealed class R2Lighting : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Renderer[] lanterns;
        [SerializeField] Material night;
        Quaternion noonRotation;
        Color noonColor;
        float noonIntensity;
        Material[] original;
        bool lit;

        public void Configure(Light source, Renderer[] shades, Material nightMaterial)
        {
            sun = source;
            lanterns = shades;
            night = nightMaterial;
        }

        void Awake()
        {
            noonRotation = sun.transform.rotation;
            noonColor = sun.color;
            noonIntensity = sun.intensity;
            original = new Material[lanterns.Length];
            for (int i = 0; i < lanterns.Length; i++) original[i] = lanterns[i].sharedMaterial;
        }

        void OnDisable()
        {
            if (sun && original != null) Apply(.5f);
        }

        public void Apply(float value)
        {
            bool morning = value < .5f;
            float blend = Mathf.Abs(value * 2f - 1f);
            var angle = morning ? Quaternion.Euler(15, -78, 0) : Quaternion.Euler(24, 54, 0);
            var tint = morning ? new Color(1f, .69f, .39f) : new Color(.43f, .57f, .97f);
            sun.transform.rotation = Quaternion.Slerp(noonRotation, angle, blend);
            sun.color = Color.Lerp(noonColor, tint, blend);
            sun.intensity = noonIntensity * Mathf.Lerp(1, morning ? .72f : .24f, blend);

            bool nowLit = value >= 2f / 3f;
            if (lit == nowLit) return;
            lit = nowLit;
            // The approved Lantern/Visual has one slot. Never edit its material asset.
            for (int i = 0; i < lanterns.Length; i++)
                if (lanterns[i]) lanterns[i].sharedMaterial = lit ? night : original[i];
        }
    }
}
