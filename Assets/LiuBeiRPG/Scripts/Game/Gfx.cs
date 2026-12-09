using System.Collections.Generic;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 绘图小工具：界面（对话、菜单、战斗面板）用 IMGUI 画贴图、色块和文字。
    /// 大地图本身由相机画（见 World），这里只管叠在上面的界面。
    /// </summary>
    public static class Gfx
    {
        // 虚拟分辨率：横屏 960×540，竖屏 540×960，多出来的一边随屏幕比例伸长。
        // 手机端允许系统自动旋转，所有 UI 坐标都基于当前方向重新计算。
        public static bool Portrait { get { return Screen.height > Screen.width; } }
        static float Scale
        {
            get
            {
                return Portrait ? Mathf.Min(Screen.width / 540f, Screen.height / 960f)
                                : Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            }
        }
        public static float VW { get { return Screen.width / Scale; } }
        public static float VH { get { return Screen.height / Scale; } }

        public static Rect SafeArea
        {
            get
            {
                Rect s = Screen.safeArea;
                return new Rect(s.x / Scale, (Screen.height - s.yMax) / Scale,
                    s.width / Scale, s.height / Scale);
            }
        }

        /// <summary>微信右上角胶囊（wx.getMenuButtonBoundingClientRect，CSS 像素）和窗口宽（CSS 像素）。
        /// WxGlue 启动时填；编辑器、Mac 包里窗口宽是 0，表示没有胶囊。</summary>
        public static Rect CapsuleCss;
        public static float WindowWidthCss;
        /// <summary>WxGlue 填：去微信取胶囊位置、写进上面两个字段。第一次用到时才调，只调一次，出错就当没有胶囊。</summary>
        public static System.Action CapsuleQuery;

        /// <summary>胶囊在虚拟坐标里的位置；不在微信里返回 false。</summary>
        public static bool TryCapsule(out Rect r)
        {
            r = default(Rect);
            if (CapsuleQuery != null)
            {
                var q = CapsuleQuery;
                CapsuleQuery = null;
                try { q(); } catch (System.Exception e) { Debug.LogWarning("取微信胶囊位置失败：" + e.Message); WindowWidthCss = 0; }
            }
            if (WindowWidthCss <= 0 || CapsuleCss.height <= 0) return false;
            float k = VW / WindowWidthCss;
            r = new Rect(CapsuleCss.x * k, CapsuleCss.y * k, CapsuleCss.width * k, CapsuleCss.height * k);
            return true;
        }

        static readonly Dictionary<string, Color> colorCache = new Dictionary<string, Color>();
        static readonly Dictionary<int, GUIStyle> styleCache = new Dictionary<int, GUIStyle>();
        public static Font CustomFont;

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            Color c;
            if (colorCache.TryGetValue(hex, out c)) return c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            colorCache[hex] = c;
            return c;
        }

        /// <summary>把虚拟分辨率 VW×VH 等比缩放铺满窗口。</summary>
        public static void BeginScaled()
        {
            float s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        }

        public static void Rect(Rect r, Color c)
        {
            r = P(r);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>读取 Resources/Map 下的贴图（本地没有就从云上下，见 Remote）；不存在或没下完返回 null（调用方退回色块）。</summary>
        public static Texture2D Tex(string name)
        {
            return string.IsNullOrEmpty(name) ? null : Remote.Tex("Map/" + name);   // 本地图的采样方式由 PixelArtImport 决定
        }

        public static void Image(Rect r, Texture2D tex)
        {
            if (tex != null) GUI.DrawTexture(P(r), tex, ScaleMode.StretchToFill, true);   // 云上的图没下完时是 null
        }

        public static void Frame(Rect r, Color c, float t = 2f)
        {
            Rect(new Rect(r.x, r.y, r.width, t), c);
            Rect(new Rect(r.x, r.yMax - t, r.width, t), c);
            Rect(new Rect(r.x, r.y, t, r.height), c);
            Rect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        /// <summary>面板：木框羊皮纸（Art/ui_panel 九宫格）。之后画的字自动换墨色，画完记得 Paper = false。
        /// 贴图缺失时退回半透明深色圆角底。</summary>
        public static void Window(Rect r, float alpha = 0.92f)
        {
            if (NineSlice(r, ref panelStyle, "Art/ui_panel", 20)) { Paper = true; return; }
            Modern(r, alpha);
        }

        /// <summary>现代风格面板：半透明深色圆角底 + 极淡的亮边（对话框、选项框用）。</summary>
        public static void Modern(Rect r, float alpha = 0.92f)
        {
            // Q 萌糖果胶囊（Theme）：深蓝软糖卡片 + 白边 + 厚边（对话框、选项框、菜单、商店、战斗共用）
            var c = Theme.Panel;
            c.a = alpha;
            Theme.Surface(r, c, 0.75f);
        }

        /// <summary>方形卡片（战斗里的敌将）：Art/ui_card 九宫格，同样换墨色字。</summary>
        public static void Card(Rect r)
        {
            if (NineSlice(r, ref cardStyle, "Art/ui_card", 26)) Paper = true;
            else Rect(r, new Color(0, 0, 0, 0.45f));
        }

        static GUIStyle panelStyle, cardStyle;

        static bool NineSlice(Rect r, ref GUIStyle style, string tex, int border)
        {
            if (style == null)
            {
                var t = Tex(tex);
                if (t == null) return false;
                style = new GUIStyle { border = new RectOffset(border, border, border, border) };
                style.normal.background = t;
            }
            if (Event.current.type == EventType.Repaint) style.Draw(r, false, false, false, false);
            return true;
        }

        /// <summary>正在羊皮纸上写字：浅色字换成墨色，金/黄换朱红，其他颜色压深；不画投影。</summary>
        public static bool Paper;

        static Color Ink(Color c)
        {
            float h, s, v;
            Color.RGBToHSV(c, out h, out s, out v);
            Color o;
            if (s < 0.3f) { o = new Color(0.24f, 0.15f, 0.09f); if (v < 0.7f) c.a *= 0.45f; }   // 白/灰 → 墨（灰的淡一些）
            else if (h > 0.07f && h < 0.2f) o = new Color(0.66f, 0.18f, 0.1f);                // 金/黄 → 朱红
            else o = Color.HSVToRGB(h, Mathf.Max(s, 0.6f), 0.5f);
            o.a = c.a;
            return o;
        }

        /// <summary>菜单的一行：选中时底色呼吸、左边一道朱红竖条、字往右让一点。</summary>
        public static void MenuRow(Rect r, string text, int size, bool sel, Color c)
        {
            if (sel)
            {
                float pulse = 0.12f + 0.06f * Mathf.Sin(Time.time * 5f);
                Rect(r, Paper ? new Color(0.6f, 0.3f, 0.1f, pulse) : new Color(1, 1, 1, pulse));
                Rect(new Rect(r.x, r.y + 3, 3, r.height - 6), Paper ? new Color(0.66f, 0.18f, 0.1f) : new Color(0.96f, 0.76f, 0.32f));
            }
            Text(new Rect(r.x + (sel ? 14 : 8), r.y + 4, r.width - 14, r.height), text, size, c);
        }

        /// <summary>圆角矩形（半径 12），任意大小都不变形。</summary>
        public static void RoundRect(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Nine(P(r), 12, c);
        }

        // ---------------- 高清绘制 ----------------
        // 界面按虚拟分辨率（竖屏 540 宽）排版，再由 GUI.matrix 放大到屏幕（手机上约 2～3 倍）。
        // 圆角贴图、字要是也按虚拟像素生成，放大后边缘一圈糊 / 锯齿、字像老黑白机。
        // 所以按屏幕实际像素生成，画的时候临时把矩阵缩回去、矩形放大同样倍数，屏幕上大小不变、边缘按物理像素抗锯齿。

        /// <summary>当前 GUI.matrix 的放大倍数（物理像素 / 虚拟像素），按 0.5 取整，至少 1。</summary>
        static float HiK()
        {
            var m = GUI.matrix;
            float k = Mathf.Sqrt(m.m00 * m.m00 + m.m10 * m.m10);
            return Mathf.Max(1f, Mathf.Round(k * 2f) * 0.5f);
        }

        /// <summary>临时把矩阵缩 1/k（后面按物理像素画），返回原矩阵，画完还原。</summary>
        static Matrix4x4 BeginHi(float k)
        {
            var old = GUI.matrix;
            if (k != 1f) GUI.matrix = old * Matrix4x4.Scale(new Vector3(1f / k, 1f / k, 1f));
            return old;
        }

        static Rect Mul(Rect r, float k) { return new Rect(r.x * k, r.y * k, r.width * k, r.height * k); }

        static readonly Dictionary<int, GUIStyle> nineStyles = new Dictionary<int, GUIStyle>();

        /// <summary>圆角矩形 / 胶囊：半径 rad（虚拟像素，超过短边一半按一半），按物理像素的白色九宫格，颜色 c（直接设成 GUI.color）。</summary>
        public static void Nine(Rect r, float rad, Color c)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            float k = HiK();
            int pr = Mathf.RoundToInt(Mathf.Min(rad, Mathf.Min(r.width, r.height) * 0.5f) * k);
            pr = pr <= 32 ? pr : pr <= 96 ? pr & ~1 : pr & ~3;   // 大半径隔 2 / 4 像素取一档，少生成几张贴图
            pr = Mathf.Clamp(pr, 1, 192);
            GUIStyle st;
            if (!nineStyles.TryGetValue(pr, out st))
            {
                int n = pr * 2 + 2;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        // 到最近圆角圆心的距离，边缘 1 个物理像素做抗锯齿
                        float dx = Mathf.Max(0, Mathf.Max(pr - x - 0.5f, x + 0.5f - (n - pr)));
                        float dy = Mathf.Max(0, Mathf.Max(pr - y - 0.5f, y + 0.5f - (n - pr)));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(pr - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f) * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                st = new GUIStyle { border = new RectOffset(pr, pr, pr, pr) };
                st.normal.background = tex;
                nineStyles[pr] = st;
            }
            var oldC = GUI.color;
            GUI.color = c;
            var oldM = BeginHi(k);
            st.Draw(Mul(r, k), false, false, false, false);
            GUI.matrix = oldM;
            GUI.color = oldC;
        }

        public static GUIStyle Style(int size, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false)
        {
            int key = size * 100 + (int)anchor * 2 + (wrap ? 1 : 0);
            GUIStyle st;
            if (styleCache.TryGetValue(key, out st)) return st;
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                alignment = anchor,
                wordWrap = wrap,
                richText = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
            };
            if (CustomFont != null) st.font = CustomFont;
            styleCache[key] = st;
            return st;
        }

        public static void ClearStyleCache() { styleCache.Clear(); }

        /// <summary>字色四个状态一起设：GUI.Label 在按下 / 悬停时会换用 active / hover 的颜色（默认皮肤是不透明的），
        /// 只设 normal 的话一按下去，投影和描边那几遍都变成同一个实色，看着就是重影。</summary>
        public static void SetColor(GUIStyle st, Color c)
        {
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = c;
            st.onNormal.textColor = st.onHover.textColor = st.onActive.textColor = st.onFocused.textColor = c;
        }

        public static void Text(Rect r, string text, int size, Color c, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false, bool shadow = true)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            r = P(r);
            float k = HiK();   // 字按物理像素大小渲染（见「高清绘制」），不然放大后像老黑白机
            var st = Style(Mathf.Max(1, Mathf.RoundToInt(size * k)), anchor, wrap);
            r = Mul(r, k);
            var oldM = BeginHi(k);
            if (Paper) { c = Ink(c); shadow = false; }
            if (shadow)
            {
                SetColor(st, new Color(0, 0, 0, 0.8f * c.a));
                GUI.Label(new Rect(r.x + 1.5f * k, r.y + 1.5f * k, r.width, r.height), text, st);
            }
            SetColor(st, c);
            GUI.Label(r, text, st);
            GUI.matrix = oldM;
        }

        static Font brushFont;
        static readonly Dictionary<int, GUIStyle> brushStyles = new Dictionary<int, GUIStyle>();

        /// <summary>毛笔字（Resources/Fonts/BrushFont，马善政）的样式，按字号、对齐缓存。</summary>
        static GUIStyle BrushStyle(int size, TextAnchor anchor)
        {
            int key = size * 100 + (int)anchor;
            GUIStyle st;
            if (brushStyles.TryGetValue(key, out st)) return st;
            if (brushFont == null) brushFont = Resources.Load<Font>("Fonts/BrushFont");
            st = new GUIStyle(GUI.skin.label)
            {
                font = brushFont, fontSize = size, alignment = anchor, wordWrap = false, richText = false,
                clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
            };
            return brushStyles[key] = st;
        }

        /// <summary>
        /// 有质感的字（只用于单行，战斗里的提示、战报、伤害数字、名字）：毛笔字体，底下一层柔和投影，一圈深褐描边，
        /// 字身上半截提亮、下半截压暗成渐变，像漆字。上下两截靠裁切画两遍：先整字画暗色，再只露上半截画亮色。
        /// 毛笔字同字号看着比黑体小，字号自动放大 15%。
        /// </summary>
        public static void FxText(Rect r, string text, int size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint) return;
            r = P(r);
            float k = HiK();   // 按物理像素渲染（见「高清绘制」）：字号、矩形都放大 k 倍，矩阵缩回去
            size = Mathf.RoundToInt(size * 1.15f * k);
            r = Mul(r, k);
            var oldM = BeginHi(k);
            var st = BrushStyle(size, anchor);
            float d = Mathf.Max(1.5f, size * 0.09f);
            // 投影：往下错开，叠两层越外越淡
            SetColor(st, new Color(0, 0, 0, 0.35f * c.a));
            GUI.Label(new Rect(r.x + d * 0.6f, r.y + d * 2.2f, r.width, r.height), text, st);
            GUI.Label(new Rect(r.x, r.y + d * 1.6f, r.width, r.height), text, st);
            // 描边
            SetColor(st, new Color(0.14f, 0.08f, 0.03f, 0.95f * c.a));
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(ang) * d, r.y + Mathf.Sin(ang) * d, r.width, r.height), text, st);
            }
            // 字身：整字压暗，再只露上半截画提亮的
            SetColor(st, new Color(c.r * 0.72f, c.g * 0.66f, c.b * 0.6f, c.a));
            GUI.Label(r, text, st);
            float mid;   // 这一行字的中线
            switch (anchor)
            {
                case TextAnchor.UpperLeft: case TextAnchor.UpperCenter: case TextAnchor.UpperRight: mid = r.y + size * 0.62f; break;
                case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight: mid = r.yMax - size * 0.62f; break;
                default: mid = r.center.y; break;
            }
            float top = Mathf.Min(r.y, mid - size);
            GUI.BeginGroup(new Rect(r.x - size, top, r.width + size * 2, mid - top));
            SetColor(st, new Color(Mathf.Lerp(c.r, 1, 0.3f), Mathf.Lerp(c.g, 1, 0.3f), Mathf.Lerp(c.b, 1, 0.3f), c.a));
            GUI.Label(new Rect(size, r.y - top, r.width, r.height), text, st);
            GUI.EndGroup();
            GUI.matrix = oldM;
        }

        /// <summary>兵力条。</summary>
        public static void Bar(Rect r, float ratio, Color fill)
        {
            ratio = Mathf.Clamp01(ratio);
            Rect(r, new Color(0, 0, 0, 0.6f));
            if (ratio < 0.25f) fill = Color.Lerp(new Color(0.9f, 0.2f, 0.2f), fill, ratio * 4f);
            Rect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * ratio, r.height - 2), fill);
        }

        /// <summary>画一个“人物格子”：底色 + 边框 + 单字。</summary>
        public static void Token(Rect r, string glyph, Color c, bool dim = false)
        {
            bool paper = Paper;
            Paper = false;   // 字块自带深色底，字保持原色
            Rect(r, dim ? new Color(0.15f, 0.15f, 0.15f, 0.9f) : new Color(0.08f, 0.08f, 0.1f, 0.95f));
            Frame(r, dim ? Color.gray : c, 2);
            Text(r, glyph, Mathf.RoundToInt(r.height * 0.62f), dim ? Color.gray : c, TextAnchor.MiddleCenter);
            Paper = paper;
        }

        /// <summary>胶囊 / 圆形：半径 = 短边一半，按半径生成九宫格贴图并缓存（Q 版按钮用）。</summary>
        public static void Pill(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            Nine(P(r), Mathf.Min(r.width, r.height) * 0.5f, c);
        }

        /// <summary>为 true 时 Clicked 一律不认（菜单上叠着对话框时，点击只给对话框）。</summary>
        public static bool BlockClicks;

        // ---------------- 点击与按压 ----------------
        // 不用 IMGUI 的点击事件（微信小游戏里收不到触摸）：直接读 Input。每帧刷新一次指针状态。
        // 松手才算点：按下和松手都落在同一个框里才触发，按着时这个框画成「按下去」，滑出去再松手 = 取消。
        static int ptrFrame = -1, ptrFinger = -1, eatFrame = -1;
        static bool ptrDown, ptrUp, ptrEaten, tapUsed, pressBuzzed;

        /// <summary>手指刚按到一个按钮上时调一次（GameRoot 接成轻震动）。</summary>
        public static System.Action OnPress;
        static Vector2 ptrStart, ptrNow;   // 屏幕坐标（左下原点）
        static Rect heldRect;              // 按着的按钮（Repaint 里由第一个命中的 Clicked 认领；按钮先画后判，所以画的时候看上一帧认领的）
        static int heldFrame = -1, handledFrame = -1;
        const int MouseFinger = 99;

        static void Poll()
        {
            if (ptrFrame == Time.frameCount) return;
            ptrFrame = Time.frameCount;
            ptrUp = false; tapUsed = false;
            if (Input.touchCount > 0)
            {
                bool found = false;
                for (int i = 0; i < Input.touchCount && ptrDown; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.fingerId != ptrFinger) continue;
                    found = true;
                    ptrNow = t.position;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { ptrDown = false; ptrUp = t.phase == TouchPhase.Ended; }
                }
                if (ptrDown && !found) ptrDown = false;   // 手指丢了：不算点
                if (!ptrDown && !ptrUp)
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        var t = Input.GetTouch(i);
                        if (t.phase == TouchPhase.Began) { Begin(t.fingerId, t.position); break; }
                    }
            }
            else
            {
                if (ptrDown && ptrFinger != MouseFinger) ptrDown = false;   // 触摸的结束帧没看到
                if (Input.GetMouseButtonDown(0)) Begin(MouseFinger, Input.mousePosition);
                if (ptrDown && ptrFinger == MouseFinger)
                {
                    ptrNow = Input.mousePosition;
                    if (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)) { ptrDown = false; ptrUp = true; }
                }
            }
        }

        static void Begin(int finger, Vector2 pos)
        {
            ptrDown = true; ptrFinger = finger; ptrStart = ptrNow = pos;
            ptrEaten = eatFrame == Time.frameCount;
            pressBuzzed = false;
        }

        /// <summary>这一下按压已经被别处用掉了（比如地图上的「菜单」钮按下就开菜单）：松手时别再点到新冒出来的按钮。</summary>
        public static void EatPress() { eatFrame = Time.frameCount; ptrEaten = true; }

        static Vector2 GuiPoint(Vector2 screen) { return GUIUtility.ScreenToGUIPoint(new Vector2(screen.x, Screen.height - screen.y)); }

        /// <summary>
        /// 检测在某个区域内的点击（已考虑缩放矩阵），松手时触发。点中了响 sfx（null = 不响，调用方自己放）。
        /// 每帧只算给第一个命中的框；sfx 为 null 的（整屏点击、吃空白）和很大的框不画按下效果。
        /// </summary>
        public static bool Clicked(Rect r, string sfx = "ui_tap")
        {
            if (BlockClicks) return false;
            if (Event.current.type != EventType.Repaint) return false;   // GameRoot 关了 Layout 事件（useGUILayout = false），点击在 Repaint 里判
            Poll();
            if (ptrEaten || tapUsed || (!ptrDown && !ptrUp)) return false;
            if (!r.Contains(GuiPoint(ptrStart)) || !r.Contains(GuiPoint(ptrNow))) return false;
            tapUsed = true;   // 这一帧被这个框认领了，后面的框（包住它的整行、整屏）不再响应
            if (ptrDown)
            {
                if (sfx != null && r.height <= 130 && r.width * r.height < VW * VH * 0.2f)
                {
                    heldRect = r; heldFrame = Time.frameCount;
                    if (!pressBuzzed) { pressBuzzed = true; if (OnPress != null) OnPress(); }   // 按下去那一下震一震
                }
                return false;
            }
            if (sfx != null) Sfx.Play(sfx);
            return true;
        }

        /// <summary>Repaint 时：r（按钮的样子）正被按着吗。软糖按钮自己画下沉，调用后这一帧不再整体缩放。</summary>
        public static bool Held(Rect r)
        {
            if (Event.current.type != EventType.Repaint || !HeldNow || handledFrame == Time.frameCount || !Inside(r, heldRect)) return false;
            handledFrame = Time.frameCount;
            return true;
        }

        // 这一帧或上一帧有按钮被认领（按钮先画、后调 Clicked，这一帧画的时候还没认领，看上一帧的）
        static bool HeldNow { get { return heldFrame >= Time.frameCount - 1 && ptrDown; } }

        static bool Inside(Rect r, Rect h) { const float m = 3; return r.xMin >= h.xMin - m && r.xMax <= h.xMax + m && r.yMin >= h.yMin - m && r.yMax <= h.yMax + m; }

        /// <summary>
        /// 通用按下效果：画在被按住的按钮框里的东西，往中心缩 5%、下沉 2。所有画图基础函数（Rect / RoundRect / Text / Pill / Shape…）都过一遍，
        /// 这样各页自己拼的按钮不用一个个改。软糖按钮（Theme.Surface）自己处理下沉，处理过就不再叠加。
        /// </summary>
        public static Rect P(Rect r)
        {
            if (!HeldNow || handledFrame == Time.frameCount || Event.current.type != EventType.Repaint || !Inside(r, heldRect)) return r;
            const float s = 0.95f;
            var c = heldRect.center;
            return new Rect(c.x + (r.x - c.x) * s, c.y + (r.y - c.y) * s + 2, r.width * s, r.height * s);
        }
    }
}
