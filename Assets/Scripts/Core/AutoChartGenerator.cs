// Assets/Scripts/Core/AutoChartGenerator.cs
// Core-only chart generation from beatTimes.
// JS anchors:
// - getMinNoteGap(): MIN_NOTE_GAP_BY_DIFF block
// - generateNotes(t): NOTE SPAWN section (generateNotes)
// This port intentionally avoids visuals (patterns/cluster), per your core-only choice.

using System;
using System.Collections.Generic;

namespace ProjectBeats.Core
{
    public static class AutoChartGenerator
    {
        // Smarter lane selection (requested):
        // - Avoid repeating the same lane back-to-back unless forced.
        // - Keep recent lane usage balanced over a rolling window.
        // - Respect a soft per-lane cap over the recent window (not "alive on screen", since this is offline chart gen).
        public static Chart GenerateFromBeatTimes(
            IReadOnlyList<double> beatTimesSeconds,
            EngineConfig cfg)
        {
            if (cfg.LaneCount <= 0) throw new ArgumentOutOfRangeException(nameof(cfg.LaneCount));

            var chart = new Chart();
            var rng = new Random(cfg.Seed);

            double minGap = DiffTables.MinNoteGapSeconds(cfg.Difficulty);
            int softPerLaneCap = Math.Max(1, DiffTables.MaxAlivePerLane(cfg.Difficulty));

            const int historyWindow = 8;
            var recent = new Queue<int>(historyWindow);
            var recentCounts = new int[cfg.LaneCount];

            double lastSpawned = double.NegativeInfinity;
            int seq = 0;
            int lastLane = -1;

            for (int i = 0; i < beatTimesSeconds.Count; i++)
            {
                double bt = beatTimesSeconds[i];

                // avoid nearly-equal beatTimes
                if (bt - lastSpawned < minGap) continue;

                int lane = PickLane(rng, cfg.LaneCount, lastLane, recentCounts, softPerLaneCap);

                chart.Notes.Add(new NoteEvent(lane, bt, seq++));
                lastSpawned = bt;
                lastLane = lane;

                recent.Enqueue(lane);
                recentCounts[lane]++;

                while (recent.Count > historyWindow)
                {
                    int old = recent.Dequeue();
                    recentCounts[old]--;
                }
            }

            return chart;
        }

        private static int PickLane(
            Random rng,
            int laneCount,
            int lastLane,
            int[] recentCounts,
            int softPerLaneCap)
        {
            int min = int.MaxValue;
            for (int i = 0; i < laneCount; i++) min = Math.Min(min, recentCounts[i]);

            var candidates = new List<int>(laneCount);

            // Pass 1: least-used + not lastLane + under cap
            for (int i = 0; i < laneCount; i++)
            {
                if (recentCounts[i] != min) continue;
                if (i == lastLane) continue;
                if (recentCounts[i] >= softPerLaneCap) continue;
                candidates.Add(i);
            }

            // Pass 2: least-used + not lastLane
            if (candidates.Count == 0)
            {
                for (int i = 0; i < laneCount; i++)
                {
                    if (recentCounts[i] != min) continue;
                    if (i == lastLane) continue;
                    candidates.Add(i);
                }
            }

            // Pass 3: least-used
            if (candidates.Count == 0)
            {
                for (int i = 0; i < laneCount; i++)
                    if (recentCounts[i] == min)
                        candidates.Add(i);
            }

            if (candidates.Count == 0) return rng.Next(laneCount);
            return candidates[rng.Next(candidates.Count)];
        }
    }
}
