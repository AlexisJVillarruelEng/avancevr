using System.Collections.Generic;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// The rolling ball. Physics (force = slope x 40, max 6 u/s, continuous collisions) lives in
    /// <see cref="BallPhysics"/>; this component only feeds it the tilt and draws the ball rolling.
    /// </summary>
    public class BallController : MonoBehaviour
    {
        public readonly BallPhysics Sim = new BallPhysics();
        public IReadOnlyList<Box2> Walls;
        Transform visual;

        public Vec2 Position => Sim.Position;
        public float Radius => Sim.Radius;

        public static BallController Create(Transform parent, Vec2 start)
        {
            var root = Visuals.Group(parent, "Ball");
            var ball = root.gameObject.AddComponent<BallController>();
            ball.visual = Visuals.Prim(PrimitiveType.Sphere, root, "Sphere", Visuals.Ball,
                Vector3.zero, Vector3.one * (ball.Sim.Radius * 2f)).transform;
            ball.Teleport(start);
            return ball;
        }

        public void Teleport(Vec2 p)
        {
            Sim.Reset(p);
            transform.localPosition = Visuals.ToLocal(p, Sim.Radius);
        }

        public void Step(Vec2 slope, float dt)
        {
            var before = Sim.Position;
            Sim.Step(slope, dt, Walls);
            transform.localPosition = Visuals.ToLocal(Sim.Position, Sim.Radius);

            // rolling look: rotate around the axis perpendicular to the motion
            var delta = Sim.Position - before;
            float dist = delta.Length;
            if (dist > 1e-5f && visual != null)
            {
                var axis = new Vector3(delta.Z, 0f, -delta.X).normalized;
                visual.Rotate(transform.TransformDirection(axis), dist / Sim.Radius * Mathf.Rad2Deg, Space.World);
            }
        }

        public void SetVisible(bool visible)
        {
            if (visual != null) visual.gameObject.SetActive(visible);
        }
    }
}
