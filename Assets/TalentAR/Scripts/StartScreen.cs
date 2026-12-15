using System;
using System.Collections.Generic;
using System.Globalization;
using TalentAR.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TalentAR
{
    /// <summary>
    /// The 7 screens, built from code and rebuilt when the phone rotates (portrait and landscape):
    /// 1 Login, 2 Menu, 3 Scan the sheet, 4 Calibrate, 5 In-game HUD, 6 Result, 7 Leaderboard.
    /// It only shows things and raises events; <see cref="MazeGameManager"/> decides what happens.
    /// </summary>
    public class StartScreen : MonoBehaviour
    {
        public event Action<string, string> LoginSubmitted;
        public event Action<GameId> PlayPressed;
        public event Action LeaderboardPressed;
        public event Action LogoutPressed;
        public event Action BackPressed;
        public event Action CalibratePressed;
        public event Action StartPressed;
        public event Action ExportPressed;

        static readonly string[] GameNames = { "Maze", "Pac-Man", "Collapse" };
        static readonly string[] GameTaglines =
        {
            "Tilt the sheet and roll the ball to the green goal.",
            "Eat every pellet and escape from the ghosts.",
            "The floor is falling: reach the center before it drops!",
        };
        static readonly string[] GameRules =
        {
            "Two levels: easy and hard. The faster you reach the goal, the higher your score.",
            "One level, 3 lives, 4 ghosts. Tilt the sheet to choose the way. Eat all 183 pellets.",
            "Two levels. Rings blink red before falling. Every fall costs 15 points.",
        };

        public static string Name(GameId g) => GameNames[(int)g];

        Canvas canvas;
        CanvasScaler scaler;
        RectTransform safe;
        RectTransform screen;
        Text hudTitle, hudStatus, overlayBig, overlaySmall, toastText, scanHint;
        GameObject overlay, toast;
        float toastTimer;
        bool landscape;
        Rect lastSafeArea;
        Action rebuild;
        readonly Dictionary<GameId, Texture2D> thumbs = new Dictionary<GameId, Texture2D>();

        public void Init()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            var root = new GameObject("TalentAR UI", typeof(RectTransform));
            root.layer = 5;
            root.transform.SetParent(transform, false);
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            safe = UiKit.Stretch(UiKit.Rect(root.transform, "SafeArea"));
            screen = UiKit.Stretch(UiKit.Rect(safe, "Screen"));

            // overlay (countdown / paused) and toast live above every screen
            overlay = UiKit.Panel(safe, "Overlay", new Color(0, 0, 0, 0.55f), false).gameObject;
            UiKit.Stretch((RectTransform)overlay.transform);
            var col = UiKit.Column(overlay.transform, "Content", 20, TextAnchor.MiddleCenter);
            UiKit.Stretch(col, 60, 60, 0, 0);
            overlayBig = UiKit.Label(col, "", 150, UiKit.Text, TextAnchor.MiddleCenter, true);
            overlaySmall = UiKit.Label(col, "", 44, UiKit.Text);
            overlay.SetActive(false);

            var toastImg = UiKit.Panel(safe, "Toast", new Color(0.05f, 0.06f, 0.12f, 0.92f));
            toast = toastImg.gameObject;
            var trt = (RectTransform)toast.transform;
            trt.anchorMin = new Vector2(0.5f, 0f); trt.anchorMax = new Vector2(0.5f, 0f);
            trt.pivot = new Vector2(0.5f, 0f);
            trt.anchoredPosition = new Vector2(0f, 60f);
            trt.sizeDelta = new Vector2(940f, 120f);
            toastText = UiKit.Label(toast.transform, "", 36, UiKit.Text);
            UiKit.Stretch(toastText.rectTransform, 30, 30, 10, 10);
            toast.SetActive(false);

            for (int i = 0; i < 3; i++)
                thumbs[(GameId)i] = Resources.Load<Texture2D>("TalentAR/QR/" + QRMazeAnchor.TargetNames[i]);

            ApplyOrientation(force: true);
        }

        void Update()
        {
            ApplyOrientation(force: false);
            if (toast != null && toast.activeSelf)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f) toast.SetActive(false);
            }
        }

        void ApplyOrientation(bool force)
        {
            bool isLandscape = Screen.width > Screen.height;
            var area = Screen.safeArea;
            if (!force && isLandscape == landscape && area == lastSafeArea) return;
            landscape = isLandscape;
            lastSafeArea = area;

            scaler.referenceResolution = landscape ? new Vector2(1920, 1080) : new Vector2(1080, 1920);
            if (Screen.width > 0 && Screen.height > 0)
            {
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
                safe.offsetMin = safe.offsetMax = Vector2.zero;
            }
            rebuild?.Invoke();
        }

        void Show(Action build)
        {
            rebuild = () =>
            {
                UiKit.Destroy(screen.gameObject);
                screen = UiKit.Stretch(UiKit.Rect(safe, "Screen"));
                screen.SetAsFirstSibling();
                hudTitle = hudStatus = scanHint = null;
                build();
            };
            rebuild();
        }

        // ---------- 1. Login ----------

        public void ShowLogin(string error = null, string name = "", string dni = "") => Show(() =>
        {
            Background();
            var col = CenteredColumn(860, 26);
            Logo(col, "Mental agility test in augmented reality");

            var card = UiKit.Column(col, "Card", 22, TextAnchor.UpperCenter, 44);
            card.gameObject.AddComponent<Image>().sprite = UiKit.Rounded;
            var cardImg = card.GetComponent<Image>(); cardImg.type = Image.Type.Sliced; cardImg.color = UiKit.Card;
            UiKit.Label(card, "Sign in", 46, UiKit.Text, TextAnchor.MiddleCenter, true);
            UiKit.Label(card, "Full name", 32, UiKit.Muted, TextAnchor.MiddleLeft);
            var nameField = UiKit.Input(card, "e.g. Ana Torres", InputField.ContentType.Name, 60);
            nameField.text = name;
            UiKit.Label(card, "DNI", 32, UiKit.Muted, TextAnchor.MiddleLeft);
            var dniField = UiKit.Input(card, "8 digits", InputField.ContentType.IntegerNumber, 8);
            dniField.text = dni;
            if (!string.IsNullOrEmpty(error)) UiKit.Label(card, error, 32, UiKit.Red);
            UiKit.Button(card, "SIGN IN", UiKit.Green, Color.white,
                () => LoginSubmitted?.Invoke(nameField.text, dniField.text), -1, 110);
        });

        // ---------- 2. Menu ----------

        public void ShowMenu(string playerName, int[] attemptsLeft) => Show(() =>
        {
            Background();
            var top = TopBar();
            UiKit.Size(UiKit.Label(top, "Hi, " + FirstName(playerName), 40, UiKit.Text, TextAnchor.MiddleLeft, true).gameObject, -1, 90, 1);
            UiKit.Button(top, "Log out", UiKit.Dark, Color.white, () => LogoutPressed?.Invoke(), 230, 84, 32);

            var col = CenteredColumn(landscape ? 1300 : 1040, landscape ? 18 : 30, topOffset: 110);
            Logo(col, "Augmented reality mini games");
            UiKit.Label(col, "CHOOSE A GAME", 30, UiKit.Muted, TextAnchor.MiddleCenter, true);

            var cards = UiKit.Row(col, "Cards", 24);
            for (int i = 0; i < 3; i++) GameCard(cards, (GameId)i, attemptsLeft[i]);

            var lb = UiKit.Row(col, "LeaderboardRow", 0);
            UiKit.Button(lb, "Leaderboard", Visuals.PacmanYellow, UiKit.Dark, () => LeaderboardPressed?.Invoke(), 440, 100);
        });

        void GameCard(Transform parent, GameId game, int left)
        {
            var card = UiKit.Column(parent, "Card " + game, 14, TextAnchor.UpperCenter, 22);
            var img = card.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = UiKit.Card;
            UiKit.Size(card.gameObject, 320, landscape ? 500 : 600);

            UiKit.Size(UiKit.Panel(card, "Accent", Visuals.GameColor(game)).gameObject, 140, 10);
            Thumb(card, game, 200);
            UiKit.Label(card, Name(game), 44, Visuals.GameColor(game), TextAnchor.MiddleCenter, true);
            UiKit.Size(UiKit.Label(card, GameTaglines[(int)game], 25, UiKit.Muted).gameObject, -1, 100);

            var footer = UiKit.Row(card, "Footer", 10);
            UiKit.Label(footer, left == 1 ? "1 attempt" : left + " attempts", 25, UiKit.Muted);
            var play = UiKit.Button(footer, left > 0 ? "PLAY" : "DONE", Visuals.GameColor(game),
                game == GameId.Pacman ? UiKit.Dark : Color.white, () => PlayPressed?.Invoke(game), 150, 76, 30);
            play.interactable = left > 0;
        }

        // ---------- 3. Scan the sheet ----------

        public void ShowScan(GameId game) => Show(() =>
        {
            ArHeader(game, "Find the sheet");
            var panel = BottomPanel();
            var row = UiKit.Row(panel, "Row", 30);
            Thumb(row, game, 180);
            var texts = UiKit.Column(row, "Texts", 10, TextAnchor.MiddleLeft);
            UiKit.Size(texts.gameObject, landscape ? 1000 : 600, -1);
            UiKit.Label(texts, $"Point the camera at the {Name(game)} sheet", 40, UiKit.Text, TextAnchor.MiddleLeft, true);
            UiKit.Label(texts, "Keep the whole sheet in view, 25-40 cm away, with good light.", 30, UiKit.Muted, TextAnchor.MiddleLeft);
            scanHint = UiKit.Label(texts, "", 30, Visuals.PacmanYellow, TextAnchor.MiddleLeft, true);
        });

        public void SetScanHint(string text)
        {
            if (scanHint != null) scanHint.text = text;
            else Toast(text);
        }

        // ---------- 4. Calibrate ----------

        public void ShowCalibrate(GameId game, bool calibrated) => Show(() =>
        {
            ArHeader(game, "Get ready");
            var panel = BottomPanel();
            UiKit.Label(panel, GameRules[(int)game], 34, UiKit.Text);
            UiKit.Label(panel, calibrated
                ? "Calibrated. Tap Start when you are ready."
                : "Hold the sheet flat (as level as you can) and tap Calibrate.", 30,
                calibrated ? UiKit.Green : UiKit.Muted);
            var buttons = UiKit.Row(panel, "Buttons", 24);
            UiKit.Button(buttons, "Calibrate", UiKit.CardLight, Color.white, () => CalibratePressed?.Invoke(), 340, 100);
            UiKit.Button(buttons, "START", UiKit.Green, Color.white, () => StartPressed?.Invoke(), 340, 100);
        });

        // ---------- 5. HUD ----------

        public void ShowHud(GameId game) => Show(() =>
        {
            var top = TopBar(transparent: true);
            UiKit.Button(top, "‹ Back", UiKit.Dark, Color.white, () => BackPressed?.Invoke(), 200, 84, 32);
            var pill = UiKit.Column(top, "Pill", 2, TextAnchor.MiddleCenter, 12);
            var img = pill.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = new Color(0.04f, 0.05f, 0.1f, 0.8f);
            UiKit.Size(pill.gameObject, -1, -1, 1);
            hudTitle = UiKit.Label(pill, Name(game), 36, Visuals.GameColor(game), TextAnchor.MiddleCenter, true);
            hudStatus = UiKit.Label(pill, "", 30, UiKit.Text);
        });

        public void SetHud(string title, string status)
        {
            if (hudTitle != null) hudTitle.text = title;
            if (hudStatus != null) hudStatus.text = status;
        }

        public void SetOverlay(string big, string small)
        {
            bool on = !string.IsNullOrEmpty(big) || !string.IsNullOrEmpty(small);
            overlay.SetActive(on);
            overlay.transform.SetAsLastSibling();
            overlayBig.text = big ?? "";
            overlayBig.gameObject.SetActive(!string.IsNullOrEmpty(big));
            overlaySmall.text = small ?? "";
        }

        // ---------- 6. Result ----------

        public void ShowResult(GameId game, int score, int attemptNumber, bool newRecord, float average, int attemptsLeft) => Show(() =>
        {
            Background();
            var col = CenteredColumn(820, 18);
            var card = UiKit.Column(col, "Card", 16, TextAnchor.UpperCenter, 44);
            var img = card.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = UiKit.Card;

            UiKit.Size(UiKit.Panel(card, "Accent", Visuals.GameColor(game)).gameObject, 160, 10);
            UiKit.Label(card, Name(game), 52, Visuals.GameColor(game), TextAnchor.MiddleCenter, true);
            UiKit.Label(card, $"Test completed  ·  attempt {attemptNumber} of {Ranking.MaxAttemptsPerGame}", 30, UiKit.Muted);
            UiKit.Label(card, score.ToString(), 200, UiKit.Text, TextAnchor.MiddleCenter, true);
            UiKit.Label(card, "out of 100", 32, UiKit.Muted);
            if (newRecord) UiKit.Label(card, "New personal best!", 40, UiKit.Green, TextAnchor.MiddleCenter, true);
            UiKit.Label(card, "Your ranking average: " + average.ToString("0.0", CultureInfo.InvariantCulture), 32, UiKit.Text);
            UiKit.Label(card, attemptsLeft > 0
                ? $"{attemptsLeft} attempt left in {Name(game)} (the best one counts)"
                : $"No attempts left in {Name(game)}. Your best score counts.", 28, UiKit.Muted);

            var buttons = UiKit.Row(card, "Buttons", 24);
            UiKit.Button(buttons, "Back to menu", UiKit.Green, Color.white, () => BackPressed?.Invoke(), 340, 100, 34);
            UiKit.Button(buttons, "Leaderboard", Visuals.PacmanYellow, UiKit.Dark, () => LeaderboardPressed?.Invoke(), 340, 100, 34);
        });

        // ---------- 7. Leaderboard ----------

        public void ShowLeaderboard(List<RankingRow> rows, string myDni) => Show(() =>
        {
            Background();
            var top = TopBar();
            UiKit.Button(top, "‹ Back", UiKit.Dark, Color.white, () => BackPressed?.Invoke(), 220, 84, 32);
            UiKit.Size(UiKit.Rect(top, "Spacer").gameObject, -1, 10, 1);
            UiKit.Button(top, "Export CSV", UiKit.CardLight, Color.white, () => ExportPressed?.Invoke(), 280, 84, 30);

            var col = UiKit.Column(screen, "Content", 16, TextAnchor.UpperCenter);
            var crt = (RectTransform)col.transform;
            crt.anchorMin = new Vector2(0.5f, 0f); crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(landscape ? 1500 : 1020, -150);
            crt.anchoredPosition = new Vector2(0, -130);

            UiKit.Label(col, "Leaderboard", 72, Visuals.PacmanYellow, TextAnchor.MiddleCenter, true);
            UiKit.Label(col, "Ranking by the average of the 3 mini games (0 to 100)", 28, UiKit.Muted);

            TableRow(col, "#", "Name", "Maze", "Pac-Man", "Collapse", "Average", UiKit.Dark, true);

            // scrollable body
            var scrollRt = UiKit.Rect(col, "Scroll");
            UiKit.Size(scrollRt.gameObject, -1, landscape ? 560 : 1200);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var viewport = UiKit.Stretch(UiKit.Rect(scrollRt, "Viewport"));
            viewport.gameObject.AddComponent<RectMask2D>();
            var body = UiKit.Column(viewport, "Body", 10);
            body.anchorMin = new Vector2(0, 1); body.anchorMax = new Vector2(1, 1); body.pivot = new Vector2(0.5f, 1);
            body.offsetMin = body.offsetMax = Vector2.zero;
            UiKit.Fit(body);
            scroll.viewport = viewport;
            scroll.content = body;

            if (rows.Count == 0) UiKit.Label(body, "No results yet. Play a game to appear here!", 34, UiKit.Muted);
            foreach (var r in rows)
            {
                bool me = r.Dni == myDni;
                TableRow(body, r.Position.ToString(), r.Name + (me ? "  (you)" : ""), F(r.Maze), F(r.Pacman), F(r.Collapse),
                    r.Average.ToString("0.0", CultureInfo.InvariantCulture), me ? new Color(0.13f, 0.55f, 0.27f) : UiKit.Card, false);
            }
        });

        void TableRow(Transform parent, string pos, string name, string maze, string pac, string col, string avg, Color bg, bool header)
        {
            var row = UiKit.Row(parent, "Row", 8, TextAnchor.MiddleLeft);
            var img = row.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = bg;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 0, 0);
            UiKit.Size(row.gameObject, -1, header ? 80 : 90);

            int size = header ? 28 : 32;
            float nameWidth = landscape ? 640 : 330;
            Cell(row, pos, 60, size, UiKit.Text, header);
            Cell(row, name, nameWidth, size, UiKit.Text, true, TextAnchor.MiddleLeft);
            Cell(row, maze, 130, size, header ? Visuals.MazeBlue : UiKit.Text, header);
            Cell(row, pac, 130, size, header ? Visuals.PacmanYellow : UiKit.Text, header);
            Cell(row, col, 150, size, header ? Visuals.CollapseOrange : UiKit.Text, header);
            Cell(row, avg, 130, size, UiKit.Text, true);
        }

        static void Cell(Transform row, string text, float width, int size, Color color, bool bold, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = UiKit.Label(row, text, size, color, align, bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Size(t.gameObject, width, 80);
        }

        static string F(float v) => Mathf.RoundToInt(v).ToString();

        // ---------- shared pieces ----------

        public void Toast(string message, float seconds = 2.8f)
        {
            toastText.text = message;
            toastTimer = seconds;
            toast.SetActive(true);
            toast.transform.SetAsLastSibling();
        }

        void Background()
        {
            var bg = UiKit.Panel(screen, "Background", UiKit.Bg, false);
            UiKit.Stretch(bg.rectTransform, -400, -400, -400, -400); // also covers the notch area
            // soft colored glows like the slides
            Glow(bg.transform, Visuals.MazeBlue, new Vector2(0.1f, 0.85f));
            Glow(bg.transform, Visuals.PacmanYellow, new Vector2(0.9f, 0.7f));
            Glow(bg.transform, Visuals.CollapseOrange, new Vector2(0.5f, 0.05f));
        }

        static void Glow(Transform parent, Color c, Vector2 anchor)
        {
            var g = UiKit.Panel(parent, "Glow", new Color(c.r, c.g, c.b, 0.12f));
            var rt = g.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(900, 900);
            g.raycastTarget = false;
        }

        RectTransform CenteredColumn(float width, float spacing, float topOffset = 0f)
        {
            var col = UiKit.Column(screen, "Center", spacing, TextAnchor.MiddleCenter);
            var rt = (RectTransform)col.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -topOffset / 2f);
            rt.sizeDelta = new Vector2(width, 0f);
            UiKit.Fit(rt);
            return rt;
        }

        static void Logo(Transform parent, string subtitle)
        {
            UiKit.Label(parent, "TalentAR", 120, UiKit.Text, TextAnchor.MiddleCenter, true);
            UiKit.BrandBars(parent);
            UiKit.Label(parent, subtitle, 34, UiKit.Muted);
        }

        RectTransform TopBar(bool transparent = true)
        {
            var bar = UiKit.Row(screen, "TopBar", 20, TextAnchor.MiddleLeft);
            var h = bar.GetComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(30, 30, 20, 0);
            h.childForceExpandWidth = false;
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, 130);
            bar.anchoredPosition = Vector2.zero;
            if (!transparent) bar.gameObject.AddComponent<Image>().color = UiKit.Card;
            return bar;
        }

        void ArHeader(GameId game, string subtitle)
        {
            var top = TopBar();
            UiKit.Button(top, "‹ Back", UiKit.Dark, Color.white, () => BackPressed?.Invoke(), 200, 84, 32);
            var pill = UiKit.Column(top, "Pill", 0, TextAnchor.MiddleCenter, 10);
            var img = pill.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = new Color(0.04f, 0.05f, 0.1f, 0.8f);
            UiKit.Size(pill.gameObject, -1, -1, 1);
            UiKit.Label(pill, Name(game), 38, Visuals.GameColor(game), TextAnchor.MiddleCenter, true);
            UiKit.Label(pill, subtitle, 28, UiKit.Muted);
        }

        RectTransform BottomPanel()
        {
            var panel = UiKit.Column(screen, "BottomPanel", 22, TextAnchor.MiddleCenter, 36);
            var img = panel.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Rounded; img.type = Image.Type.Sliced; img.color = new Color(0.06f, 0.07f, 0.13f, 0.9f);
            panel.anchorMin = new Vector2(0.5f, 0f); panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.sizeDelta = new Vector2(landscape ? 1500 : 1000, 0);
            panel.anchoredPosition = new Vector2(0, 40);
            UiKit.Fit(panel);
            return panel;
        }

        void Thumb(Transform parent, GameId game, float size)
        {
            var frame = UiKit.Panel(parent, "Thumb", Color.white);
            UiKit.Size(frame.gameObject, size, size);
            var raw = UiKit.Rect(frame.transform, "QR").gameObject.AddComponent<RawImage>();
            UiKit.Stretch(raw.rectTransform, 8, 8, 8, 8);
            raw.texture = thumbs.TryGetValue(game, out var t) ? t : null;
            raw.color = raw.texture != null ? Color.white : Visuals.GameColor(game);
            raw.raycastTarget = false;
        }

        static string FirstName(string full)
        {
            var parts = (full ?? "").Split(' ');
            return parts.Length > 0 && parts[0].Length > 0 ? parts[0] : full;
        }
    }
}
