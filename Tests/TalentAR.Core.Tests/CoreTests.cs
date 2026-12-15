using System;
using System.Collections.Generic;
using System.Linq;
using TalentAR.Core;
using Xunit;

public class MazeGridTests
{
    [Theory]
    [InlineData(10, 7, 1)]
    [InlineData(18, 12, 2)]
    [InlineData(13, 13, 3)]
    public void Generated_maze_is_perfect(int cols, int rows, int seed)
    {
        var maze = MazeGrid.Generate(cols, rows, seed);
        var dist = maze.Distances(new Cell(0, 0));

        // every cell reachable
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                Assert.True(dist[c, r] >= 0, $"cell {c},{r} unreachable");

        // perfect maze = spanning tree: passages = cells - 1
        int passages = 0;
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
            {
                if (maze.CanMove(new Cell(c, r), Direction.East)) passages++;
                if (maze.CanMove(new Cell(c, r), Direction.North)) passages++;
            }
        Assert.Equal(cols * rows - 1, passages);
    }

    [Fact]
    public void Same_seed_same_maze_and_different_seed_different_maze()
    {
        var a = MazeGrid.Generate(10, 7, 42).ShortestPath(new Cell(0, 0), new Cell(9, 6));
        var b = MazeGrid.Generate(10, 7, 42).ShortestPath(new Cell(0, 0), new Cell(9, 6));
        Assert.Equal(a, b);
        var differs = Enumerable.Range(1, 10).Any(s =>
            !MazeGrid.Generate(10, 7, s).ShortestPath(new Cell(0, 0), new Cell(9, 6)).SequenceEqual(a));
        Assert.True(differs);
    }

    [Fact]
    public void Shortest_path_is_connected_and_matches_bfs_distance()
    {
        var maze = MazeGrid.Generate(18, 12, 7);
        var start = new Cell(0, 0);
        var goal = new Cell(17, 11);
        var path = maze.ShortestPath(start, goal);

        Assert.Equal(start, path.First());
        Assert.Equal(goal, path.Last());
        Assert.Equal(maze.Distances(start)[17, 11] + 1, path.Count);
        for (int i = 1; i < path.Count; i++)
        {
            var moved = Enumerable.Range(0, 4).Any(d =>
                maze.CanMove(path[i - 1], (Direction)d) && MazeGrid.Step(path[i - 1], (Direction)d) == path[i]);
            Assert.True(moved, $"step {i} crosses a wall");
        }
    }

    [Fact]
    public void Wall_boxes_include_the_outer_border()
    {
        var maze = MazeGrid.Generate(10, 7, 1);
        var boxes = maze.BuildWallBoxes(0.1f);
        Assert.Contains(boxes, b => b.MinZ < -3.5f && b.MaxX - b.MinX > 9.9f); // bottom border, full width
        Assert.Contains(boxes, b => b.MinX < -5f && b.MaxZ - b.MinZ > 6.9f);  // left border, full height
    }

    [Fact]
    public void CellAt_inverts_CellCenter()
    {
        var maze = MazeGrid.Generate(18, 12, 3);
        for (int c = 0; c < 18; c++)
            for (int r = 0; r < 12; r++)
                Assert.Equal(new Cell(c, r), maze.CellAt(maze.CellCenter(new Cell(c, r))));
    }
}

public class BallPhysicsTests
{
    [Fact]
    public void Ball_never_leaves_the_maze_or_crosses_walls()
    {
        var maze = MazeGrid.Generate(10, 7, 5);
        var walls = maze.BuildWallBoxes(0.12f);
        var ball = new BallPhysics();
        ball.Reset(maze.CellCenter(new Cell(0, 0)));
        var rng = new Random(1);
        var tilt = new Vec2(1, 0);
        var reachable = maze.Distances(new Cell(0, 0));
        var current = maze.CellAt(ball.Position);

        for (int frame = 0; frame < 6000; frame++)
        {
            if (frame % 60 == 0) tilt = new Vec2((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1));
            ball.Step(tilt, 1f / 30f, walls);

            Assert.InRange(ball.Position.X, -5f, 5f);
            Assert.InRange(ball.Position.Z, -3.5f, 3.5f);
            var cell = maze.CellAt(ball.Position);
            if (cell != current)
            {
                // moving to a new cell is only legal through an open side
                bool legal = Enumerable.Range(0, 4).Any(d =>
                    maze.CanMove(current, (Direction)d) && MazeGrid.Step(current, (Direction)d) == cell);
                Assert.True(legal, $"frame {frame}: jumped {current} -> {cell}");
                current = cell;
            }
            Assert.True(ball.Velocity.Length <= ball.MaxSpeed + 1e-3f);
        }
    }

