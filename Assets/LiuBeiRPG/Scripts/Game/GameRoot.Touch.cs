using UnityEngine;
using LiuBeiRPG.World;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 手机虚拟按键（只在大地图上、没有对话框时出现）：左下摇杆走路，右下一个按钮——身边有人时是「对话」（会先转身面向他），
    /// 其余时候是「菜单」。门、楼梯这类机关靠撞上去触发，不靠这个按钮。画风「皮影剪纸」（Theme）。
    /// 用 Input.touches 读多指（IMGUI 只认第一根手指，按着摇杆再点按钮会丢），结果塞进 held / OnKey，跟键盘走同一条路。
    /// 对话、选项、战斗本来就能直接点，不用这套。
    /// </summary>
    public partial class GameRoot
    {
        const float TouchK = 1.5f;   // 摇杆、按钮整体放大倍数
        const float JoyR = 70f * TouchK, KnobR = 30f * TouchK, DeadZone = 18f * TouchK;
        const float BtnR = 50f * TouchK;

        int joyFinger = -1;
        Vector2 joyBase, joyKnob;
        InputKey? joyKey;
        int pressBtn = -1;   // 只跟踪按压外观
        bool btnTalk;        // 这一帧按钮是「对话」还是「菜单」（按下的那一刻和画出来的一致）
        float talkSince = -10;
        float lastTouch;

        // UnityEngine.Device 版会跟着 Device Simulator 变；UnityEngine.Application 在编辑器里永远是 false
        // 微信开发者工具报 macOS，isMobilePlatform 是 false，所以再看能不能触摸
        static bool TouchUi { get { return UnityEngine.Device.Application.isMobilePlatform || Input.touchSupported; } }

        bool TouchUiShown { get { return TouchUi && mode == Mode.Map && !UiBusy; } }

        // 静止时摇杆底座、按钮的位置（虚拟坐标，贴安全区左下 / 右下）
        static Vector2 JoyHome { get { var s = Gfx.SafeArea; return new Vector2(s.x + 40 + JoyR, s.yMax - 40 - JoyR); } }
        static Vector2 BtnPos { get { var s = Gfx.SafeArea; return new Vector2(s.xMax - 40 - BtnR, s.yMax - 60 - BtnR); } }

        /// <summary>身边能说话的人：先看面前那格，再看另外三个方向。dx/dy 是他相对刘备的方向。</summary>
        Npc TalkTarget(out int dx, out int dy)
        {
            dx = faceX; dy = faceY;
            if (map == null) return null;
            var front = TalkableAt(px + faceX, py + faceY);
            if (front != null) return front;
            int[] dirs = { 0, 1, 0, -1, 1, 0, -1, 0 };
            for (int i = 0; i < dirs.Length; i += 2)
            {
                var n = TalkableAt(px + dirs[i], py + dirs[i + 1]);
                if (n != null) { dx = dirs[i]; dy = dirs[i + 1]; return n; }
            }
            return null;
        }

        Npc TalkableAt(int x, int y)
        {
            var n = map.NpcAt(x, y);
            return n != null && n.Visible() && n.Talk != null ? n : null;
        }

        static Vector2 ToVirtual(Vector2 p) { return new Vector2(p.x * Gfx.VW / Screen.width, (Screen.height - p.y) * Gfx.VH / Screen.height); }

        void UpdateTouch()
        {
            if (!TouchUiShown) { ReleaseJoy(); pressBtn = -1; return; }
            int tdx, tdy;
            bool talk = TalkTarget(out tdx, out tdy) != null;
            if (talk && !btnTalk) talkSince = Time.unscaledTime;   // 刚走到人旁边：按钮闪一下提示
            btnTalk = talk;
            bool holding = false;
            foreach (var t in Touches())
            {
                lastTouch = Time.unscaledTime;
                var p = ToVirtual(t.position);
                bool down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
                holding |= down && t.fingerId == pressBtn;
                if (t.phase == TouchPhase.Began)
                {
                    if ((p - BtnPos).magnitude < BtnR + 14)
                    {
                        holding = true; pressBtn = t.fingerId;
                        Gfx.EatPress();
                        if (vibrateEnabled) VibrateTap();   // 按下就开了菜单 / 对话：这根手指松开时别点到新冒出来的按钮
                        if (btnTalk)
                        {
                            // 人在侧面或背后：先转过去面向他，再走「确定」那条路（Investigate）
                            faceX = tdx; faceY = tdy;
                            var lp = Puppet(party.Members[0]);
                            if (lp != null) lp.Facing = FacingOf(tdx, tdy);
                            OnKey(InputKey.Confirm);
                        }
                        else OnKey(InputKey.Cancel);
                    }
                    else if (joyFinger < 0 && p.x < Gfx.VW * 0.5f) { joyFinger = t.fingerId; joyBase = p; joyKnob = p; }   // 左半屏哪里按下，摇杆就挪到哪里
                }
                else if (joyFinger < 0 && down && t.fingerId != pressBtn && p.x < Gfx.VW * 0.5f)
                {
                    // 按下那一帧没接住的手指（微信里第一次触摸时 touchSupported 还是 false、触摸 UI 没出来；或者在加载页 / 对话框关掉的同时按下的）：
                    // 摇杆空着就接过来，从当前位置当摇杆中心，不用抬手再按一次
                    joyFinger = t.fingerId; joyBase = p; joyKnob = p;
                }
                else if (t.fingerId == joyFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { ReleaseJoy(); continue; }
                    var d = Vector2.ClampMagnitude(p - joyBase, JoyR);
                    joyKnob = joyBase + d;
                    // 只走四方向：取偏得多的那根轴。加回差：已经在走时往回拉一点不停、斜着推不在两根轴之间来回跳（跳一次就顿一下）
                    bool walking = joyKey != null, wasH = joyKey == InputKey.Left || joyKey == InputKey.Right;
                    float ax = Mathf.Abs(d.x), ay = Mathf.Abs(d.y);
                    bool horiz = !walking ? ax > ay : wasH ? ax * 1.4f > ay : ax > ay * 1.4f;
                    InputKey? k = d.magnitude < (walking ? DeadZone * 0.6f : DeadZone) ? (InputKey?)null
                        : horiz ? (d.x > 0 ? InputKey.Right : InputKey.Left)
                        : (d.y > 0 ? InputKey.Down : InputKey.Up);
                    if (k == joyKey) continue;
                    if (joyKey != null) held.Remove(joyKey.Value);
                    joyKey = k;
                    if (k != null) { held.Add(k.Value); OnKey(k.Value); }
                    if (!TouchUiShown) { ReleaseJoy(); pressBtn = -1; return; }   // 这一步踩出了对话或战斗
                }
            }
            if (!holding) pressBtn = -1;
        }

        // 没有真触摸时拿鼠标冒充一根手指：Device Simulator 有时只给鼠标事件，编辑器里也能点着测
        static System.Collections.Generic.IEnumerable<Touch> Touches()
        {
            if (Input.touchCount > 0) { foreach (var t in Input.touches) yield return t; yield break; }
            TouchPhase ph;
            if (Input.GetMouseButtonDown(0)) ph = TouchPhase.Began;
            else if (Input.GetMouseButtonUp(0)) ph = TouchPhase.Ended;
            else if (Input.GetMouseButton(0)) ph = TouchPhase.Moved;
            else yield break;
            yield return new Touch { fingerId = 99, phase = ph, position = Input.mousePosition };
        }

        void ReleaseJoy()
        {
            if (joyKey != null) held.Remove(joyKey.Value);
            joyKey = null;
            joyFinger = -1;
        }

        void DrawTouchUi()
        {
            if (!TouchUiShown || Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Lerp(1f, 0.65f, Mathf.Clamp01(Time.unscaledTime - lastTouch - 3f)));   // 3 秒没碰就淡一点

            // 摇杆（Q 萌糖果胶囊）：半透明蓝色软糖圆盘 + 内圈细白环，摇杆头是天蓝软糖圆钮
            bool on = joyFinger >= 0;
            var c = on ? joyBase : JoyHome;
            Theme.Circle(c, JoyR, Theme.Stick, TouchK);
            RingAt(c, JoyR - 19 * TouchK, 2 * TouchK, new Color(1, 1, 1, 0.6f), Color.clear);
            Theme.Circle(on ? joyKnob : c, KnobR, Theme.Plate, TouchK);

            // 情境按钮：身边有人 = 橙黄「对话」（刚变过来时金色光环扩散一次），否则天蓝「菜单」
            bool pressed = pressBtn >= 0;
            var fill = btnTalk ? Theme.Accent : Theme.Plate;
            var ink = btnTalk ? Theme.AccentInk : Theme.Ink;
            float pulse = Mathf.Clamp01((Time.unscaledTime - talkSince) / 0.75f);
            if (btnTalk && pulse < 1f) RingAt(BtnPos, BtnR * Mathf.Lerp(0.93f, 1.65f, pulse), 4 * TouchK, Theme.Fade(Theme.Flare, 1 - pulse), Color.clear);
            var bc = Theme.Circle(BtnPos, BtnR, fill, TouchK, pressed);
            const float k = TouchK;
            Theme.Icon(btnTalk ? "chat" : "menu", new Rect(bc.x - 16 * k, bc.y - 30 * k, 32 * k, 32 * k), ink, Theme.CandyOf(fill).Face, Theme.EdgeOf(fill));
            Theme.Outlined(new Rect(bc.x - BtnR, bc.y + 4 * k, BtnR * 2, 24 * k), btnTalk ? "对话" : "菜单", Mathf.RoundToInt(20 * k), ink, Theme.EdgeOf(fill));
            GUI.color = old;
        }

        /// <summary>空心圆环：先画实心圆，再用底色挖掉中间；底色是透明时用细线段拼一圈。</summary>
        static void RingAt(Vector2 c, float r, float w, Color col, Color bg)
        {
            if (bg.a > 0)
            {
                Gfx.Pill(Theme.Round(c, r), GUI.color * col);
                Gfx.Pill(Theme.Round(c, r - w), GUI.color * bg);
                return;
            }
            int n = Mathf.Max(16, Mathf.RoundToInt(r * 0.6f));
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                Theme.Line(c + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r, c + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r, w, col);   // Line 自己会乘 GUI.color
            }
        }
    }
}
