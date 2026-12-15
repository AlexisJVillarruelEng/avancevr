using System;
using System.Collections.Generic;

namespace TalentAR.Core
{
    /// <summary>
    /// Original TalentAR grid map for the Pac-Man mini game.
    /// '#' wall, '.' pellet, ' ' empty corridor, 'P' player start, 'G' ghost start.
    /// Row 0 of <see cref="Layout"/> is the top of the sheet (+Z).
    /// </summary>
    public sealed class PacmanBoard
    {
        public static readonly string[] Layout =
        {
            "#####################",
            "#.........#.........#",
            "#.###.###.#.###.###.#",
            "#......... .........#",
            "#.###.#.#####.#.###.#",
            "#.....#...#...#.....#",
            "#####.###.#.###.#####",
            "#.....#       #.....#",
            "#.###.#.##G##.#.###.#",
            "#.#...#.#GGG#.#...#.#",
            "#.#.#.#.#####.#.#.#.#",
            "#...#           #...#",
            "###.#.#########.#.###",
            "#......   P   ......#",
            "#.###.###.#.###.###.#",
            "#...#..       ..#...#",
            "###.#.#.#####.#.#.###",
            "#.....#...#...#.....#",
            "#.#######.#.#######.#",
            "#........ . ........#",
            "#####################",
        };

        public const int ExpectedPellets = 183;

        public int Cols { get; }
        public int Rows { get; }
        public Cell PlayerStart { get; }
        public List<Cell> GhostStarts { get; } = new List<Cell>();
        public List<Cell> Pellets { get; } = new List<Cell>();

        readonly bool[,] wall;

        public PacmanBoard() : this(Layout) { }

        public PacmanBoard(string[] layout)
        {
            Rows = layout.Length;
            Cols = layout[0].Length;
            wall = new bool[Cols, Rows];
            for (int line = 0; line < Rows; line++)
            {
                if (layout[line].Length != Cols) throw new ArgumentException($"Row {line} has a different width.");
                int row = Rows - 1 - line; // flip so row grows towards +Z
                for (int col = 0; col < Cols; col++)
                {
                    var cell = new Cell(col, row);
                    switch (layout[line][col])
                    {
                        case '#': wall[col, row] = true; break;
                        case '.': Pellets.Add(cell); break;
                        case 'P': PlayerStart = cell; break;
                        case 'G': GhostStarts.Add(cell); break;
                    }
                }
            }
        }

        public bool IsWall(Cell c) => c.Col < 0 || c.Row < 0 || c.Col >= Cols || c.Row >= Rows || wall[c.Col, c.Row];

        public bool CanMove(Cell c, Direction d) => !IsWall(MazeGrid.Step(c, d));

        /// <summary>Cell center in board-local units (origin at board center, 1 unit per cell).</summary>
        public Vec2 CellCenter(Cell c) => new Vec2(c.Col - Cols / 2f + 0.5f, c.Row - Rows / 2f + 0.5f);

        /// <summary>
        /// Ghost choice at an intersection: the open direction (no U-turn unless it is a dead end)
        /// that brings it closest to <paramref name="target"/>.
        /// </summary>
        public Direction ChooseDirection(Cell from, Direction current, Cell target, Random random = null)
        {
            var options = new List<Direction>(4);
            for (int d = 0; d < 4; d++)
            {
                var dir = (Direction)d;
                if (dir == MazeGrid.Opposite(current)) continue;
                if (CanMove(from, dir)) options.Add(dir);
            }
            if (options.Count == 0) return MazeGrid.Opposite(current);
            if (random != null) return options[random.Next(options.Count)];

            var best = options[0];
            int bestDist = int.MaxValue;
            foreach (var dir in options)
            {
                var n = MazeGrid.Step(from, dir);
                int dist = (n.Col - target.Col) * (n.Col - target.Col) + (n.Row - target.Row) * (n.Row - target.Row);
                if (dist < bestDist) { bestDist = dist; best = dir; }
            }
            return best;
        }
    }
}
