using System.Linq;
using NUnit.Framework;

namespace VC5PvE.DualTrack.Tests
{
    public sealed class DualTrackRulesTests
    {
        [Test]
        public void Stage1_FullTutorialAndComboWalkthrough_WinsCleanly()
        {
            var state = DualTrackCampaign.CreateStage1(17);
            Assert.That(state.Act, Is.EqualTo(1));
            Assert.That(state.HandHidden, Is.True);
            Assert.That(state.Energy, Is.EqualTo(1));
            Assert.That(DualTrackRules.IsBasicAttackUnlocked(state), Is.False);
            AssertDeployment(state, "scout_intro", new DPos(1, 2), 2);
            Assert.That(state.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(1));
            Assert.That(state.Hand.Select(c => c.Kind), Is.EquivalentTo(new[] { DCard.RaisePillar, DCard.CrossPincer }));
            Assert.That(state.Deck.Take(3).Select(c => c.Kind), Is.EqualTo(new[] { DCard.SwapPlaces, DCard.Shockwave, DCard.TacticalEncore }));

            // Stage 1 locks Vanguard Basic Attack
            Assert.That(DualTrackRules.CanUseAttackMode(state.FindUnit("vanguard"), DAttackMode.Basic, state), Is.False);

            // Act 1: move and defeat the 2 HP scout to trigger the first transition.
            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            var act1Kill = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_intro" });
            Assert.That(state.FindUnit("scout_intro").Alive, Is.False);
            Assert.That(act1Kill.TriggeredAct2Transition, Is.True);
            Assert.That(act1Kill.Events.Any(e => e.Kind == DEventKind.WaveArrived && e.ActorId == "captain" && e.To == new DPos(3, 2) && e.Label == "重盾队长带队压境！"), Is.True);
            Assert.That(state.Act, Is.EqualTo(2));
            Assert.That(state.HandHidden, Is.False);
            Assert.That(state.Energy, Is.EqualTo(1));
            AssertDeployment(state, "scout_a", new DPos(1, 2), 4);
            AssertDeployment(state, "captain", new DPos(3, 2), 7);
            Assert.That(state.FindUnit("captain").Shield, Is.EqualTo(8));
            AssertDeployment(state, "crossbow_a", new DPos(4, 2), 6);
            Assert.That(state.Props, Is.Empty);
            Assert.That(state.FindUnit("vanguard").Position, Is.EqualTo(new DPos(1, 4)));
            Assert.That(state.FindUnit("mage").Position, Is.EqualTo(new DPos(3, 4)));
            Assert.That(state.FindUnit("archer").Position, Is.EqualTo(new DPos(4, 4)));

            // Act 2: raise a pillar, bash the scout into it, and build a flanking combo.
            var pillarCard = state.Hand.First(c => c.Kind == DCard.RaisePillar);
            ApplyValid(state, new DAction { Kind = DActionKind.PlayCard, CardId = pillarCard.Id, TargetCell = new DPos(1, 1) });
            Assert.That(state.Energy, Is.EqualTo(0));
            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            var bash = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_a" });
            Assert.That(state.FindUnit("scout_a").Alive, Is.False);
            Assert.That(bash.EnergyGained, Is.EqualTo(1));
            Assert.That(state.Energy, Is.EqualTo(1));
            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(2, 2) });

