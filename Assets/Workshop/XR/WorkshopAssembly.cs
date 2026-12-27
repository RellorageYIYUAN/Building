using UnityEngine;
#if WORKSHOP_USE_C
using Workshop.Assembly;
#else
using Workshop.Integration.Preview;
#endif

namespace Workshop.Integration
{
    // Only a scene root carrying this marker belongs to the generator.
    [DisallowMultipleComponent]
    public sealed class WorkshopAssembly : MonoBehaviour
    {
        [SerializeField] BuildManager manager;
        [SerializeField] Light finishLight;
        public BuildManager Manager => manager;
        public Light FinishLight => finishLight;

        public void Configure(BuildManager rules, Light lamp)
        {
            manager = rules;
            finishLight = lamp;
            finishLight.enabled = false;
        }

        void OnEnable()
        {
            if (!manager || !finishLight)
            {
                Debug.LogError("Regenerate Workshop after changing the rules provider.", this);
                return;
            }
            manager.Completed += Illuminate;
            manager.ResetPerformed += Clear;
        }

        void OnDisable()
        {
            if (!manager) return;
            manager.Completed -= Illuminate;
            manager.ResetPerformed -= Clear;
        }

        void Illuminate(float elapsed) => finishLight.enabled = true;
        void Clear() => finishLight.enabled = false;
    }
}