    [Fact]
    public void Flat_board_slows_the_ball_down()
    {
        var ball = new BallPhysics();
        ball.Reset(Vec2.Zero);
        ball.Velocity = new Vec2(3, 0);
        for (int i = 0; i < 300; i++) ball.Step(Vec2.Zero, 1f / 60f, null);
        Assert.True(ball.Velocity.Length < 0.1f);
    }
}

public class ScoringTests
{
    [Fact]
    public void Ideal_time_formula() => Assert.Equal(20f / 1.5f + 3f, Scoring.IdealTime(20), 3);

    [Theory]
    [InlineData(10f, 5f, 100f)]
    [InlineData(10f, 10f, 100f)]
    [InlineData(10f, 20f, 50f)]
    [InlineData(10f, 0f, 100f)]
    public void Maze_score(float ideal, float time, float expected) =>
        Assert.Equal(expected, Scoring.Maze(ideal, time), 3);

    [Fact]
    public void Collapse_score_penalizes_falls_and_never_goes_below_zero()
    {
        Assert.Equal(70f, Scoring.Collapse(10f, 10f, 2), 3);
        Assert.Equal(0f, Scoring.Collapse(10f, 100f, 3), 3);
    }

    [Fact]
    public void Pacman_score()
    {
        Assert.Equal(100f, Scoring.Pacman(183, 183, 60f), 3);
        Assert.Equal(60f + 40f * 0.5f, Scoring.Pacman(183, 183, 180f), 3);
        Assert.Equal(60f * 91 / 183, Scoring.Pacman(91, 183, 10f), 3); // half eaten: no speed bonus
        Assert.Equal(0f, Scoring.Pacman(0, 183, 10f), 3);
    }

    [Fact]
    public void Two_levels_average() => Assert.Equal(75f, Scoring.TwoLevels(100f, 50f), 3);
}

public class CollapsePlanTests
{
    [Theory]
    [InlineData(9, 1)]
    [InlineData(13, 2)]
    [InlineData(13, 99)]
    public void Reference_player_always_reaches_the_center(int size, int seed)
    {
        var plan = new CollapsePlan(size, seed);
        Assert.Equal(plan.Goal, plan.Path.Last());
        for (int i = 0; i < plan.Path.Count; i++)
        {
            // a reference-speed player standing on path[i] during [i, i+1]/v must not have the floor fall
            float leave = (i + 1) / Scoring.ReferenceSpeedCellsPerSecond;
            Assert.False(plan.HasFallen(plan.Path[i], leave - 0.01f), $"cell {i} fell too early");
        }
    }

    [Fact]
    public void Outer_rings_fall_first_and_center_never_falls()
    {
        var plan = new CollapsePlan(13, 4);
        for (int k = plan.RingCount - 1; k > 1; k--)
            Assert.True(plan.RingFallTimes[k] <= plan.RingFallTimes[k - 1]);
        Assert.False(plan.HasFallen(plan.Goal, 1e6f));
    }

    [Fact]
    public void Even_size_becomes_odd_and_respawn_is_standing()
    {
        var plan = new CollapsePlan(10, 1);
        Assert.Equal(11, plan.Maze.Cols);
        float t = plan.RingFallTimes[plan.RingCount - 1] + 0.1f;
        var respawn = plan.RespawnCell(new Cell(0, 0), t);
        Assert.False(plan.HasFallen(respawn, t));
    }
}

public class PacmanBoardTests
{
    [Fact]
    public void Map_has_183_pellets_4_ghosts_and_one_player()
    {
        var board = new PacmanBoard();
        Assert.Equal(PacmanBoard.ExpectedPellets, board.Pellets.Count);
        Assert.Equal(4, board.GhostStarts.Count);
        Assert.False(board.IsWall(board.PlayerStart));
    }

