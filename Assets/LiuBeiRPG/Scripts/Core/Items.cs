using System.Collections.Generic;

namespace LiuBeiRPG.Core
{
    // 装备六格的顺序就是人物页上的顺序：武器 头盔 防具 / 鞋子 坐骑 饰品（Weapon 往后都是装备）
    // Material = 材料杂物：打怪必掉，不能用，只能卖钱
    public enum ItemKind { Book, Heal, Revive, Wine, Material, Weapon, Helmet, Armor, Boots, Horse, Trinket }

    public class ItemDef
    {
        public string Id;
        public string Name;
        public string Desc;
        public ItemKind Kind;
        public int Price;        // 0 = 不卖（剧情给的），也不能卖掉
        public int Power;        // 回兵力 / 回法力 / 装备加的数值（武器武力，头盔防具防御力，鞋子坐骑速度，饰品智力）
        public string Teaches;   // 兵书：读了全军学会的法术 Id
        public string Sprite;    // 兵器：引擎 weapons/ 下的贴图名
        public string Owner;     // 专属兵器：只有这个武将能拿

        public bool Equip { get { return Kind >= ItemKind.Weapon; } }
        public int Slot { get { return Kind - ItemKind.Weapon; } }   // 装备在第几格
    }

    /// <summary>数值见 Docs/设计文档.md 第 5、7 节。图标：兵器用引擎贴图，其余 Art/item_&lt;Id&gt;。</summary>
    public static class ItemDb
    {
        public static readonly List<ItemDef> All = new List<ItemDef>
        {
            new ItemDef { Id = "liutao", Name = "六韬", Kind = ItemKind.Book, Desc = "太公望所传兵法。研读后全军习得「落石」。", Teaches = "luoshi" },
            new ItemDef { Id = "wuzi",   Name = "吴子", Kind = ItemKind.Book, Desc = "吴起兵法，重在励士。研读后全军习得「鼓舞」。", Teaches = "guwu" },
            new ItemDef { Id = "lianhuo", Name = "炼火策", Kind = ItemKind.Book, Desc = "青州陈登所藏火攻之法。研读后全军习得「炼火」。", Teaches = "lianhuo" },
            new ItemDef { Id = "taipingyaoshu", Name = "太平要术", Kind = ItemKind.Book, Desc = "张角的妖书。研读后全军习得「落雷」。", Teaches = "luolei" },

            new ItemDef { Id = "caoyao",  Name = "草药", Kind = ItemKind.Heal, Power = 150, Price = 10, Desc = "山野常见的止血草。一人兵力 +150。" },
            new ItemDef { Id = "huanhundan", Name = "还魂丹", Kind = ItemKind.Revive, Price = 1500, Desc = "起死回生的灵丹。救回败走的一人，兵力回到一半。" },
            new ItemDef { Id = "zhuojiu", Name = "浊酒", Kind = ItemKind.Wine, Power = 10,  Price = 30, Desc = "乡间自酿的浊酒，饮之提神。法力 +10。" },

            new ItemDef { Id = "huangjinbu", Name = "黄巾", Kind = ItemKind.Material, Price = 4, Desc = "从黄巾贼头上扯下的黄布巾。县里差役按条收，十条换赏；商店也收。" },

            new ItemDef { Id = "qimeigun",    Name = "齐眉棍", Kind = ItemKind.Weapon, Sprite = "gun",    Power = 6, Price = 40,  Desc = "齐眉高的硬木棍。武力 +6。" },
            new ItemDef { Id = "tiejian",     Name = "铁剑",   Kind = ItemKind.Weapon, Sprite = "jian",   Power = 8, Price = 100, Desc = "寻常铁剑。武力 +8。" },
            new ItemDef { Id = "huanshoudao", Name = "环首刀", Kind = ItemKind.Weapon, Sprite = "dao",    Power = 10, Price = 120, Desc = "汉军制式长刀。武力 +10。" },
            new ItemDef { Id = "changqiang",  Name = "长枪",   Kind = ItemKind.Weapon, Sprite = "qiang",  Power = 10, Price = 120, Desc = "白蜡杆长枪。武力 +10。" },
            new ItemDef { Id = "shoufu",      Name = "手斧",   Kind = ItemKind.Weapon, Sprite = "shoufu", Power = 12, Price = 150, Desc = "短柄阔刃斧。武力 +12。" },
            // 徐州、青州商店和第一章 Boss 掉落（设计文档 5.1 / 8.3）
            new ItemDef { Id = "gangcha",   Name = "钢叉",   Kind = ItemKind.Weapon, Sprite = "cha",   Power = 14, Price = 220, Desc = "三股钢叉，农家兵器里最凶的。武力 +14。" },
            new ItemDef { Id = "tongchui",  Name = "铜锤",   Kind = ItemKind.Weapon, Sprite = "chui",  Power = 16, Price = 300, Desc = "实心铜锤，沉。武力 +16。" },
            new ItemDef { Id = "podao",     Name = "朴刀",   Kind = ItemKind.Weapon, Sprite = "podao", Power = 18, Price = 380, Desc = "可装长柄的阔刃刀。武力 +18。" },
            new ItemDef { Id = "tieqiang",  Name = "铁枪",   Kind = ItemKind.Weapon, Sprite = "qiang", Power = 20, Price = 450, Desc = "通体铁打的枪，不怕砍断。武力 +20。" },
            new ItemDef { Id = "dafu",      Name = "大斧",   Kind = ItemKind.Weapon, Sprite = "dafu",  Power = 24, Price = 600, Desc = "双手开山大斧。武力 +24。" },
            new ItemDef { Id = "duanjian",  Name = "短剑",   Kind = ItemKind.Weapon, Sprite = "jian",  Power = 22, Price = 520, Desc = "轻便锋利的短剑。武力 +22。" },
            new ItemDef { Id = "langyabang", Name = "狼牙棒", Kind = ItemKind.Weapon, Sprite = "langya", Power = 26, Desc = "张梁的兵器，棒头满是铁刺。武力 +26。" },
            new ItemDef { Id = "jiujiezhang", Name = "九节杖", Kind = ItemKind.Trinket, Power = 12, Desc = "张宝的法杖，九节相扣。智力 +12。" },
            // ponytail: 名器先固定 +5，设计文档里的随等级成长（5 + 0.5×(Lv−1)）等第 2 章再做
            new ItemDef { Id = "shuanggu", Name = "双股剑",     Kind = ItemKind.Weapon, Sprite = "shuanggu", Power = 5, Owner = "liubei",   Desc = "张世平所赠镔铁打造。刘备专属。武力 +5。" },
            new ItemDef { Id = "yanyue",   Name = "青龙偃月刀", Kind = ItemKind.Weapon, Sprite = "yanyue",   Power = 5, Owner = "guanyu",   Desc = "张世平所赠镔铁打造。关羽专属。武力 +5。" },
            new ItemDef { Id = "shemao",   Name = "丈八蛇矛",   Kind = ItemKind.Weapon, Sprite = "shemao",   Power = 5, Owner = "zhangfei", Desc = "张世平所赠镔铁打造。张飞专属。武力 +5。" },

            new ItemDef { Id = "pikui", Name = "皮盔", Kind = ItemKind.Helmet, Power = 8, Price = 80, Desc = "牛皮缝的软盔，护住头脸。防御力 +8。" },
            new ItemDef { Id = "pijia", Name = "皮甲", Kind = ItemKind.Armor, Power = 15, Price = 150, Desc = "鞣制牛皮缝成的甲。防御力 +15。" },
            new ItemDef { Id = "tiejia", Name = "铁甲", Kind = ItemKind.Armor, Power = 28, Price = 600, Desc = "铁片缀成的甲。防御力 +28。" },
            new ItemDef { Id = "toudai", Name = "头带", Kind = ItemKind.Helmet, Power = 4, Price = 30, Desc = "一条束发的布带。防御力 +4。" },
            new ItemDef { Id = "buxue", Name = "布靴", Kind = ItemKind.Boots, Power = 2, Price = 60, Desc = "千层底的布靴，走得轻快。速度 +2。" },
            new ItemDef { Id = "numa",  Name = "驽马", Kind = ItemKind.Horse, Power = 3, Price = 200, Desc = "脚力平平的乘马。速度 +3。" },
            new ItemDef { Id = "yupei", Name = "玉佩", Kind = ItemKind.Trinket, Power = 5, Price = 150, Desc = "温润的青玉佩，佩之静心。智力 +5。" },
        };

        public static ItemDef Get(string id)
        {
            if (id == null) return null;
            foreach (var i in All) if (i.Id == id) return i;
            return null;
        }

        /// <summary>这个武将的专属兵器（刘关张），没有返回 null。</summary>
        public static ItemDef Signature(string generalId)
        {
            foreach (var i in All) if (i.Owner == generalId) return i;
            return null;
        }
    }
}
