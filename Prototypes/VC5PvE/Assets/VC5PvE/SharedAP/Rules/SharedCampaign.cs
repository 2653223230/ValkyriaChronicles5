using System;
using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.SharedAP
{
    /// <summary>Battle-only setup for the three-stage Shared AP campaign.</summary>
    public static class SharedCampaign
    {
        static readonly SCard[] OpeningCards = { SCard.Attack, SCard.Move, SCard.Charge, SCard.Shield, SCard.Skill };

        public static List<SCardInstance> StartingDeck()
        {
            var counts = new[] { 4, 2, 3, 2, 3, 2, 2 };
            var result = new List<SCardInstance>();
            var id = 0;
            for (var kind = 0; kind < counts.Length; kind++)
                for (var i = 0; i < counts[kind]; i++)
                    result.Add(new SCardInstance { Id = "card-" + (++id), Kind = (SCard)kind });
            return result;
        }

        /// <summary>
        /// Creates stage 1-3 using an already campaign-adjusted deck. Pass null for the base deck.
        /// The caller retains ownership of its campaign snapshot; every card is cloned here.
        /// </summary>
        public static SState CreateStage(int stage, int seed, IEnumerable<SCardInstance> deck, SRole? talent, string openingRewardId = null, int? medkitCount = null)
        {
            if (stage < 1 || stage > 3) throw new ArgumentOutOfRangeException("stage", "Campaign stage must be 1, 2, or 3.");
            var state = new SState { Round = 1, Ap = 6, Phase = SPhase.Player, Seed = seed, Stage = stage, Talent = talent, OpeningRewardId = openingRewardId, MedkitCount = medkitCount ?? 0 };
            var cards = (deck ?? StartingDeck()).Where(x => x != null).Select(x => x.Clone()).ToList();
            if (cards.Select(x => x.Id).Distinct().Count() != cards.Count) throw new ArgumentException("Card instance IDs must be unique.", "deck");

            ConfigureStage(state);
            DealOpeningHand(state, cards, seed, openingRewardId);
            return state;
        }

        static void ConfigureStage(SState s)
        {
            Add(s, "vanguard", SRole.Vanguard, "先锋", true, 9, 2, 5);
            Add(s, "archer", SRole.Archer, "射手", true, 6, s.Stage == 2 ? 1 : 4, s.Stage == 2 ? 5 : 6);
            Add(s, "mage", SRole.Mage, "术师", true, 6, s.Stage == 2 ? 4 : 3, s.Stage == 2 ? 5 : 5);
            if (s.Stage == 1)
            {
                Add(s, "patrol", SRole.Patrol, "巡兵", false, 4, 2, 3);
                Add(s, "crossbow", SRole.Crossbow, "弩手", false, 3, 4, 3);
                s.Obstacles.UnionWith(new[] { new SPos(1, 3), new SPos(5, 3) });
            }
            else if (s.Stage == 2)
            {
                Add(s, "patrol", SRole.Patrol, "巡兵", false, 4, 4, 1);
                Add(s, "crossbow", SRole.Crossbow, "弩手", false, 3, 4, 0);
                Add(s, "guard", SRole.Guard, "护卫", false, 5, 5, 2);
                s.SupplyPoint = new SPos(5, 0);
                s.TowerPosition = new SPos(6, 2);
                s.Obstacles.UnionWith(new[] { new SPos(3, 4), new SPos(6, 1), new SPos(6, 3), new SPos(3, 0) });
            }
            else
            {
                Add(s, "boss", SRole.Boss, "关底首领", false, 12, 3, 1);
                Add(s, "patrol", SRole.Patrol, "巡兵", false, 4, 2, 3);
                Add(s, "crossbow", SRole.Crossbow, "弩手", false, 3, 4, 3);
                s.Obstacles.UnionWith(new[] { new SPos(3, 2), new SPos(5, 3) });
            }
        }

        static void DealOpeningHand(SState s, List<SCardInstance> cards, int seed, string openingRewardId)
        {
            var chosen = new List<SCardInstance>();
            foreach (var kind in OpeningCards)
            {
                if (kind == SCard.Shield && !string.IsNullOrEmpty(openingRewardId))
                {
                    var reward = cards.FirstOrDefault(x => x.Id == openingRewardId);
                    if (reward != null) { chosen.Add(reward); cards.Remove(reward); continue; }
                }
                var card = cards.FirstOrDefault(x => x.Kind == kind);
                if (card != null) { chosen.Add(card); cards.Remove(card); }
            }
            s.Hand.AddRange(chosen);
            Shuffle(cards, seed);
            s.Deck.AddRange(cards);
            while (s.Hand.Count < 5 && s.Deck.Count > 0)
            {
                s.Hand.Add(s.Deck[0]); s.Deck.RemoveAt(0);
            }
        }

        static void Add(SState s, string id, SRole role, string name, bool player, int hp, int x, int y)
        {
            s.Units.Add(new SUnit { Id = id, Role = role, Name = name, Player = player, Hp = hp, MaxHp = hp, Position = new SPos(x, y) });
        }

        static void Shuffle(List<SCardInstance> cards, int seed)
        {
            var random = new Random(seed);
            for (var i = cards.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var card = cards[i]; cards[i] = cards[j]; cards[j] = card;
            }
        }
    }
}
