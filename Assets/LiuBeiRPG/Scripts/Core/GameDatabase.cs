using System;
using System.Collections.Generic;

namespace LiuBeiRPG.Core
{
    /// <summary>
    /// 武将数据表（设计文档第 4 节，剧情按《三国演义》刘备线，玩法照吞食天地）。Demo 里直接写在代码里，方便改数值；
    /// 正式开发建议换成 ScriptableObject 或表格导出的 JSON。
    /// </summary>
    public static class GameDatabase
    {
        // ---------- 我方 ----------
        public static readonly GeneralDef LiuBei = new GeneralDef
        {
            Id = "liubei", Name = "刘备", Glyph = "刘", Color = "#ffd75e",
            Wu = 75, Zhi = 78, Tong = 80, Su = 70, BaseSoldiers = 300
        };
        public static readonly GeneralDef GuanYu = new GeneralDef
        {
            Id = "guanyu", Name = "关羽", Glyph = "关", Color = "#6bd47a",
            Wu = 97, Zhi = 75, Tong = 88, Su = 72, BaseSoldiers = 400
        };
        public static readonly GeneralDef ZhangFei = new GeneralDef
        {
            Id = "zhangfei", Name = "张飞", Glyph = "张", Color = "#9aa8ff",
            Wu = 98, Zhi = 30, Tong = 60, Su = 80, BaseSoldiers = 400
        };
        public static readonly GeneralDef MiZhu = new GeneralDef
        {
            Id = "mizhu", Name = "糜竺", Glyph = "糜", Color = "#e0d0a0", Skin = "shangren",
            Wu = 25, Zhi = 70, Tong = 32, Su = 45, BaseSoldiers = 220
        };
        // 黄巾将领韩忠（演义第二回，宛城）：败走后可招降，第二章用
        public static readonly GeneralDef HanZhong = new GeneralDef
        {
            Id = "hanzhong", Name = "韩忠", Glyph = "韩", Color = "#e8c547", Skin = "hjtm",
            Wu = 78, Zhi = 40, Tong = 60, Su = 60, BaseSoldiers = 300,
            ExpReward = 60, GoldReward = 60, Capturable = true, CaptureRate = 1   // 不标 IsBoss：入队后别画成首领
        };
        public static readonly GeneralDef LiuFeng = new GeneralDef
        {
            Id = "liufeng", Name = "刘封", Glyph = "封", Color = "#ffd0a0", Skin = "cunmin_nan",
            Wu = 80, Zhi = 45, Tong = 68, Su = 70, BaseSoldiers = 360
        };

        public static readonly GeneralDef[] Allies = { LiuBei, GuanYu, ZhangFei, MiZhu, HanZhong, LiuFeng };

        // ---------- 黄巾军小兵 ----------
        // 弱点靠防御力 / 智力拉开：力士甲厚脑笨（砍不动，怕策略），术士身弱智高（策略打不动，怕砍），兵和头目两样都行
        public static readonly GeneralDef HuangJinBing = new GeneralDef
        {
            Id = "hjb", Name = "黄巾兵", Glyph = "兵", Color = "#e8c547", Skin = "huangjin",
            Wu = 75, Zhi = 20, Tong = 40, Su = 50, BaseSoldiers = 160, ExpReward = 10, GoldReward = 8,
            Drop = "caoyao", DropRate = 0.2, Junk = "huangjinbu"
        };
        public static readonly GeneralDef HuangJinLiShi = new GeneralDef
        {
            Id = "hjls", Name = "黄巾力士", Glyph = "力", Color = "#e89a47",
            Wu = 90, Zhi = 15, Tong = 110, Su = 40, BaseSoldiers = 230, ExpReward = 15, GoldReward = 12,
            Drop = "zhuojiu", DropRate = 0.15, Junk = "huangjinbu"
        };
        public static readonly GeneralDef HuangJinShuShi = new GeneralDef
        {
            Id = "hjss", Name = "黄巾术士", Glyph = "术", Color = "#c47be8",
            Wu = 35, Zhi = 110, Tong = 35, Su = 60, BaseSoldiers = 130, ExpReward = 14, GoldReward = 15,
            Tactics = new[] { "yaoshu" }, Drop = "zhuojiu", DropRate = 0.25, Junk = "huangjinbu"
        };
        public static readonly GeneralDef HuangJinTouMu = new GeneralDef
        {
            Id = "hjtm", Name = "黄巾头目", Glyph = "头", Color = "#ff7a5c",
            Wu = 82, Zhi = 60, Tong = 70, Su = 55, BaseSoldiers = 380, ExpReward = 30, GoldReward = 30,
            Drop = "caoyao", DropRate = 0.5, Junk = "huangjinbu",
            Capturable = true, CaptureRate = 0.25   // 吞食天地的招降：杂牌将领打倒后有机会收进来（同一种只收一次）
        };

