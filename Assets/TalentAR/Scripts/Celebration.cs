using System;
using System.Collections.Generic;
using UnityEngine;

namespace TalentAR
{
    /// <summary>3D sign with the score above the sheet plus a confetti burst (no particle shaders needed).</summary>
    public class Celebration : MonoBehaviour
    {
        public float Duration = 2.8f;

        sealed class Bit
        {
            public Transform T;
            public Vector3 Velocity;
            public Vector3 Spin;
        }

        static readonly Color[] ConfettiColors =
        {
            Visuals.MazeBlue, Visuals.PacmanYellow, Visuals.CollapseOrange, Visuals.Goal, Visuals.Hex("EC4899"),
        };

        readonly List<Bit> bits = new List<Bit>();
        Transform root;
        Transform sign;
        float timer;
        float unit = 1f;
        Action done;

        /// <param name="board">Game board (board units: 1 = one cell).</param>
        /// <param name="boardSize">Board width in cells, to size the sign.</param>
        public void Show(Transform board, float boardSize, int score, bool confetti, Action onDone)
        {
            Clear();
            done = onDone;
            timer = Duration;

            root = Visuals.Group(board, "Celebration");
            float s = boardSize / 10f;
            unit = s;

            sign = Visuals.Group(root, "Sign");
            sign.localPosition = new Vector3(0f, 2.2f * s, 0f);
            Visuals.Prim(PrimitiveType.Cube, sign, "Panel", Visuals.FloorDark, Vector3.zero, new Vector3(5f * s, 2.2f * s, 0.15f * s));
            var text = new GameObject("Score").AddComponent<TextMesh>();
            text.transform.SetParent(sign, false);
            text.transform.localPosition = new Vector3(0f, 0f, -0.1f * s);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = score.ToString();
            text.fontSize = 96;
            text.characterSize = 0.06f * s;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = score >= 70 ? Visuals.Goal : score >= 40 ? Visuals.PacmanYellow : Visuals.Warning;
            sign.localScale = Vector3.one * 0.01f;

            if (!confetti) return;
            var rng = new System.Random();
            for (int i = 0; i < 70; i++)
            {
                var color = ConfettiColors[i % ConfettiColors.Length];
                var t = Visuals.Prim(PrimitiveType.Cube, root, "Confetti", color,
                    new Vector3(0f, 0.5f * s, 0f), new Vector3(0.25f, 0.02f, 0.15f) * s).transform;
                float angle = (float)(rng.NextDouble() * Math.PI * 2);
                float out_ = (float)(1.5 + rng.NextDouble() * 3) * s;
                bits.Add(new Bit
                {
                    T = t,
                    Velocity = new Vector3(Mathf.Cos(angle) * out_, (float)(5 + rng.NextDouble() * 4) * s, Mathf.Sin(angle) * out_),
                    Spin = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * 720f,
                });
            }
        }

        void Update()
        {
            if (root == null) return;
            float dt = Time.deltaTime;
            timer -= dt;

            if (sign != null)
            {
                // pop-in with a little overshoot, then face the camera
                float age = Duration - timer;
                float k = Mathf.Clamp01(age / 0.35f);
                float pop = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f) : 1f;
                sign.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                var cam = Camera.main;
                if (cam != null)
                    sign.rotation = Quaternion.LookRotation(sign.position - cam.transform.position, cam.transform.up);
            }

            float gravity = 12f * unit;
            foreach (var b in bits)
            {
                b.Velocity += Vector3.down * (gravity * dt);
                b.Velocity *= 1f - 0.8f * dt;
                b.T.localPosition += b.Velocity * dt;
                b.T.Rotate(b.Spin * dt, Space.Self);
            }

            if (timer <= 0f)
            {
                var callback = done;
                Clear();
                callback?.Invoke();
            }
        }

        public void Clear()
        {
            bits.Clear();
            if (root != null) Destroy(root.gameObject);
            root = null;
            sign = null;
            done = null;
        }
    }
}
