using System;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Base for the three mini games. Content is built in board units (1 unit = 1 cell) under <see cref="Board"/>,
    /// which the manager scales to fit the 15 cm sheet. The manager starts/pauses with <see cref="Running"/>.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        public BoardTilt Tilt;

        /// <summary>Root of the game content (scaled to the sheet by the manager).</summary>
        public Transform Board { get; private set; }

        public abstract GameId Id { get; }
        public abstract int LevelCount { get; }

        /// <summary>Board size in cells (largest side), used to fit it on the sheet.</summary>
        public abstract float BoardSize { get; }

        /// <summary>Board depth in cells (rows). Square boards keep the default.</summary>
        public virtual float BoardDepth => BoardSize;

        public int Level { get; private set; }
        public float Elapsed { get; protected set; }
        public bool Running { get; set; }
        public bool LevelDone { get; private set; }

        /// <summary>Raised once per level with its 0-100 score.</summary>
        public event Action<float> LevelFinished;

        public void Prepare(Transform board) => Board = board;

        public void StartLevel(int level, int seed)
        {
            Level = level;
            Elapsed = 0f;
            LevelDone = false;
            Running = false;
            Visuals.DestroyChildren(Board);
            Build(level, seed);
        }

        /// <summary>Short live status for the HUD (time, lives, falls, next collapse...).</summary>
        public abstract string Status { get; }

        public string LevelName => LevelCount <= 1 ? "" : (Level == 0 ? "Easy" : "Hard") + $" ({Level + 1}/{LevelCount})";

        protected abstract void Build(int level, int seed);
        protected abstract void Tick(float dt);

        protected void Finish(float score)
        {
            if (LevelDone) return;
            LevelDone = true;
            Running = false;
            LevelFinished?.Invoke(Mathf.Clamp(score, 0f, 100f));
        }

        void Update()
        {
            if (!Running || LevelDone || Board == null) return;
            // clamp dt so a hiccup (or the app coming back from background) does not teleport anything
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Elapsed += dt;
            Tick(dt);
        }

        public void Clear()
        {
            Running = false;
            if (Board != null) Visuals.DestroyChildren(Board);
        }
    }
}