            // Step 7: Mage casts Starfire on D3 captain, hitting captain + E3 crossbow_a, drawing 1 card!
            int handBeforeMage = state.Hand.Count;
            var starfire = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = new DPos(3, 2) });
            Assert.That(state.FindUnit("captain").StarMark, Is.True);
            Assert.That(state.FindUnit("crossbow_a").Hp, Is.EqualTo(5));
            Assert.That(state.FindUnit("crossbow_a").StarMark, Is.True);
            Assert.That(starfire.CardsDrawn, Is.EqualTo(1));
            Assert.That(state.Hand.Count, Is.EqualTo(handBeforeMage + 1));

            // Step 8: Archer snipes E3 crossbow_a for 5 dmg -> kills + triggers Archer passive (+1 energy -> 2!) + chain StarMarks chip captain to 3 shield + draws 1 more card!
            var snipe = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "crossbow_a" });
            Assert.That(state.FindUnit("crossbow_a").Alive, Is.False);
            Assert.That(state.Energy, Is.EqualTo(2));
            Assert.That(snipe.CardsDrawn, Is.EqualTo(1));
            Assert.That(state.FindUnit("archer").MoveRemaining, Is.EqualTo(2));

            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "archer", TargetCell = new DPos(4, 2) });
            var pincer = state.Hand.First(c => c.Kind == DCard.CrossPincer);
            var breakPlan = ApplyValid(state, new DAction { Kind = DActionKind.PlayCard, CardId = pincer.Id, TargetId = "captain" });
            Assert.That(breakPlan.FlankedBonus, Is.True);
            Assert.That(state.FindUnit("captain").Alive, Is.False);
            Assert.That(breakPlan.TriggeredAct3Transition, Is.True);
            Assert.That(breakPlan.Events.Any(e => e.Kind == DEventKind.WaveArrived && e.ActorId == "patrol_free" && e.To == new DPos(4, 1) && e.Label == "教学完成！2 名追兵赶到，开始自由练手！"), Is.True);
            Assert.That(state.Act, Is.EqualTo(3));
            Assert.That(state.Energy, Is.GreaterThanOrEqualTo(2));
            Assert.That(state.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(2));
            AssertDeployment(state, "scout_free", new DPos(2, 1), 4);
            AssertDeployment(state, "patrol_free", new DPos(4, 1), 6);

            // Act 3: use refreshed actions to clear both pursuers.
            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "mage", TargetCell = new DPos(3, 3) });
            var freePracticeMage = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = new DPos(3, 1) });
            Assert.That(freePracticeMage.CardsDrawn, Is.EqualTo(1));
            ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "patrol_free" });
            ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_free" });
            Assert.That(state.Phase, Is.EqualTo(DPhase.Won));
        }

        [Test]
        public void Stage2_OpeningDeploymentAndBarrelDamage_HasNoReinforcementWave()
        {
            var deck = DualTrackCampaign.CreateInitialDeck();
            var reward = new DCardInstance { Id = "reward-boulder", Kind = DCard.BoulderToss };
            deck.Add(reward);

            var s2 = DualTrackCampaign.CreateStage2(29, deck, reward.Id);
            Assert.That(s2.Hand.Any(c => c.Id == reward.Id), Is.True);
            Assert.That(s2.Hand.Any(c => c.Kind == DCard.FieldWit), Is.True);
            Assert.That(s2.Deck.Take(2).Any(c => c.Kind == DCard.CrossPincer), Is.True);
            Assert.That(s2.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(6));
            Assert.That(s2.Stage2WaveSpawned, Is.True);
            AssertDeployment(s2, "heavy_guard", new DPos(3, 1), 6);
            Assert.That(s2.FindUnit("heavy_guard").Shield, Is.EqualTo(8));
            AssertDeployment(s2, "patrol_1", new DPos(3, 2), 8);
            AssertDeployment(s2, "patrol_2", new DPos(4, 2), 8);
            AssertDeployment(s2, "scout_1", new DPos(1, 3), 5);
            AssertDeployment(s2, "scout_2", new DPos(5, 3), 5);
            AssertDeployment(s2, "crossbow_1", new DPos(1, 1), 5);

            var barrelCell = new DPos(4, 3);
            ApplyValid(s2, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetCell = barrelCell });
            Assert.That(s2.BlockingPropAt(barrelCell), Is.Null);
            Assert.That(s2.FindUnit("patrol_2").Hp, Is.EqualTo(4));
            Assert.That(s2.FindUnit("scout_2").Hp, Is.EqualTo(1));
            Assert.That(s2.Stage2WaveSpawned, Is.True);

            var end = DualTrackRules.EndTurn(s2);
            Assert.That(end.Valid, Is.True, end.Reason);
            Assert.That(end.After.Round, Is.EqualTo(2));
            Assert.That(end.After.Stage2WaveSpawned, Is.True);
            Assert.That(end.After.FindUnit("heavy_guard")?.Hp, Is.EqualTo(6));
            Assert.That(end.After.FindUnit("heavy_guard")?.Shield, Is.EqualTo(8));
            Assert.That(end.After.Units.Any(u => u.Id == "crossbow_2" || u.Id == "scout_3"), Is.False);
        }

        [Test]
        public void Stage2_AtTwoEnemiesAndAfterEndTurn_DoesNotSpawnReinforcements()
        {
            var s2 = DualTrackCampaign.CreateStage2(29, DualTrackCampaign.CreateInitialDeck());
            foreach (var enemy in s2.Units.Where(u => !u.Player && u.Id != "patrol_1" && u.Id != "scout_1"))
                enemy.Hp = 0;

            ApplyValid(s2, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(2, 4) });
            Assert.That(s2.Stage2WaveSpawned, Is.True);
            Assert.That(s2.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(2));
            var end = DualTrackRules.EndTurn(s2);
            Assert.That(end.Valid, Is.True, end.Reason);
            Assert.That(end.After.Round, Is.EqualTo(2));
            Assert.That(s2.Stage2WaveSpawned, Is.True);
            Assert.That(end.After.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(2));
            Assert.That(end.After.Units.Any(u => u.Id == "crossbow_2" || u.Id == "scout_3"), Is.False);
        }

        [Test]
        public void Mage_Starfire_TargetsEmptyFloorTile_HitsTwoEnemiesAndDrawsCard()
        {
            var state = new DState { Stage = 2, Phase = DPhase.Player };
            state.Units.Add(new DUnit { Id = "mage", Role = DRole.Mage, Name = "术师", Player = true, Hp = 6, MaxHp = 6, Position = new DPos(3, 4) });
            state.Units.Add(new DUnit { Id = "enemy-a", Role = DRole.Scout, Name = "斥候甲", Player = false, Hp = 4, MaxHp = 4, Position = new DPos(3, 1) });
            state.Units.Add(new DUnit { Id = "enemy-b", Role = DRole.Patrol, Name = "巡兵乙", Player = false, Hp = 6, MaxHp = 6, Position = new DPos(4, 2) });
            state.Deck.Add(new DCardInstance { Id = "drawn", Kind = DCard.Shockwave });
            var emptyCenter = new DPos(3, 2);
            Assert.That(state.UnitAt(emptyCenter), Is.Null);

            var plan = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = emptyCenter });

            Assert.That(plan.CardsDrawn, Is.EqualTo(1));
            Assert.That(state.Hand.Single().Id, Is.EqualTo("drawn"));
            Assert.That(state.FindUnit("enemy-a").Hp, Is.EqualTo(3));
            Assert.That(state.FindUnit("enemy-b").Hp, Is.EqualTo(5));
            Assert.That(state.FindUnit("enemy-a").StarMark, Is.True);
            Assert.That(state.FindUnit("enemy-b").StarMark, Is.True);
        }

        [Test]
        public void CrossPincer_OppositeFlank_StripsShieldDealsBonusAndRefundsEnergy()
        {
            var s = new DState { Stage = 2, Energy = 2, Phase = DPhase.Player };
            s.Units.Add(new DUnit { Id = "v", Role = DRole.Vanguard, Name = "先锋", Player = true, Hp = 9, MaxHp = 9, Position = new DPos(3, 2) });
            s.Units.Add(new DUnit { Id = "m", Role = DRole.Mage, Name = "术师", Player = true, Hp = 6, MaxHp = 6, Position = new DPos(3, 0) });
            DualTrackCampaign.SpawnStage2Reinforcements(s);
            s.Hand.Add(new DCardInstance { Id = "pincer", Kind = DCard.CrossPincer });

            var plan = ApplyValid(s, new DAction { Kind = DActionKind.PlayCard, CardId = "pincer", TargetId = "heavy_guard" });
            Assert.That(plan.FlankedBonus, Is.True);
            Assert.That(s.FindUnit("heavy_guard").Shield, Is.EqualTo(0));
            Assert.That(s.FindUnit("heavy_guard").Hp, Is.EqualTo(4)); // 10 - (2 + 1 + 3)
            Assert.That(s.Energy, Is.EqualTo(1));
        }

        [TestCase(DRole.Vanguard, true, 3)]
        [TestCase(DRole.Archer, true, 2)]
        [TestCase(DRole.Mage, true, 2)]
        [TestCase(DRole.Scout, false, 3)]
        [TestCase(DRole.Patrol, false, 2)]
        [TestCase(DRole.HeavyGuard, false, 2)]
        [TestCase(DRole.Crossbow, false, 1)]
        public void MoveRange_MatchesRole(DRole role, bool player, int expected)
        {
            Assert.That(DualTrackRules.MoveRange(new DUnit { Role = role, Player = player }), Is.EqualTo(expected));
        }

        [TestCase(DRole.Scout, 3)]
        [TestCase(DRole.Patrol, 3)]
        [TestCase(DRole.Crossbow, 3)]
        [TestCase(DRole.HeavyGuard, 4)]
        public void EnemyWeaponDamage_MatchesRole(DRole role, int expected)
        {
            Assert.That(DualTrackRules.WeaponDamage(new DUnit { Role = role }), Is.EqualTo(expected));
        }

        [TestCase(DAttackMode.Basic, 6, 2, 0)]
        [TestCase(DAttackMode.Skill, 8, 1, 2)]
        public void VanguardAttackMode_ChangesDamagePushAndShield(DAttackMode mode, int hp, int targetY, int shield)
        {
            var state = new DState { Stage = 2 };
            state.Units.Add(new DUnit { Id = "vanguard", Role = DRole.Vanguard, Player = true, Hp = 9, Position = new DPos(3, 3) });
            state.Units.Add(new DUnit { Id = "patrol", Role = DRole.Patrol, Hp = 10, Position = new DPos(3, 2) });
            var attack = new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "patrol", AttackMode = mode };

            var plan = ApplyValid(state, attack);
            Assert.That(plan.EnergySpent, Is.Zero);
            Assert.That(state.FindUnit("vanguard").Shield, Is.EqualTo(shield));
            Assert.That(state.FindUnit("vanguard").AttackUsed, Is.True);
            Assert.That(state.FindUnit("patrol").Hp, Is.EqualTo(hp));
            Assert.That(state.FindUnit("patrol").Position, Is.EqualTo(new DPos(3, targetY)));

            // The two modes spend the same attack, even when the second target is in reach.
            state.Units.Add(new DUnit { Id = "scout", Role = DRole.Scout, Hp = 5, Position = new DPos(4, 3) });
            attack.TargetId = "scout";
            attack.AttackMode = mode == DAttackMode.Basic ? DAttackMode.Skill : DAttackMode.Basic;
            Assert.That(DualTrackRules.Apply(state, attack).Valid, Is.False);
            Assert.That(state.FindUnit("scout").Hp, Is.EqualTo(5));
        }

        [Test]
        public void ArcherStationarySkill_ReachesFourTilesAndChargesWithoutAKill()
        {
            var state = new DState { Stage = 2, Energy = 0 };
            state.Units.Add(new DUnit { Id = "archer", Role = DRole.Archer, Player = true, Hp = 6, Position = new DPos(4, 5), MoveRemaining = 2 });
            state.Units.Add(new DUnit { Id = "scout_b", Role = DRole.Scout, Hp = 6, Position = new DPos(4, 1) });
            var archer = state.FindUnit("archer");
            var attack = new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "scout_b", AttackMode = DAttackMode.Basic };

            Assert.That(DualTrackRules.WeaponRange(archer, DAttackMode.Basic), Is.EqualTo(3));
            Assert.That(DualTrackRules.WeaponRange(archer, DAttackMode.Skill), Is.EqualTo(4));
            Assert.That(DualTrackRules.Apply(state, attack).Valid, Is.False);
            attack.AttackMode = DAttackMode.Skill;
            ApplyValid(state, attack);
            Assert.That(state.FindUnit("scout_b").Hp, Is.EqualTo(1));
            Assert.That(state.Energy, Is.EqualTo(1));
            Assert.That(state.ArcherPassiveCount, Is.EqualTo(1));
        }

        [TestCase(4, 1, 0)]
        [TestCase(3, 0, 1)]
        public void ArcherAfterMoving_RejectsSkillAndKeepsBasic(int targetHp, int expectedHp, int passiveCount)
        {
            var state = new DState { Stage = 2, Energy = 0 };
            state.Units.Add(new DUnit { Id = "archer", Role = DRole.Archer, Player = true, Hp = 6, Position = new DPos(4, 5), MoveRemaining = 2 });
            state.Units.Add(new DUnit { Id = "scout_b", Role = DRole.Scout, Hp = targetHp, Position = new DPos(4, 1) });
            ApplyValid(state, new DAction { Kind = DActionKind.FreeMove, ActorId = "archer", TargetCell = new DPos(4, 4) });

            var archer = state.FindUnit("archer");
            Assert.That(DualTrackRules.CanUseAttackMode(archer, DAttackMode.Skill, state), Is.False);
            Assert.That(DualTrackRules.CanUseAttackMode(archer, DAttackMode.Basic, state), Is.True);
            Assert.That(DualTrackRules.ResolveAttackMode(archer, DAttackMode.Skill, state), Is.EqualTo(DAttackMode.Basic));
            var attack = new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "scout_b" };
            var rejected = DualTrackRules.Apply(state, attack);
            Assert.That(rejected.Valid, Is.False);
            Assert.That(rejected.Reason, Is.EqualTo("本回合已移动，无法使用架狙重矢"));
            Assert.That(state.FindUnit("archer").AttackUsed, Is.False);
            Assert.That(state.FindUnit("scout_b").Hp, Is.EqualTo(targetHp));

            attack.AttackMode = DAttackMode.Basic;
            ApplyValid(state, attack);
            Assert.That(state.FindUnit("scout_b").Hp, Is.EqualTo(expectedHp));
            Assert.That(state.ArcherPassiveCount, Is.EqualTo(passiveCount));
            Assert.That(state.Energy, Is.EqualTo(passiveCount)); // Archer passive only (hidden first-kill bonus removed!)
        }

        [Test]
        public void MageEncore_AllowsBasicToBurstTheMarkAppliedBySkill()
        {
            var state = new DState { Stage = 2 };
            state.Units.Add(new DUnit { Id = "mage", Role = DRole.Mage, Player = true, Hp = 6, Position = new DPos(3, 4) });
            state.Units.Add(new DUnit { Id = "patrol", Role = DRole.Patrol, Hp = 7, Position = new DPos(3, 2) });
            state.Hand.Add(new DCardInstance { Id = "encore", Kind = DCard.TacticalEncore });
            state.Deck.Add(new DCardInstance { Id = "pillar", Kind = DCard.RaisePillar });

            ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = new DPos(3, 2) });
            Assert.That(state.FindUnit("patrol").Hp, Is.EqualTo(6));
            Assert.That(state.FindUnit("patrol").StarMark, Is.True);
            Assert.That(state.FindUnit("mage").AttackUsed, Is.True);
            ApplyValid(state, new DAction { Kind = DActionKind.PlayCard, CardId = "encore", TargetId = "mage" });
            Assert.That(state.FindUnit("mage").AttackUsed, Is.False);

            var burst = ApplyValid(state, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetId = "patrol", AttackMode = DAttackMode.Basic });
            Assert.That(state.FindUnit("patrol").Hp, Is.EqualTo(1));
            Assert.That(state.FindUnit("patrol").StarMark, Is.False);
            Assert.That(burst.Events.Count(e => e.Kind == DEventKind.StarExplosion), Is.EqualTo(1));
            Assert.That(burst.CardsDrawn, Is.EqualTo(1));
            Assert.That(state.Hand.Single().Id, Is.EqualTo("pillar"));
        }

        static DPlan ApplyValid(DState state, DAction action)
        {
            var plan = DualTrackRules.Apply(state, action);
            Assert.That(plan.Valid, Is.True, plan.Reason);
            return plan;
        }

        static void AssertDeployment(DState state, string id, DPos position, int hp)
        {
            var unit = state.FindUnit(id);
            Assert.That(unit, Is.Not.Null, id);
            Assert.That(unit.Position, Is.EqualTo(position), id);
            Assert.That(unit.Hp, Is.EqualTo(hp), id);
            Assert.That(unit.MaxHp, Is.EqualTo(hp), id);
        }

        [Test]
        public void MovePool_AllowsSplitMovementAndArcherSnipeThenRetreat()
        {
            var s = DualTrackCampaign.CreateStage1(17);
            ApplyValid(s, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            ApplyValid(s, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_intro" });
            var vanguard = s.FindUnit("vanguard"); // B5 (1,4), MoveRemaining = 3
            Assert.That(vanguard.MoveRemaining, Is.EqualTo(3));

            // Walk 1 step to B4 (1,3), attack scout_a, then walk remaining 2 steps!
            Assert.That(DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) }).Valid, Is.True);
            Assert.That(s.FindUnit("vanguard").MoveRemaining, Is.EqualTo(2));
            Assert.That(DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_a", AttackMode = DAttackMode.Skill }).Valid, Is.True);
            Assert.That(DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(3, 3) }).Valid, Is.True);
            Assert.That(s.FindUnit("vanguard").MoveRemaining, Is.EqualTo(0));

            // Archer snipes before moving (5 dmg), then still retreats using remaining 2 move!
            var archer = s.FindUnit("archer"); // E5 (4,4)
            Assert.That(archer.MoveRemaining, Is.EqualTo(2));
            var snipe = DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "crossbow_a", AttackMode = DAttackMode.Skill });
            Assert.That(snipe.Valid, Is.True);
            Assert.That(s.FindUnit("archer").MoveRemaining, Is.EqualTo(2));
        }

        [Test]
        public void BoulderToss_Stage2D3BlockedBehind_StillSpawnsGuaranteedPillar()
        {
            var deck = DualTrackCampaign.CreateInitialDeck();
            deck.Add(new DCardInstance { Id = "toss", Kind = DCard.BoulderToss });
            var s = DualTrackCampaign.CreateStage2(17, deck, "toss");
            s.Energy = 3;

            // Throw B3 (1,2) rock at D3 (3,2) patrol_1 -> behind E3 (4,2) is occupied by patrol_2!
            var plan = DualTrackRules.Apply(s, new DAction { Kind = DActionKind.PlayCard, CardId = "toss", TargetCell = new DPos(1, 2), TargetId = "patrol_1" });
            Assert.That(plan.Valid, Is.True);
            Assert.That(s.FindUnit("patrol_1").Hp, Is.EqualTo(4));
            Assert.That(s.Props.Any(p => p.Kind == DPropKind.StonePillar && p.Hp == 4), Is.True);
        }

        [Test]
        public void CrossPincer_FlankHintCellsAndShieldBroken_Work()
        {
            var s = DualTrackCampaign.CreateStage2(17, DualTrackCampaign.CreateInitialDeck());
            DualTrackCampaign.SpawnStage2Reinforcements(s);
            var guard = s.FindUnit("heavy_guard");
            guard.Position = new DPos(3, 3);
            s.FindUnit("vanguard").Position = new DPos(3, 4); // South
            s.FindUnit("archer").Position = new DPos(4, 5);   // South-East (same side, not opposite!)
            s.FindUnit("mage").Position = new DPos(2, 5);     // South-West

            // Not yet flanked -> should provide golden hint cells!
            var hints = DualTrackRules.CrossPincerFlankHintCells(s, guard);
            Assert.That(hints.Count, Is.GreaterThan(0));

            // Move archer north of guard -> flanked!
            s.FindUnit("archer").Position = new DPos(3, 1);
            var pincer = s.Hand.FirstOrDefault(c => c.Kind == DCard.CrossPincer) ?? s.Deck.First(c => c.Kind == DCard.CrossPincer);
            if (!s.Hand.Contains(pincer)) { s.Deck.Remove(pincer); s.Hand.Add(pincer); }
            s.Energy = 3;
            var plan = DualTrackRules.Apply(s, new DAction { Kind = DActionKind.PlayCard, CardId = pincer.Id, TargetId = guard.Id });
            Assert.That(plan.Valid, Is.True);
            Assert.That(plan.FlankedBonus, Is.True);
            Assert.That(plan.ShieldBroken, Is.EqualTo(8));
            Assert.That(s.FindUnit("heavy_guard").Shield, Is.EqualTo(0));
        }

        [Test]
        public void Passives_TriggerOncePerActionWithoutRoundCap()
        {
            var s = DualTrackCampaign.CreateStage2(17, DualTrackCampaign.CreateInitialDeck());
            s.Energy = 2;
            var archer = s.FindUnit("archer");
            archer.Position = new DPos(3, 5);
            s.FindUnit("patrol_1").Position = new DPos(3, 2); // 3 tiles away
            s.FindUnit("patrol_2").Position = new DPos(4, 2); // 4 tiles away

            // First snipe -> +1 energy (ArcherPassiveCount == 1)
            var p1 = DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "patrol_1", AttackMode = DAttackMode.Skill });
            Assert.That(p1.EnergyGained, Is.EqualTo(1));

            // Tactical Encore -> second snipe in the SAME round still grants +1 energy!
            var encore = s.Hand.FirstOrDefault(c => c.Kind == DCard.TacticalEncore) ?? s.Deck.First(c => c.Kind == DCard.TacticalEncore);
            if (!s.Hand.Contains(encore)) { s.Deck.Remove(encore); s.Hand.Add(encore); }
            Assert.That(DualTrackRules.Apply(s, new DAction { Kind = DActionKind.PlayCard, CardId = encore.Id, TargetId = "archer" }).Valid, Is.True);
            var p2 = DualTrackRules.Apply(s, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "patrol_2", AttackMode = DAttackMode.Skill });
            Assert.That(p2.EnergyGained, Is.EqualTo(1));
            Assert.That(s.ArcherPassiveCount, Is.EqualTo(2));
        }
    }
}
