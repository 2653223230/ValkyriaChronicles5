using System.Linq;
using NUnit.Framework;

namespace VC5PvE.SharedAP.Tests
{
    public class SharedCampaignRuleFinishingTests
    {
        static SState StageTwo()
        {
            var state = SharedCampaign.CreateStage(2, 23, null, null);
            state.Obstacles.Clear();
            state.Find("patrol").Hp = 0;
            state.Find("crossbow").Hp = 0;
            state.Find("guard").Hp = 0;
            return state;
        }

        [Test]
        public void QinglanOpensWithVanguardAtC6ForDemoAndFreeBattles()
        {
            Assert.AreEqual(new SPos(2, 5), SharedRules.Create(17, true).Find("vanguard").Position);
            Assert.AreEqual(new SPos(2, 5), SharedRules.Create(23, false).Find("vanguard").Position);
        }

        [Test]
        public void BossHasThreeDamageAndAttacksAnAdjacentPlayer()
        {
            var state = SharedCampaign.CreateStage(3, 23, null, null);
            state.Find("patrol").Hp = 0;
            state.Find("crossbow").Hp = 0;
            state.Find("boss").Position = new SPos(3, 4);
            state.Find("vanguard").Position = new SPos(3, 5);
            state.Find("mage").Position = new SPos(0, 6);
            var hp = state.Find("vanguard").Hp;

            var preview = SharedRules.EnemyPreview(state);
            var boss = preview.Steps.Single(step => step.Action.ActorId == "boss");

            Assert.AreEqual(3, SharedRules.WeaponDamage(state.Find("boss")));
            Assert.AreEqual("vanguard", boss.Action.TargetId);
            Assert.AreEqual(hp - 3, boss.After.Find("vanguard").Hp);
        }

        [Test]
        public void TowerInterruptsMovementAtImpactCellAndKillsBeforeAnyFurtherMovement()
        {
            var state = StageTwo();
            state.CounterattackStarted = true;
            var towerPosition = state.TowerPosition.Value;
            var impactPosition = new SPos(towerPosition.X - 3, towerPosition.Y);
            state.Find("archer").Position = towerPosition;
            state.Find("guard").Position = new SPos(towerPosition.X - 4, towerPosition.Y);
            state.Find("vanguard").Position = new SPos(towerPosition.X - 2, towerPosition.Y);
            state.Find("mage").Position = new SPos(0, 6);
            state.Find("guard").Hp = 2;

            var preview = SharedRules.EnemyPreview(state);
            var approach = preview.Steps.First(step => step.Action.ActorId == "guard");
            var tower = preview.Steps.First(step => step.Action.CardId == "tower-intercept");

            Assert.AreEqual("guard", approach.Action.ActorId);
            Assert.AreEqual(impactPosition, approach.After.Find("guard").Position);
            Assert.AreEqual(2, approach.After.Find("guard").Hp);
            Assert.AreEqual(2, approach.Path.Count);
            Assert.AreEqual("archer", tower.Action.ActorId);
            Assert.AreEqual("guard", tower.Action.TargetId);
            Assert.AreEqual(0, tower.After.Find("guard").Hp);
            Assert.IsTrue(tower.Summary.Contains("箭塔迎击"));
        }

        [Test]
        public void SurvivingTowerTargetContinuesItsPathAndEnemyTurnMatchesPreview()
        {
            var state = StageTwo();
            state.CounterattackStarted = true;
            var towerPosition = state.TowerPosition.Value;
            var impactPosition = new SPos(towerPosition.X - 3, towerPosition.Y);
            state.Find("archer").Position = towerPosition;
            state.Find("guard").Position = new SPos(towerPosition.X - 4, towerPosition.Y);
            state.Find("vanguard").Position = new SPos(towerPosition.X - 2, towerPosition.Y);
            state.Find("mage").Position = new SPos(0, 6);
            state.Find("guard").Hp = 5;

            var preview = SharedRules.EnemyPreview(state);
            var previewSteps = preview.Steps.ToArray();
            var turn = SharedRules.EndTurn(state, null);
            var tower = turn.Steps.First(step => step.Action.CardId == "tower-intercept");
            var attack = turn.Steps.Last(step => step.Action.ActorId == "guard");

            Assert.AreEqual(impactPosition, attack.After.Find("guard").Position);
            Assert.AreEqual(3, tower.After.Find("guard").Hp);
            Assert.AreEqual(3, attack.Before.Find("vanguard").Hp - attack.After.Find("vanguard").Hp);
            Assert.AreEqual(previewSteps.Length, turn.Steps.Count);
            for (var i = 0; i < previewSteps.Length; i++)
            {
                Assert.AreEqual(previewSteps[i].Action.ActorId, turn.Steps[i].Action.ActorId);
                Assert.AreEqual(previewSteps[i].Action.TargetId, turn.Steps[i].Action.TargetId);
                Assert.AreEqual(previewSteps[i].After.Find("guard").Hp, turn.Steps[i].After.Find("guard").Hp);
            }
        }

