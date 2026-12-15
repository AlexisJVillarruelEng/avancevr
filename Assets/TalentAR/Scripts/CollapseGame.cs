using System.Collections.Generic;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Collapse (speed under a time limit): reach the center of an orange maze while the floor falls ring by ring
    /// from the outside in. Fall times come from BFS (see <see cref="CollapsePlan"/>).
    /// Score = 100 x min(1, ideal / time) - 15 x falls.
    /// </summary>
    public class CollapseGame : MiniGame
    {
        static readonly int[] Sizes = { 9, 13 };
        const float WarningSeconds = 1.5f;
        const float DropSeconds = 0.7f;

        sealed class Piece
        {
            public Transform Transform;
            public Renderer Renderer;
            public Color BaseColor;
            public int Ring;
            public bool Fallen;
            public float FallTimer;
        }

        CollapsePlan plan;
        BallController ball;
        Vec2 goal;
        readonly List<Piece> tiles = new List<Piece>();
        readonly List<Piece> wallPieces = new List<Piece>();
        readonly List<Box2> wallBoxes = new List<Box2>();
        readonly List<int> wallRings = new List<int>();
        readonly List<Box2> standingWalls = new List<Box2>();
        Piece[,] tileAt;
        int fallenRings;
        float dropTimer;
        public int Falls { get; private set; }

        public override GameId Id => GameId.Collapse;
        public override int LevelCount => Sizes.Length;
        public override float BoardSize => plan != null ? plan.Maze.Cols : Sizes[0];

        public override string Status
        {
            get
            {
                string s = $"{Elapsed:0.0} s";
                float next = plan != null ? plan.NextFallIn(Elapsed) : -1f;
                if (next >= 0f) s += $"  ·  collapse in {Mathf.CeilToInt(next)}s";
                if (Falls > 0) s += $"  ·  falls {Falls}";
                return s;
            }
        }

        protected override void Build(int level, int seed)
        {
            plan = new CollapsePlan(Sizes[level], seed);
            var maze = plan.Maze;
            tiles.Clear(); wallPieces.Clear(); wallBoxes.Clear(); wallRings.Clear();
            Falls = 0; fallenRings = 0; dropTimer = 0f;

            // floor tiles, one per cell, so each ring can fall on its own
            var floor = Visuals.Group(Board, "Tiles");
            tileAt = new Piece[maze.Cols, maze.Rows];
            for (int c = 0; c < maze.Cols; c++)
                for (int r = 0; r < maze.Rows; r++)
                {
                    var cell = new Cell(c, r);
                    int ring = plan.Ring(cell);
                    var color = ring % 2 == 0 ? Visuals.Floor : Color.Lerp(Visuals.Floor, Color.black, 0.25f);
                    var go = Visuals.Prim(PrimitiveType.Cube, floor, "Tile", color,
                        Visuals.ToLocal(maze.CellCenter(cell), -0.05f), new Vector3(0.97f, 0.1f, 0.97f));
                    var renderer = go.GetComponent<Renderer>();
                    renderer.sharedMaterial = Visuals.UniqueMat(color);
                    var piece = new Piece { Transform = go.transform, Renderer = renderer, BaseColor = color, Ring = ring };
                    tiles.Add(piece);
                    tileAt[c, r] = piece;
                }

            // walls per cell side; a wall belongs to the outer of its two cells so it falls with that ring
            var walls = Visuals.Group(Board, "Walls");
            float ox = -maze.Cols / 2f, oz = -maze.Rows / 2f, h = MazeGenerator.WallThickness / 2f;
            for (int c = 0; c < maze.Cols; c++)
                for (int r = 0; r < maze.Rows; r++)
                {
                    var cell = new Cell(c, r);
                    if (maze.HasWall(cell, Direction.South))
                        AddWall(walls, new Box2(ox + c - h, oz + r - h, ox + c + 1 + h, oz + r + h), cell, new Cell(c, r - 1));
                    if (maze.HasWall(cell, Direction.West))
                        AddWall(walls, new Box2(ox + c - h, oz + r - h, ox + c + h, oz + r + 1 + h), cell, new Cell(c - 1, r));
                    if (r == maze.Rows - 1 && maze.HasWall(cell, Direction.North))
                        AddWall(walls, new Box2(ox + c - h, oz + r + 1 - h, ox + c + 1 + h, oz + r + 1 + h), cell, cell);
                    if (c == maze.Cols - 1 && maze.HasWall(cell, Direction.East))
                        AddWall(walls, new Box2(ox + c + 1 - h, oz + r - h, ox + c + 1 + h, oz + r + 1 + h), cell, cell);
                }

            goal = maze.CellCenter(plan.Goal);
            MazeGenerator.AddGoal(Board, goal);
            ball = BallController.Create(Board, maze.CellCenter(plan.Start));
            RefreshStandingWalls();
        }

        void AddWall(Transform parent, Box2 box, Cell a, Cell b)
        {
            int ring = plan.Maze.InBounds(b) ? Mathf.Max(plan.Ring(a), plan.Ring(b)) : plan.Ring(a);
            var go = MazeGenerator.AddWall(parent, box, Visuals.CollapseOrange);
            wallBoxes.Add(box);
            wallRings.Add(ring);
            wallPieces.Add(new Piece { Transform = go.transform, Renderer = go.GetComponent<Renderer>(), BaseColor = Visuals.CollapseOrange, Ring = ring });
        }

        void RefreshStandingWalls()
        {
            standingWalls.Clear();
            for (int i = 0; i < wallBoxes.Count; i++)
                if (Elapsed < plan.RingFallTimes[wallRings[i]]) standingWalls.Add(wallBoxes[i]);
            ball.Walls = standingWalls;
        }

        int CountFallenRings()
        {
            int n = 0;
            for (int k = 1; k < plan.RingCount; k++) if (Elapsed >= plan.RingFallTimes[k]) n++;
            return n;
        }

        protected override void Tick(float dt)
        {
            int fallen = CountFallenRings();
            if (fallen != fallenRings)
            {
                fallenRings = fallen;
                RefreshStandingWalls();
            }
            AnimatePieces(tiles, dt, blink: true);
            AnimatePieces(wallPieces, dt, blink: false);

            if (dropTimer > 0f)
            {
                // ball is falling: sink it, then respawn on the first standing cell towards the goal
                dropTimer -= dt;
                ball.transform.localPosition += Vector3.down * (dt * 4f);
                if (dropTimer <= 0f)
                {
                    var cell = plan.RespawnCell(plan.Maze.CellAt(ball.Position), Elapsed);
                    ball.Teleport(plan.Maze.CellCenter(cell));
                }
                return;
            }

            ball.Step(Tilt.SlopeVec, dt);

            if ((ball.Position - goal).Length < 0.35f)
            {
                Finish(Scoring.Collapse(plan.IdealSeconds, Elapsed, Falls));
                return;
            }

            if (plan.HasFallen(plan.Maze.CellAt(ball.Position), Elapsed))
            {
                Falls++;
                dropTimer = DropSeconds;
            }
        }

        void AnimatePieces(List<Piece> pieces, float dt, bool blink)
        {
            foreach (var p in pieces)
            {
                if (p.Ring == 0) continue;
                float fallAt = plan.RingFallTimes[p.Ring];
                float timeLeft = fallAt - Elapsed;

                if (!p.Fallen && timeLeft <= 0f) p.Fallen = true;

                if (p.Fallen)
                {
                    if (!p.Transform.gameObject.activeSelf) continue;
                    p.FallTimer += dt;
                    p.Transform.localPosition += Vector3.down * (p.FallTimer * 9f * dt);
                    if (p.FallTimer > 1.2f) p.Transform.gameObject.SetActive(false);
                }
                else if (blink && timeLeft <= WarningSeconds)
                {
                    // tiles blink red before falling (each tile has its own material)
                    bool on = Mathf.Repeat(timeLeft * 6f, 1f) > 0.5f;
                    p.Renderer.sharedMaterial.color = on ? Visuals.Warning : p.BaseColor;
                }
            }
        }
    }
}
