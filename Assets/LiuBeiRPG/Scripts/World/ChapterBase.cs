using System;
using System.Collections.Generic;
using LiuBeiRPG.Core;

namespace LiuBeiRPG.World
{
    /// <summary>
    /// 各章剧情脚本的公用件：对话、宝箱、路人、店小二、商店老板、没原画的室内屋子。
    /// 每一章一个类继承它（Chapter1、Chapter2…），只写自己的地图、NPC、剧情标记和 Boss。
    /// </summary>
    public abstract class ChapterBase
    {
        protected readonly IGameHost host;
        protected static readonly System.Random chatRng = new System.Random();

        /// <summary>这一章所有地图（存档按 Id 找）。</summary>
        public readonly List<MapData> AllMaps = new List<MapData>();
        /// <summary>这一章的支线任务，人物页“任务”页签列的就是这些。</summary>
        public readonly List<Quest> Quests = new List<Quest>();

        protected ChapterBase(IGameHost host) { this.host = host; }

        protected StoryFlags Flags { get { return host.Flags; } }
        protected static DialogueLine L(string speaker, string text) { return new DialogueLine(speaker, text); }
        protected void Say(params DialogueLine[] lines) { host.Say(new List<DialogueLine>(lines)); }

        /// <summary>队长的名字：刘备在就是刘备。对白里“大哥”“兄长”都改口用这个。</summary>
        protected string Leader { get { return host.Party.Members.Count > 0 ? host.Party.Members[0].Name : "刘备"; } }

        /// <summary>宝箱（通用）：开一次给钱 / 东西，开的时候演一段（GameRoot.Chest），开过换成打开的图。图见 ArtSrc/宝箱提示词.md，缺图时箱子看不见但照样能开。</summary>
        protected Npc Chest(string flag, int x, int y, int gold, string item = null, int count = 1)
        {
            var flags = host.Flags;
            var n = new Npc { Id = flag, Name = "宝箱", Glyph = "箱", X = x, Y = y, Size = 1f, Sprite = flags.Has(flag) ? "Art/chest_open" : "Art/chest" };
            n.Talk = () =>
            {
                if (flags.Has(flag)) { Say(L(null, "箱子是空的。")); return; }
                var it = ItemDb.Get(item);
                if (it != null && !host.Party.CanHold(item)) { Say(L(null, "行囊满了，拿不下。")); return; }
                flags.Set(flag);
                host.Party.Gold += gold;
                for (int i = 0; it != null && i < count; i++) host.Party.Items.Add(item);
                string got = it == null ? "金钱 " + gold : it.Name + (count > 1 ? " ×" + count : "") + (gold > 0 ? "、金钱 " + gold : "");
                host.OpenChest(n, it == null ? null : item, count, gold, "打开宝箱，获得" + got + "！");
            };
            return n;
        }

        /// <summary>路人：沿 route（x0,y0,x1,y1…）来回闲逛，搭话时随机说一句；天黑走回 home（家门口 x,y）进屋，天亮再出来。
        /// skin 是引擎里的骨骼角色，weapon 是手里拿的东西。</summary>
        protected Npc Walker(string id, string name, string skin, string weapon, float step, int[] route, int[] home, params string[] lines)
        {
            var n = new Npc { Id = id, Name = name, Glyph = name.Substring(0, 1), Skin = skin, Weapon = weapon, StepSeconds = step, Route = route, Home = home, X = route[0], Y = route[1] };
            n.Visible = () => !n.Indoors;
            n.Talk = () => Say(L(name, lines[chatRng.Next(lines.Length)]));
            return n;
        }

        /// <summary>站着不动的人，说的话按剧情阶段变（lines 每次搭话现算）。</summary>
        protected Npc Talker(string id, string name, string skin, int x, int y, Func<string[]> lines, string weapon = null)
        {
            var n = new Npc { Id = id, Name = name, Glyph = name.Substring(0, 1), Skin = skin, Weapon = weapon, X = x, Y = y };
            n.Talk = () => { var list = new List<DialogueLine>(); foreach (var t in lines()) list.Add(L(name, t)); host.Say(list); };
            return n;
        }

        protected Npc Shopkeeper(string id, string name, int x, int y, string[] goods, string greeting)
        {
            return new Npc
            {
                Id = id, Name = name, Glyph = "店", Skin = "shangren", X = x, Y = y,
                Talk = () => host.Say(new List<DialogueLine> { L(name, greeting) }, () => host.OpenShop(goods))
            };
        }

        protected Npc Innkeeper(string id, int x, int y, int cost)
        {
            return new Npc
            {
                Id = id, Name = "店小二", Glyph = "店", Skin = "xiaoer", X = x, Y = y,
                Talk = () =>
                {
                    host.Choose("客官，住店一晚 " + cost + " 金，兵马都能休整好。住吗？", new[] { "住店", "不了" }, i =>
                    {
                        if (i != 0) { Say(L("店小二", "客官慢走！")); return; }
                        if (host.Party.Gold < cost) { Say(L("店小二", "客官，您这钱……不太够啊。")); return; }
                        host.Party.Gold -= cost;
                        host.Party.FullRestore();
                        host.SetHour(7f);
                        Say(L(null, "一夜休整。全军兵力、法力已恢复！"));
                    });
                }
            };
        }

        /// <summary>没有原画的室内：四周墙（W）、木地板（o），下边敞口走出去就回 back 图的 (bx, by)。出了图把 Art 填上、Rows 照原画改。</summary>
        protected MapData Room(string id, string name, int w, int h, Func<MapData> back, int bx, int by, params Npc[] npcs)
        {
            var rows = new string[h];
            for (int y = 0; y < h; y++) rows[y] = y < 2 ? new string('W', w) : "W" + new string('o', w - 2) + "W";
            rows[h - 1] = new string('o', w);   // 最下一行整行敞开，走出画面就出门
            var m = new MapData { Id = id, Name = name, Rows = rows, Grade = "#fff0dc", Light = "#e8d6c0", ArtMargin = 0, Ground = 'o', EncounterRate = 0 };
            foreach (var n in npcs) m.Npcs.Add(n);
            m.OnTouch = (x, y) =>
            {
                if (y >= m.Height) { host.Warp(back(), bx, by); return true; }
                return false;
            };
            return m;
        }

        /// <summary>把地图上一块格子换掉（营寨打掉后变成空地、桥放下来）。</summary>
        protected static void SetCells(MapData m, int x0, int y0, int x1, int y1, Func<int, int, char, char> f)
        {
            for (int y = y0; y <= y1; y++)
            {
                var row = m.Rows[y].ToCharArray();
                for (int x = x0; x <= x1; x++) row[x] = f(x, y, row[x]);
                m.Rows[y] = new string(row);
            }
        }
    }
}
