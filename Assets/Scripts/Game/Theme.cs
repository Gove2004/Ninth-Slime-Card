using UnityEngine;
using Slime.Core;

namespace Slime.Game
{
    /// <summary>全局视觉令牌。所有界面只从这里取颜色与尺寸，保证风格统一。</summary>
    public static class Theme
    {
        public static readonly Color Bg = Hex("#0B0D10");
        public static readonly Color BgDeep = Hex("#06080A");
        public static readonly Color Panel = Hex("#121519");
        public static readonly Color PanelRaised = Hex("#1C2026");
        public static readonly Color PanelSunken = Hex("#0A0C0F");
        public static readonly Color Border = Hex("#2E333A");
        public static readonly Color BorderSoft = Hex("#1D2228");

        // 纸墨主色：暖纸白正文压墨黑底，墨黑作纸票上的字色与 CTA 的字色。
        public static readonly Color Text = Hex("#F2EBDD");
        public static readonly Color TextDim = Hex("#A69C8B");
        public static readonly Color TextFaint = Hex("#6A6255");
        public static readonly Color Paper = Hex("#F2EBDD");
        public static readonly Color Ink = Hex("#0A0B0D");
        // 朱印：印章、警示与少数强调点；不是满屏主色。
        public static readonly Color Seal = Hex("#D9503A");

        public static readonly Color Accent = Hex("#5FE08A");
        public static readonly Color AccentDeep = Hex("#2E8F54");
        public static readonly Color Danger = Hex("#FF6157");
        public static readonly Color Gold = Hex("#EEB94D");

        /// <summary>魔力（法力）专用色。</summary>
        public static readonly Color Mana = Hex("#4EA8FF");
        public static readonly Color Shield = Hex("#9FB4CC");
        public static readonly Color Hp = Hex("#E8556B");

        // ---- 品质五档（白/绿/蓝/紫/金）：卡框描边色，不给卡面加文字 ----
        public static readonly Color QualityWhite = Hex("#D9D4C8");
        public static readonly Color QualityGreen = Hex("#7FBF6A");
        public static readonly Color QualityBlue = Hex("#6FA8FF");
        public static readonly Color QualityPurple = Hex("#B57BFF");
        public static readonly Color QualityGold = Hex("#F2C14E");

        public static Color QualityColor(int rarity)
        {
            switch (rarity)
            {
                case 1: return QualityGreen;
                case 2: return QualityBlue;
                case 3: return QualityPurple;
                case 4: return QualityGold;
                default: return QualityWhite;
            }
        }

        // ---- 系列配色（战技 / 剑技 / 炎咒 / 冰咒 / 雷咒 / 光咒 / 暗咒 / 秘术 / 新春 / 一周年 / 磨砺 / 余烬 / 咒缚 / 唤灵）----
        public static readonly Color SeriesStrike = Hex("#8FA6BF");  // 战技 · 中性钢灰
        public static readonly Color SeriesBlade = Hex("#D9553F");   // 剑技 · 火焰赤
        public static readonly Color SeriesFire = Hex("#E8862A");    // 炎咒 · 橙金
        public static readonly Color SeriesIce = Hex("#4FA8D8");     // 冰咒 · 寒蓝
        public static readonly Color SeriesThunder = Hex("#E0C452");  // 雷咒 · 电黄
        public static readonly Color SeriesLight = Hex("#EFE3B0");    // 光咒 · 暖白
        public static readonly Color SeriesDark = Hex("#8465D6");     // 暗咒 · 幽紫
        public static readonly Color SeriesArcane = Hex("#4FC0A8");   // 秘术 · 青碧
        public static readonly Color SeriesSpring = Hex("#D8402F");   // 新春 · 灯笼红（比剑技的火焰赤更深更沉）
        public static readonly Color SeriesAnniversary = Hex("#C9A227"); // 一周年 · 香槟金（比雷咒的电黄更暗更暖）
        public static readonly Color SeriesTemper = Hex("#B99A6B");   // 磨砺 · 砂金褐
        public static readonly Color SeriesEmber = Hex("#C96A3B");    // 余烬 · 炉铜
        public static readonly Color SeriesHex = Hex("#7FBF4D");      // 咒缚 · 咒绿
        public static readonly Color SeriesSpirit = Hex("#C56BDD");   // 唤灵 · 灵紫

        // 字号按「手机横屏能不能看清」定。画布为 Expand 缩放（参考 1920×1080），
        // 20:9 手机（2400×1080）逻辑尺寸 2400×1080、scaleFactor=1，1 逻辑字号 = 1 物理像素。
        // 按 6.7 寸屏（高边约 382dpi）估算，dp ≈ 逻辑字号 × 0.42：Body 32≈13.4dp、Caption 28≈11.7dp。
        public const int Display = 108;
        public const int H1 = 68;
        public const int H2 = 54;
        public const int H3 = 42;
        public const int H4 = 36;
        public const int Body = 32;
        public const int Caption = 28;

        /// <summary>非阅读型弱信息（版本号、版权、角签编号）：不小于 24。</summary>
        public const int Micro = 24;

        /// <summary>卡面描述用字：比 Caption 略小，不做过小缩字。</summary>
        public const int CardText = 24;

        public const int GapS = 6;
        public const int GapM = 12;
        public const int GapL = 20;
        public const int GapXl = 32;

        public const int RadiusS = 8;
        public const int RadiusM = 14;
        public const int RadiusL = 22;

        public const float Fast = 0.12f;
        public const float Normal = 0.2f;
        public const float Slow = 0.34f;

        public static Color SeriesColor(CardSeries series)
        {
            switch (series)
            {
                case CardSeries.Strike: return SeriesStrike;
                case CardSeries.Blade: return SeriesBlade;
                case CardSeries.Fire: return SeriesFire;
                case CardSeries.Ice: return SeriesIce;
                case CardSeries.Thunder: return SeriesThunder;
                case CardSeries.Light: return SeriesLight;
                case CardSeries.Dark: return SeriesDark;
                case CardSeries.Arcane: return SeriesArcane;
                case CardSeries.Spring: return SeriesSpring;
                case CardSeries.Anniversary: return SeriesAnniversary;
                case CardSeries.Temper: return SeriesTemper;
                case CardSeries.Ember: return SeriesEmber;
                case CardSeries.Hex: return SeriesHex;
                case CardSeries.Spirit: return SeriesSpirit;
                default: return TextFaint;
            }
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color Darken(Color c, float amount)
        {
            return new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), c.a);
        }

        public static Color Lighten(Color c, float amount)
        {
            return new Color(
                c.r + (1f - c.r) * amount,
                c.g + (1f - c.g) * amount,
                c.b + (1f - c.b) * amount,
                c.a);
        }

        public static Color Hex(string hex)
        {
            Color parsed;
            if (ColorUtility.TryParseHtmlString(hex, out parsed))
            {
                return parsed;
            }

            return Color.magenta;
        }
    }
}
