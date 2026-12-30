using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Workshop.Integration;

namespace Workshop.Round2
{
    // Study and Compare share one reversible path. Reversing mid-move (or restarting
    // Compare in the same frame) never recaptures a transient position as the home.
    [DisallowMultipleComponent]
    public sealed class R2DeskSwap : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float duration = 1.15f;
        [SerializeField] Transform bench, stand, plinth, exhibit, sockets, lamp;
        [SerializeField] Transform assemblyAnchor, displayAnchor;
        [SerializeField] XRSocketInteractor[] seats;

        Vector3 front, rear, pedestalSize, lampOffset;
        Quaternion restYaw;
        float elapsed, goal;
        public bool Moving => elapsed != goal;
        public bool AtFront => elapsed == 1f && goal == 1f;

        public void Configure(WorkshopAssembly owner, Transform desk)
        {
            var yard = owner.transform.Find("Courtyard");
            bench = yard.Find("Workbench");
            stand = yard.Find("Stand");
            plinth = yard.Find("StandPlinth");
            exhibit = desk;
            sockets = owner.transform.Find("Sockets");
            lamp = owner.FinishLight.transform;
            assemblyAnchor = bench.Find("AssemblyAnchor");
            displayAnchor = stand.Find("DisplayAnchor");
            seats = sockets.GetComponentsInChildren<XRSocketInteractor>(true);
        }

        void Awake()
        {
            front = bench.localPosition;
            rear = stand.localPosition;
            restYaw = stand.localRotation;
            pedestalSize = plinth.localScale;
            lampOffset = lamp.localPosition - front;
        }

        public void SetDesk(R2Desk mode)
        {
            goal = mode is R2Desk.Study or R2Desk.Compare ? 1f : 0f;
            if (mode is R2Desk.RaceView or R2Desk.Covered) RestoreNow();
        }

        void OnDisable()
        {
            if (bench && stand && sockets && exhibit && lamp) RestoreNow();
        }

        // A replay or a reset can begin before the return animation has finished.
        public void RestoreNow()
        {
            goal = 0;
            if (elapsed == 0 || !bench || !stand || !sockets || !exhibit || !lamp) return;
            elapsed = 0;
            // The exhibit and the workbench belong to different scene roots.
            // Either can already be destroyed when the scene is unloaded.
            if (!bench || !stand || !plinth || !exhibit || !lamp || !sockets) return;
            Place(0);
        }

        void Update()
        {
            if (!Moving) return;
            elapsed = Mathf.MoveTowards(elapsed, goal, Time.unscaledDeltaTime / Mathf.Max(.1f, duration));
            Place(Mathf.SmoothStep(0, 1, elapsed));
        }

        void Place(float t)
        {
            // Passing lanes in the narrow gap between the two racks and the sign.
            // The furniture briefly contracts as the tables pass each other. Both
            // surfaces return to full size at either end, flush with the paving.
            float scale = Mathf.SmoothStep(1, .55f, Mathf.Min(t, 1 - t) / .30f);
            var work = new Vector3(
                Cubic(front.x, front.x - .85f, rear.x - .65f, rear.x, t),
                front.y,
                Cubic(front.z, front.z + .89f, rear.z - .55f, rear.z, t));
            var display = new Vector3(
                Cubic(rear.x, rear.x - .73f, front.x + .99f, front.x, t),
                Mathf.Lerp(rear.y, front.y, 1 - scale),
                Mathf.SmoothStep(rear.z, front.z, (t - .14f) / .40f));
            var yaw = Quaternion.Slerp(restYaw, bench.localRotation, t);
            bench.localPosition = work;
            bench.localScale = Vector3.one * scale;
            lamp.localPosition = work + lampOffset * scale;
            stand.SetLocalPositionAndRotation(display, yaw);
            stand.localScale = Vector3.one * scale;
            plinth.SetLocalPositionAndRotation(
                new Vector3(display.x, (display.y + front.y) * .5f, display.z), yaw);
            plinth.localScale = pedestalSize * scale;
            exhibit.SetPositionAndRotation(displayAnchor.position, displayAnchor.rotation);
            exhibit.localScale = Vector3.one * scale;

            // The completed building can have swapped pillars. Move the actual
            // selected pair, never a guessed ID, and leave loose pieces alone.
            // Keep the socket and its kinematic body together even across slow
            // frames. XRI also needs the target pose for the next physics step.
            sockets.SetPositionAndRotation(assemblyAnchor.position, assemblyAnchor.rotation);
            foreach (var seat in seats)
            {
                if (!seat || !seat.hasSelection || seat.interactablesSelected[0] is not XRGrabInteractable grab || !grab)
                    continue;
                var target = seat.attachTransform;
                var pose = new Pose(target.position, target.rotation);
                grab.SetTargetPose(pose);
                var body = grab.GetComponent<Rigidbody>();
                body.position = pose.position;
                body.rotation = pose.rotation;
                grab.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
            Physics.SyncTransforms();
        }

        static float Cubic(float a, float b, float c, float d, float t)
        {
            float u = 1 - t;
            return u * u * u * a + 3 * u * t * (u * b + t * c) + t * t * t * d;
        }
    }
}
