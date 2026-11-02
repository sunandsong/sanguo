using System.Collections.Generic;
using LiuBeiRPG.Core;

namespace LiuBeiRPG.World
{
    /// <summary>
    /// 第二章「黄巾之乱」（演义第一、二回）：青州解围 → 广宗助卢植 → 张宝、张梁、张角。
    /// 一张图一张图做，现在只有第一张：青州地界（涿郡郊外南边官道出去的野外，青州城被黄巾围着）。
    /// </summary>
    public class Chapter2 : ChapterBase
    {
        public readonly MapData Border;
        // ponytail: 青州城、广宗还没做，做了加在这里

        // 剧情标记
        const string F_Envoy = "c2_envoy";       // 见过龚景的使者
        const string F_Siege = "c2_siege";       // 城外黄巾大营打掉了（张宝败走）
        const string F_ChestBorderE = "c2_chest_border_e", F_ChestBorderLake = "c2_chest_border_lake";

        public Chapter2(IGameHost host) : base(host)
        {
            Border = BuildBorder();
            AllMaps.AddRange(new[] { Border });
        }

        /// <summary>第一章那张郊外（回去的出口用）。</summary>
        public MapData FieldBack;

        // =====================================================================
        // 青州地界：北口接涿郡郊外的官道，官道一路往南到青州城；城门外一座黄巾大营堵着路
        // =====================================================================
        MapData BuildBorder()
        {
            var m = new MapData
            {
                Id = "qingzhou_border",
                Name = "青州地界",
                Grade = "#f0f4fa", Light = "#f2eee6", Weather = "leaf",
                EncounterRate = 0.09,
                EnemyLevel = 5,   // 第二章等级段 4～10：地界 4～6 级
                ActorScale = 0.8f,
                Ground = ',',
                Rows = new[]
                {
                    "MMMMMMMMMMMMMMMMMMMeMMMMMMMMMMMMMMMMM",
                    "M,,,,,,,,,,,T,,,,,,=,,,,,,T,,,,,,,,,M",
                    "M,,T,,,,,,,,,,,,,,,=,,,,,,,,,,T,,,,,M",
                    "M,,,,,,,,MM,,,,,,,,=,,,,T,,,,,,,,,,,M",
                    "M,T,,,,,MMM,,,,,,,,==,,,,,,,,,,,T,,,M",
                    "M,,,,,,,MM,,,,,,,,,,=,,,,,T,,,,,,,,,M",
                    "M,,w~~w,,,,,,,T,,,,,==,,,,,,,,,,,,,,M",
                    "M,w~~~~w,,,,,,,,,,,,,=,,,T,,,,,TT,,,M",
                    "M,w~~~~w,,,,,,,,,,,,,=,,,,,,,,,T,,,,M",
                    "M,,w~~w,,,,,T,,,,,,,,=,,,,,,,,,,,,,,M",
                    "M,,,,,,,,,,,,,,,,,,,,=,,,,T,,,,,,,,,M",
                    "M,,,,T,,,,,,,,,,,,,===,,,,,,,,,,,T,,M",
                    "M,,,,,,,,,,,,,,,,,,=,,,,,,,,,,,,,,,,M",
                    "M,,,MM,,,,,,,,,,,,,=,,,,,,,,,MM,,,,,M",
                    "M,,,,,,,,,,T,,,,,,,=,,,,,,,,,,,,,,,,M",
                    "M,,,,,,,,,,,,,,,,CCCCC,,,,,T,,,,,,,,M",
                    "M,,,,,,,T,,,,,,,,CCCCC,,,,,,,,,,,,,,M",
                    "M,,,,,,,,,,,,,,,,CCCCC,,,,,,,,,,,T,,M",
                    "M,,,T,,,,,,,,,,,,,,=,,,,,,,,,,,,,,,,M",
                    "M,,,,,,,,,,,,,kkkkktkkkkkkk,,,,,,,,,M",
                    "M,,,,,,,,,,,,,kkkkkkkkkkkkk,,,,,,T,,M",
                    "M,,T,,,,,,,,,,kkkkkkkkkkkkk,,,,,,,,,M",
                    "M,,,,,,,,,,,,,kkkkkkkkkkkkk,,,,,,,,,M",
                    "MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM",
                }
            };
            m.Critters.Add(new CritterSpawn("sparrow", 4));
            m.Critters.Add(new CritterSpawn("rabbit", 3));
            m.Critters.Add(new CritterSpawn("butterfly", 2));
            m.Critters.Add(new CritterSpawn("fish", 3));
            m.Critters.Add(new CritterSpawn("dragonfly", 2));
            var flags = host.Flags;
            if (flags.Has(F_Siege)) ClearCamp(m);

            m.Npcs.Add(Chest(F_ChestBorderE, 35, 1, 0, "caoyao", 3));      // 东北角
            m.Npcs.Add(Chest(F_ChestBorderLake, 1, 9, 150));                // 湖边西南

            // 龚景的使者：在官道口等援兵
            m.Npcs.Add(Talker("gongjing_envoy", "青州使者", "shouwei", 18, 2, () =>
            {
                if (flags.Has(F_Siege)) return new[] { "围解了！太守大人在城里备了酒，诸位快请进城。" };
                if (!flags.Has(F_Envoy))
                {
                    flags.Set(F_Envoy);
                    return new[]
                    {
                        "诸位可是涿郡刘玄德的人马？在下是青州太守龚景派出来求援的。",
                        "黄巾贼张宝带着大队人马把青州围了，城门外扎了大营，城里粮草快撑不住了。",
                        "张宝那厮会妖法，官军几次冲阵都被他的妖风黑雾打散……诸位千万当心。",
                        "大营就在往南的官道尽头，挡在城门口。拜托了！",
                    };
                }
                return new[] { "大营在往南的官道尽头，挡在城门口。张宝会妖法，当心。" };
            }, "qiang"));

            m.Npcs.Add(Walker("border_refugee", "难民", "nanmin", null, 1.2f, new[] { 9, 7, 11, 7, 11, 9, 9, 9 }, null,
                "城里的人都逃光了，就剩太守带着几百兵守着。", "黄巾贼见人就抢，连我这破碗都不放过。", "湖那边以前有渔家，现在也跑了，东西怕是还留在那儿……"));
            m.Npcs.Add(Walker("border_deserter", "逃兵", "cunmin_nan", "gun", 1.0f, new[] { 24, 12, 28, 12, 28, 14, 24, 14 }, null,
                "别、别打我！我是青州的兵，叫妖风吹散了才逃出来的……", "张宝念咒的时候天都黑了，刀砍上去跟砍在棉花上一样。", "听说那妖法最怕法术，光靠砍不行。"));

            m.OnStep = (x, y) =>
            {
                char c = m.At(x, y);
                if (c == 'e') { host.Warp(FieldBack, 19, 22); return true; }
                if (c == 't')
                {
                    if (!flags.Has(F_Siege)) { SiegeBattle(); return true; }
                    // ponytail: 青州城还没做，先立牌子；做了就 Warp 进去
                    Say(L("关羽", "青州城到了。"), L(null, "（青州城尚未开放）"));
                    return true;
                }
                return false;
            };
            m.OnTouch = (x, y) =>
            {
                if (m.At(x, y) != 'C') return false;
                if (flags.Has(F_Siege)) return false;
                SiegeBattle();
                return true;
            };
            return m;
        }

        /// <summary>大营打掉：营地变空地，路接上。</summary>
        static void ClearCamp(MapData m)
        {
            SetCells(m, 17, 15, 21, 17, (x, y, c) => x == 19 ? '=' : ',');
        }

        void SiegeBattle()
        {
            var flags = host.Flags;
            host.Say(new List<DialogueLine>
            {
                L("张宝", "呵，涿郡那几个织席贩履的也敢来？大贤良师的妖法，让你们开开眼！"),
                L("张飞", "妖法？俺这丈八蛇矛专戳会妖法的！"),
                L("关羽", "兄长，此人会术法，让军师盯紧了。"),
                L(Leader, "张宝！青州百姓何辜？今日便破你这大营！"),
            }, () => host.StartBattle(GameDatabase.QingzhouSiege(), true, () =>
            {
                flags.Set(F_Siege);
                ClearCamp(Border);
                host.Say(new List<DialogueLine>
                {
                    L(null, "张宝妖法被破，黄巾大营土崩瓦解。张宝带着残兵往西逃了。"),
                    L("关羽", "张宝往西……是广宗方向。张角的主力在那儿。"),
                    L(Leader, "先进城见龚太守。青州之围既解，再图广宗。"),
                });
            }));
        }
    }
}
