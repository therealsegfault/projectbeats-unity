// Assets/Scripts/Core/EngineCore.cs
// Core-only judgement + expiry sweep.
// JS anchors in your snippet:
// - findEarliestLaneNote(): INPUT + LANE PICKING
// - laneIsHittable(): INPUT + LANE PICKING
// - judge(): JUDGEMENT
// - registerHit()/registerMiss(): JUDGEMENT
// - miss sweep in loop(): MAIN LOOP (Miss cleanup)

using System;
using System.Collections.Generic;

namespace ProjectBeats.Core
{
    public sealed class LiveNote
    {
        public int Lane;
        public double TimeSeconds;
        public int Seq;

        public bool Judged;
        public double EffectTimeSeconds;
        public JudgementLabel? Result;

        public LiveNote(NoteEvent e)
        {
            Lane = e.Lane;
            TimeSeconds = e.TimeSeconds;
            Seq = e.Seq;
        }
    }

    public sealed class EngineCore
    {
        private readonly List<LiveNote> _notes = new();
        private readonly int _laneCount;

        public Difficulty Diff { get; private set; } = Difficulty.Normal;

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public double NowSeconds { get; private set; }

        public IReadOnlyList<LiveNote> Notes => _notes;

        public event Action<JudgementLabel, int /*lane*/, int /*deltaScore*/, int /*combo*/>? OnJudge;

        public EngineCore(int laneCount)
        {
            _laneCount = laneCount;
        }

        public void SetDifficulty(Difficulty diff) => Diff = diff;

        public void LoadChart(Chart chart)
        {
            _notes.Clear();
            Score = 0;
            Combo = 0;

            for (int i = 0; i < chart.Notes.Count; i++)
                _notes.Add(new LiveNote(chart.Notes[i]));
        }

        public void Update(double nowSeconds)
        {
            NowSeconds = nowSeconds;

            var w = DiffTables.Windows(Diff);
            for (int i = 0; i < _notes.Count; i++)
            {
                var n = _notes[i];
                if (n.Judged) continue;

                if (nowSeconds > n.TimeSeconds + w.Miss)
                    RegisterMiss(n, nowSeconds);
            }
        }

        public void TryJudgeLane(int lane, double nowSeconds)
        {
            if ((uint)lane >= (uint)_laneCount) return;

            var earliest = FindEarliestLaneNote(lane);
            if (!LaneIsHittable(earliest, nowSeconds)) return;

            Judge(earliest!, nowSeconds);
        }

        // Touch/mouse: closest-in-time hittable note (placeholder; no spatial model in core-only build).
        public void TryJudgeNearest(double nowSeconds)
        {
            var w = DiffTables.Windows(Diff);

            LiveNote? best = null;
            double bestAbs = double.PositiveInfinity;

            for (int i = 0; i < _notes.Count; i++)
            {
                var n = _notes[i];
                if (n.Judged) continue;

                if (nowSeconds < n.TimeSeconds - w.Sad) continue;
                if (nowSeconds > n.TimeSeconds + w.Miss) continue;

                double d = Math.Abs(n.TimeSeconds - nowSeconds);
                if (d < bestAbs)
                {
                    bestAbs = d;
                    best = n;
                }
            }

            if (best == null) return;
            Judge(best, nowSeconds);
        }

        private LiveNote? FindEarliestLaneNote(int lane)
        {
            LiveNote? best = null;
            for (int i = 0; i < _notes.Count; i++)
            {
                var n = _notes[i];
                if (n.Judged) continue;
                if (n.Lane != lane) continue;

                if (best == null) best = n;
                else if (n.TimeSeconds < best.TimeSeconds) best = n;
                else if (n.TimeSeconds == best.TimeSeconds && n.Seq < best.Seq) best = n;
            }
            return best;
        }

        private bool LaneIsHittable(LiveNote? note, double nowSeconds)
        {
            if (note == null) return false;
            var w = DiffTables.Windows(Diff);
            if (nowSeconds < note.TimeSeconds - w.Sad) return false;
            if (nowSeconds > note.TimeSeconds + w.Miss) return false;
            return true;
        }

        private void Judge(LiveNote n, double nowSeconds)
        {
            double d = Math.Abs(n.TimeSeconds - nowSeconds);
            var w = DiffTables.Windows(Diff);

            if (d <= w.Perfect) { RegisterHit(n, nowSeconds, JudgementLabel.PERFECT, 500); return; }
            if (d <= w.Good)    { RegisterHit(n, nowSeconds, JudgementLabel.COOL,    300); return; }
            if (d <= w.Safe)    { RegisterHit(n, nowSeconds, JudgementLabel.FINE,    150); return; }
            if (d <= w.Sad)     { RegisterHit(n, nowSeconds, JudgementLabel.SAD,      50); return; }

            RegisterMiss(n, nowSeconds);
        }

        private void RegisterHit(LiveNote n, double nowSeconds, JudgementLabel label, int baseScore)
        {
            if (n.Judged) return;

            n.Judged = true;
            n.Result = label;
            n.EffectTimeSeconds = nowSeconds;

            Combo++;

            // JS: score += floor(baseScore * (1 + combo*0.03))
            int add = (int)Math.Floor(baseScore * (1.0 + Combo * 0.03));
            Score += add;

            OnJudge?.Invoke(label, n.Lane, add, Combo);
        }

        private void RegisterMiss(LiveNote n, double nowSeconds)
        {
            if (n.Judged) return;

            n.Judged = true;
            n.Result = JudgementLabel.MISS;
            n.EffectTimeSeconds = nowSeconds;

            Combo = 0;
            OnJudge?.Invoke(JudgementLabel.MISS, n.Lane, 0, Combo);
        }
    }
}
