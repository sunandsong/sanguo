using System.Collections.Generic;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 界面风格「皮影剪纸」（设计稿：方案 06）：朱红 / 绛紫的透光皮影色块，4 像素墨色粗边 + 5 像素硬投影，
    /// 左上右下小圆角、右上左下大圆角，内圈一道金线，左侧金色菱形花孔。首页、关于我们、地图上的按钮、设置页、菜单共用这里。
    /// 尺寸参数都是虚拟像素，k 是整体缩放（横屏放不下时缩小）。
    /// </summary>
    public static class Theme
    {
        // ---------------- 颜色 ----------------
        public static readonly Color Edge = new Color32(37, 19, 30, 255);          // 墨色粗边、硬投影
        public static readonly Color GoldLine = new Color32(255, 192, 107, 145);   // 内圈金线
        public static readonly Color Ink = new Color32(255, 240, 196, 255);        // 红底上的字
        public static readonly Color Plate = new Color32(183, 52, 66, 255);        // 普通按钮：绛红
        public static readonly Color Accent = new Color32(218, 82, 54, 255);       // 主按钮：朱红
        public static readonly Color AccentInk = new Color32(255, 246, 200, 255);
        public static readonly Color Paper = new Color32(255, 211, 148, 255);      // 纸面：面板、卡片
        public static readonly Color PaperInk = new Color32(64, 23, 41, 255);
        public static readonly Color Danger = new Color32(88, 25, 50, 255);        // 退出：深酒红
        public static readonly Color DangerInk = new Color32(255, 241, 189, 255);
        public static readonly Color Stick = new Color32(146, 42, 73, 203);        // 摇杆底座（半透明）
        public static readonly Color Flare = new Color32(255, 224, 143, 255);      // 「对话」提示光环
        public static readonly Color Divider = new Color32(127, 43, 77, 102);         // 纸面上的分隔线
        public static readonly Color SwitchOff = new Color32(88, 49, 68, 255);
        public static readonly Color SwitchOn = new Color32(156, 33, 57, 255);
        public static readonly Color Knob = new Color32(255, 228, 162, 255);
        public static readonly Color StripeA = new Color32(161, 43, 68, 255);      // 戏幕斜条纹
        public static readonly Color StripeB = new Color32(129, 36, 62, 255);
        public static readonly Color Shade = new Color32(12, 14, 22, 171);         // 弹窗底下压暗

        static bool Repaint { get { return Event.current.type == EventType.Repaint; } }

        // ---------------- 形状 ----------------

        /// <summary>剪纸形：左上、右下小圆角，右上、左下大圆角。按大圆角半径缓存一张白色遮罩九宫格，用 GUI.color 着色。</summary>
        public static void Shape(Rect r, Color c)
        {
            if (!Repaint || r.width <= 0 || r.height <= 0) return;
            int big = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(22f, Mathf.Min(r.width, r.height) * 0.4f)), 2, 22);
            var st = ShapeStyle(big);
            var old = GUI.color;
            GUI.color = old * c;
            st.Draw(r, false, false, false, false);
            GUI.color = old;
        }

        static readonly Dictionary<int, GUIStyle> shapeStyles = new Dictionary<int, GUIStyle>();

        static GUIStyle ShapeStyle(int big)
        {
            GUIStyle st;
            if (shapeStyles.TryGetValue(big, out st)) return st;
            int small = Mathf.Max(1, Mathf.RoundToInt(big * 5f / 22f));
            int b = big + 2, n = b * 2 + 4;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // 贴图 y 朝上：上半是屏幕上的上边。左上 / 右下用小圆角，右上 / 左下用大圆角
                    bool left = x < n / 2, top = y >= n / 2;
                    float rad = left == top ? small : big;
                    float cx = left ? rad : n - rad, cy = top ? n - rad : rad;
                    float dx = left ? Mathf.Max(0, cx - (x + 0.5f)) : Mathf.Max(0, (x + 0.5f) - cx);
                    float dy = top ? Mathf.Max(0, (y + 0.5f) - cy) : Mathf.Max(0, cy - (y + 0.5f));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            st = new GUIStyle { border = new RectOffset(b, b, b, b) };
            st.normal.background = tex;
            return shapeStyles[big] = st;
        }

        /// <summary>
        /// 一块剪纸面：5 像素硬投影（按下时没有、整体下沉 4 像素）+ 4 像素墨边 + 填充 + 内圈 2 像素金线，可选左侧菱形花孔。
        /// 返回实际画出来的框（按下时下沉过），里面的字、图标照它摆。
        /// </summary>
        public static Rect Surface(Rect r, Color fill, float k = 1f, bool pressed = false, bool disabled = false, bool diamond = false)
        {
            if (pressed) r.y += 4 * k;
            if (disabled) fill = Color.Lerp(Gray(fill), new Color(0.35f, 0.33f, 0.36f), 0.3f);
            float a = disabled ? 0.62f : 1f;
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * a);
            if (!pressed) Shape(new Rect(r.x, r.y + 5 * k, r.width, r.height), Edge);
            Shape(r, Edge);
            var inner = Inset(r, 4 * k);
            Shape(inner, GoldLine);
            Shape(Inset(inner, 2 * k), fill);
            if (diamond) Diamond(new Vector2(r.x + 15.5f * k, r.center.y), 13 * k);
            GUI.color = old;
            return r;
        }

        /// <summary>圆形剪纸面（摇杆、情境按钮）：同样的墨边、硬投影、金线。</summary>
        public static Vector2 Circle(Vector2 c, float radius, Color fill, float k = 1f, bool pressed = false)
        {
            if (pressed) c.y += 4 * k;
            if (!pressed) Dot(Round(c + new Vector2(0, 5 * k), radius), Fade(Edge, fill.a));
            Dot(Round(c, radius), Fade(Edge, fill.a));
            Dot(Round(c, radius - 4 * k), Fade(GoldLine, fill.a));
            Dot(Round(c, radius - 6 * k), fill);
            return c;
        }

        /// <summary>金色菱形花孔：墨边、红圈、金心，转 45 度。</summary>
        public static void Diamond(Vector2 c, float size)
        {
            if (!Repaint) return;
            var old = GUI.matrix;
            var p = (Vector3)c;
            GUI.matrix = old * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one);
            float h = size * 0.5f;
            Box(new Rect(c.x - h, c.y - h, size, size), new Color32(46, 20, 38, 255));
            Box(new Rect(c.x - h + 2, c.y - h + 2, size - 4, size - 4), new Color32(187, 66, 62, 255));
            Box(new Rect(c.x - h + 4, c.y - h + 4, size - 8, size - 8), new Color32(255, 210, 121, 255));
            GUI.matrix = old;
        }

        /// <summary>虚线框（关于我们的内圈）。</summary>
        public static void DashedRect(Rect r, Color c, float w = 2f, float dash = 7f, float gap = 5f)
        {
            if (!Repaint) return;
            for (float x = r.x; x < r.xMax; x += dash + gap)
            {
                float len = Mathf.Min(dash, r.xMax - x);
                Box(new Rect(x, r.y, len, w), c);
                Box(new Rect(x, r.yMax - w, len, w), c);
            }
            for (float y = r.y; y < r.yMax; y += dash + gap)
            {
                float len = Mathf.Min(dash, r.yMax - y);
                Box(new Rect(r.x, y, w, len), c);
                Box(new Rect(r.xMax - w, y, w, len), c);
            }
        }

        /// <summary>虚线圆（摇杆底座内圈）：一圈小短划。</summary>
        public static void DashedCircle(Vector2 c, float radius, Color col, float w = 2f)
        {
            if (!Repaint) return;
            int n = Mathf.Max(8, Mathf.RoundToInt(radius * 2 * Mathf.PI / 10f));
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = a0 + Mathf.PI * 2 / n * 0.55f;
                Line(c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius, w, col);
            }
        }

        /// <summary>戏幕斜条纹铺满 r（关于我们的背景）。</summary>
        public static void Stripes(Rect r)
        {
            if (!Repaint) return;
            if (stripeTex == null)
            {
                const int n = 48;   // 45° 条纹，每道宽 17 → 沿 x+y 方向周期 24，48 正好无缝平铺
                stripeTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Repeat };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        px[y * n + x] = (x + y) % 48 < 24 ? (Color32)StripeA : (Color32)StripeB;
                stripeTex.SetPixels32(px);
                stripeTex.Apply(false, true);
            }
            GUI.DrawTextureWithTexCoords(r, stripeTex, new Rect(0, 0, r.width / 48f, r.height / 48f));
        }

        static Texture2D stripeTex;

        // ---------------- 开关、按钮 ----------------

        /// <summary>方拨片开关（66×44 的点击区，里面一条 30 高的槽 + 20 方钮）。</summary>
        public static void Switch(Rect r, bool on, float k = 1f)
        {
            var track = new Rect(r.x, r.center.y - 15 * k, r.width, 30 * k);
            Box(track, Edge);
            Box(Inset(track, 2 * k), on ? SwitchOn : SwitchOff);
            float d = 20 * k;
            var knob = new Rect(on ? track.xMax - 5 * k - d : track.x + 5 * k, track.center.y - d * 0.5f, d, d);
            Box(knob, Knob);
        }

        /// <summary>带字的剪纸按钮。返回实际框。</summary>
        public static Rect Button(Rect r, string label, int size, Color fill, Color ink, float k = 1f, bool pressed = false, bool disabled = false, bool diamond = false)
        {
            var s = Surface(r, fill, k, pressed, disabled, diamond);
            var tr = diamond ? new Rect(s.x + 12 * k, s.y, s.width - 12 * k, s.height) : s;
            Gfx.Text(tr, label, size, disabled ? Fade(ink, 0.7f) : ink, TextAnchor.MiddleCenter, false, false);
            return s;
        }

        // ---------------- 线条图标（24 格的设计稿坐标）----------------

        /// <summary>画一个图标：back / close / gear / chat / menu / music / sound / vibrate。bg 是底色（画空心圆用）。</summary>
        public static void Icon(string name, Rect r, Color col, Color bg)
        {
            if (!Repaint) return;
            float s = r.width / 24f, w = Mathf.Max(1.5f, 2.2f * s);
            System.Func<float, float, Vector2> P = (x, y) => new Vector2(r.x + x * s, r.y + y * s);
            switch (name)
            {
                case "back":
                    Line(P(15, 5), P(8, 12), w, col); Line(P(8, 12), P(15, 19), w, col); Line(P(8, 12), P(20, 12), w, col);
                    break;
                case "close":
                    Line(P(6, 6), P(18, 18), w, col); Line(P(18, 6), P(6, 18), w, col);
                    break;
                case "menu":
                    for (int i = 0; i < 3; i++) Line(P(4, 6 + i * 6), P(20, 6 + i * 6), w, col);
                    break;
                case "gear":
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        var d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                        Line(P(12, 12) + d * 10 * s, P(12, 12) + d * 7 * s, 3.6f * s, col);
                    }
                    Dot(Round(P(12, 12), 9 * s), col);
                    Dot(Round(P(12, 12), 5 * s), bg);
                    Dot(Round(P(12, 12), 2.2f * s), col);
                    break;
                case "chat":
                    Poly(new[] { P(3, 5), P(21, 5), P(21, 17), P(10, 17), P(5, 21), P(5, 17), P(3, 17) }, w, col);
                    for (int i = 0; i < 3; i++) Dot(Round(P(7 + i * 5, 11), 1.4f * s), col);
                    break;
                case "music":
                    Line(P(9, 17), P(9, 5), w, col); Line(P(9, 5), P(20, 3), w, col); Line(P(20, 3), P(20, 15), w, col); Line(P(9, 8), P(20, 6), w, col);
                    RingIcon(P(6, 17), 3 * s, w, col, bg); RingIcon(P(17, 15), 3 * s, w, col, bg);
                    break;
                case "sound":
                    Poly(new[] { P(3, 9), P(7, 9), P(12, 5), P(12, 19), P(7, 15), P(3, 15) }, w, col);
                    Line(P(16, 9), P(18, 12), w, col); Line(P(18, 12), P(16, 15), w, col);
                    Line(P(19, 6), P(22.5f, 12), w, col); Line(P(22.5f, 12), P(19, 18), w, col);
                    break;
                case "vibrate":
                    Poly(new[] { P(8, 3), P(16, 3), P(16, 21), P(8, 21) }, w, col);
                    Line(P(4, 7), P(4, 17), w, col); Line(P(20, 7), P(20, 17), w, col);
                    break;
            }
        }

        static void RingIcon(Vector2 c, float radius, float w, Color col, Color bg)
        {
            Dot(Round(c, radius + w * 0.5f), col);
            Dot(Round(c, radius - w * 0.5f), bg);
        }

        static void Poly(Vector2[] pts, float w, Color col)
        {
            for (int i = 0; i < pts.Length; i++) Line(pts[i], pts[(i + 1) % pts.Length], w, col);
        }

        /// <summary>圆头粗线：转好角度画一条胶囊。</summary>
        public static void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            var mid = (a + b) * 0.5f;
            var old = GUI.matrix;
            var p = (Vector3)mid;
            GUI.matrix = old * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one);
            Dot(new Rect(mid.x - len * 0.5f - w * 0.5f, mid.y - w * 0.5f, len + w, w), c);
            GUI.matrix = old;
        }

        // ---------------- 小工具 ----------------

        // Gfx.Pill / Gfx.Rect 会把 GUI.color 直接换掉，这里先乘上外面的 GUI.color（淡入淡出时整体跟着透明）
        static void Dot(Rect r, Color c) { Gfx.Pill(r, GUI.color * c); }
        static void Box(Rect r, Color c) { Gfx.Rect(r, GUI.color * c); }

        public static Rect Round(Vector2 c, float r) { return new Rect(c.x - r, c.y - r, r * 2, r * 2); }
        public static Rect Inset(Rect r, float d) { return new Rect(r.x + d, r.y + d, r.width - d * 2, r.height - d * 2); }
        public static Color Fade(Color c, float a) { c.a *= a; return c; }
        static Color Gray(Color c) { float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; return new Color(l, l, l, c.a); }
    }
}
