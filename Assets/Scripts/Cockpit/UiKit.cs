// UiKit.cs
// Small helpers that build uGUI elements from code: shapes drawn into
// textures at start-up (circle, ring, rounded box), images, labels and
// press-and-hold buttons. No art files are needed.

using UnityEngine;
using UnityEngine.UI;

namespace DrivingTrainer.Hud
{
    public static class UiKit
    {
        static Font font;
        static Sprite white, circle, ring, rounded;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite White { get { if (white == null) white = MakeRoundShape(8, 0f, 0f); return white; } }
        public static Sprite Circle { get { if (circle == null) circle = MakeDisc(128, 0f); return circle; } }
        public static Sprite Ring { get { if (ring == null) ring = MakeDisc(256, 0.80f); return ring; } }
        /// <summary>Rounded box for 9-slicing (Image.Type.Sliced).</summary>
        public static Sprite Rounded { get { if (rounded == null) rounded = MakeRoundShape(64, 18f, 22f); return rounded; } }

        // ------------------------------------------------------------------

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
                                Sprite sprite, Color colour, bool raycast = false)
        {
            var rt = Rect(name, parent, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = colour;
            img.raycastTarget = raycast;
            if (sprite == Rounded) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text Label(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
                                 string text, int fontSize, Color colour,
                                 TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect(name, parent, anchor, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = colour;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static TapButton Button(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size,
                                       string text, int fontSize = 24)
        {
            var img = Img(name, parent, anchor, pos, size, Rounded, TapButton.Idle, raycast: true);
            var b = img.gameObject.AddComponent<TapButton>();
            b.Background = img;
            b.Caption = Label("Text", img.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, text, fontSize, Color.white);
            return b;
        }

        // ------------------------------------------------------------------

        /// <summary>A filled disc, or a ring when inner (0..1 of the radius) is above 0. Soft 1.5-pixel edges.</summary>
        static Sprite MakeDisc(int size, float inner)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Disc" + size };
            float r = size / 2f, ri = r * inner;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    float a = Mathf.Clamp01((r - d) / 1.5f);
                    if (inner > 0f) a *= Mathf.Clamp01((d - ri) / 1.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A white box with rounded corners (radius in pixels) and a 9-slice border.</summary>
        static Sprite MakeRoundShape(int size, float radius, float border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Round" + size };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a = 1f;
                    if (radius > 0f)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                        float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        a = Mathf.Clamp01((radius - d) / 1.5f);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                                 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }
    }
}
