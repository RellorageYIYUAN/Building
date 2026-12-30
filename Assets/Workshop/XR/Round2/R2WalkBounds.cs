using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Workshop.Round2
{
    // The simulator can move the tracked head independently of XRI locomotion.
    // Constrain the floor projection by moving the origin, never overwrite a tracked pose.
    [DefaultExecutionOrder(900), DisallowMultipleComponent]
    public sealed class R2WalkBounds : MonoBehaviour
    {
        [SerializeField] XROrigin origin;
        [SerializeField] R2Travel travel;
        [SerializeField] Transform door;
        [SerializeField] Transform[] furniture;
        [SerializeField] Vector2[] clearance;
        Vector3 lastFeet;
        bool anchored;
        TeleportationProvider provider;
        R2Area lastArea;
        const float Radius = .18f;
        // The four treads of Base_01, scaled 25x in Visit/HallVisual.
        const float StairHalfWidth = 1.975f - Radius;
        const float Bottom = -5.28f, Top = -4.05f, TerraceEdge = -3.82f;

        public void Configure(XROrigin player, R2Travel routes, Transform gate, Transform yard)
        {
            origin = player;
            travel = routes;
            door = gate;
            // Record original footprints, not the transforms of the moving exhibits.
            var items = new System.Collections.Generic.List<Transform>();
            var sizes = new System.Collections.Generic.List<Vector2>();
            foreach (Transform item in yard)
            {
                if (item.name is not ("Rack" or "Workbench" or "SignPlinth" or "StandPlinth" or "LanternStand")) continue;
                var box = item.GetComponent<BoxCollider>();
                var size = Vector3.Scale(box.size, item.lossyScale) * .5f;
                var footprint = new GameObject(item.name + "Footprint").transform;
                footprint.SetParent(transform, false);
                footprint.SetPositionAndRotation(item.position, item.rotation);
                if (item.name == "StandPlinth")
                {
                    footprint.rotation = Quaternion.identity;
                    size = new Vector3(.74f, 0, .55f);
                }
                items.Add(footprint);
                sizes.Add(new Vector2(size.x + Radius, size.z + Radius));
            }
            furniture = items.ToArray();
            clearance = sizes.ToArray();
        }

        void OnEnable()
        {
            provider = origin.GetComponentInChildren<TeleportationProvider>();
            if (provider) provider.locomotionEnded += OnTeleport;
            anchored = false;
        }

        void OnDisable()
        {
            if (provider) provider.locomotionEnded -= OnTeleport;
        }

        void OnTeleport(LocomotionProvider _) => anchored = false;

        void Start()
        {
            if (origin.Origin.TryGetComponent<CharacterController>(out var body))
            {
                body.enabled = true;
                body.radius = Radius;
            }
        }

        void LateUpdate()
        {
            if (!origin || !origin.Camera || !travel || travel.Busy || (provider && provider.isLocomotionActive))
            {
                anchored = false;
                return;
            }

            var rig = origin.Origin.transform;
            var feet = origin.Camera.transform.position;
            feet.y = rig.position.y;
            var area = travel.Area;
            bool inPavilion = travel.PavilionUnlocked && area != R2Area.Gate;
            var p = feet;
            if (area == R2Area.Gate)
            {
                var local = door.InverseTransformPoint(p);
                local.x = Mathf.Clamp(local.x, -8.64f, 8.64f);
                // The opening grows as the leaf swings beyond the unlock angle.
                // Slide along the jamb instead of ejecting a player already inside.
                float left = -.8f + Radius + .06f + 1.58f * Mathf.Max(0,
                    Mathf.Cos(travel.GateAngle * Mathf.Deg2Rad));
                const float right = .8f - Radius - .02f;
                bool inOpening = travel.GateOpen && (local.x >= left && local.x <= right ||
                    anchored && lastArea == area && door.InverseTransformPoint(lastFeet).z > -.35f);
                local.z = Mathf.Clamp(local.z, -3.65f, inOpening ? .64f : -.36f);
                if (inOpening && local.z > -.36f) local.x = Mathf.Clamp(local.x, left, right);
                local.y = 0;
                p = door.TransformPoint(local);
                if (local.z > .43f) travel.CrossDoorway(p);
            }
            else if (area != R2Area.Hall || !TryConstrainApproach(ref p))
            {
                float width = inPavilion ? 6.23f : 3.12f;
                float depth = inPavilion ? -TerraceEdge : 2.60f;
                p.x = Mathf.Clamp(p.x, -width, width);
                p.z = Mathf.Clamp(p.z, -depth, depth);
                p.y = 0;
                // Avoid tunnelling when a simulated device supplies a large pose delta.
                var start = anchored && area == lastArea && Mathf.Abs(lastFeet.y) < .3f ? lastFeet : p;
                var delta = p - start;
                int steps = Mathf.Clamp(Mathf.CeilToInt(delta.magnitude / .08f), 1, 100);
                p = start;
                for (int n = 0; n < steps; n++)
                {
                    p += delta / steps;
                    for (int i = 0; i < furniture.Length; ++i)
                    {
                        var f = furniture[i];
                        var q = f.InverseTransformPoint(p);
                        float dx = clearance[i].x - Mathf.Abs(q.x), dz = clearance[i].y - Mathf.Abs(q.z);
                        if (dx <= 0 || dz <= 0) continue;
                        if (dx < dz) q.x = Mathf.Sign(q.x) * clearance[i].x;
                        else q.z = Mathf.Sign(q.z) * clearance[i].y;
                        p = f.TransformPoint(q);
                    }
                    if (inPavilion)
                    {
                        var pillar = new Vector3(Mathf.Sign(p.x) * 4.75f, 0, Mathf.Sign(p.z) * 2.85f);
                        var diff = p - pillar;
                        if (diff.sqrMagnitude < .77f * .77f)
                            p = pillar + (diff.sqrMagnitude > .00001f ? diff.normalized : Vector3.forward) * .77f;
                    }
                }
                p.y = 0;
            }
            var correction = p - feet;
            if (correction.sqrMagnitude > .0000005f) rig.position += correction;
            if (area == R2Area.Hall) travel.FollowHallWalk(p);
            lastFeet = p;
            lastArea = area;
            anchored = true;
        }

        bool TryConstrainApproach(ref Vector3 p)
        {
            bool walking = anchored && lastArea == R2Area.Hall;
            bool below = (walking ? lastFeet.y : p.y) < -.001f;
            bool onStairs = walking && lastFeet.z > Bottom && lastFeet.z < TerraceEdge;
            if (onStairs) p.x = Mathf.Clamp(p.x, -StairHalfWidth, StairHalfWidth);
            bool center = Mathf.Abs(p.x) <= StairHalfWidth;
            if (!below && (!center || p.z >= TerraceEdge)) return false;

            p.x = Mathf.Clamp(p.x, -8.64f, 8.64f);
            p.z = Mathf.Clamp(p.z, door.position.z + .44f, center ? TerraceEdge : Bottom);
            // A continuous foot height avoids four abrupt head jumps in VR.
            p.y = Mathf.Lerp(door.position.y, 0, Mathf.InverseLerp(Bottom, Top, p.z));
            if (p.x < -.28f && p.x > -1.16f && p.z < door.position.z + 1.85f)
                p.x = -.28f;
            return true;
        }
    }
}
