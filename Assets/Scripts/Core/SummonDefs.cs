using System;
using System.Collections.Generic;

namespace Slime.Core
{
    /// <summary>召唤物模板：占 1 个召唤位，玩家回合结束自动攻击，敌方攻击先打在它身上。</summary>
    public sealed class SummonDef
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        /// <summary>UI 徽章上的单字字形。</summary>
        public string Glyph = string.Empty;
        public int Hp;
        public int Attack;
        /// <summary>自动攻击命中后给敌方施加 1 层灼烧（焰尾）。</summary>
        public bool BurnsOnHit;
        /// <summary>美术资源名（Resources/Art/Summons/<Sprite>，缺图走 SpriteForge 回退）。</summary>
        public string Sprite = string.Empty;
    }

    /// <summary>战斗内的一个召唤物实例。只活在 BattleSession 里，不进存档。</summary>
    public sealed class SummonUnit
    {
        public SummonDef Def;
        public int Hp;
        public int HpMax;

        public string Name { get { return Def != null ? Def.Name : string.Empty; } }
        public string Glyph { get { return Def != null ? Def.Glyph : string.Empty; } }
    }

    public static class SummonDefs
    {
        public static readonly SummonDef Mud = new SummonDef
        {
            Id = "mud", Name = "泥甲", Glyph = "泥", Hp = 18, Attack = 3, Sprite = "summon_mud"
        };

        public static readonly SummonDef Flame = new SummonDef
        {
            Id = "flame", Name = "焰尾", Glyph = "焰", Hp = 10, Attack = 5, BurnsOnHit = true,
            Sprite = "summon_flame"
        };

        public static readonly SummonDef Shade = new SummonDef
        {
            Id = "shade", Name = "影仆", Glyph = "影", Hp = 8, Attack = 7, Sprite = "summon_shade"
        };

        public static readonly SummonDef[] All = { Mud, Flame, Shade };

        public static SummonDef Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }

            return null;
        }
    }
}