    [Fact]
    public void Every_pellet_is_reachable_from_the_player()
    {
        var board = new PacmanBoard();
        var seen = new HashSet<Cell> { board.PlayerStart };
        var queue = new Queue<Cell>(seen);
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            for (int d = 0; d < 4; d++)
            {
                if (!board.CanMove(c, (Direction)d)) continue;
                var n = MazeGrid.Step(c, (Direction)d);
                if (seen.Add(n)) queue.Enqueue(n);
            }
        }
        Assert.All(board.Pellets, p => Assert.Contains(p, seen));
        Assert.All(board.GhostStarts, g => Assert.Contains(g, seen));
    }

    [Fact]
    public void Ghost_moves_towards_target_without_u_turn()
    {
        var board = new PacmanBoard();
        // top-left corridor, moving East, target far to the East
        var from = new Cell(1, board.Rows - 2);
        var dir = board.ChooseDirection(from, Direction.East, new Cell(board.Cols - 2, board.Rows - 2));
        Assert.Equal(Direction.East, dir);
    }
}

public class RankingTests
{
    static AttemptRecord A(GameId g, float s, bool abandoned = false) =>
        new AttemptRecord { game = (int)g, score = s, abandoned = abandoned };

    [Theory]
    [InlineData("12345678", true)]
    [InlineData("1234567", false)]
    [InlineData("1234567a", false)]
    [InlineData(null, false)]
    public void Dni_validation(string dni, bool ok) => Assert.Equal(ok, Ranking.IsValidDni(dni));

    [Fact]
    public void Login_reuses_player_by_dni()
    {
        var r = new Ranking(new RankingData());
        var p1 = r.Login("  Ana   Torres ", "12345678");
        var p2 = r.Login("Ana Torres Diaz", "12345678");
        Assert.Same(p1, p2);
        Assert.Equal("Ana Torres Diaz", p2.name);
        Assert.Single(r.Data.players);
        Assert.Throws<ArgumentException>(() => r.Login("", "12345678"));
    }

    [Fact]
    public void Two_attempts_best_counts_abandon_is_zero()
    {
        var r = new Ranking(new RankingData());
        var p = r.Login("Piero", "11111111");
        Assert.True(r.AddAttempt(p, A(GameId.Maze, 80)));
        Assert.False(r.AddAttempt(p, A(GameId.Maze, 60, abandoned: true)));
        Assert.Equal(80f, Ranking.Best(p, GameId.Maze));
        Assert.Equal(0, Ranking.AttemptsLeft(p, GameId.Maze));
        Assert.Equal(0f, p.attempts[1].score);
        Assert.Throws<InvalidOperationException>(() => r.AddAttempt(p, A(GameId.Maze, 99)));
    }

    [Fact]
    public void Ranking_by_average_of_three_games_unplayed_counts_zero()
    {
        var r = new Ranking(new RankingData());
        var piero = r.Login("Piero", "11111111");
        var aaron = r.Login("Aaron", "22222222");
        r.AddAttempt(piero, A(GameId.Maze, 94)); r.AddAttempt(piero, A(GameId.Pacman, 41)); r.AddAttempt(piero, A(GameId.Collapse, 70));
        r.AddAttempt(aaron, A(GameId.Maze, 78)); r.AddAttempt(aaron, A(GameId.Pacman, 52)); r.AddAttempt(aaron, A(GameId.Collapse, 67));
        var rows = r.Rows();
        Assert.Equal("Piero", rows[0].Name);
        Assert.Equal(68.33f, rows[0].Average, 2);
        Assert.Equal(65.67f, rows[1].Average, 2);
        Assert.Equal(2, r.PositionOf("22222222"));

        var newbie = r.Login("Ana", "33333333");
        r.AddAttempt(newbie, A(GameId.Maze, 90));
        Assert.Equal(30f, Ranking.Average(newbie), 2);
    }

    [Fact]
    public void Csv_has_header_and_escapes_formulas()
    {
        var r = new Ranking(new RankingData());
        r.Login("=HYPERLINK(\"x\")", "12345678");
        var lines = r.ToCsv().Trim().Split('\n');
        Assert.StartsWith("position,name,dni", lines[0]);
        Assert.Contains("\"'=HYPERLINK(\"\"x\"\")\"", lines[1]);
    }
}
