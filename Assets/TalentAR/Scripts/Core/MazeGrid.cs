using System;
using System.Collections.Generic;

namespace TalentAR.Core
{
    /// <summary>Grid cell coordinate. Column grows to the right (+X), row grows forward (+Z).</summary>
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int Col;
        public int Row;

        public Cell(int col, int row) { Col = col; Row = row; }

        public bool Equals(Cell other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (Col * 397) ^ Row;
        public override string ToString() => $"({Col},{Row})";
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
    }

    public enum Direction { North = 0, East = 1, South = 2, West = 3 }

    /// <summary>
    /// Perfect maze on a rectangular grid: generated with iterative depth-first search (recursive backtracker)
    /// and solved with breadth-first search.
    /// </summary>
    public sealed class MazeGrid
    {
        static readonly int[] DCol = { 0, 1, 0, -1 };
        static readonly int[] DRow = { 1, 0, -1, 0 };

        // wall flags per cell: bit d set => wall on side d
        readonly byte[,] walls;

        public int Cols { get; }
        public int Rows { get; }

        MazeGrid(int cols, int rows)
        {
            if (cols < 2 || rows < 2) throw new ArgumentException("Maze must be at least 2x2.");
            Cols = cols;
            Rows = rows;
            walls = new byte[cols, rows];
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                    walls[c, r] = 0b1111;
        }

        public static MazeGrid Generate(int cols, int rows, int seed)
        {
            var maze = new MazeGrid(cols, rows);
            var rng = new Random(seed);
            var visited = new bool[cols, rows];
            var stack = new Stack<Cell>();
            var start = new Cell(0, 0);
            visited[0, 0] = true;
            stack.Push(start);
            var options = new List<Direction>(4);

            while (stack.Count > 0)
            {
                var cell = stack.Peek();
                options.Clear();
                for (int d = 0; d < 4; d++)
                {
                    var n = Step(cell, (Direction)d);
                    if (maze.InBounds(n) && !visited[n.Col, n.Row]) options.Add((Direction)d);
                }

                if (options.Count == 0) { stack.Pop(); continue; }

                var dir = options[rng.Next(options.Count)];
                var next = Step(cell, dir);
                maze.Carve(cell, dir);
                visited[next.Col, next.Row] = true;
                stack.Push(next);
            }
            return maze;
        }

        public static Cell Step(Cell c, Direction d) => new Cell(c.Col + DCol[(int)d], c.Row + DRow[(int)d]);
        public static Direction Opposite(Direction d) => (Direction)(((int)d + 2) % 4);

        public bool InBounds(Cell c) => c.Col >= 0 && c.Row >= 0 && c.Col < Cols && c.Row < Rows;

        public bool HasWall(Cell c, Direction d) => (walls[c.Col, c.Row] & (1 << (int)d)) != 0;

        public bool CanMove(Cell c, Direction d) => InBounds(c) && !HasWall(c, d) && InBounds(Step(c, d));

        void Carve(Cell c, Direction d)
        {
            var n = Step(c, d);
            walls[c.Col, c.Row] &= (byte)~(1 << (int)d);
            walls[n.Col, n.Row] &= (byte)~(1 << (int)Opposite(d));
        }

        /// <summary>BFS distances (in steps) from <paramref name="from"/>; unreachable cells are -1.</summary>
        public int[,] Distances(Cell from)
        {
            var dist = new int[Cols, Rows];
            for (int c = 0; c < Cols; c++)
                for (int r = 0; r < Rows; r++)
                    dist[c, r] = -1;

            var queue = new Queue<Cell>();
            dist[from.Col, from.Row] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    if (!CanMove(cell, (Direction)d)) continue;
                    var n = Step(cell, (Direction)d);
                    if (dist[n.Col, n.Row] >= 0) continue;
                    dist[n.Col, n.Row] = dist[cell.Col, cell.Row] + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>Shortest path from start to goal, both included.</summary>
        public List<Cell> ShortestPath(Cell start, Cell goal)
        {
            var dist = Distances(goal);
            var path = new List<Cell> { start };
            if (dist[start.Col, start.Row] < 0) return path;

            var cell = start;
            while (cell != goal)
            {
                for (int d = 0; d < 4; d++)
                {
                    if (!CanMove(cell, (Direction)d)) continue;
                    var n = Step(cell, (Direction)d);
                    if (dist[n.Col, n.Row] == dist[cell.Col, cell.Row] - 1) { cell = n; break; }
                }
                path.Add(cell);
            }
            return path;
        }

        /// <summary>
        /// Axis-aligned wall boxes in cell units (maze centered on the origin, 1 unit per cell),
        /// merged into long segments so the renderer and the collision code handle few boxes.
        /// </summary>
        public List<Box2> BuildWallBoxes(float thickness)
        {
            var boxes = new List<Box2>();
            float ox = -Cols / 2f, oz = -Rows / 2f, h = thickness / 2f;

            // horizontal walls: line z = row, spans columns
            for (int r = 0; r <= Rows; r++)
            {
                int runStart = -1;
                for (int c = 0; c <= Cols; c++)
                {
                    bool wall = c < Cols && HorizontalWallBelow(c, r);
                    if (wall && runStart < 0) runStart = c;
                    if (!wall && runStart >= 0)
                    {
                        boxes.Add(new Box2(ox + runStart - h, oz + r - h, ox + c + h, oz + r + h));
                        runStart = -1;
                    }
                }
            }
            // vertical walls: line x = col, spans rows
            for (int c = 0; c <= Cols; c++)
            {
                int runStart = -1;
                for (int r = 0; r <= Rows; r++)
                {
                    bool wall = r < Rows && VerticalWallLeft(c, r);
                    if (wall && runStart < 0) runStart = r;
                    if (!wall && runStart >= 0)
                    {
                        boxes.Add(new Box2(ox + c - h, oz + runStart - h, ox + c + h, oz + r + h));
                        runStart = -1;
                    }
                }
            }
            return boxes;
        }

        // wall on line z=row between cell (c,row-1) and (c,row)
        bool HorizontalWallBelow(int c, int row)
        {
            if (row == 0) return HasWall(new Cell(c, 0), Direction.South);
            return HasWall(new Cell(c, row - 1), Direction.North);
        }

        // wall on line x=col between cell (col-1,r) and (col,r)
        bool VerticalWallLeft(int col, int r)
        {
            if (col == 0) return HasWall(new Cell(0, r), Direction.West);
            return HasWall(new Cell(col - 1, r), Direction.East);
        }

        /// <summary>Center of a cell in maze-local units (origin at maze center).</summary>
        public Vec2 CellCenter(Cell c) => new Vec2(c.Col - Cols / 2f + 0.5f, c.Row - Rows / 2f + 0.5f);

        /// <summary>Cell that contains a maze-local point (clamped to the grid).</summary>
        public Cell CellAt(Vec2 p)
        {
            int col = (int)Math.Floor(p.X + Cols / 2f);
            int row = (int)Math.Floor(p.Z + Rows / 2f);
            return new Cell(Math.Clamp(col, 0, Cols - 1), Math.Clamp(row, 0, Rows - 1));
        }
    }
}
