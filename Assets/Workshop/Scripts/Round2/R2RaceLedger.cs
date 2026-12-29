using System;
using System.Globalization;

namespace Workshop.Round2
{
    // Personal best for this application run: tenths of a second first, fewer hints second, exact ties keep the old record.
    public sealed class R2RaceLedger
    {
        public bool HasBest { get; private set; }
        public int BestTicks { get; private set; }
        public int BestHints { get; private set; }

        // Rounds the raw BuildManager elapsed value to tenths: floor(elapsedSeconds * 10 + 0.5).
        public static int ToTicks(float elapsedSeconds)
        {
            double seconds = elapsedSeconds > 0f ? elapsedSeconds : 0f;
            return (int)Math.Floor(seconds * 10.0 + 0.5);
        }

        public static string FormatTicks(int ticks)
        {
            if (ticks < 0) ticks = 0;
            return (ticks / 10).ToString(CultureInfo.InvariantCulture) + "." +
                   (ticks % 10).ToString(CultureInfo.InvariantCulture);
        }

        // Returns true only when a new personal best was written. Withdrawn or cancelled races never reach this method.
        public bool Submit(float elapsedSeconds, int hints)
        {
            int ticks = ToTicks(elapsedSeconds);
            if (hints < 0) hints = 0;
            if (HasBest)
            {
                if (ticks > BestTicks) return false;
                if (ticks == BestTicks && hints >= BestHints) return false;
            }
            HasBest = true;
            BestTicks = ticks;
            BestHints = hints;
            return true;
        }

        public void Clear()
        {
            HasBest = false;
            BestTicks = 0;
            BestHints = 0;
        }
    }
}
