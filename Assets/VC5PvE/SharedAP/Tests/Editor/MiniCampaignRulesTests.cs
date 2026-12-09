using System.Linq;
using NUnit.Framework;

namespace VC5PvE.SharedAP.Tests
{
    public class MiniCampaignRulesTests
    {
        static SCardInstance AddCard(SState s, SCard kind)
        {
            var card = new SCardInstance { Id = "test-" + kind, Kind = kind };
            s.Hand.Add(card);
            return card;
        }

        [Test]
        public void StagesUseApprovedLayoutsAndSecondStageActors()
        {
            var first = SharedCampaign.CreateStage(1, 23, null, null);
            var second = SharedCampaign.CreateStage(2, 23, null, null);
            var third = SharedCampaign.CreateStage(3, 23, null, null);

            Assert.AreEqual(new SPos(4, 6), first.Find("archer").Position);
            Assert.AreEqual(new SPos(1, 5), second.Find("archer").Position);
            Assert.AreEqual(new SPos(4, 5), second.Find("mage").Position);
            Assert.AreEqual(new SPos(4, 1), second.Find("patrol").Position);
            Assert.AreEqual(new SPos(5, 0), second.SupplyPoint.Value);
            Assert.AreEqual(new SPos(6, 2), second.TowerPosition.Value);
            Assert.AreEqual(SRole.Boss, third.Find("boss").Role);
            Assert.AreEqual(3, SharedRules.WeaponDamage(third.Find("boss")));
        }

        [Test]
        public void SecondStageUsesApprovedSupplyRaidSetupAndOneMedkit()
        {
            var second = SharedCampaign.CreateStage(2, 23, null, null);

            Assert.AreEqual(new SPos(2, 5), second.Find("vanguard").Position, "先锋 C6");
            Assert.AreEqual(new SPos(1, 5), second.Find("archer").Position, "射手 B6");
            Assert.AreEqual(new SPos(4, 5), second.Find("mage").Position, "术师 E6");
            Assert.AreEqual(new SPos(4, 1), second.Find("patrol").Position, "巡兵 E2");
            Assert.AreEqual(new SPos(4, 0), second.Find("crossbow").Position, "弩手 E1");
            Assert.AreEqual(new SPos(5, 2), second.Find("guard").Position, "护卫 F3 是上塔唯一通路");
            CollectionAssert.AreEquivalent(new[]
            {
                new SPos(3, 0), new SPos(3, 4), new SPos(6, 1), new SPos(6, 3)
            }, second.Obstacles);
            Assert.AreEqual(new SPos(5, 0), second.SupplyPoint.Value, "补给点 F1");
            Assert.AreEqual(new SPos(6, 2), second.TowerPosition.Value, "箭塔 G3");
            Assert.AreEqual(0, second.MedkitCount, "药箱在夺点前不可领取");
            Assert.IsFalse(second.SupplyClaimed);
            Assert.IsFalse(second.CounterattackStarted);
        }

        [Test]
        public void CapturingBeforeOrAfterClearingDefendersStartsTheSameCounterattackOnce()
        {
            var afterClear = SharedCampaign.CreateStage(2, 23, null, null);
            afterClear.Find("patrol").Hp = 0;
            afterClear.Find("crossbow").Hp = 0;
            afterClear.Find("guard").Hp = 0;
            afterClear.Find("vanguard").Position = new SPos(5, 1);
            var clearedFirst = SharedRules.Apply(afterClear, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = afterClear.SupplyPoint
            });

            Assert.IsTrue(clearedFirst.Valid, clearedFirst.Reason);
            Assert.IsTrue(afterClear.SupplyClaimed);
            Assert.IsTrue(afterClear.CounterattackStarted);
            Assert.AreEqual(1, afterClear.ReinforcementCountdown);
            Assert.AreEqual(1, afterClear.MedkitCount, "首次夺点获得唯一药箱");
            Assert.AreNotEqual(SPhase.Won, afterClear.Phase, "夺点后战斗继续");

