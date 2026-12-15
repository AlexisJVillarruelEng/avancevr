using System;
using TalentAR.Core;
using UnityEngine;
using Vuforia;

namespace TalentAR
{
    /// <summary>
    /// Registers the three QR sheets (one Image Target each) from the Vuforia database when the app starts,
    /// and only accepts the sheet of the game being played. Raises Found / Lost (with a short debounce so a
    /// one-frame tracking glitch does not pause the game) and WrongSheet when another sheet is in view.
    /// </summary>
    public class QRMazeAnchor : MonoBehaviour
    {
        public const string DatabasePath = "Vuforia/meritovr.xml";

        /// <summary>Target names inside the database, indexed by <see cref="GameId"/>.</summary>
        public static readonly string[] TargetNames = { "laberinto_vuforia", "pacman_vuforia", "colapso_vuforia" };

        [Tooltip("Seconds without tracking before the sheet counts as lost.")]
        public float LostDebounce = 0.35f;

        public event Action Found;
        public event Action Lost;
        public event Action<GameId> WrongSheet;

        readonly ImageTargetBehaviour[] targets = new ImageTargetBehaviour[3];
        readonly bool[] rawTracked = new bool[3];
        float lostTimer;
        float wrongSheetCooldown;

        public bool Ready { get; private set; }
        public string Error { get; private set; }
        public GameId? ActiveGame { get; private set; }
        public bool IsTracked { get; private set; }

        /// <summary>Transform of the active sheet (content is parented here).</summary>
        public Transform ActiveTarget => ActiveGame.HasValue ? targets[(int)ActiveGame.Value]?.transform : null;

        /// <summary>Real width of the sheet in this target's local units (Vuforia keeps targets 1:1 in meters).</summary>
        public float ActiveTargetWidth
        {
            get
            {
                var t = ActiveGame.HasValue ? targets[(int)ActiveGame.Value] : null;
                if (t == null) return 0.15f;
                float w = t.GetSize().x;
                return w > 0f ? w : 0.15f;
            }
        }

        void Start()
        {
            if (VuforiaApplication.Instance.IsRunning) CreateTargets();
            else VuforiaApplication.Instance.OnVuforiaStarted += CreateTargets;
        }

        void OnDestroy()
        {
            if (VuforiaApplication.Instance != null)
                VuforiaApplication.Instance.OnVuforiaStarted -= CreateTargets;
            foreach (var t in targets)
                if (t != null) t.OnTargetStatusChanged -= OnStatusChanged;
        }

        void CreateTargets()
        {
            VuforiaApplication.Instance.OnVuforiaStarted -= CreateTargets;
            if (Ready) return;
            try
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    var target = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(DatabasePath, TargetNames[i]);
                    if (target == null) throw new InvalidOperationException($"Target '{TargetNames[i]}' not found in {DatabasePath}.");
                    target.gameObject.name = "Sheet_" + (GameId)i;
                    target.OnTargetStatusChanged += OnStatusChanged;
                    targets[i] = target;
                }
                Ready = true;
            }
            catch (Exception e)
            {
                Error = "Could not load the QR sheets: " + e.Message;
                Debug.LogError("[TalentAR] " + Error + "\n" + e);
            }
        }

        /// <summary>Selects which sheet is valid. Pass null to stop listening (menus).</summary>
        public void SetActiveGame(GameId? game)
        {
            ActiveGame = game;
            IsTracked = game.HasValue && rawTracked[(int)game.Value];
            lostTimer = 0f;
        }

        void OnStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            int index = Array.IndexOf(targets, behaviour as ImageTargetBehaviour);
            if (index < 0) return;
            rawTracked[index] = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
        }

        void Update()
        {
            if (wrongSheetCooldown > 0f) wrongSheetCooldown -= Time.unscaledDeltaTime;
            if (!ActiveGame.HasValue) return;

            int active = (int)ActiveGame.Value;
            if (rawTracked[active])
            {
                lostTimer = 0f;
                if (!IsTracked)
                {
                    IsTracked = true;
                    Found?.Invoke();
                }
            }
            else if (IsTracked)
            {
                lostTimer += Time.unscaledDeltaTime;
                if (lostTimer >= LostDebounce)
                {
                    IsTracked = false;
                    Lost?.Invoke();
                }
            }

            if (!rawTracked[active] && wrongSheetCooldown <= 0f)
            {
                for (int i = 0; i < rawTracked.Length; i++)
                {
                    if (i == active || !rawTracked[i]) continue;
                    wrongSheetCooldown = 2f;
                    WrongSheet?.Invoke((GameId)i);
                    break;
                }
            }
        }
    }
}
