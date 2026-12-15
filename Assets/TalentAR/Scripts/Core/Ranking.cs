using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TalentAR.Core
{
    [Serializable]
    public class AttemptRecord
    {
        public int game;                 // GameId
        public float score;              // 0-100
        public float durationSeconds;
        public int falls;                // Collapse
        public int pelletsEaten;         // Pac-Man
        public bool abandoned;
        public string timestampUtc;      // ISO 8601
    }

    [Serializable]
    public class PlayerRecord
    {
        public string name;
        public string dni;
        public List<AttemptRecord> attempts = new List<AttemptRecord>();
    }

    /// <summary>Root object saved as JSON (fields are public so Unity's JsonUtility can serialize them).</summary>
    [Serializable]
    public class RankingData
    {
        public int version = 1;
        public List<PlayerRecord> players = new List<PlayerRecord>();
    }

    public sealed class RankingRow
    {
        public int Position;
        public string Name;
        public string Dni;
        public float Maze, Pacman, Collapse, Average;
    }

    /// <summary>Attempts, best score per game and ranking by the average of the three games.</summary>
    public sealed class Ranking
    {
        public const int MaxAttemptsPerGame = 2;
        public static readonly GameId[] Games = { GameId.Maze, GameId.Pacman, GameId.Collapse };

        public RankingData Data { get; }

        public Ranking(RankingData data) { Data = data ?? new RankingData(); }

        public static bool IsValidDni(string dni) =>
            dni != null && dni.Length == 8 && dni.All(c => c >= '0' && c <= '9');

        public static string CleanName(string name) =>
            string.Join(" ", (name ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>Finds the player by DNI or creates it; the name is updated to the latest one typed.</summary>
        public PlayerRecord Login(string name, string dni)
        {
            if (!IsValidDni(dni)) throw new ArgumentException("DNI must have 8 digits.");
            name = CleanName(name);
            if (name.Length == 0) throw new ArgumentException("Name is required.");

            var player = Find(dni);
            if (player == null)
            {
                player = new PlayerRecord { name = name, dni = dni };
                Data.players.Add(player);
            }
            else player.name = name;
            return player;
        }

        public PlayerRecord Find(string dni) => Data.players.FirstOrDefault(p => p.dni == dni);

        public static int AttemptsUsed(PlayerRecord p, GameId game) => p.attempts.Count(a => a.game == (int)game);

        public static int AttemptsLeft(PlayerRecord p, GameId game) =>
            Math.Max(0, MaxAttemptsPerGame - AttemptsUsed(p, game));

        /// <summary>Best score of a game; a game not played counts 0.</summary>
        public static float Best(PlayerRecord p, GameId game)
        {
            float best = 0f;
            foreach (var a in p.attempts)
                if (a.game == (int)game && a.score > best) best = a.score;
            return best;
        }

        public static float Average(PlayerRecord p) => Games.Average(g => Best(p, g));

        /// <summary>Stores an attempt. Returns true when it is a new personal best for that game.</summary>
        public bool AddAttempt(PlayerRecord p, AttemptRecord attempt)
        {
            if (AttemptsLeft(p, (GameId)attempt.game) <= 0)
                throw new InvalidOperationException("No attempts left for this game.");
            if (attempt.abandoned) attempt.score = 0f;
            float previousBest = Best(p, (GameId)attempt.game);
            p.attempts.Add(attempt);
            return attempt.score > previousBest;
        }

        public List<RankingRow> Rows()
        {
            var rows = Data.players
                .Select(p => new RankingRow
                {
                    Name = p.name,
                    Dni = p.dni,
                    Maze = Best(p, GameId.Maze),
                    Pacman = Best(p, GameId.Pacman),
                    Collapse = Best(p, GameId.Collapse),
                    Average = Average(p),
                })
                .OrderByDescending(r => r.Average)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            for (int i = 0; i < rows.Count; i++) rows[i].Position = i + 1;
            return rows;
        }

        public int PositionOf(string dni)
        {
            var row = Rows().FirstOrDefault(r => r.Dni == dni);
            return row?.Position ?? 0;
        }

        /// <summary>CSV for the recruiter (DNI included; the in-app table only shows names).</summary>
        public string ToCsv()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("position,name,dni,maze,pacman,collapse,average,maze_attempts,pacman_attempts,collapse_attempts");
            foreach (var r in Rows())
            {
                var p = Find(r.Dni);
                sb.Append(r.Position).Append(',')
                  .Append(Csv(r.Name)).Append(',')
                  .Append(r.Dni).Append(',')
                  .Append(r.Maze.ToString("0.0", inv)).Append(',')
                  .Append(r.Pacman.ToString("0.0", inv)).Append(',')
                  .Append(r.Collapse.ToString("0.0", inv)).Append(',')
                  .Append(r.Average.ToString("0.0", inv)).Append(',')
                  .Append(AttemptsUsed(p, GameId.Maze)).Append(',')
                  .Append(AttemptsUsed(p, GameId.Pacman)).Append(',')
                  .Append(AttemptsUsed(p, GameId.Collapse)).AppendLine();
            }
            return sb.ToString();
        }

        static string Csv(string s)
        {
            s ??= "";
            // neutralize spreadsheet formulas and quote
            if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
