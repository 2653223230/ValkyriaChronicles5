using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.DualTrack
{
    public static class DualTrackCampaign
    {
        public static readonly DCard[] Stage1RewardPool =
        {
            DCard.DropBarrel,  // R01 空投爆裂桶
            DCard.BoulderToss, // R02 搬山投掷
            DCard.WindPad      // R03 弹射风场
        };

        /// <summary>Builds the 10-card zero-filler initial deck specified in Docs/02.</summary>
        public static List<DCardInstance> CreateInitialDeck()
        {
            var specs = new (DCard Kind, int Count)[]
            {
                (DCard.RaisePillar, 1),
                (DCard.SwapPlaces, 2),
                (DCard.GravityPull, 2),
                (DCard.Shockwave, 1),
                (DCard.TacticalEncore, 2),
                (DCard.FieldWit, 1),
                (DCard.CrossPincer, 1)
            };
            var deck = new List<DCardInstance>();
            int id = 1;
            foreach (var (kind, count) in specs)
            {
                for (int i = 0; i < count; i++)
                    deck.Add(new DCardInstance { Id = "dt-card-" + (id++), Kind = kind });
            }
            return deck;
        }

        /// <summary>Stage 1 · Act 1: pure tactics warm-up, followed by the card-combo tutorial and free practice.</summary>
        public static DState CreateStage1(int seed = 17, IEnumerable<DCardInstance> customDeck = null)
        {
            var s = new DState
            {
                Stage = 1,
                Act = 1,
                Round = 1,
                Energy = 1,
                Seed = seed,
                Phase = DPhase.Player,
                HandHidden = true
            };

            AddUnit(s, "vanguard", DRole.Vanguard, "先锋", true, 9, new DPos(1, 4)); // B5
            AddUnit(s, "mage", DRole.Mage, "术师", true, 6, new DPos(3, 4));         // D5
            AddUnit(s, "archer", DRole.Archer, "射手", true, 6, new DPos(4, 4));     // E5

            AddUnit(s, "scout_intro", DRole.Scout, "前哨斥候", false, 2, new DPos(1, 2)); // B3

            var pool = (customDeck ?? CreateInitialDeck()).Select(c => c.Clone()).ToList();
            DCardInstance Take(DCard kind)
            {
                var found = pool.FirstOrDefault(c => c.Kind == kind);
                if (found != null) pool.Remove(found);
                return found;
            }

            // Crisp 2-card tutorial opening hand: RaisePillar (1) + CrossPincer (2)
            foreach (var k in new[] { DCard.RaisePillar, DCard.CrossPincer })
            {
                var c = Take(k);
                if (c != null) s.Hand.Add(c);
            }

            // Deterministic top-of-deck draws for the Act 2 combo tutorial and Act 3 free practice.
            var topCards = new List<DCardInstance>();
            foreach (var k in new[] { DCard.SwapPlaces, DCard.Shockwave, DCard.TacticalEncore })
            {
                var c = Take(k);
                if (c != null) topCards.Add(c);
            }
            DualTrackRules.Shuffle(pool, seed);
            s.Deck.AddRange(topCards);
            s.Deck.AddRange(pool);
            return s;
        }

        /// <summary>Stage 1 · Act 1 to Act 2: reset the squad and deploy the card-combo tutorial wave.</summary>
        public static void AdvanceStage1ToAct2(DState s, DPlan plan = null)
        {
            s.Act = 2;
            s.HandHidden = false;
            s.Energy = 1;
            s.FirstKillBonusUsed = false;
            s.VanguardPassiveCount = 0;
            s.ArcherPassiveCount = 0;
            s.MagePassiveCount = 0;
            s.HadCollisionOrStarburstThisRound = false;

            foreach (var ally in s.Units.Where(u => u.Player && u.Alive))
            {
                switch (ally.Id)
                {
                    case "vanguard": ally.Position = new DPos(1, 4); break; // B5
                    case "mage": ally.Position = new DPos(3, 4); break; // D5
                    case "archer": ally.Position = new DPos(4, 4); break; // E5
                }
                ally.MoveRemaining = DualTrackRules.MoveRange(ally);
                ally.MoveUsed = false;
                ally.AttackUsed = false;
            }

            s.Props.Clear();
            AddUnit(s, "scout_a", DRole.Scout, "轻装斥候", false, 4, new DPos(1, 2)); // B3
            var captain = AddUnit(s, "captain", DRole.HeavyGuard, "重盾队长", false, 7, new DPos(3, 2)); // D3
            captain.Shield = 8;
            AddUnit(s, "crossbow_a", DRole.Crossbow, "帝国弩手", false, 6, new DPos(4, 2)); // E3

            if (plan != null)
            {
                plan.TriggeredAct2Transition = true;
                plan.Events.Add(new DEvent { Kind = DEventKind.WaveArrived, ActorId = "captain", To = new DPos(3, 2), Label = "重盾队长带队压境！" });
            }
        }

        /// <summary>Stage 1 · Act 2 to Act 3: refresh survivors and deploy the free-practice pursuers.</summary>
        public static void AdvanceStage1ToAct3(DState s, DPlan plan = null)
        {
            s.Act = 3;
            s.HandHidden = false;
            if (s.Energy < 2) s.Energy = 2;
            s.FirstKillBonusUsed = false;
            s.VanguardPassiveCount = 0;
            s.ArcherPassiveCount = 0;
            s.MagePassiveCount = 0;
            s.HadCollisionOrStarburstThisRound = false;

            foreach (var ally in s.Units.Where(u => u.Player && u.Alive))
            {
                ally.MoveRemaining = DualTrackRules.MoveRange(ally);
                ally.MoveUsed = false;
                ally.AttackUsed = false;
            }

            AddUnit(s, "scout_free", DRole.Scout, "轻装斥候", false, 4, new DPos(2, 1)); // C2
            AddUnit(s, "patrol_free", DRole.Patrol, "盾牌巡兵", false, 6, new DPos(4, 1)); // E2

            while (s.Hand.Count < 4 && s.Deck.Count > 0)
            {
                s.Hand.Add(s.Deck[0]);
                s.Deck.RemoveAt(0);
            }

            if (plan != null)
            {
                plan.TriggeredAct3Transition = true;
                plan.Events.Add(new DEvent { Kind = DEventKind.WaveArrived, ActorId = "patrol_free", To = new DPos(4, 1), Label = "教学完成！2 名追兵赶到，开始自由练手！" });
            }
        }

        /// <summary>Stage 2 · 乱石山谷: six-enemy Heavy Guard combo playground.</summary>
        public static DState CreateStage2(int seed, IEnumerable<DCardInstance> campaignDeck, string openingRewardCardId = null)
        {
            var s = new DState
            {
                Stage = 2,
                Act = 1,
                Round = 1,
                Energy = 1,
                Seed = seed,
                Phase = DPhase.Player,
                HandHidden = false,
                Stage2WaveSpawned = true,
                OpeningRewardCardId = openingRewardCardId
            };

            AddUnit(s, "vanguard", DRole.Vanguard, "先锋", true, 9, new DPos(2, 5)); // C6
            AddUnit(s, "mage", DRole.Mage, "术师", true, 6, new DPos(3, 5));         // D6
            AddUnit(s, "archer", DRole.Archer, "射手", true, 6, new DPos(4, 5));     // E6

            // Rocks & 2 natural Explosive Barrels!
            AddRock(s, new DPos(3, 0));   // D1
            AddRock(s, new DPos(1, 2));   // B3
            AddRock(s, new DPos(5, 2));   // F3
            AddBarrel(s, new DPos(2, 2)); // C3
            AddBarrel(s, new DPos(4, 3)); // E4

            // All six enemies are deployed face-up at battle start (Heavy Guard 6HP+8Shield -> single barrel can't crack!).
            var guard = AddUnit(s, "heavy_guard", DRole.HeavyGuard, "重甲护卫", false, 6, new DPos(3, 1)); // D2
            guard.Shield = 8;
            AddUnit(s, "patrol_1", DRole.Patrol, "盾牌巡兵", false, 8, new DPos(3, 2));    // D3
            AddUnit(s, "patrol_2", DRole.Patrol, "盾牌巡兵", false, 8, new DPos(4, 2));    // E3
            AddUnit(s, "scout_1", DRole.Scout, "轻装斥候", false, 5, new DPos(1, 3));      // B4
            AddUnit(s, "scout_2", DRole.Scout, "轻装斥候", false, 5, new DPos(5, 3));      // F4
            AddUnit(s, "crossbow_1", DRole.Crossbow, "帝国弩手", false, 5, new DPos(1, 1)); // B2

            var cards = (campaignDeck ?? CreateInitialDeck()).Select(c => c.Clone()).ToList();

            // F19 Director Shuffle:
            // - Opening 4-card hand guarantees [Stage 1 Reward Card] + [FieldWit]
            // - [CrossPincer] sits within top 2 cards of Deck so FieldWit (or Turn 2 draw) delivers it cleanly!
            if (!string.IsNullOrEmpty(openingRewardCardId))
            {
                var reward = cards.FirstOrDefault(c => c.Id == openingRewardCardId);
                if (reward != null)
                {
                    cards.Remove(reward);
                    s.Hand.Add(reward);
                }
            }
            var fieldWit = cards.FirstOrDefault(c => c.Kind == DCard.FieldWit);
            if (fieldWit != null && s.Hand.Count < 4)
            {
                cards.Remove(fieldWit);
                s.Hand.Add(fieldWit);
            }
            var crossPincer = cards.FirstOrDefault(c => c.Kind == DCard.CrossPincer);
            if (crossPincer != null)
                cards.Remove(crossPincer);

            DualTrackRules.Shuffle(cards, seed);
            while (s.Hand.Count < 4 && cards.Count > 0)
            {
                s.Hand.Add(cards[0]);
                cards.RemoveAt(0);
            }
            s.Deck.AddRange(cards);
            if (crossPincer != null)
            {
                int insertIdx = System.Math.Min(s.Deck.Count, (seed & 1) == 0 ? 0 : 1);
                s.Deck.Insert(insertIdx, crossPincer);
            }

            return s;
        }

        public static void SpawnStage2Reinforcements(DState s, DPlan plan = null)
        {
            if (s.Stage2WaveSpawned) return;
            s.Stage2WaveSpawned = true;

            var guardPos = FreeCellNear(s, new DPos(3, 1)); // D2
            var guard = AddUnit(s, "heavy_guard", DRole.HeavyGuard, "重甲护卫", false, 10, guardPos);
            guard.Shield = 4;
            AddUnit(s, "crossbow_2", DRole.Crossbow, "帝国弩手", false, 5, FreeCellNear(s, new DPos(4, 1))); // E2
            AddUnit(s, "scout_3", DRole.Scout, "轻装斥候", false, 5, FreeCellNear(s, new DPos(2, 1)));      // C2

            if (plan != null)
                plan.Events.Add(new DEvent { Kind = DEventKind.WaveArrived, ActorId = "heavy_guard", To = guardPos, Label = "敌方重甲援军入场！" });
        }

        static DUnit AddUnit(DState s, string id, DRole role, string name, bool player, int hp, DPos pos)
        {
            var u = new DUnit
            {
                Id = id,
                Role = role,
                Name = name,
                Player = player,
                Hp = hp,
                MaxHp = hp,
                Position = pos
            };
            u.MoveRemaining = DualTrackRules.MoveRange(u);
            s.Units.Add(u);
            return u;
        }

        static void AddRock(DState s, DPos pos)
        {
            s.Props.Add(new DProp
            {
                Id = "rock-" + pos.Coord,
                Kind = DPropKind.NaturalRock,
                Position = pos,
                Hp = 99,
                MaxHp = 99
            });
        }

        static void AddBarrel(DState s, DPos pos)
        {
            s.Props.Add(new DProp
            {
                Id = "barrel-" + pos.Coord,
                Kind = DPropKind.ExplosiveBarrel,
                Position = pos,
                Hp = 1,
                MaxHp = 1
            });
        }

        static DPos FreeCellNear(DState s, DPos preferred)
        {
            if (DualTrackRules.IsEmptyForSpawn(s, preferred)) return preferred;
            for (int r = 1; r <= 4; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (System.Math.Abs(dx) + System.Math.Abs(dy) != r) continue;
                        var candidate = preferred.Offset(dx, dy);
                        if (DualTrackRules.IsEmptyForSpawn(s, candidate)) return candidate;
                    }
                }
            }
            return preferred;
        }
    }
}
