using UnityEngine;

namespace Workshop.Validation
{
    // Only this subtree of PlacementProbe may be replaced by the validation tool.
    [DisallowMultipleComponent]
    public sealed class ProbeRoot : MonoBehaviour { }
}
