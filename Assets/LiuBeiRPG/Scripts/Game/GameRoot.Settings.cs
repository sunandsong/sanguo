using System;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    public partial class GameRoot
    {
        // Handheld 只在安卓 / iOS 有；WebGL（微信包）编译不过，那边由 WxGlue 换成 wx.vibrateShort
        public static Action Vibrate = () =>
        {
#if UNITY_ANDROID || UNITY_IOS
            if (!Application.isEditor) Handheld.Vibrate();
#endif
        };
        /// <summary>按按钮时的轻震动（比 Vibrate 轻）。微信包由 WxGlue 换成 wx.vibrateShort(light)；其它平台没有轻震，不震。</summary>
        public static Action VibrateTap = () => { };
        public static Action ExitGame = () => Application.Quit();

        const string MusicPref = "set_music", EffectsPref = "set_sfx", VibratePref = "set_vibrate";
        bool settingsOpen, confirmExit, vibrateEnabled;

        void LoadSettings()
        {
            Sfx.MusicEnabled = PlayerPrefs.GetInt(MusicPref, 1) != 0;
            Sfx.EffectsEnabled = PlayerPrefs.GetInt(EffectsPref, 1) != 0;
            vibrateEnabled = PlayerPrefs.GetInt(VibratePref, 1) != 0;
        }

        /// <summary>地图上的设置钮：背包位置正下方，绛红剪纸方块 + 齿轮。</summary>
        void DrawSettingsButton()
        {
            var bag = BagRect();
            var button = Theme.Surface(new Rect(bag.xMax - 44, bag.yMax + 10, 44, 44), Theme.Plate);
            Theme.Icon("gear", new Rect(button.center.x - 12.5f, button.center.y - 13.5f, 25, 25), Theme.Ink, Theme.Plate, Theme.EdgeOf(Theme.Plate));
            if (UiBusy || !Gfx.Clicked(new Rect(button.x - 6, button.y - 6, button.width + 12, button.height + 12))) return;
            settingsOpen = true;
            confirmExit = false;
            held.Clear();
            queuedMove = null;
            ReleaseJoy();
        }

        // 设置页（皮影剪纸，设计稿 .dialog）：纸面板 410 宽；横屏放不下时整体按 k 缩小
        const float PanelW = 410, PanelH = 432, ConfirmH = 214;

        void DrawSettingsPanel()
        {
            var screen = new Rect(0, 0, Gfx.VW, Gfx.VH);
            var safe = Gfx.SafeArea;
            float k = Mathf.Min(1f, (safe.width - 24) / PanelW, (safe.height - 24) / PanelH);
            Gfx.Rect(screen, Theme.Shade);
            Func<float, int> F = size => Mathf.Max(10, Mathf.RoundToInt(size * k));
            bool live = !confirmExit;   // 确认框开着时，底下的面板只画不响应

            var panel = new Rect(safe.center.x - PanelW * k * 0.5f, safe.center.y - PanelH * k * 0.5f, PanelW * k, PanelH * k);
            Func<float, float, float, float, Rect> R = (x, y, w, h) => new Rect(panel.x + x * k, panel.y + y * k, w * k, h * k);
            Theme.Surface(panel, Theme.Paper, k, false, false, true);
            Gfx.Text(R(0, 28, PanelW, 46), "设置", F(34), Theme.PaperInk, TextAnchor.MiddleCenter, false, false);
            if (CloseButton(R(PanelW - 58, 14, 44, 44), k, live)) { settingsOpen = false; return; }

            string[] icons = { "music", "sound", "vibrate" }, labels = { "音乐", "音效", "震动" };
            for (int i = 0; i < 3; i++)
            {
                var row = R(31, 99 + i * 66, PanelW - 62, 66);
                if (i == 0) Gfx.Rect(new Rect(row.x, row.y, row.width, Mathf.Max(1, k)), Theme.Divider);
                Gfx.Rect(new Rect(row.x, row.yMax - Mathf.Max(1, k), row.width, Mathf.Max(1, k)), Theme.Divider);
                Theme.Icon(icons[i], new Rect(row.x + 2 * k, row.center.y - 12.5f * k, 25 * k, 25 * k), Theme.PaperInk, Theme.Paper);
                Gfx.Text(new Rect(row.x + 40 * k, row.y, 160 * k, row.height), labels[i], F(22), Theme.PaperInk, TextAnchor.MiddleLeft, false, false);
                bool on = i == 0 ? Sfx.MusicEnabled : i == 1 ? Sfx.EffectsEnabled : vibrateEnabled;
                Theme.Switch(new Rect(row.xMax - 66 * k, row.center.y - 22 * k, 66 * k, 44 * k), on, k);
                if (!live || !Gfx.Clicked(row)) continue;   // 整行都能点，手指好按
                on = !on;
                if (i == 0) Sfx.MusicEnabled = on; else if (i == 1) Sfx.EffectsEnabled = on; else vibrateEnabled = on;
                PlayerPrefs.SetInt(i == 0 ? MusicPref : i == 1 ? EffectsPref : VibratePref, on ? 1 : 0);
                PlayerPrefs.Save();
            }

            var exit = R(31, 321, PanelW - 62, 49);
            Theme.Button(exit, "退出游戏", F(20), Theme.Danger, Theme.DangerInk, k);
            if (live && Gfx.Clicked(exit)) confirmExit = true;
            Gfx.Text(R(0, 384, PanelW, 26), "v" + Application.version, F(15), Theme.Fade(Theme.PaperInk, 0.8f), TextAnchor.MiddleCenter, false, false);

            if (confirmExit)
            {
                Gfx.Rect(screen, Theme.Shade);
                var box = new Rect(safe.center.x - PanelW * k * 0.5f, safe.center.y - ConfirmH * k * 0.5f, PanelW * k, ConfirmH * k);
                Func<float, float, float, float, Rect> C = (x, y, w, h) => new Rect(box.x + x * k, box.y + y * k, w * k, h * k);
                Theme.Surface(box, Theme.Paper, k, false, false, true);
                Gfx.Text(C(0, 30, PanelW, 46), "退出到首页？", F(30), Theme.PaperInk, TextAnchor.MiddleCenter, false, false);
                Gfx.Text(C(0, 84, PanelW, 28), "没存档的进度会丢失", F(18), Theme.Fade(Theme.PaperInk, 0.85f), TextAnchor.MiddleCenter, false, false);
                bool closeHit = CloseButton(C(PanelW - 58, 14, 44, 44), k);
                var cancel = C(31, 137, (PanelW - 62 - 14) / 2, 49);
                var ok = C(31 + (PanelW - 62 - 14) / 2 + 14, 137, (PanelW - 62 - 14) / 2, 49);
                Theme.Button(cancel, "取消", F(20), Theme.Plate, Theme.Ink, k);
                Theme.Button(ok, "退出", F(20), Theme.Danger, Theme.DangerInk, k);
                if (closeHit || Gfx.Clicked(cancel)) confirmExit = false;
                else if (Gfx.Clicked(ok))
                {
                    settingsOpen = confirmExit = false;
                    PlayerPrefs.Save();
                    ReturnToTitle();
                    return;
                }
                else if (!Gfx.Clicked(box, null) && Gfx.Clicked(screen, null)) confirmExit = false;   // 点框外 = 取消
                return;
            }
            // 先吃掉面板内的空白点击，再看面板外：点外面关掉
            if (!Gfx.Clicked(panel, null) && Gfx.Clicked(screen, null)) settingsOpen = false;
        }

        /// <summary>右上角关闭钮：绛红剪纸小方块 + ×。点到返回 true。</summary>
        static bool CloseButton(Rect r, float k, bool live = true)
        {
            var b = Theme.Surface(r, Theme.Plate, k);
            Theme.Icon("close", new Rect(b.center.x - 11 * k, b.center.y - 12 * k, 22 * k, 22 * k), Theme.Ink, Theme.Plate, Theme.EdgeOf(Theme.Plate));
            return live && Gfx.Clicked(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12));   // 只画不响应时别抢点击
        }
    }
}