        [Test]
        public void SupplyPointCanBeLostAndCapturedAgainAfterCounterattackStarts()
        {
            var state = StageTwo();
            state.Find("patrol").Hp = 4;
            var supplyPoint = state.SupplyPoint.Value;
            state.Find("patrol").Position = new SPos(supplyPoint.X - 1, supplyPoint.Y);
            state.Find("vanguard").Position = state.SupplyPoint.Value;
            state.Find("vanguard").Hp = 1;
            state.Find("mage").Position = new SPos(0, 6);

            var lost = SharedRules.EndTurn(state, null);
            Assert.IsTrue(lost.Valid, lost.Reason);
            Assert.AreNotEqual(SPhase.Won, state.Phase);
            Assert.IsTrue(state.CounterattackStarted);

            state.Find("mage").Position = state.SupplyPoint.Value;
            var reclaimed = SharedRules.EndTurn(state, null);

            Assert.IsTrue(reclaimed.Valid, reclaimed.Reason);
            Assert.AreEqual(SPhase.Won, state.Phase);
        }

        [Test]
        public void GuardHoldsTheTowerEntranceUntilTheSupplyCounterattackStarts()
        {
            var state = StageTwo();
            state.Find("guard").Hp = 5;
            var post = new SPos(state.TowerPosition.Value.X - 1, state.TowerPosition.Value.Y);
            state.Find("guard").Position = post;

            var preview = SharedRules.EnemyPreview(state);
            var guard = preview.Steps.Single(step => step.Action.ActorId == "guard");

            Assert.AreEqual(post, guard.After.Find("guard").Position);
            Assert.IsNull(guard.Action.TargetId);
        }

        [Test]
        public void ClearingEnemiesWinsWhenAPlayerAlreadyHoldsTheSupplyPoint()
        {
            var state = StageTwo();
            var supplyPoint = state.SupplyPoint.Value;
            state.Find("vanguard").Position = new SPos(supplyPoint.X - 1, supplyPoint.Y);

            var capture = SharedRules.Apply(state, new SAction
            {
                Kind = SActionKind.ShortStep,
                ActorId = "vanguard",
                Destination = supplyPoint
            });

            Assert.IsTrue(capture.Valid, capture.Reason);
            Assert.AreEqual(SPhase.Won, state.Phase);
        }

        [Test]
        public void ClearingEnemiesWithoutHoldingTheSupplyPointDoesNotWin()
        {
            var state = StageTwo();

            var endTurn = SharedRules.EndTurn(state, null);

            Assert.IsTrue(endTurn.Valid, endTurn.Reason);
            Assert.AreNotEqual(SPhase.Won, state.Phase);
            Assert.AreEqual(2, state.Round);
        }

        [Test]
        public void GrowthSummariesNameTheTriggeredTalentAndActualDraw()
        {
            var vanguardState = SharedCampaign.CreateStage(1, 23, null, SRole.Vanguard);
            vanguardState.Find("vanguard").Position = new SPos(2, 3);
            vanguardState.Find("patrol").Position = new SPos(3, 3);
            vanguardState.Find("crossbow").Hp = 0;
            vanguardState.Ap = 1;
            var vanguardSkill = vanguardState.Hand.First(card => card.Kind == SCard.Skill);
            var route = SharedRules.Apply(vanguardState, new SAction { Kind = SActionKind.Card, ActorId = "vanguard", CardId = vanguardSkill.Id, TargetId = "patrol" });
            Assert.IsTrue(route.Valid, route.Reason);
            StringAssert.Contains("开路：冲撞返还 1 AP", route.Summary);
            Assert.AreEqual(1, vanguardState.Ap);

            var mageState = SharedCampaign.CreateStage(1, 23, null, SRole.Mage);
            mageState.Find("mage").Position = new SPos(3, 4);
            var mageSkill = mageState.Hand.First(card => card.Kind == SCard.Skill);
            var echo = SharedRules.Apply(mageState, new SAction { Kind = SActionKind.Card, ActorId = "mage", CardId = mageSkill.Id, Destination = new SPos(3, 3) });
            Assert.IsTrue(echo.Valid, echo.Reason);
            StringAssert.Contains("余波：抽到「", echo.Summary);
            StringAssert.Contains(SharedRules.CardName(mageState.Hand.Last().Kind), echo.Summary);
        }

        [Test]
        public void CardTextMatchesApprovedShortDescriptions()
        {
            CollectionAssert.AreEqual(new[]
            {
                "用武器攻击一次。", "武器攻击，主目标伤害 +2。", "移动 1–2 格。", "移动 1–2 格，再攻击。",
                "发动接牌队员的战技。", "自身护盾补至 3，持续到下轮开始。", "自身回复 3 生命。",
                "武器攻击。击倒敌人返还 1 AP。", "移动 1–3 格。"
            }, System.Enum.GetValues(typeof(SCard)).Cast<SCard>().Select(SharedRules.CardText).ToArray());
        }
    }
}
