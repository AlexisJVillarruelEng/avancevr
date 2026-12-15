using System.Collections.Generic;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Pac-Man (decisions under pressure): 183 pellets, 3 lives and 4 chasing ghosts on an original grid map.
    /// Tilting the sheet picks the direction; Pac-Man moves on the grid and turns at intersections.
    /// Score = 60 x share of pellets + 40 x speed (speed only if every pellet was eaten).
    /// </summary>
    public class PacmanGame : MiniGame
    {
        public const int StartLives = 3;
        public const float TimeLimitSeconds = 180f;
        const float PlayerSpeed = 4.2f;      // cells per second
        const float GhostSpeed = 3.4f;
        const float TurnSlope = 0.07f;       // ~4 degrees of tilt to steer
        const float HitDistance = 0.6f;
        const float RespawnGrace = 1.5f;
        static readonly float[] GhostRelease = { 0f, 2.5f, 5f, 7.5f };
        static readonly Color[] GhostColors = { Visuals.Hex("FF3B3B"), Visuals.Hex("FF9BE8"), Visuals.Hex("36E7FF"), Visuals.Hex("FFB347") };

        /// <summary>Entity that moves cell to cell: position = center(cell) + dir * progress.</summary>
        sealed class Mover
        {
            public Cell Cell;
            public Direction Dir;
            public float Progress;      // 0..1 towards the next cell
            public bool Moving;
            public Transform Transform;

            public Vec2 Position(PacmanBoard b)
            {
                var c = b.CellCenter(Cell);
                if (!Moving || Progress <= 0f) return c;
                var n = b.CellCenter(MazeGrid.Step(Cell, Dir));
                return c + (n - c) * Progress;
            }
        }

        PacmanBoard board;
        Mover player;
        readonly List<Mover> ghosts = new List<Mover>();
        readonly Dictionary<Cell, GameObject> pellets = new Dictionary<Cell, GameObject>();
        System.Random rng;
        Direction wanted;
        float sinceRespawn;
        float graceTimer;

        public int Lives { get; private set; }
        public int Eaten { get; private set; }
        public int TotalPellets => board != null ? board.Pellets.Count : PacmanBoard.ExpectedPellets;

        public override GameId Id => GameId.Pacman;
        public override int LevelCount => 1;
        public override float BoardSize => board != null ? board.Cols : 21f;
        public override float BoardDepth => board != null ? board.Rows : BoardSize;

        public override string Status =>
            $"{Eaten}/{TotalPellets} pellets  ·  lives {Mathf.Max(0, Lives)}  ·  {Mathf.Max(0f, TimeLimitSeconds - Elapsed):0} s left";

        protected override void Build(int level, int seed)
        {
            board = new PacmanBoard();
            rng = new System.Random(seed);
            Lives = StartLives;
            Eaten = 0;
            pellets.Clear();
            ghosts.Clear();

            Visuals.Prim(PrimitiveType.Cube, Board, "Floor", Visuals.FloorDark,
                new Vector3(0f, -0.05f, 0f), new Vector3(board.Cols, 0.1f, board.Rows));

            // walls: merge horizontal runs of '#' into single boxes
            var walls = Visuals.Group(Board, "Walls");
            for (int r = 0; r < board.Rows; r++)
            {
                int run = -1;
                for (int c = 0; c <= board.Cols; c++)
                {
                    bool wall = c < board.Cols && board.IsWall(new Cell(c, r));
                    if (wall && run < 0) run = c;
                    if (!wall && run >= 0)
                    {
                        var a = board.CellCenter(new Cell(run, r));
                        var b = board.CellCenter(new Cell(c - 1, r));
                        Visuals.Prim(PrimitiveType.Cube, walls, "Wall", Visuals.PacmanWall,
                            new Vector3((a.X + b.X) / 2f, 0.25f, a.Z), new Vector3(c - run, 0.5f, 0.9f));
                        run = -1;
                    }
                }
            }

            var pelletGroup = Visuals.Group(Board, "Pellets");
            foreach (var cell in board.Pellets)
                pellets[cell] = Visuals.Prim(PrimitiveType.Sphere, pelletGroup, "Pellet", Visuals.Hex("FFE8B8"),
                    Visuals.ToLocal(board.CellCenter(cell), 0.15f), Vector3.one * 0.2f);

            player = new Mover
            {
                Transform = Visuals.Prim(PrimitiveType.Sphere, Board, "PacMan", Visuals.PacmanYellow,
                    Vector3.zero, Vector3.one * 0.8f).transform,
            };
            for (int i = 0; i < board.GhostStarts.Count; i++)
            {
                var g = Visuals.Group(Board, "Ghost" + i);
                Visuals.Prim(PrimitiveType.Capsule, g, "Body", GhostColors[i % GhostColors.Length],
                    new Vector3(0f, 0.4f, 0f), new Vector3(0.75f, 0.4f, 0.75f));
                ghosts.Add(new Mover { Transform = g });
            }
            ResetPositions();
        }

        void ResetPositions()
        {
            player.Cell = board.PlayerStart;
            player.Dir = Direction.West;
            player.Progress = 0f;
            player.Moving = false;
            wanted = Direction.West;
            for (int i = 0; i < ghosts.Count; i++)
            {
                ghosts[i].Cell = board.GhostStarts[i];
                ghosts[i].Dir = Direction.North;
                ghosts[i].Progress = 0f;
                ghosts[i].Moving = false;
            }
            sinceRespawn = 0f;
            UpdateTransforms();
        }

        protected override void Tick(float dt)
        {
            if (Elapsed >= TimeLimitSeconds) { End(); return; }

            sinceRespawn += dt;
            if (graceTimer > 0f) graceTimer -= dt;

            ReadSteering();
            MovePlayer(dt);
            for (int i = 0; i < ghosts.Count; i++)
                if (sinceRespawn >= GhostRelease[i % GhostRelease.Length]) MoveGhost(i, dt);
            UpdateTransforms();

            if (Eaten >= TotalPellets) { End(); return; }

            if (graceTimer <= 0f)
            {
                var p = player.Position(board);
                foreach (var g in ghosts)
                {
                    if ((g.Position(board) - p).Length >= HitDistance) continue;
                    Lives--;
                    if (Lives <= 0) { End(); return; }
                    graceTimer = RespawnGrace;
                    ResetPositions();
                    break;
                }
            }
        }

        void End() => Finish(Scoring.Pacman(Eaten, TotalPellets, Elapsed));

        void ReadSteering()
        {
            var s = Tilt.Slope;
            if (Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)) < TurnSlope) return;
            wanted = Mathf.Abs(s.x) > Mathf.Abs(s.y)
                ? (s.x > 0f ? Direction.East : Direction.West)
                : (s.y > 0f ? Direction.North : Direction.South);
        }

        void MovePlayer(float dt)
        {
            // instant U-turn between cells
            if (player.Moving && wanted == MazeGrid.Opposite(player.Dir))
            {
                player.Cell = MazeGrid.Step(player.Cell, player.Dir);
                player.Dir = wanted;
                player.Progress = 1f - player.Progress;
            }

            if (!player.Moving)
            {
                if (board.CanMove(player.Cell, wanted)) { player.Dir = wanted; player.Moving = true; }
                else if (board.CanMove(player.Cell, player.Dir)) player.Moving = true;
                else return;
            }

            player.Progress += PlayerSpeed * dt;
            while (player.Progress >= 1f)
            {
                player.Progress -= 1f;
                player.Cell = MazeGrid.Step(player.Cell, player.Dir);
                Eat(player.Cell);

                // at the cell center: turn if the wanted way is open, stop at walls
                if (board.CanMove(player.Cell, wanted)) player.Dir = wanted;
                else if (!board.CanMove(player.Cell, player.Dir))
                {
                    player.Progress = 0f;
                    player.Moving = false;
                    break;
                }
            }
        }

        void Eat(Cell cell)
        {
            if (!pellets.TryGetValue(cell, out var go) || go == null || !go.activeSelf) return;
            go.SetActive(false);
            Eaten++;
        }

        void MoveGhost(int i, float dt)
        {
            var g = ghosts[i];
            if (!g.Moving)
            {
                g.Dir = board.ChooseDirection(g.Cell, g.Dir, GhostTarget(i), i == 2 ? rng : null);
                g.Moving = board.CanMove(g.Cell, g.Dir);
                if (!g.Moving) return;
            }

            g.Progress += GhostSpeed * dt;
            while (g.Progress >= 1f)
            {
                g.Progress -= 1f;
                g.Cell = MazeGrid.Step(g.Cell, g.Dir);
                g.Dir = board.ChooseDirection(g.Cell, g.Dir, GhostTarget(i), i == 2 ? rng : null);
                if (!board.CanMove(g.Cell, g.Dir)) { g.Progress = 0f; g.Moving = false; break; }
            }
        }

        /// <summary>Four personalities so ghosts do not stack: chaser, ambusher, wanderer, shy.</summary>
        Cell GhostTarget(int i)
        {
            var p = player.Cell;
            switch (i)
            {
                case 0: return p;
                case 1:
                    var ahead = p;
                    for (int k = 0; k < 4; k++) ahead = MazeGrid.Step(ahead, player.Dir);
                    return ahead;
                case 3:
                    var g = ghosts[3].Cell;
                    int d = Mathf.Abs(g.Col - p.Col) + Mathf.Abs(g.Row - p.Row);
                    return d > 6 ? p : new Cell(1, 1);
                default: return p; // ghost 2 moves randomly (handled by passing rng)
            }
        }

        void UpdateTransforms()
        {
            player.Transform.localPosition = Visuals.ToLocal(player.Position(board), 0.4f);
            // blink while invulnerable after losing a life
            player.Transform.gameObject.SetActive(graceTimer <= 0f || Mathf.Repeat(graceTimer * 8f, 1f) > 0.4f);
            foreach (var g in ghosts) g.Transform.localPosition = Visuals.ToLocal(g.Position(board), 0f);
        }
    }
}
