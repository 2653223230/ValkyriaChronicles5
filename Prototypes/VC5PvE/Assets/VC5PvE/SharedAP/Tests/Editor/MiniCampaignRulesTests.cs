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
            Assert.IsTrue(SharedRules.EndTurn(clear, null).Valid);
            Assert.AreEqual(SPhase.Won, clear.Phase);

            var enemyOnPoint = SharedCampaign.CreateStage(2, 23, null, null);
            enemyOnPoint.Find("patrol").Hp = 0; enemyOnPoint.Find("crossbow").Hp = 0;
            enemyOnPoint.Find("guard").Position = enemyOnPoint.SupplyPoint.Value;
            Assert.IsTrue(SharedRules.EndTurn(enemyOnPoint, null).Valid);
            Assert.AreNotEqual(SPhase.Won, enemyOnPoint.Phase);
        }
    }
}
