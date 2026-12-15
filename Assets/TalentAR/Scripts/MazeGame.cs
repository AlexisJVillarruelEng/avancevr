using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Maze (spatial planning): random DFS maze, easy 10 x 7 and hard 18 x 12. Tilt the sheet to roll the ball
    /// from the bottom-left corner to the green goal at the top-right. Score = 100 x min(1, ideal / time).
    /// </summary>
    public class MazeGame : MiniGame
    {
        static readonly Vector2Int[] Sizes = { new Vector2Int(10, 7), new Vector2Int(18, 12) };

        MazeGrid maze;
        BallController ball;
        Vec2 goal;
        float idealSeconds;

        public override GameId Id => GameId.Maze;
        public override int LevelCount => Sizes.Length;
        public override float BoardSize => Sizes[Mathf.Clamp(Level, 0, Sizes.Length - 1)].x;
        public override float BoardDepth => Sizes[Mathf.Clamp(Level, 0, Sizes.Length - 1)].y;
        public float IdealSeconds => idealSeconds;

        public override string Status => $"{Elapsed:0.0} s";

        protected override void Build(int level, int seed)
        {
            var size = Sizes[level];
            maze = MazeGrid.Generate(size.x, size.y, seed);
            var start = new Cell(0, 0);
            var end = new Cell(size.x - 1, size.y - 1);
            idealSeconds = Scoring.IdealTime(maze.ShortestPath(start, end).Count);

            var walls = MazeGenerator.Build(maze, Board, Visuals.MazeWall, Visuals.Floor);
            goal = maze.CellCenter(end);
            MazeGenerator.AddGoal(Board, goal);
            ball = BallController.Create(Board, maze.CellCenter(start));
            ball.Walls = walls;
        }

        protected override void Tick(float dt)
        {
            ball.Step(Tilt.SlopeVec, dt);
            if ((ball.Position - goal).Length < 0.35f)
                Finish(Scoring.Maze(idealSeconds, Elapsed));
        }
    }
}
