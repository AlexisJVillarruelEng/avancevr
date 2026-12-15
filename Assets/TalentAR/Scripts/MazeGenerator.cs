using System.Collections.Generic;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>
    /// Builds the 3D maze (floor + walls) for a <see cref="MazeGrid"/> generated with DFS.
    /// Walls are merged into long boxes, so an 18 x 12 maze stays at ~100 draw-cheap cubes.
    /// </summary>
    public static class MazeGenerator
    {
        public const float WallThickness = 0.14f;
        public const float WallHeight = 0.6f;

        /// <summary>Builds floor and merged walls. Returns the wall boxes used by the ball physics.</summary>
        public static List<Box2> Build(MazeGrid maze, Transform parent, Color wallColor, Color floorColor)
        {
            Visuals.Prim(PrimitiveType.Cube, parent, "Floor", floorColor,
                new Vector3(0f, -0.05f, 0f), new Vector3(maze.Cols + WallThickness, 0.1f, maze.Rows + WallThickness));

            var boxes = maze.BuildWallBoxes(WallThickness);
            var walls = Visuals.Group(parent, "Walls");
            foreach (var b in boxes) AddWall(walls, b, wallColor);
            return boxes;
        }

        public static GameObject AddWall(Transform parent, Box2 b, Color color)
        {
            var c = b.Center;
            var s = b.Size;
            return Visuals.Prim(PrimitiveType.Cube, parent, "Wall", color,
                new Vector3(c.X, WallHeight / 2f, c.Z), new Vector3(s.X, WallHeight, s.Z));
        }

        /// <summary>Goal marker on a cell (green pad + glowing cube, like the printed sheet).</summary>
        public static Transform AddGoal(Transform parent, Vec2 center)
        {
            var goal = Visuals.Group(parent, "Goal");
            goal.localPosition = Visuals.ToLocal(center, 0f);
            Visuals.Prim(PrimitiveType.Cube, goal, "Pad", Visuals.Goal, new Vector3(0f, 0.01f, 0f), new Vector3(0.8f, 0.02f, 0.8f));
            Visuals.Prim(PrimitiveType.Sphere, goal, "Beacon", Visuals.Goal, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.45f);
            return goal;
        }
    }
}
