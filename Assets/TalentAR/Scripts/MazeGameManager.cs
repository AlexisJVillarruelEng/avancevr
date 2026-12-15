using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Entry point and state machine: Login -> Menu -> Scan -> Calibrate -> Countdown -> Playing
    /// (-> Paused when the QR is lost) -> next level -> Celebration -> Result / Leaderboard.
    /// Only component needed in the scene (next to the Vuforia ARCamera); everything else is created here.
    /// </summary>
    public class MazeGameManager : MonoBehaviour
    {
        enum State { Login, Menu, Scan, Calibrate, Countdown, Playing, Paused, BetweenLevels, Celebrating, Result, Leaderboard }

        [Tooltip("Share of the 15 cm sheet covered by the game board.")]
        [Range(0.5f, 1f)] public float BoardFill = 1f;

        State state;
        Leaderboard leaderboard;
        StartScreen ui;
        QRMazeAnchor anchor;
        BoardTilt tilt;
        Celebration celebration;
        readonly Dictionary<GameId, MiniGame> games = new Dictionary<GameId, MiniGame>();

        PlayerRecord player;
        MiniGame game;
        Transform board;
        int seed;
        readonly List<float> levelScores = new List<float>();
        int totalFalls;
        float attemptSeconds;
        float quitArmedUntil;
        Coroutine countdown;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            leaderboard = new Leaderboard();
            leaderboard.Load();

            anchor = gameObject.AddComponent<QRMazeAnchor>();
            tilt = gameObject.AddComponent<BoardTilt>();
            tilt.ArCamera = Camera.main;
            celebration = gameObject.AddComponent<Celebration>();

            games[GameId.Maze] = gameObject.AddComponent<MazeGame>();
            games[GameId.Pacman] = gameObject.AddComponent<PacmanGame>();
            games[GameId.Collapse] = gameObject.AddComponent<CollapseGame>();
            foreach (var g in games.Values)
            {
                g.Tilt = tilt;
                g.LevelFinished += OnLevelFinished;
            }

            ui = gameObject.AddComponent<StartScreen>();
            ui.Init();
            ui.LoginSubmitted += OnLogin;
            ui.PlayPressed += OnPlay;
            ui.LeaderboardPressed += OnLeaderboard;
            ui.LogoutPressed += OnLogout;
            ui.BackPressed += OnBack;
            ui.CalibratePressed += OnCalibrate;
            ui.StartPressed += OnStart;
            ui.ExportPressed += OnExport;

            anchor.Found += OnSheetFound;
            anchor.Lost += OnSheetLost;
            anchor.WrongSheet += g => ui.SetScanHint($"That is the {StartScreen.Name(g)} sheet. Use the {StartScreen.Name(game.Id)} one.");
        }

        void Start()
        {
            state = State.Login;
            ui.ShowLogin();
        }

        void Update()
        {
            if (state == State.Playing && game != null)
            {
                attemptSeconds += Time.deltaTime;
                string level = game.LevelName;
                ui.SetHud(StartScreen.Name(game.Id) + (level.Length > 0 ? "  ·  " + level : ""), game.Status);
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && (state == State.Playing || state == State.Countdown)) Pause("Game paused");
        }

        // ---------- login / menu ----------

        void OnLogin(string name, string dni)
        {
            dni = (dni ?? "").Trim();
            if (Ranking.CleanName(name).Length == 0) { ui.ShowLogin("Please type your full name.", name, dni); return; }
            if (!Ranking.IsValidDni(dni)) { ui.ShowLogin("The DNI must have exactly 8 digits.", name, dni); return; }

            player = leaderboard.Ranking.Login(name, dni);
            Save();
            ShowMenu();
        }

        void ShowMenu()
        {
            EndGameSession();
            state = State.Menu;
            ui.SetOverlay(null, null);
            ui.ShowMenu(player.name, Ranking.Games.Select(g => Ranking.AttemptsLeft(player, g)).ToArray());
        }

        void OnLogout()
        {
            player = null;
            state = State.Login;
            ui.ShowLogin();
        }

        void OnLeaderboard()
        {
            state = State.Leaderboard;
            ui.ShowLeaderboard(leaderboard.Ranking.Rows(), player?.dni);
        }

        void OnExport()
        {
            try { ui.Toast("CSV saved:\n" + leaderboard.ExportCsv(), 5f); }
            catch (System.Exception e) { ui.Toast("Could not export the CSV: " + e.Message); }
        }

        // ---------- game session ----------

        void OnPlay(GameId id)
        {
            if (player == null) return;
            if (Ranking.AttemptsLeft(player, id) <= 0) { ui.Toast("No attempts left for this game."); return; }
            if (!anchor.Ready)
            {
                ui.Toast(anchor.Error ?? "The camera is still starting. Try again in a moment.");
                return;
            }

            game = games[id];
            seed = System.Environment.TickCount;
            levelScores.Clear();
            totalFalls = 0;
            attemptSeconds = 0f;

            anchor.SetActiveGame(id);
            var target = anchor.ActiveTarget;
            board = Visuals.Group(target, "GameBoard");
            tilt.Board = target;
            tilt.ResetFilter();
            game.Prepare(board);
            game.StartLevel(0, seed);
            FitBoard();
            board.gameObject.SetActive(anchor.IsTracked);

            state = State.Scan;
            ui.ShowScan(id);
            if (anchor.IsTracked) OnSheetFound();
        }

        void FitBoard()
        {
            var target = anchor.ActiveTarget;
            float localWidth = anchor.ActiveTargetWidth / Mathf.Max(1e-4f, target.lossyScale.x);
            board.localPosition = Vector3.zero;
            board.localRotation = Quaternion.identity;
            float cells = Mathf.Max(1f, Mathf.Max(game.BoardSize, game.BoardDepth));
            board.localScale = Vector3.one * (localWidth * BoardFill / cells);

            // opaque square the size of the whole sheet, so the printed paper never shows around the game
            float side = cells / BoardFill;
            Visuals.Prim(PrimitiveType.Cube, board, "SheetCover", Visuals.FloorDark,
                new Vector3(0f, -0.12f, 0f), new Vector3(side, 0.02f, side));
        }

        void OnSheetFound()
        {
            if (board != null) board.gameObject.SetActive(true);
            switch (state)
            {
                case State.Scan:
                    state = State.Calibrate;
                    ui.ShowCalibrate(game.Id, tilt.IsCalibrated);
                    break;
                case State.Paused:
                    BeginCountdown();
                    break;
            }
        }

        void OnSheetLost()
        {
            if (board != null) board.gameObject.SetActive(false);
            if (state == State.Playing || state == State.Countdown) Pause("Sheet lost");
            else if (state == State.Calibrate) ui.Toast("Point the camera at the sheet again.");
        }

        void Pause(string title)
        {
            if (countdown != null) { StopCoroutine(countdown); countdown = null; }
            if (game != null) game.Running = false;
            state = State.Paused;
            ui.SetOverlay(title, "Point the camera at the sheet to continue.\nThe timer is stopped.");
        }

        void OnCalibrate()
        {
            if (!anchor.IsTracked) { ui.Toast("Point the camera at the sheet first."); return; }
            tilt.Calibrate();
            ui.ShowCalibrate(game.Id, true);
        }

        void OnStart()
        {
            if (state != State.Calibrate) return;
            if (!anchor.IsTracked) { ui.Toast("Point the camera at the sheet first."); return; }
            ui.ShowHud(game.Id);
            BeginCountdown();
        }

        void BeginCountdown()
        {
            if (countdown != null) StopCoroutine(countdown);
            countdown = StartCoroutine(Countdown());
        }

        IEnumerator Countdown()
        {
            state = State.Countdown;
            game.Running = false;
            for (int i = 3; i >= 1; i--)
            {
                ui.SetOverlay(i.ToString(), "Get ready...");
                yield return new WaitForSecondsRealtime(0.8f);
            }
            ui.SetOverlay("GO!", null);
            yield return new WaitForSecondsRealtime(0.4f);
            ui.SetOverlay(null, null);
            countdown = null;
            state = State.Playing;
            game.Running = true;
        }

        void OnLevelFinished(float score)
        {
            levelScores.Add(score);
            if (game is CollapseGame collapse) totalFalls += collapse.Falls;

            if (levelScores.Count < game.LevelCount)
                StartCoroutine(NextLevel(score));
            else
                FinishAttempt(abandoned: false);
        }

        IEnumerator NextLevel(float score)
        {
            state = State.BetweenLevels;
            ui.SetOverlay("Level complete", $"Score {Mathf.RoundToInt(score)}  ·  Hard level next");
            yield return new WaitForSecondsRealtime(2.2f);
            if (state != State.BetweenLevels) yield break; // quit meanwhile
            game.StartLevel(levelScores.Count, seed + levelScores.Count);
            FitBoard();
            if (anchor.IsTracked) BeginCountdown();
            else Pause("Sheet lost");
        }

        void FinishAttempt(bool abandoned)
        {
            if (countdown != null) { StopCoroutine(countdown); countdown = null; }
            game.Running = false;

            float score = abandoned ? 0f
                : game.LevelCount == 2 ? Scoring.TwoLevels(levelScores[0], levelScores[1])
                : levelScores.Count > 0 ? levelScores[0] : 0f;
            int pellets = game is PacmanGame pac ? pac.Eaten : 0;

            var attempt = Leaderboard.NewAttempt(game.Id, score, attemptSeconds, totalFalls, pellets, abandoned);
            bool record = leaderboard.Ranking.AddAttempt(player, attempt);
            Save();

            int shown = Scoring.Round(attempt.score);
            ui.SetOverlay(null, null);
            if (abandoned || board == null || !board.gameObject.activeInHierarchy)
            {
                ShowResult(shown, record);
                return;
            }
            state = State.Celebrating;
            ui.SetHud(StartScreen.Name(game.Id), "Finished!");
            celebration.Show(board, game.BoardSize, shown, record || shown >= 70, () => ShowResult(shown, record));
        }

        void ShowResult(int score, bool record)
        {
            var id = game.Id;
            int used = Ranking.AttemptsUsed(player, id);
            EndGameSession();
            state = State.Result;
            ui.ShowResult(id, score, used, record, Ranking.Average(player), Ranking.AttemptsLeft(player, id));
        }

        void EndGameSession()
        {
            if (countdown != null) { StopCoroutine(countdown); countdown = null; }
            celebration.Clear();
            if (game != null) game.Clear();
            if (board != null) Destroy(board.gameObject);
            board = null;
            anchor.SetActiveGame(null);
        }

        void OnBack()
        {
            switch (state)
            {
                case State.Scan:
                case State.Calibrate:
                case State.Result:
                case State.Leaderboard:
                    ShowMenu();
                    break;
                case State.Countdown:
                case State.Playing:
                case State.Paused:
                case State.BetweenLevels:
                    // ask twice: quitting counts this attempt as 0
                    if (Time.unscaledTime > quitArmedUntil)
                    {
                        quitArmedUntil = Time.unscaledTime + 3f;
                        ui.Toast("Tap Back again to quit. This attempt will count as 0.", 3f);
                    }
                    else FinishAttempt(abandoned: true);
                    break;
            }
        }

        void Save()
        {
            try { leaderboard.Save(); }
            catch (System.Exception e)
            {
                Debug.LogError("[TalentAR] Could not save results: " + e);
                ui.Toast("Could not save the results on this device.");
            }
        }
    }
}