            var pointFirst = SharedCampaign.CreateStage(2, 23, null, null);
            pointFirst.Find("vanguard").Position = new SPos(5, 1);
            var occupy = SharedRules.Apply(pointFirst, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = pointFirst.SupplyPoint
            });
            Assert.IsTrue(occupy.Valid, occupy.Reason);
            Assert.IsFalse(pointFirst.SupplyClaimed, "守军未清时站上补给点不算夺点");
            pointFirst.Find("patrol").Hp = 0;
            pointFirst.Find("crossbow").Hp = 0;
            pointFirst.Find("guard").Hp = 1;
            pointFirst.Find("guard").Position = new SPos(6, 0);
            var clearLast = SharedRules.Apply(pointFirst, new SAction
            {
                Kind = SActionKind.Card,
                ActorId = "vanguard",
                CardId = pointFirst.Hand.First(c => c.Kind == SCard.Attack).Id,
                TargetId = "guard"
            });
            Assert.IsTrue(clearLast.Valid, clearLast.Reason);
            Assert.IsTrue(pointFirst.SupplyClaimed);
            Assert.AreEqual(1, pointFirst.MedkitCount);
            Assert.AreEqual(1, pointFirst.ReinforcementCountdown);
            Assert.AreNotEqual(SPhase.Won, pointFirst.Phase);
        }

        [Test]
        public void ReinforcementPreviewUsesThreeStableEntriesAndFallbackWhenBlocked()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.Find("patrol").Hp = 0;
            state.Find("crossbow").Hp = 0;
            state.Find("guard").Hp = 0;
            state.SupplyClaimed = true;
            state.CounterattackStarted = true;
            state.ReinforcementCountdown = 1;

            var preview = SharedRules.ReinforcementPreview(state);
            CollectionAssert.AreEqual(new[] { "light1", "assault1", "crossbow2" }, preview.Select(u => u.Id));
            CollectionAssert.AreEqual(new[] { new SPos(3, 3), new SPos(1, 2), new SPos(1, 1) }, preview.Select(u => u.Position));
            Assert.AreEqual(2, preview[0].Hp);
            Assert.AreEqual(2, preview[0].MoveAllowance);
            Assert.AreEqual(2, preview[0].DamageOverride);
            Assert.AreEqual(4, preview[1].Hp);
            Assert.AreEqual(2, preview[1].MoveAllowance);
            Assert.AreEqual(3, preview[1].DamageOverride);
            Assert.AreEqual(3, preview[2].Hp);
            Assert.AreEqual(1, preview[2].MoveAllowance);
            Assert.AreEqual(2, preview[2].DamageOverride);

            state.Find("vanguard").Position = new SPos(3, 3);
            state.Find("archer").Position = new SPos(1, 2);
            state.Find("mage").Position = new SPos(1, 1);
            preview = SharedRules.ReinforcementPreview(state);
            Assert.AreNotEqual(new SPos(3, 3), preview[0].Position);
            Assert.AreNotEqual(new SPos(1, 2), preview[1].Position);
            Assert.AreNotEqual(new SPos(1, 1), preview[2].Position);
            Assert.IsFalse(preview.Any(u => state.Obstacles.Contains(u.Position)));
            Assert.IsFalse(preview.Any(u => state.UnitAt(u.Position) != null));
        }

        [Test]
        public void OneFullPlayerRoundPrecedesReinforcementsAndPreviewMatchesEveryActorStep()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.Find("patrol").Hp = 0;
            state.Find("crossbow").Hp = 0;
            state.Find("guard").Hp = 0;
            state.Find("vanguard").Position = new SPos(4, 0);
            Assert.IsTrue(SharedRules.Apply(state, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "archer",
                Destination = new SPos(0, 5)
            }).Valid);
            var capture = SharedRules.Apply(state, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = state.SupplyPoint
            });
            Assert.IsTrue(capture.Valid, capture.Reason);
            Assert.AreEqual(1, state.ReinforcementCountdown);

            var firstEnd = SharedRules.EndTurn(state, null);
            Assert.IsTrue(firstEnd.Valid, firstEnd.Reason);
            Assert.AreEqual(2, state.Round);
            Assert.AreEqual(6, state.Ap);
            Assert.AreEqual(1, state.ReinforcementCountdown);
            Assert.IsFalse(state.ReinforcementsEntered);
            Assert.IsNull(state.Find("light1"));

            var leavePoint = SharedRules.Apply(state, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = new SPos(5, 1)
            });
            Assert.IsTrue(leavePoint.Valid, leavePoint.Reason);
            Assert.AreNotEqual(state.SupplyPoint.Value, state.Find("vanguard").Position);

            // Spend no AP, but complete the promised setup round before arrival.
            var secondEndBefore = SharedRules.EnemyPreview(state);
            CollectionAssert.AreEqual(new[] { "light1", "assault1", "crossbow2" },
                secondEndBefore.Steps.Where(step => step.Action.CardId == "reinforcement-arrival")
                    .Select(step => step.Action.ActorId));
            var previewSteps = secondEndBefore.Steps.ToArray();
            var secondEnd = SharedRules.EndTurn(state, null);
            Assert.IsTrue(secondEnd.Valid, secondEnd.Reason);
            Assert.IsTrue(state.ReinforcementsEntered);
            Assert.IsNotNull(state.Find("light1"));
            Assert.IsNotNull(state.Find("assault1"));
            Assert.IsNotNull(state.Find("crossbow2"));
            Assert.AreEqual(previewSteps.Length, secondEnd.Steps.Count);
            for (var i = 0; i < previewSteps.Length; i++)
            {
                Assert.AreEqual(previewSteps[i].Action.ActorId, secondEnd.Steps[i].Action.ActorId);
                Assert.AreEqual(previewSteps[i].Action.TargetId, secondEnd.Steps[i].Action.TargetId);
                foreach (var actorId in new[] { "light1", "assault1", "crossbow2" })
                    Assert.AreEqual(previewSteps[i].After.Find(actorId)?.Position, secondEnd.Steps[i].After.Find(actorId)?.Position);
            }
        }

        [Test]
        public void SupplyFailureWarnsOnFirstEnemyHoldAndLosesOnlyOnTheSecondConsecutiveHold()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.Find("patrol").Hp = 0;
            state.Find("crossbow").Hp = 0;
            state.Find("guard").Hp = 0;
            state.SupplyClaimed = true;
            state.CounterattackStarted = true;
            state.ReinforcementsEntered = true;
            state.Find("vanguard").Position = new SPos(0, 6);
            state.Find("archer").Position = new SPos(4, 0);
            state.Find("archer").Hp = 10;
            state.Find("mage").Position = new SPos(0, 4);
            var raider = state.Units.First(u => !u.Player);
            raider.Position = state.SupplyPoint.Value;
            raider.Hp = 10;
            foreach (var enemy in state.Units.Where(u => !u.Player && u.Id != raider.Id)) enemy.Hp = 0;

            var warning = SharedRules.EndTurn(state, null);
            Assert.IsTrue(warning.Valid, warning.Reason);
            Assert.AreEqual(1, state.SupplyBreachCount);
            Assert.IsTrue(state.SupplyUnderThreat);
            Assert.AreNotEqual(SPhase.Lost, state.Phase);

            var failure = SharedRules.EndTurn(state, null);
            Assert.IsTrue(failure.Valid, failure.Reason);
            Assert.AreEqual(2, state.SupplyBreachCount);
            Assert.AreEqual(SPhase.Lost, state.Phase);
        }

        [Test]
        public void LeavingOrClearingTheSupplyPointResetsTheConsecutiveFailureWarning()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.SupplyClaimed = true;
            state.CounterattackStarted = true;
            state.ReinforcementsEntered = true;
            state.SupplyBreachCount = 1;
            state.Find("patrol").Position = state.SupplyPoint.Value;
            state.Find("patrol").Hp = 0;
            foreach (var enemy in state.Units.Where(u => !u.Player && u.Id != "patrol")) enemy.Hp = 0;

            var recovered = SharedRules.EndTurn(state, null);
            Assert.IsTrue(recovered.Valid, recovered.Reason);
            Assert.AreEqual(0, state.SupplyBreachCount);
            Assert.IsFalse(state.SupplyUnderThreat);
            Assert.AreNotEqual(SPhase.Lost, state.Phase);
        }

        [Test]
        public void MedkitHealsThreeWithoutApOnceAndRejectsFullDeadOrMissingTargets()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.MedkitCount = 1;
            var ap = state.Ap;
            state.Find("mage").Hp = 4;
            var used = SharedRules.UseMedkit(state, "mage");
            Assert.IsTrue(used.Valid, used.Reason);
            Assert.AreEqual(6, state.Find("mage").Hp);
            Assert.AreEqual(ap, state.Ap, "药箱不耗 AP");
            Assert.AreEqual(0, state.MedkitCount);

            Assert.IsFalse(SharedRules.UseMedkit(state, "mage").Valid, "不可重复领取");
            state.MedkitCount = 1;
            state.Find("mage").Hp = 0;
            Assert.IsFalse(SharedRules.UseMedkit(state, "mage").Valid, "不可复活");
            state.Find("mage").Hp = state.Find("mage").MaxHp;
            Assert.IsFalse(SharedRules.UseMedkit(state, "mage").Valid, "满血不能使用");
            Assert.AreEqual(1, state.MedkitCount);
            Assert.AreEqual(ap, state.Ap);
        }

        [Test]
        public void ReinforcementsMustAllFallAndAPlayerMustHoldPointBeforeTheStageCanBeWon()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            foreach (var enemy in state.Units.Where(u => !u.Player)) enemy.Hp = 0;
            state.SupplyClaimed = true;
            state.CounterattackStarted = true;
            state.ReinforcementsEntered = true;
            var end = SharedRules.EndTurn(state, null);
            Assert.IsTrue(end.Valid, end.Reason);
            Assert.AreNotEqual(SPhase.Won, state.Phase, "无人占点不能因敌方清空而胜利");

            state.Find("vanguard").Position = new SPos(4, 0);
            state.Ap = 6;
            var approach = SharedRules.Apply(state, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = new SPos(5, 0)
            });
            Assert.IsTrue(approach.Valid, approach.Reason);
            Assert.AreEqual(SPhase.Won, state.Phase);
        }

        [Test]
        public void SameSeedAndDeckProduceSameOpeningAndRewardCardGetsPriority()
        {
            var deck = SharedCampaign.StartingDeck();
            deck.Add(new SCardInstance { Id = "campaign-reward", Kind = SCard.Pursuit });
            var first = SharedCampaign.CreateStage(3, 177, deck, SRole.Archer, "campaign-reward");
            var retry = SharedCampaign.CreateStage(3, 177, deck, SRole.Archer, "campaign-reward");

            Assert.AreEqual(SCard.Pursuit, first.Hand[3].Kind);
            CollectionAssert.AreEqual(first.Hand.Select(c => c.Id), retry.Hand.Select(c => c.Id));
            CollectionAssert.AreEqual(first.Deck.Select(c => c.Id), retry.Deck.Select(c => c.Id));
            Assert.AreEqual(19, deck.Count);
            Assert.IsFalse(first.Deck.Any(c => c.Id == "campaign-reward"));
        }

        [Test]
        public void MageSkillAcceptsVisibleEmptyCenterAndRejectsObstacleOrFriend()
        {
            var state = SharedCampaign.CreateStage(1, 23, null, null);
            state.Find("mage").Position = new SPos(3, 4);
            var skill = state.Hand.First(c => c.Kind == SCard.Skill);
            var emptyCenter = SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "mage", CardId = skill.Id, Destination = new SPos(3, 3) });
            Assert.IsTrue(emptyCenter.Valid, emptyCenter.Reason);
            Assert.AreEqual(2, emptyCenter.After.Find("patrol").Hp);
            Assert.AreEqual(1, emptyCenter.After.Find("crossbow").Hp);

            state.Find("mage").Position = new SPos(3, 3);
            Assert.IsFalse(SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "mage", CardId = skill.Id, Destination = new SPos(1, 3) }).Valid);
            state.Find("mage").Position = new SPos(2, 4);
            Assert.IsFalse(SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "mage", CardId = skill.Id, Destination = state.Find("vanguard").Position }).Valid);
            Assert.IsTrue(SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "mage", CardId = skill.Id, TargetId = "patrol" }).Valid);
        }

        [Test]
        public void PursuitRefundsApWhenItKillsAndDashMovesUpToThree()
        {
            var state = SharedCampaign.CreateStage(1, 23, null, null);
            state.Ap = 1;
            state.Find("vanguard").Position = new SPos(2, 4);
            state.Find("patrol").Hp = 3;
            var pursuit = AddCard(state, SCard.Pursuit);
            var attack = SharedRules.Apply(state, new SAction { Kind = SActionKind.Card, ActorId = "vanguard", CardId = pursuit.Id, TargetId = "patrol" });
            Assert.IsTrue(attack.Valid, attack.Reason);
            Assert.AreEqual(1, state.Ap);
            StringAssert.Contains("返还 1 AP", attack.Summary);

            var dash = AddCard(state, SCard.Dash);
            state.Find("vanguard").Position = new SPos(0, 6);
            state.Ap = 1;
            Assert.IsTrue(SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "vanguard", CardId = dash.Id, Destination = new SPos(0, 3) }).Valid);
            Assert.IsFalse(SharedRules.Plan(state, new SAction { Kind = SActionKind.Card, ActorId = "vanguard", CardId = dash.Id, Destination = new SPos(0, 2) }).Valid);
        }

        [Test]
        public void TowerInterruptsActualEnemyPathAndSupplyDefenseNeedsSurvivorOnPoint()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.Obstacles.Clear();
            state.Find("archer").Position = new SPos(6, 2);
            state.Find("patrol").Position = new SPos(4, 0);
            state.Find("crossbow").Hp = 0;
            state.Find("guard").Hp = 0;
            var preview = SharedRules.EnemyPreview(state);
            var entry = preview.Steps.First(x => x.Action.ActorId == "patrol" && x.Path.Count > 1);
            var intercept = preview.Steps.Single(x => x.Action.CardId == "tower-intercept");
            Assert.AreEqual(entry.After.Find("patrol").Position, intercept.Before.Find("patrol").Position);
            Assert.AreEqual(2, intercept.After.Find("patrol").Hp);
            StringAssert.Contains("迎击", intercept.Summary);

            var clear = SharedCampaign.CreateStage(2, 23, null, null);
            clear.Find("patrol").Hp = 0; clear.Find("crossbow").Hp = 0; clear.Find("guard").Hp = 0;
            clear.Find("vanguard").Position = clear.SupplyPoint.Value;
            var capture = SharedRules.EndTurn(clear, null);
            Assert.IsTrue(capture.Valid, capture.Reason);
            Assert.IsTrue(clear.SupplyClaimed);
            Assert.AreEqual(1, clear.MedkitCount);
            Assert.AreNotEqual(SPhase.Won, clear.Phase, "夺点后仍须完成布防并击退援军");
            Assert.IsTrue(SharedRules.EndTurn(clear, null).Valid);
            Assert.IsTrue(clear.ReinforcementsEntered);
            foreach (var id in new[] { "light1", "assault1", "crossbow2" }) clear.Find(id).Hp = 0;
            Assert.IsTrue(SharedRules.EndTurn(clear, null).Valid);
            Assert.AreEqual(SPhase.Won, clear.Phase, "援军全灭且我方仍占 F1 后才胜利");

            var enemyOnPoint = SharedCampaign.CreateStage(2, 23, null, null);
            enemyOnPoint.Find("patrol").Hp = 0; enemyOnPoint.Find("crossbow").Hp = 0;
            enemyOnPoint.Find("guard").Position = enemyOnPoint.SupplyPoint.Value;
            Assert.IsTrue(SharedRules.EndTurn(enemyOnPoint, null).Valid);
            Assert.AreNotEqual(SPhase.Won, enemyOnPoint.Phase);
        }
    }
}
