using System.Collections.Generic;
using TalentAR.Core;
using UnityEngine;

namespace TalentAR
{
    /// <summary>Palette, shared materials and primitive helpers (no colliders: physics runs in TalentAR.Core).</summary>
    public static class Visuals
    {
        public static readonly Color MazeBlue = Hex("3B82F6");
        public static readonly Color MazeWall = Hex("8B93F8");
        public static readonly Color PacmanYellow = Hex("FACC15");
        public static readonly Color PacmanWall = Hex("2B3CFF");
        public static readonly Color CollapseOrange = Hex("F97316");
        public static readonly Color Floor = Hex("4A3B35");
        public static readonly Color FloorDark = Hex("1E1B2E");
        public static readonly Color Goal = Hex("22C55E");
        public static readonly Color Ball = Hex("FDE047");
        public static readonly Color Warning = Hex("EF4444");

        static Material baseMaterial;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Color GameColor(GameId game) =>
            game == GameId.Maze ? MazeBlue : game == GameId.Pacman ? PacmanYellow : CollapseOrange;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        /// <summary>Shared lit material per color (GPU instancing on, so 183 pellets cost little).</summary>
        public static Material Mat(Color color)
        {
            if (cache.TryGetValue(color, out var m) && m != null) return m;
            if (baseMaterial == null)
            {
                baseMaterial = Resources.Load<Material>("TalentAR/TalentAR_Lit");
                if (baseMaterial == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    baseMaterial = new Material(shader);
                }
            }
            m = new Material(baseMaterial) { color = color, enableInstancing = true };
            cache[color] = m;
            return m;
        }

        /// <summary>Unique material for objects that change color over time (Collapse tiles).</summary>
        public static Material UniqueMat(Color color)
        {
            var m = new Material(Mat(color)) { color = color };
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, string name, Color color,
            Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public static Vector3 ToLocal(Vec2 p, float y) => new Vector3(p.X, y, p.Z);

        public static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
