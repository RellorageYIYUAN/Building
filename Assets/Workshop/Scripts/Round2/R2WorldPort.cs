using System;

namespace Workshop.Round2
{
    // The R2 v1 surface R2Flow needs from A's world. R2WorldPort forwards it verbatim; the offline sandbox implements it.
    public interface IR2WorldPort
    {
        R2Area Area { get; }
        // Live read-only state from A's world, read again whenever the panel binds or rebinds.
        bool GateOpen { get; }
        bool TravelBusy { get; }

        void SetDesk(R2Desk mode);
        void SetSeparation(float value01);
        void SetTimeOfDay(float value01);
        bool TryTravel(R2Area destination);
        void SetInspectionFault(bool missingBracket);
        void MarkDifference(string partId);
        void ResetForRace();
        void BeginRaceBuild();

        event Action<R2Area> Arrived;
        event Action<R2Area> TravelFailed;
        event Action<bool> GatePassable;
        event Action<R2Station, string> Selected;
        event Action<int, int, int, int> ProgressChanged;
        event Action<float> Completed;
        event Action ResetPerformed;
    }

    // Thin pass-through to A's single R2World. It keeps no state and never raises events on its own.
    public sealed class R2WorldPort : IR2WorldPort
    {
        readonly R2World world;
        public R2WorldPort(R2World world) => this.world = world ?? throw new ArgumentNullException(nameof(world));

        public R2Area Area => world.Area;
        public bool GateOpen => world.GateOpen;
        public bool TravelBusy => world.TravelBusy;

        public void SetDesk(R2Desk mode) => world.SetDesk(mode);
        public void SetSeparation(float value01) => world.SetSeparation(value01);
        public void SetTimeOfDay(float value01) => world.SetTimeOfDay(value01);
        public bool TryTravel(R2Area destination) => world.TryTravel(destination);
        public void SetInspectionFault(bool missingBracket) => world.SetInspectionFault(missingBracket);
        public void MarkDifference(string partId) => world.MarkDifference(partId);
        public void ResetForRace() => world.ResetForRace();
        public void BeginRaceBuild() => world.BeginRaceBuild();

        public event Action<R2Area> Arrived { add => world.Arrived += value; remove => world.Arrived -= value; }
        public event Action<R2Area> TravelFailed { add => world.TravelFailed += value; remove => world.TravelFailed -= value; }
        public event Action<bool> GatePassable { add => world.GatePassable += value; remove => world.GatePassable -= value; }
        public event Action<R2Station, string> Selected { add => world.Selected += value; remove => world.Selected -= value; }
        public event Action<int, int, int, int> ProgressChanged { add => world.ProgressChanged += value; remove => world.ProgressChanged -= value; }
        public event Action<float> Completed { add => world.Completed += value; remove => world.Completed -= value; }
        public event Action ResetPerformed { add => world.ResetPerformed += value; remove => world.ResetPerformed -= value; }
    }
}
