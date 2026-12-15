using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TalentAR
{
    /// <summary>Small helpers to build uGUI from code (rounded 9-slice sprite generated at runtime).</summary>
    public static class UiKit
    {
        public static readonly Color Bg = Visuals.Hex("0F1222");
        public static readonly Color Card = Visuals.Hex("1E2235");
        public static readonly Color CardLight = Visuals.Hex("2A2F47");
        public static readonly Color Text = Color.white;
        public static readonly Color Muted = Visuals.Hex("A3A9C2");
        public static readonly Color Green = Visuals.Hex("22C55E");
        public static readonly Color Red = Visuals.Hex("EF4444");
        public static readonly Color Dark = Visuals.Hex("0B0D18");

        static Font font;
        static Sprite rounded;

        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>White rounded rectangle, sliced, so any Image gets rounded corners.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 64, radius = 24;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                        float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                        float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return rounded;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, bool round = true)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.color = color;
            if (round) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = Rect(parent, "Text").gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, Color textColor, UnityAction onClick,
            float width = 360, float height = 110, int fontSize = 40)
        {
            var img = Panel(parent, "Button " + label, color);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            var t = Label(img.transform, label, fontSize, textColor, TextAnchor.MiddleCenter, true);
            Stretch(t.rectTransform);
            Size(img.gameObject, width, height);
            return button;
        }

        public static InputField Input(Transform parent, string placeholder, InputField.ContentType type, int limit)
        {
            var bg = Panel(parent, "Input", CardLight);
            var field = bg.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;

            var text = Label(bg.transform, "", 40, Text, TextAnchor.MiddleLeft);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(text.rectTransform, 32, 32, 8, 8);
            var ph = Label(bg.transform, placeholder, 40, Muted, TextAnchor.MiddleLeft);
            ph.fontStyle = FontStyle.Italic;
            Stretch(ph.rectTransform, 32, 32, 8, 8);

            field.textComponent = text;
            field.placeholder = ph;
            field.contentType = type;
            field.characterLimit = limit;
            Size(bg.gameObject, -1, 110);
            return field;
        }

        public static RectTransform Column(Transform parent, string name, float spacing, TextAnchor align = TextAnchor.UpperCenter,
            int padding = 0, bool expandWidth = true)
        {
            var rt = Rect(parent, name);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = align;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = expandWidth;
            v.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(Transform parent, string name, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Preferred size for layout groups (-1 = leave free).</summary>
        public static LayoutElement Size(GameObject go, float width, float height, float flexibleWidth = -1)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (width >= 0) { le.preferredWidth = width; le.minWidth = Math.Min(width, 120); }
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        public static void Fit(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        /// <summary>Three colored bars (blue, yellow, orange) under the logo.</summary>
        public static void BrandBars(Transform parent)
        {
            var row = Row(parent, "Bars", 14);
            foreach (var c in new[] { Visuals.MazeBlue, Visuals.PacmanYellow, Visuals.CollapseOrange })
                Size(Panel(row, "Bar", c).gameObject, 70, 10);
        }

        public static void Destroy(GameObject go)
        {
            if (go != null) UnityEngine.Object.Destroy(go);
        }
    }
}