        // ---------- 黄巾军敌将：第一章 程远志、邓茂（演义第一回），第二章 张梁、张宝、张角（青州、广宗） ----------
        public static readonly GeneralDef ZhangLiang = new GeneralDef
        {
            Id = "zhangliang", Name = "张梁", Glyph = "梁", Color = "#ff7a4d", Skin = "hjtm",
            Wu = 92, Zhi = 50, Tong = 70, Su = 62, BaseSoldiers = 1000, ExpReward = 200, GoldReward = 300, IsBoss = true,
            Drop = "langyabang", DropRate = 1
        };
        public static readonly GeneralDef ZhangBao = new GeneralDef
        {
            Id = "zhangbao", Name = "张宝", Glyph = "宝", Color = "#d47bff", Skin = "hjss",
            Wu = 70, Zhi = 85, Tong = 60, Su = 60, BaseSoldiers = 800, ExpReward = 180, GoldReward = 250, IsBoss = true,
            Tactics = new[] { "yaoshu" }, Drop = "jiujiezhang", DropRate = 1
        };
        public static readonly GeneralDef ChengYuanZhi = new GeneralDef
        {
            Id = "chengyuanzhi", Name = "程远志", Glyph = "程", Color = "#ff4d4d",
            Wu = 118, Zhi = 40, Tong = 65, Su = 60, BaseSoldiers = 950, ExpReward = 150, GoldReward = 300, IsBoss = true,
            Drop = "tiejia", DropRate = 1
        };
        public static readonly GeneralDef ZhangJiao = new GeneralDef
        {
            Id = "zhangjiao", Name = "张角", Glyph = "角", Color = "#ffe04d", Skin = "hjss",
            Wu = 60, Zhi = 95, Tong = 75, Su = 65, BaseSoldiers = 1400, ExpReward = 400, GoldReward = 600, IsBoss = true,
            Tactics = new[] { "yaoshu", "yaoshu", "luolei" }, Drop = "taipingyaoshu", DropRate = 1
        };
        public static readonly GeneralDef DengMao = new GeneralDef
        {
            Id = "dengmao", Name = "邓茂", Glyph = "邓", Color = "#ff8a4d",
            Wu = 108, Zhi = 30, Tong = 55, Su = 65, BaseSoldiers = 600, ExpReward = 80, GoldReward = 100, IsBoss = true,
            Drop = "pikui", DropRate = 1
        };

        public static readonly GeneralDef[] Enemies =
        {
            HuangJinBing, HuangJinLiShi, HuangJinShuShi, HuangJinTouMu,
            ZhangLiang, ZhangBao, ChengYuanZhi, ZhangJiao, DengMao, HanZhong,
        };

        /// <summary>按 Id 找武将（我方 + 敌方），读档、招降用。</summary>
        public static GeneralDef Find(string id)
        {
            foreach (var d in Allies) if (d.Id == id) return d;
            foreach (var d in Enemies) if (d.Id == id) return d;
            return null;
        }

        /// <summary>野外随机遇敌。等级越高越容易遇到头目。敌人等级 = 地图等级随机 ±1。</summary>
        public static List<General> RandomEncounter(Random rng, int partyLevel, int mapLevel)
        {
            var pool = new List<GeneralDef> { HuangJinBing, HuangJinBing, HuangJinBing, HuangJinLiShi, HuangJinShuShi };
            if (mapLevel >= 2) pool.Add(HuangJinLiShi);
            if (mapLevel >= 3) pool.Add(HuangJinTouMu);
            if (mapLevel >= 6) { pool.Add(HuangJinTouMu); pool.Add(HuangJinShuShi); }

            int count = 1 + rng.Next(mapLevel >= 2 ? 5 : 3);   // 和吞食天地一样最多 5 队：1 级地图 1~3 队，2 级起 1~5 队
            var list = new List<General>();
            for (int i = 0; i < count; i++) list.Add(new General(pool[rng.Next(pool.Count)], Math.Max(1, mapLevel + rng.Next(-1, 2))));
            return list;
        }

        // ---------- 第一章 Boss（演义第一回：刘关张初战程远志） ----------
        public static List<General> Chapter1Boss()
        {
            return new List<General>
            {
                new General(HuangJinBing, 3),
                new General(DengMao, 3),
                new General(ChengYuanZhi, 4),
                new General(HuangJinShuShi, 3),
                new General(HuangJinLiShi, 3),
            };
        }

        // ---------- 第二章「黄巾之乱」的编队（设计文档 4.3：张宝 7、张梁 8、张角 10） ----------
        /// <summary>青州城外的黄巾大营：张宝（妖术）带两个术士。</summary>
        public static List<General> QingzhouSiege()
        {
            return new List<General> { new General(HuangJinLiShi, 6), new General(HuangJinShuShi, 6), new General(ZhangBao, 7), new General(HuangJinShuShi, 6), new General(HuangJinBing, 6) };
        }
        public static List<General> GuangzongBoss()
        {
            return new List<General> { new General(HuangJinLiShi, 8), new General(ZhangBao, 7), new General(ZhangJiao, 10), new General(ZhangLiang, 8), new General(HuangJinShuShi, 8) };
        }
    }
}
