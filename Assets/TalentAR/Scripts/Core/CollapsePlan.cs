using System;
using System.Collections.Generic;

namespace TalentAR.Core
{
    /// <summary>
    /// Collapse level: square maze, ball starts in a corner, goal in the center. The floor falls ring by ring
    /// from the outside in. Fall times come from the BFS shortest path, so a player moving at the reference
    /// speed (times a slack factor) always has a way to reach the center.
    /// </summary>
    public sealed class CollapsePlan
    {
        public MazeGrid Maze { get; }
        public Cell Start { get; }
        public Cell Goal { get; }
        public List<Cell> Path { get; }
        public float IdealSeconds { get; }

        /// <summary>Fall time (seconds since level start) per ring; ring 0 (the goal) never falls.</summary>
        public float[] RingFallTimes { get; }

        public int RingCount => RingFallTimes.Length;

        public CollapsePlan(int size, int seed, float slack = 1.6f, float grace = 4f)
        {
            if (size % 2 == 0) size += 1; // odd size => a single center cell
            Maze = MazeGrid.Generate(size, size, seed);
            Start = new Cell(0, 0);
            Goal = new Cell(size / 2, size / 2);
            Path = Maze.ShortestPath(Start, Goal);
            IdealSeconds = Scoring.IdealTime(Path.Count);

            int rings = size / 2 + 1;
            var raw = new float[rings];
            for (int i = 0; i < Path.Count; i++)
            {
                int ring = Ring(Path[i]);
                // time when a reference player leaves this cell
                float leave = (i + 1) / Scoring.ReferenceSpeedCellsPerSecond;
                raw[ring] = Math.Max(raw[ring], leave * slack + grace);
            }
            for (int k = 1; k < rings; k++)
                if (raw[k] <= 0f) raw[k] = grace; // ring not on the path: falls early is fine, but not instantly

            // outer rings must fall first: fall(k) = max(raw(j)) for j >= k
            RingFallTimes = new float[rings];
            float running = 0f;
            for (int k = rings - 1; k >= 1; k--)
            {
                running = Math.Max(running, raw[k]);
                RingFallTimes[k] = running;
            }
            RingFallTimes[0] = float.PositiveInfinity;
        }

        /// <summary>Chebyshev distance to the center: 0 = goal cell, larger = outer ring.</summary>
        public int Ring(Cell c) => Math.Max(Math.Abs(c.Col - Goal.Col), Math.Abs(c.Row - Goal.Row));

        public bool HasFallen(Cell c, float elapsed) => elapsed >= RingFallTimes[Ring(c)];

        /// <summary>Seconds until the next ring falls, or -1 if none is left.</summary>
        public float NextFallIn(float elapsed)
        {
            float best = float.PositiveInfinity;
            for (int k = 1; k < RingFallTimes.Length; k++)
                if (RingFallTimes[k] > elapsed && RingFallTimes[k] < best) best = RingFallTimes[k];
            return float.IsPositiveInfinity(best) ? -1f : best - elapsed;
        }

        /// <summary>Where to respawn after a fall: first standing cell on the way from the fall cell to the goal.</summary>
        public Cell RespawnCell(Cell fallCell, float elapsed)
        {
            foreach (var c in Maze.ShortestPath(fallCell, Goal))
                if (!HasFallen(c, elapsed)) return c;
            return Goal;
        }
    }
}
