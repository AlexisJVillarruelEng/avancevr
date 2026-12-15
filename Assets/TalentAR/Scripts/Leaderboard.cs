using System;
using System.IO;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Attempts and ranking saved on the device as JSON (atomic write) and exported as CSV for the recruiter.
    /// Rules (2 attempts, best counts, abandon = 0, average of the 3 games) live in <see cref="Ranking"/>.
    /// </summary>
    public class Leaderboard
    {
        public const string FileName = "talentar_ranking.json";
        public const string CsvName = "talentar_ranking.csv";

        public Ranking Ranking { get; private set; }
        public string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public void Load()
        {
            RankingData data = null;
            try
            {
                if (File.Exists(FilePath)) data = JsonUtility.FromJson<RankingData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                // keep a copy of the unreadable file instead of silently losing results
                Debug.LogError("[TalentAR] Ranking file unreadable, starting a new one: " + e.Message);
                TryCopy(FilePath, FilePath + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"));
            }
            Ranking = new Ranking(data ?? new RankingData());
        }

        public void Save()
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Ranking.Data, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }

        /// <summary>Writes the CSV next to the JSON and returns its full path.</summary>
        public string ExportCsv()
        {
            string path = Path.Combine(Application.persistentDataPath, CsvName);
            File.WriteAllText(path, Ranking.ToCsv(), new System.Text.UTF8Encoding(true)); // BOM: Excel reads accents
            return path;
        }

        public static AttemptRecord NewAttempt(GameId game, float score, float seconds, int falls = 0, int pellets = 0, bool abandoned = false) =>
            new AttemptRecord
            {
                game = (int)game,
                score = abandoned ? 0f : Mathf.Round(score * 10f) / 10f,
                durationSeconds = Mathf.Round(seconds * 10f) / 10f,
                falls = falls,
                pelletsEaten = pellets,
                abandoned = abandoned,
                timestampUtc = DateTime.UtcNow.ToString("o"),
            };

        static void TryCopy(string from, string to)
        {
            try { if (File.Exists(from)) File.Copy(from, to, true); } catch { /* best effort */ }
        }
    }
}
