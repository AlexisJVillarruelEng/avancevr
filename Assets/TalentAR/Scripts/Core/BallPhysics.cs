using System;
using System.Collections.Generic;

namespace TalentAR.Core
{
    /// <summary>2D vector on the board plane (X = right, Z = forward).</summary>
    [Serializable]
    public struct Vec2
    {
        public float X;
        public float Z;

        public Vec2(float x, float z) { X = x; Z = z; }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);
        public float Length => (float)Math.Sqrt(X * X + Z * Z);
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Z + b.Z);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Z - b.Z);
        public static Vec2 operator *(Vec2 a, float k) => new Vec2(a.X * k, a.Z * k);
        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Z * b.Z;
        public override string ToString() => $"({X:0.###}, {Z:0.###})";
    }

    /// <summary>Axis-aligned box on the board plane.</summary>
    [Serializable]
    public struct Box2
    {
        public float MinX, MinZ, MaxX, MaxZ;

        public Box2(float minX, float minZ, float maxX, float maxZ)
        {
            MinX = minX; MinZ = minZ; MaxX = maxX; MaxZ = maxZ;
        }

        public Vec2 Center => new Vec2((MinX + MaxX) / 2f, (MinZ + MaxZ) / 2f);
        public Vec2 Size => new Vec2(MaxX - MinX, MaxZ - MinZ);
    }

    /// <summary>
    /// Rolling ball on a tilted board, in board units (1 unit = 1 maze cell).
    /// Same model as a Rigidbody pushed with Force = (gx, 0, gz) * 40 and a 6 u/s speed cap, but deterministic,
    /// independent of the AR scale (the board is only 15 cm wide) and continuous: it sub-steps so the ball
    /// never moves more than a fraction of its radius per step, so it cannot tunnel through walls.
    /// </summary>
    public sealed class BallPhysics
    {
        public float Radius = 0.28f;
        public float ForceScale = 40f;
        public float MaxSpeed = 6f;
        public float RollingDamping = 1.2f;   // 1/s, keeps the ball controllable
        public float Restitution = 0.25f;     // bounce on walls

        public Vec2 Position;
        public Vec2 Velocity;

        public void Reset(Vec2 position)
        {
            Position = position;
            Velocity = Vec2.Zero;
        }

        /// <param name="tilt">Board slope (gx, gz), each in [-1, 1]; |tilt| = sin(angle).</param>
        public void Step(Vec2 tilt, float dt, IReadOnlyList<Box2> walls)
        {
            if (dt <= 0f || float.IsNaN(dt)) return;

            float maxMove = Radius * 0.25f;
            int steps = Math.Max(1, (int)Math.Ceiling(MaxSpeed * dt / maxMove));
            float h = dt / steps;

            for (int i = 0; i < steps; i++)
            {
                Velocity += tilt * (ForceScale * h);
                Velocity *= Math.Max(0f, 1f - RollingDamping * h);

                float speed = Velocity.Length;
                if (speed > MaxSpeed) Velocity *= MaxSpeed / speed;

                Position += Velocity * h;
                if (walls != null) ResolveCollisions(walls);
            }
        }

        void ResolveCollisions(IReadOnlyList<Box2> walls)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < walls.Count; i++)
                {
                    var b = walls[i];
                    float cx = Math.Clamp(Position.X, b.MinX, b.MaxX);
                    float cz = Math.Clamp(Position.Z, b.MinZ, b.MaxZ);
                    var delta = new Vec2(Position.X - cx, Position.Z - cz);
                    float dist = delta.Length;
                    if (dist >= Radius) continue;

                    Vec2 normal;
                    float push;
                    if (dist > 1e-5f)
                    {
                        normal = delta * (1f / dist);
                        push = Radius - dist;
                    }
                    else
                    {
                        // center inside the box: push out along the shallowest axis
                        float left = Position.X - b.MinX, right = b.MaxX - Position.X;
                        float down = Position.Z - b.MinZ, up = b.MaxZ - Position.Z;
                        float min = Math.Min(Math.Min(left, right), Math.Min(down, up));
                        if (min == left) normal = new Vec2(-1, 0);
                        else if (min == right) normal = new Vec2(1, 0);
                        else if (min == down) normal = new Vec2(0, -1);
                        else normal = new Vec2(0, 1);
                        push = min + Radius;
                    }

                    Position += normal * push;
                    float vn = Vec2.Dot(Velocity, normal);
                    if (vn < 0f) Velocity -= normal * ((1f + Restitution) * vn);
                }
            }
        }
    }
}
