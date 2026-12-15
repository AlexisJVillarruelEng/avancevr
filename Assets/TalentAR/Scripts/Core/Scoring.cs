using System;

namespace TalentAR.Core
{
    public enum GameId { Maze = 0, Pacman = 1, Collapse = 2 }

    /// <summary>All scores are 0-100 so the three games are comparable.</summary>
    public static class Scoring
    {
        public const float ReferenceSpeedCellsPerSecond = 1.5f;
        public const float IdealTimeMarginSeconds = 3f;
        public const float CollapseFallPenalty = 15f;
        public const float PacmanReferenceSeconds = 90f;

        /// <summary>Ideal time = cells on the shortest path / 1.5 + 3 s.</summary>
        public static float IdealTime(int pathCells) =>
            Math.Max(0, pathCells) / ReferenceSpeedCellsPerSecond + IdealTimeMarginSeconds;

        /// <summary>Maze: 100 x min(1, ideal / time).</summary>
        public static float Maze(float idealSeconds, float elapsedSeconds) =>
            Clamp100(100f * TimeRatio(idealSeconds, elapsedSeconds));

        /// <summary>Collapse: 100 x min(1, ideal / time) - 15 x falls.</summary>
        public static float Collapse(float idealSeconds, float elapsedSeconds, int falls) =>
            Clamp100(100f * TimeRatio(idealSeconds, elapsedSeconds) - CollapseFallPenalty * Math.Max(0, falls));

        /// <summary>
        /// Pac-Man: 60 x share of pellets eaten + 40 x speed. Speed only counts when every pellet was eaten:
        /// min(1, 90 s / time).
        /// </summary>
        public static float Pacman(int eaten, int total, float elapsedSeconds)
        {
            if (total <= 0) return 0f;
            float share = Math.Clamp((float)eaten / total, 0f, 1f);
            float speed = eaten >= total ? TimeRatio(PacmanReferenceSeconds, elapsedSeconds) : 0f;
            return Clamp100(60f * share + 40f * speed);
        }

        /// <summary>Attempt score of a two-level game = average of both levels.</summary>
        public static float TwoLevels(float easy, float hard) => Clamp100((easy + hard) / 2f);

        public static int Round(float score) => (int)Math.Round(Clamp100(score), MidpointRounding.AwayFromZero);

        static float TimeRatio(float ideal, float elapsed)
        {
            if (elapsed <= 0f) return 1f;
            return Math.Min(1f, ideal / elapsed);
        }

        static float Clamp100(float v) => float.IsNaN(v) ? 0f : Math.Clamp(v, 0f, 100f);
    }
}
