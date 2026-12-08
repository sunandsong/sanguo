using System;
using UnityEngine;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 首页「关于我们」：皮影剪纸风格（Theme），文案照登天闯关（woyaoshangtian 的 Story.ts ABOUT_PAGE）。
    /// 底图上的位置是量图量的：紫标题条中心 y 108、浅蓝面板 y 231~1039、黄底牌中心 y 1179。底牌点一下复制邮箱。
    /// </summary>
    public partial class GameRoot
    {
        const string AboutEmail = "quandoufa@quandoufa.cn";
        // 属性不是字段：Application.version 要在主线程取，别放进静态初始化
        static string AboutText => string.Join("\n", new[]
        {
            "济南泉都发科技有限公司  v" + Application.version,
            "",
            "我们是来自泉城济南的一支小团队，",
            "专注于制作好玩、耐玩的原创小游戏。",
            "",
            "《刘备英雄传》由我们独立设计与开发，",
            "从涿县结义到三顾茅庐，",
            "每一段旅程都用心打磨。",
            "",
            "游戏中遇到问题，或有任何意见和建议，",
            "欢迎来信：",
            "",
            AboutEmail,
            "",
            "感谢你的游玩！",
        });

        /// <summary>复制到剪贴板；微信包里由 WxGlue 换成 wx.setClipboardData（它自己会弹「内容已复制」）。</summary>
        public static Action<string> CopyText = s => GUIUtility.systemCopyBuffer = s;

        bool aboutOpen;
        float aboutCopiedAt = -10;

        void DrawAbout()
        {
            // Q 萌糖果胶囊（Theme）：天空渐变铺底，中间一张奶白卡片，卡片上方两颗金星，橙黄「复制邮箱」按钮
            Theme.Backdrop(new Rect(0, 0, Gfx.VW, Gfx.VH));
            var safe = Gfx.SafeArea;
            Rect cap;
            float top = Gfx.TryCapsule(out cap) ? cap.yMax + 30 : Mathf.Max(safe.y, 8) + 74;   // 让开后退钮那一行
            float bottom = safe.yMax - 40;
            const float DesignH = 736;   // 设计稿里卡片高（960 - 142 - 82）
            float k = Mathf.Clamp((bottom - top) / DesignH, 0.62f, 1f);
            float w = Mathf.Min(safe.width - 64, 476);
            var card = new Rect(safe.center.x - w * 0.5f, top, w, Mathf.Min(bottom - top, DesignH));
            Theme.Surface(card, Theme.Paper, k);
            Theme.Diamond(new Vector2(card.x + 30 * k, card.y - 14 * k), 26 * k);
            Theme.Diamond(new Vector2(card.xMax - 26 * k, card.y - 20 * k), 38 * k);

            var title = new Rect(card.x, card.y + 34 * k, card.width, 46 * k);
            Gfx.Text(new Rect(title.x, title.y + 3 * k, title.width, title.height), "关于我们", Mathf.RoundToInt(37 * k), new Color32(217, 230, 250, 255), TextAnchor.MiddleCenter, false, false);
            Gfx.Text(title, "关于我们", Mathf.RoundToInt(37 * k), Theme.PaperInk, TextAnchor.MiddleCenter, false, false);
            var copy = new Rect(card.center.x - 121 * k, card.yMax - 30 * k - 55 * k, 242 * k, 55 * k);
            var story = new Rect(card.x + 26 * k, card.y + 90 * k, card.width - 52 * k, copy.y - card.y - 100 * k);
            Gfx.Text(story, AboutText, Mathf.RoundToInt(19 * k), Theme.PaperInk, TextAnchor.MiddleCenter, true, false);

            bool copied = Time.time - aboutCopiedAt < 1.5f;
            Theme.Button(copy, copied ? "已复制" : "点此复制邮箱", Mathf.RoundToInt(21 * k), Theme.Accent, Theme.AccentInk, k);
            if (Gfx.Clicked(copy)) { CopyText(AboutEmail); aboutCopiedAt = Time.time; }

            if (BackButton()) aboutOpen = false;
        }

        /// <summary>左上角后退钮（关于我们、读档页共用），微信里和胶囊同一行；点到返回 true。绛红剪纸方块 + 返回箭头。</summary>
        bool BackButton()
        {
            float by = Mathf.Max(Gfx.SafeArea.y, 8) + 4;
            Rect cap;
            if (Gfx.TryCapsule(out cap)) by = cap.center.y - 22;
            var back = Theme.Surface(new Rect(Gfx.SafeArea.x + 16, by, 44, 44), Theme.Plate);
            Theme.Icon("back", new Rect(back.center.x - 12, back.center.y - 13, 24, 24), Theme.Ink, Theme.Plate, Theme.EdgeOf(Theme.Plate));
            return Gfx.Clicked(new Rect(back.x - 10, back.y - 10, back.width + 20, back.height + 20));
        }

    }
}
