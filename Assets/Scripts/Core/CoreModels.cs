// Assets/Scripts/Core/CoreModels.cs
// Core-only port (Unity-free) from your JS engine constants + note model.
// Source anchors (JS snippet provided by you):
// - HIT_WINDOWS_BY_DIFF / getHitWindows(): "HIT_WINDOWS_BY_DIFF" block
// - APPROACH_BY_DIFF / applyDifficulty(): "APPROACH_BY_DIFF" block
// - MIN_NOTE_GAP_BY_DIFF / getMinNoteGap(): "MIN_NOTE_GAP_BY_DIFF" block

using System;
using System.Collections.Generic;

namespace ProjectBeats.Core
{
    public enum Difficulty { Easy, Normal, Hard, Extreme }

    public readonly record struct HitWindows(float Perfect, float Good, float Safe, float Sad, float Miss);

    public static class DiffTables
    {
        // JS: APPROACH_BY_DIFF
        public static float ApproachSeconds(Difficulty d) => d switch
        {
            Difficulty.Easy => 3.2f,
            Difficulty.Normal => 2.8f,
            Difficulty.Hard => 2.4f,
            Difficulty.Extreme => 2.0f,
            _ => 2.8f
        };

        // JS: HIT_WINDOWS_BY_DIFF
        public static HitWindows Windows(Difficulty d) => d switch
        {
            Difficulty.Easy    => new HitWindows(0.11f, 0.25f, 0.34f, 0.42f, 0.50f),
            Difficulty.Normal  => new HitWindows(0.08f, 0.18f, 0.26f, 0.33f, 0.40f),
            Difficulty.Hard    => new HitWindows(0.065f,0.15f, 0.22f, 0.28f, 0.34f),
            Difficulty.Extreme => new HitWindows(0.055f,0.13f, 0.19f, 0.25f, 0.30f),
            _ => new HitWindows(0.08f,0.18f,0.26f,0.33f,0.40f),
        };

        // JS: MIN_NOTE_GAP_BY_DIFF
        public static double MinNoteGapSeconds(Difficulty d) => d switch
        {
            Difficulty.Easy => 0.28,
            Difficulty.Normal => 0.22,
            Difficulty.Hard => 0.18,
            Difficulty.Extreme => 0.14,
            _ => 0.22
        };

        // JS: MAX_ALIVE_PER_LANE_BY_DIFF (used for generation heuristics)
        public static int MaxAlivePerLane(Difficulty d) => d switch
        {
            Difficulty.Easy => 1,
            Difficulty.Normal => 1,
            Difficulty.Hard => 2,
            Difficulty.Extreme => 3,
            _ => 1
        };
    }

    public enum JudgementLabel { PERFECT, COOL, FINE, SAD, MISS }

    public readonly record struct NoteEvent(int Lane, double TimeSeconds, int Seq);

    public sealed class Chart
    {
        public List<NoteEvent> Notes { get; } = new();
    }

    public sealed class EngineConfig
    {
        public int LaneCount { get; init; } = 4;
        public Difficulty Difficulty { get; init; } = Difficulty.Normal;
        public int Seed { get; init; } = 1337;

        // Required for fallback beat grid / note spacing logic
        public float Bpm { get; init; } = 120f;
    }
}
