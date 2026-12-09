using System.Collections.Generic;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 界面风格「Q 萌糖果胶囊」（设计稿：方案 16）：亮色软糖按钮 = 3 像素白描边 + 底下深一号的厚边（6 + 2 像素，立体感）
    /// + 顶部椭圆果冻高光，按下整体下沉、厚边变薄；面板是奶白 / 深蓝大圆角卡片，白边 + 厚边。
    /// 字是白色粗体 + 深色描边 + 字底投影。首页、关于我们、地图按钮、设置页、菜单、战斗共用这里。
    /// 尺寸参数都是虚拟像素，k 是整体缩放（横屏放不下时缩小）。
    /// </summary>
    public static class Theme
    {
        // ---------------- 颜色 ----------------
        public static readonly Color Ink = Color.white;                             // 按钮上的字
        public static readonly Color Plate = new Color32(93, 201, 255, 255);       // 普通 / 导航按钮：天蓝
        public static readonly Color Accent = new Color32(255, 174, 66, 255);      // 主按钮：橙黄
        public static readonly Color AccentInk = Color.white;
        public static readonly Color Paper = new Color32(255, 247, 232, 255);      // 奶白卡片：设置、关于我们
        public static readonly Color PaperInk = new Color32(40, 56, 90, 255);      // 卡片上的深蓝字
        public static readonly Color Danger = new Color32(255, 114, 140, 255);     // 退出 / 放生：红粉
        public static readonly Color DangerInk = Color.white;
        public static readonly Color Panel = new Color32(44, 62, 104, 255);        // 对话框、菜单面板：深蓝（字是白的）
        public static readonly Color Stick = new Color32(68, 113, 169, 200);       // 摇杆底座（半透明）
        public static readonly Color Flare = new Color32(255, 218, 97, 255);       // 「对话」提示光环
        public static readonly Color Divider = new Color32(191, 211, 239, 255);    // 卡片上的分隔线
        public static readonly Color SwitchOff = new Color32(130, 146, 173, 255);
        public static readonly Color SwitchOn = new Color32(41, 158, 230, 255);
        public static readonly Color Knob = Color.white;
        public static readonly Color SkyTop = new Color32(141, 227, 251, 255);     // 关于我们的天空底
        public static readonly Color SkyBottom = new Color32(82, 92, 178, 255);
        public static readonly Color Star = new Color32(255, 196, 72, 255);        // 金色星星点缀
        public static readonly Color Shade = new Color32(23, 32, 60, 192);         // 弹窗底下压暗

        static readonly Color Border = new Color32(255, 253, 245, 255);            // 白描边
        static readonly Color DropShadow = new Color32(20, 33, 59, 85);            // 厚边下面的软投影

        static bool Repaint { get { return Event.current.type == EventType.Repaint; } }

        // ---------------- 配色推导 ----------------

        /// <summary>按钮的一组颜色：顶部亮色、面色、底部暗带、厚边（侧面）、最外深边（也是字的描边色）。</summary>
        public struct Candy { public Color Top, Face, Low, Side, Edge; }

        /// <summary>设计稿里给了值的几种颜色直接用，其它颜色按明度推导。</summary>
        public static Candy CandyOf(Color fill)
        {
            fill.a = 1;
            if (Same(fill, Accent)) return C(fill, 0xffe18a, 0xed8c25, 0xba591e, 0x814522);
            if (Same(fill, Plate)) return C(fill, 0xbbf3ff, 0x35a4f2, 0x2573bd, 0x254d82);
            if (Same(fill, Danger)) return C(fill, 0xffc5d1, 0xfc537c, 0xbf3861, 0x822445);
            if (Same(fill, Paper)) return C(fill, 0xffffff, 0xfff3dd, 0xddc9a8, 0x9d816c);
            float h, s, v;
            Color.RGBToHSV(fill, out h, out s, out v);
            return new Candy
            {
                Top = Color.Lerp(fill, Color.white, 0.4f),
                Face = fill,
                Low = Color.HSVToRGB(h, Mathf.Min(1, s * 1.08f), v * 0.9f),
                Side = Color.HSVToRGB(h, Mathf.Min(1, s * 1.12f), v * 0.68f),
                Edge = Color.HSVToRGB(h, Mathf.Min(1, s * 1.15f), v * 0.45f),
            };
        }

        /// <summary>按钮字的描边色（= 厚边最外层的深色）。</summary>
        public static Color EdgeOf(Color fill) { return CandyOf(fill).Edge; }

        static readonly Candy Disabled = C(new Color32(189, 198, 209, 255), 0xe3e8ee, 0xa8b4c4, 0x778599, 0x525f73);

        static Candy C(Color face, int top, int low, int side, int edge)
        {
            return new Candy { Top = Hex(top), Face = face, Low = Hex(low), Side = Hex(side), Edge = Hex(edge) };
        }

        static Color Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
        static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f; }

        // ---------------- 形状 ----------------

        /// <summary>圆角矩形：半径 = min(短边一半, rad)，按半径缓存白色九宫格，用 GUI.color × c 着色。</summary>
        public static void Shape(Rect r, Color c, float rad)
        {
            if (!Repaint || r.width <= 0 || r.height <= 0) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(rad, Mathf.Min(r.width, r.height) * 0.5f)), 1, 64);
            var st = ShapeStyle(n);
            var old = GUI.color;
            GUI.color = old * c;
            st.Draw(Gfx.P(r), false, false, false, false);
            GUI.color = old;
        }

        static readonly Dictionary<int, GUIStyle> shapeStyles = new Dictionary<int, GUIStyle>();

        static GUIStyle ShapeStyle(int rad)
        {
            GUIStyle st;
            if (shapeStyles.TryGetValue(rad, out st)) return st;
            int n = rad * 2 + 2;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad - x - 0.5f, x + 0.5f - (n - rad)));
                    float dy = Mathf.Max(0, Mathf.Max(rad - y - 0.5f, y + 0.5f - (n - rad)));
                    float a = Mathf.Clamp01(rad - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            st = new GUIStyle { border = new RectOffset(rad, rad, rad, rad) };
            st.normal.background = tex;
            return shapeStyles[rad] = st;
        }

        /// <summary>
        /// 一块软糖面。矮的（按钮、名牌，高 ≤ 90k）是胶囊：白边 3、厚边 6 + 2、底部暗带、顶部椭圆高光；
        /// 高的（卡片、面板）是大圆角卡片：白边 4、厚边 8 + 3，没有高光。
        /// 按下：下沉、厚边只剩 1 + 1。fill 的 alpha 让整块一起半透明。
        /// 返回实际画出来的框（按下时下沉过），里面的字、图标照它摆。diamond = 右上角贴一颗金色小星星。
        /// </summary>
        public static Rect Surface(Rect r, Color fill, float k = 1f, bool pressed = false, bool disabled = false, bool diamond = false)
        {
            bool card = r.height > 90 * k;
            if (!card && !pressed && !disabled) pressed = Gfx.Held(r);   // 手指按着这颗按钮：下沉（松手才触发）
            float side = (card ? 8 : 6) * k, edge = (card ? 11 : 8) * k;
            if (pressed) { r.y += side - k; side = k; edge = 2 * k; }
            var pal = disabled ? Disabled : CandyOf(fill);
            float rad = card ? 30 * k : r.height * 0.5f;
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * fill.a);

            if (!pressed) Shape(new Rect(r.x, r.y + edge + 3 * k, r.width, r.height), DropShadow, rad);
            Shape(new Rect(r.x, r.y + edge, r.width, r.height), pal.Edge, rad);
            Shape(new Rect(r.x, r.y + side, r.width, r.height), pal.Side, rad);
            Shape(r, Border, rad);
            float bw = (card ? 4 : 3) * k;
            var inner = Inset(r, bw);
            float ir = Mathf.Max(1, rad - bw);
            if (card)
            {
                Shape(inner, pal.Face, ir);
            }
            else
            {
                // 底部暗带（inset 0 -3px 0）→ 面色 → 上半渐亮 → 椭圆果冻高光
                Shape(inner, pal.Low, ir);
                Shape(new Rect(inner.x, inner.y, inner.width, inner.height - 3 * k), pal.Face, ir);
                Shape(new Rect(inner.x, inner.y, inner.width, inner.height * 0.5f), Fade(pal.Top, 0.55f), ir);
                var hl = new Rect(r.x + r.width * 0.13f, r.y + 4 * k, r.width * 0.74f, r.height * 0.37f);
                Shape(hl, new Color(1, 1, 1, 0.38f), hl.height * 0.5f);
                Shape(new Rect(hl.x + hl.width * 0.06f, hl.y, hl.width * 0.88f, hl.height * 0.55f), new Color(1, 1, 1, 0.22f), hl.height * 0.3f);
            }
            if (diamond && !disabled) Diamond(new Vector2(r.xMax - 16 * k, r.y + 3 * k), 17 * k);
            GUI.color = old;
            return r;
        }

        /// <summary>圆形软糖（摇杆、情境按钮）：同样的厚边、白边、高光。返回圆心（按下时下沉过）。</summary>
        public static Vector2 Circle(Vector2 c, float radius, Color fill, float k = 1f, bool pressed = false)
        {
            float side = 6 * k, edge = 8 * k;
            if (pressed) { c.y += side - k; side = k; edge = 2 * k; }
            var pal = CandyOf(fill);
            var old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * fill.a);
            if (!pressed) Dot(Round(c + new Vector2(0, edge + 3 * k), radius), DropShadow);
            Dot(Round(c + new Vector2(0, edge), radius), pal.Edge);
            Dot(Round(c + new Vector2(0, side), radius), pal.Side);
            Dot(Round(c, radius), Border);
            float ir = radius - 3 * k;
            Dot(Round(c, ir), pal.Low);
            Dot(Round(c + new Vector2(0, -1.5f * k), ir - 1.5f * k), pal.Face);
            Dot(new Rect(c.x - ir * 0.62f, c.y - ir * 0.86f, ir * 1.24f, ir * 0.62f), new Color(1, 1, 1, 0.36f));
            GUI.color = old;
            return c;
        }

        /// <summary>金色小星星（四角星）：两个压扁的菱形交叉，中间亮心。</summary>
        public static void Diamond(Vector2 c, float size)
        {
            if (!Repaint) return;
            Spike(c, size, size * 0.34f, 0, Star);
            Spike(c, size, size * 0.34f, 90, Star);
            Spike(c, size * 0.5f, size * 0.18f, 45, Star);
            Dot(Round(c, size * 0.13f), new Color(1, 0.98f, 0.8f, 1));
        }

        // 长 len、宽 w 的菱形，转 deg 度：正方形转 45° 成菱形，再沿一轴压扁
        static void Spike(Vector2 c, float len, float w, float deg, Color col)
        {
            var old = GUI.matrix;
            var p = (Vector3)c;
            GUI.matrix = old * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, deg), new Vector3(1, w / len, 1)) * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one);
            float h = len * 0.3536f;   // 对角线 = len
            Box(new Rect(c.x - h, c.y - h, h * 2, h * 2), col);
            GUI.matrix = old;
        }

        /// <summary>天空渐变底 + 左上角一团亮光（关于我们的背景）。</summary>
        public static void Backdrop(Rect r)
        {
            if (!Repaint) return;
            if (skyTex == null)
            {
                const int n = 64;
                skyTex = new Texture2D(1, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n];
                var mid = new Color32(107, 134, 218, 255);
                for (int y = 0; y < n; y++)
                {
                    float t = 1 - y / (n - 1f);   // 贴图 y 朝上：t = 0 是屏幕顶
                    px[y] = t < 0.58f ? Color.Lerp(SkyTop, mid, t / 0.58f) : Color.Lerp(mid, SkyBottom, (t - 0.58f) / 0.42f);
                }
                skyTex.SetPixels32(px);
                skyTex.Apply(false, true);
            }
            GUI.DrawTexture(r, skyTex, ScaleMode.StretchToFill);
            var glow = new Vector2(r.x + r.width * 0.17f, r.y + r.height * 0.12f);
            for (int i = 0; i < 4; i++) Dot(Round(glow, r.width * (0.18f + i * 0.09f)), new Color(0.75f, 0.95f, 1f, 0.1f));
        }

        static Texture2D skyTex;

        // ---------------- 开关、按钮、字 ----------------

        /// <summary>胶囊开关（66×44 的点击区，里面一条 52×28 的槽 + 20 圆钮，开 = 天蓝）。</summary>
        public static void Switch(Rect r, bool on, float k = 1f)
        {
            var track = new Rect(r.center.x - 26 * k, r.center.y - 14 * k, 52 * k, 28 * k);
            Shape(track, Border, track.height * 0.5f);
            var inner = Inset(track, 2 * k);
            Shape(inner, on ? SwitchOn : SwitchOff, inner.height * 0.5f);
            Shape(new Rect(inner.x + 4 * k, inner.y, inner.width - 8 * k, 3 * k), new Color(0.16f, 0.24f, 0.38f, 0.25f), 1.5f * k);
            float d = 20 * k;
            var knob = new Vector2(on ? inner.xMax - 2 * k - d * 0.5f : inner.x + 2 * k + d * 0.5f, inner.center.y);
            Dot(Round(knob + new Vector2(0, 2 * k), d * 0.5f), new Color32(59, 82, 117, 255));
            Dot(Round(knob, d * 0.5f), Knob);
        }

        /// <summary>带字的软糖按钮：白字 + 深色描边 + 字底投影。返回实际框。</summary>
        public static Rect Button(Rect r, string label, int size, Color fill, Color ink, float k = 1f, bool pressed = false, bool disabled = false, bool diamond = false)
        {
            var s = Surface(r, fill, k, pressed, disabled, diamond);
            var edge = disabled ? Disabled.Edge : EdgeOf(fill);
            Outlined(new Rect(s.x, s.y - 1, s.width, s.height), label, size, ink, edge, TextAnchor.MiddleCenter);
            return s;
        }

        /// <summary>描边字：四角各偏一下画深色 + 底下投影，再画正字。描边粗细随字号。</summary>
        public static void Outlined(Rect r, string text, int size, Color ink, Color edge, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (!Repaint || string.IsNullOrEmpty(text)) return;
            float o = Mathf.Clamp(size * 0.07f, 1f, 2.2f);
            edge.a *= ink.a;
            Gfx.Text(new Rect(r.x, r.y + o * 1.6f, r.width, r.height), text, size, edge, anchor, false, false);
            Gfx.Text(new Rect(r.x - o, r.y - o, r.width, r.height), text, size, edge, anchor, false, false);
            Gfx.Text(new Rect(r.x + o, r.y - o, r.width, r.height), text, size, edge, anchor, false, false);
            Gfx.Text(new Rect(r.x - o, r.y + o, r.width, r.height), text, size, edge, anchor, false, false);
            Gfx.Text(new Rect(r.x + o, r.y + o, r.width, r.height), text, size, edge, anchor, false, false);
            Gfx.Text(r, text, size, ink, anchor, false, false);
        }

        // ---------------- 圆润线条图标（24 格的设计稿坐标，线宽 2.7）----------------

        /// <summary>
        /// 画一个图标：back / close / gear / chat / menu / music / sound / vibrate。
        /// bg 是底色（挖空心用）；shadow 不透明时先往下 2 格画一遍当投影（软糖按钮上的白图标用）。
        /// </summary>
        public static void Icon(string name, Rect r, Color col, Color bg, Color shadow = default(Color))
        {
            if (!Repaint) return;
            if (shadow.a > 0) IconOnce(name, new Rect(r.x, r.y + r.height / 12f, r.width, r.height), shadow, bg);
            IconOnce(name, r, col, bg);
        }

        static void IconOnce(string name, Rect r, Color col, Color bg)
        {
            float s = r.width / 24f, w = Mathf.Max(1.6f, 2.7f * s);
            System.Func<float, float, Vector2> P = (x, y) => new Vector2(r.x + x * s, r.y + y * s);
            switch (name)
            {
                case "back":
                    Line(P(11, 5), P(4, 12), w, col); Line(P(4, 12), P(11, 19), w, col); Line(P(5, 12), P(20, 12), w, col);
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
                        Line(P(12, 12) + d * 9.5f * s, P(12, 12) + d * 7 * s, 3.4f * s, col);
                    }
                    RingIcon(P(12, 12), 6.2f * s, w, col, bg);
                    break;
                case "chat":
                    RoundBox(new Rect(r.x + 2.5f * s, r.y + 4 * s, 19 * s, 14 * s), 5 * s, w, col, bg);
                    Line(P(6.5f, 18), P(5.5f, 21), w, col); Line(P(5.5f, 21), P(10, 18), w, col);
                    for (int i = 0; i < 3; i++) Dot(Round(P(7 + i * 5, 11), 1.5f * s), col);
                    break;
                case "music":
                    Line(P(9, 17), P(9, 6), w, col); Line(P(9, 6), P(20, 3), w, col); Line(P(20, 3), P(20, 15), w, col); Line(P(9, 9), P(20, 6), w, col);
                    RingIcon(P(6.5f, 17), 2.5f * s, w, col, bg); RingIcon(P(17.5f, 15), 2.5f * s, w, col, bg);
                    break;
                case "sound":
                    Poly(new[] { P(3, 9), P(7, 9), P(12, 5), P(12, 19), P(7, 15), P(3, 15) }, w, col);
                    Line(P(16, 9), P(18, 12), w, col); Line(P(18, 12), P(16, 15), w, col);
                    Line(P(19, 6), P(22, 12), w, col); Line(P(22, 12), P(19, 18), w, col);
                    break;
                case "vibrate":
                    RoundBox(new Rect(r.x + 8 * s, r.y + 3 * s, 8 * s, 18 * s), 2.5f * s, w, col, bg);
                    Line(P(4, 7), P(4, 17), w, col); Line(P(20, 7), P(20, 17), w, col);
                    break;
            }
        }

        static void RingIcon(Vector2 c, float radius, float w, Color col, Color bg)
        {
            Dot(Round(c, radius + w * 0.5f), col);
            Dot(Round(c, radius - w * 0.5f), bg);
        }

        // 空心圆角框：先画外框实心，再用底色挖掉里面
        static void RoundBox(Rect r, float rad, float w, Color col, Color bg)
        {
            var o = new Rect(r.x - w * 0.5f, r.y - w * 0.5f, r.width + w, r.height + w);
            Shape(o, col, rad + w * 0.5f);
            Shape(Inset(o, w), bg, Mathf.Max(0.5f, rad - w * 0.5f));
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
    }
}
