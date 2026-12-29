using System.Collections.Generic;

namespace Workshop.Round2
{
    // In-memory codex for this application run. Ordinary cumulative placements unlock cards; resets and ordinary replays keep them.
    public sealed class R2Codex
    {
        readonly bool[] unlocked = new bool[WorkshopKnowledge.Entries.Length];

        public int Count => UnlockedIndices().Count;

        public bool IsUnlocked(int index) => index >= 0 && index < unlocked.Length && unlocked[index];

        // Feed the cumulative ordinary count (placedTotal) from ProgressChanged. Returns how many new cards opened.
        public int Reach(int placedTotal)
        {
            int opened = 0;
            for (int i = 0; i < unlocked.Length; i++)
            {
                if (unlocked[i] || placedTotal < WorkshopKnowledge.Entries[i].UnlockAt) continue;
                unlocked[i] = true;
                opened++;
            }
            return opened;
        }

        // Only unlocked cards, in stage order. Empty when nothing has been collected.
        public List<int> UnlockedIndices()
        {
            var list = new List<int>(unlocked.Length);
            for (int i = 0; i < unlocked.Length; i++)
                if (unlocked[i]) list.Add(i);
            return list;
        }

        // Independent "switch player" entry only. Ordinary replay and race must never call this.
        public void Clear()
        {
            for (int i = 0; i < unlocked.Length; i++) unlocked[i] = false;
        }
    }
}
