using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 战利品弹层：盖在章节卡牌屏上选奖励，不再单独切一块屏。
    /// 每轮按难度给 2 / 3 / 4 选 1；精英战给两轮（第二轮锁定该系列）。
    /// 牌组到达上限后奖励转为「替换」——选一张移出，再把新牌放进去，
    /// 这样一路打下来牌组不会膨胀到 40 张，构筑反而越打越精。
    /// </summary>
    public sealed class RewardOverlay
    {
        private const float CardScale = 1.5f;
        private const float CardGap = 76f;

        private readonly BattleSession session;
        private readonly System.Action onDone;

        private RectTransform root;
        private RectTransform content;
        private TextMeshProUGUI headline;
        private Image headMark;

        private readonly List<CardView> choices = new List<CardView>();
        private readonly List<GameObject> hintNodes = new List<GameObject>();
        private GameObject skipButton;

        /// <summary>
        /// 调试用：固定候选，好验收特定卡面的提示文案。
        /// 奖励候选是随机的，靠反复跳转碰运气验证不了任何一种提示。真机包里恒为 null。
        /// </summary>
        public static List<CardDef> ForcedChoices;

        private int round;

        public RewardOverlay(BattleSession battle, System.Action done)
        {
            session = battle;
            onDone = done;
        }

        /// <summary>精英额外多给一轮奖励，普通战一轮（Boss 战走章节推进，不进弹层）。</summary>
        private int TotalRounds { get { return session != null && session.IsElite ? 2 : 1; } }

        public void Build(RectTransform host)
        {
            root = Ui.Node("RewardOverlay", host);

            // 不透明底挡住章节屏，避免底层标题与候选卡文字叠影。
            Ui.Solid("Dim", root, Theme.BgDeep, true);

            headMark = Ui.Solid("HeadMark", root, Theme.Seal);
            headMark.raycastTarget = false;
            Ui.Fixed(headMark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(HollowUi.PickerLeft, -50f), new Vector2(6f, 52f));

            headline = Ui.Label("Headline", root, string.Empty, Theme.H2, Theme.Paper, TextAlignmentOptions.Left);
            headline.characterSpacing = 4f;
            Ui.Fixed(headline.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(HollowUi.PickerLeft + 24f, -44f), new Vector2(1400f, 64f));

            var rule = Ui.Solid("Rule", root, Theme.WithAlpha(Theme.Paper, 0.18f));
            rule.raycastTarget = false;
            rule.rectTransform.anchorMin = new Vector2(0f, 1f);
            rule.rectTransform.anchorMax = new Vector2(1f, 1f);
            rule.rectTransform.pivot = new Vector2(0f, 1f);
            rule.rectTransform.offsetMin = new Vector2(HollowUi.PickerLeft, -125f);
            rule.rectTransform.offsetMax = new Vector2(-HollowUi.PickerLeft, -123.5f);

            content = Ui.Node("Content", root);
            Ui.Stretch(content, 0f, 150f, 0f, 0f);

            Render();
        }

        // ------------------------------------------------------------ 候选渲染

        private void Render()
        {
            ClearChoices();

            if (round >= TotalRounds)
            {
                Complete();
                return;
            }

            var director = GameApp.I.Director;
            var list = ForcedChoices != null && round == 0
                ? new List<CardDef>(ForcedChoices)
                : director.BuildRewardChoices(director.RewardChoiceCount);
            if (list.Count == 0)
            {
                Complete();
                return;
            }

            // 候选一出现就记入图鉴：单局没选的牌，跨局仍然会慢慢集齐
            GameApp.I.Director.MarkSeen(list);

            bool bonus = round > 0;
            headline.text = bonus
                ? "精 英 额 外 奖 励 · 再 选 一 张"
                : "选 择 一 张 卡 牌 加 入 牌 组";
            headline.color = bonus ? Theme.Gold : Theme.Paper;
            headMark.color = bonus ? Theme.Gold : Theme.Seal;
            headline.rectTransform.localScale = Vector3.one;
            Tween.PopIn(headline.rectTransform, 0f, 0.86f, 0.26f);

            float step = CardView.W * CardScale + CardGap;
            float left = -(list.Count - 1) * 0.5f * step;

            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                var view = CardView.Create(content, def, v => Take(v.Def));
                // 250 是卡片底边（锚在内容区底边），下方留给角色标签与跳过按钮。
                view.SetPosition(new Vector2(left + step * i, 250f), 0f, CardScale);
                choices.Add(view);

                // 逐张发牌：错峰弹入 + 把初始倾角抹平，比整排"啪"地出现像发牌
                var rt = view.Root;
                // 扇形倾角绕整排中点对称展开，3 张与 4 张都不会偏向一侧
                float fan = (i - (list.Count - 1) * 0.5f) * 6f;
                rt.localScale = Vector3.one * (CardScale * 0.7f);
                rt.localRotation = Quaternion.Euler(0f, 0f, fan);
                Tween.Scale(rt, CardScale * 0.7f, CardScale, 0.34f, Easing.OutBack, null, 0.06f * i);
                Tween.To(0.34f, k =>
                {
                    if (rt == null)
                    {
                        return;
                    }

                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fan, 0f, k));
                }, Easing.OutCubic, null, 0.06f * i);

                BuildRoleTag(content, def, left + step * i, 0.06f * i);
            }

            var skip = Ui.GhostButton("Skip", content, TotalRounds > 1 ? "放 弃 剩 余 奖 励" : "跳 过", Theme.Body, Skip);
            Ui.Fixed(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 58f), new Vector2(340f, 76f));
            skipButton = skip.gameObject;
        }

        /// <summary>卡片下方的角色标签：这张牌在链里是铺垫还是兑现。</summary>
        private void BuildRoleTag(RectTransform parent, CardDef def, float x, float delay)
        {
            var role = CardRoles.Role(def);
            Color roleColor = role == CardRole.Payoff ? Theme.Gold
                : role == CardRole.Setup ? Theme.Mana
                : role == CardRole.Both ? Theme.Accent
                : role == CardRole.Conditional ? Theme.SeriesThunder
                : Theme.TextFaint;

            // 角色标签占 [182, 224]，上接卡底 250、下离跳过按钮顶 134 各留余量。
            const float TagBottom = 182f;
            const float TagHeight = 42f;
            var label = Ui.Label("Role" + def.Id, parent, CardRoles.RoleName(role), Theme.Caption,
                role == CardRole.Plain ? Theme.TextFaint : Theme.Lighten(roleColor, 0.3f),
                TextAlignmentOptions.Center);
            label.characterSpacing = 2f;
            Ui.Fixed(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(x, TagBottom), new Vector2(200f, TagHeight));
            hintNodes.Add(label.gameObject);
        }

        private void ClearChoices()
        {
            for (int i = 0; i < choices.Count; i++)
            {
                choices[i].Destroy();
            }

            choices.Clear();

            // 角色提示是独立节点，不挂在 CardView 下，得自己收。
            // 漏掉这一步，第二轮奖励会把第一轮的三行提示留在原地。
            for (int i = hintNodes.Count - 1; i >= 0; i--)
            {
                if (hintNodes[i] != null)
                {
                    Object.Destroy(hintNodes[i]);
                }
            }

            hintNodes.Clear();

            if (skipButton != null)
            {
                Object.Destroy(skipButton);
                skipButton = null;
            }
        }

        // ------------------------------------------------------------ 交互

        private void Take(CardDef def)
        {
            if (def == null)
            {
                return;
            }

            GameApp.I.Audio.PlaySfx("reward");

            // 牌组满员：先请玩家弃一张，再入库
            if (GameApp.I.Director.AtDeckCap)
            {
                ShowReplacePrompt(def);
                return;
            }

            GameApp.I.Director.TakeReward(def);
            GameApp.I.Toast("加入牌组 · " + def.Name);
            round++;
            Render();
        }

        private void Skip()
        {
            GameApp.I.Audio.PlaySfx("ui_click");
            round = TotalRounds;
            Render();
        }

        /// <summary>
        /// 牌组已满：列出当前牌组，让玩家亲手挑一张换出去。
        /// 这一步是后期牌组唯一的成长方式——换掉初始的弱牌，而不是无限堆牌。
        /// 摊开真实卡面，全屏不透明底，与其他选牌界面同一套版式。
        /// </summary>
        private void ShowReplacePrompt(CardDef incoming)
        {
            var overlay = Ui.Solid("ReplaceOverlay", root, Theme.BgDeep, true);
            overlay.rectTransform.SetAsLastSibling();

            HollowUi.PickerHeader(overlay.transform, "牌 组 已 满 · 换 出 一 张",
                GameApp.I.Director.DeckCount + " / " + DeckRules.DeckCap, Theme.Gold);

            RectTransform listContent;
            var scroll = Ui.VerticalScroll("List", overlay.transform, out listContent);
            Ui.Stretch(scroll.GetComponent<RectTransform>(), HollowUi.PickerLeft, 152f, HollowUi.PickerLeft, 132f);

            var director = GameApp.I.Director;
            var composition = director.DeckComposition();
            var ids = new List<int>(composition.Keys);
            ids.Sort((a, b) =>
            {
                var da = GameApp.I.Cards.Get(a);
                var db = GameApp.I.Cards.Get(b);
                if (da == null || db == null)
                {
                    return 0;
                }

                return da.Cost != db.Cost ? da.Cost - db.Cost : da.Id - db.Id;
            });

            // 同名牌合成一格：展示牌组里已升级最高的那张，角标写持有张数
            var samples = new List<CardInstance>();
            var ownedList = new List<int>();
            for (int i = 0; i < ids.Count; i++)
            {
                CardInstance sample = null;
                for (int d = 0; d < director.Deck.Count; d++)
                {
                    var inst = director.Deck[d];
                    if (inst.Def.Id == ids[i] && (sample == null || inst.Level > sample.Level))
                    {
                        sample = inst;
                    }
                }

                if (sample == null)
                {
                    continue;
                }

                samples.Add(sample);
                ownedList.Add(composition[ids[i]]);
            }

            var grid = HollowUi.CardGrid(listContent, samples.Count);
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                int owned = ownedList[i];
                var view = HollowUi.CardCell(grid, sample, v =>
                {
                    director.RemoveFromDeck(sample.Def.Id);
                    director.TakeReward(incoming);
                    GameApp.I.Audio.PlaySfx("reward");
                    GameApp.I.Toast("换入《" + incoming.Name + "》，移出《" + sample.Name + "》");

                    Object.Destroy(overlay.gameObject);
                    round++;
                    Render();
                });

                if (view != null && owned > 1)
                {
                    HollowUi.CardCellTag(view.Root, "×" + owned, Theme.Paper);
                }
            }

            HollowUi.PadCardGrid(grid, samples.Count);

            var cancel = Ui.GhostButton("Cancel", overlay.transform, "保 留 原 牌 组（放 弃 本 次 奖 励）",
                Theme.Body, () =>
                {
                    GameApp.I.Audio.PlaySfx("ui_back");
                    Object.Destroy(overlay.gameObject);
                    round = TotalRounds;
                    Render();
                });
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(HollowUi.PickerLeft, 32f), new Vector2(600f, 76f));
        }

        /// <summary>奖励流程收尾：先撤弹层，再让宿主章节屏接手（推进层并刷新）。</summary>
        private void Complete()
        {
            if (root != null)
            {
                Object.Destroy(root.gameObject);
                root = null;
            }

            onDone?.Invoke();
        }
    }
}
