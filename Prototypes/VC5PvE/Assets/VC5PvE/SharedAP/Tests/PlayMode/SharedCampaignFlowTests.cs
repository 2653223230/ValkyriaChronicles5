using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VC5PvE.SharedAP.Tests
{
    public class SharedCampaignFlowTests
    {
        [UnityTest]
        public IEnumerator PlayThreeStagesUsingOnlyPlayerActions()
        {
            yield return SharedLegacyInteractionTests.EmptyScene();
            var host = new GameObject("Mini campaign playthrough");
            try
            {
                var flow = host.AddComponent<SharedBattleController>();
                flow.StartWithCampaign = true;
                yield return null;
                Assert.IsFalse(flow.FocusTutorialActive);
                AssertEnemyHp(flow, "patrol", "4 / 4");
                yield return PlayCard(flow, SCard.Skill, "mage", new SPos(3, 3));
                AssertEnemyHp(flow, "patrol", "2 / 4");
                AssertEnemyHp(flow, "crossbow", "1 / 3");
                yield return PlayCard(flow, SCard.Attack, "archer", new SPos(4, 3));
                yield return Basic(flow, "vanguard", SActionKind.ShortStep, new SPos(2, 4));
                yield return Basic(flow, "vanguard", SActionKind.BasicAttack, new SPos(2, 3));
                Assert.AreEqual(SPhase.Won, flow.State.Phase);
                Press(flow, "Talent choice 1");
                Press(flow, "Talent choice 0");
                Press(flow, "确认并出发");
                Assert.AreEqual(SRole.Archer, flow.State.Talent);

                yield return Step(flow, "vanguard", 2, 4);
                yield return Step(flow, "mage", 4, 4);
                yield return PlayCard(flow, SCard.Skill, "mage", new SPos(4, 2));
                yield return Step(flow, "archer", 1, 4);
                yield return PlayCard(flow, SCard.Move, "archer", new SPos(2, 3));
                yield return PlayCard(flow, SCard.Charge, "archer", new SPos(4, 3), new SPos(4, 1));
                Assert.AreEqual(3, flow.State.Hand.Count, "接应应抽一张未知牌");
                yield return Basic(flow, "archer", SActionKind.BasicAttack, new SPos(5, 2));
                yield return End(flow);
                yield return Step(flow, "vanguard", 2, 3);
                yield return Step(flow, "archer", 5, 3);
                yield return PlayCard(flow, SCard.Attack, "archer", new SPos(5, 2));
                yield return Step(flow, "mage", 4, 3);
                yield return End(flow);
                yield return Step(flow, "vanguard", 3, 3);
                yield return Step(flow, "archer", 5, 2);
                yield return Step(flow, "mage", 4, 4);
                yield return PlayCard(flow, SCard.Shield, "archer");
                yield return End(flow);
                yield return Step(flow, "archer", 6, 2);
                yield return End(flow);
                Assert.AreEqual(1, flow.State.Find("crossbow").Hp, "预先布置的射手应在敌方移动时迎击");
                AssertEnemyHp(flow, "crossbow", "1 / 3");

                // From here the squad can take and defend the depot using only basic actions.
                yield return Basic(flow, "archer", SActionKind.BasicAttack, flow.State.Find("crossbow").Position);
                yield return Step(flow, "vanguard", 4, 3);
                yield return End(flow);
                yield return Step(flow, "vanguard", 4, 2);
                yield return End(flow);
                yield return Step(flow, "vanguard", 5, 2);
                yield return Step(flow, "mage", 4, 3);
                yield return End(flow);
                yield return Step(flow, "vanguard", 5, 1);
                yield return End(flow);
                yield return Step(flow, "vanguard", 5, 0);
                Assert.AreEqual(1, flow.CampaignMedkitCount);
                yield return End(flow);
                Assert.AreEqual(6, flow.State.Ap);
                Assert.IsFalse(flow.State.ReinforcementsEntered);
                yield return End(flow);
                Assert.IsTrue(flow.State.ReinforcementsEntered);
                AssertEnemyHp(flow, "crossbow2", "3 / 3");
                Assert.IsFalse(flow.State.Find("light1").Alive, "驻塔迎击应击倒第一名援军");
                yield return Step(flow, "mage", 5, 3);
                yield return End(flow);
                yield return Basic(flow, "archer", SActionKind.BasicAttack, flow.State.Find("assault1").Position);
                yield return End(flow);
                yield return Step(flow, "archer", 5, 2);
                yield return Step(flow, "mage", 4, 3);
                yield return End(flow);
                yield return Basic(flow, "archer", SActionKind.BasicAttack, flow.State.Find("crossbow2").Position);
                yield return Step(flow, "mage", 4, 2);
                yield return Basic(flow, "mage", SActionKind.BasicAttack, flow.State.Find("crossbow2").Position);
                Assert.AreEqual(SPhase.Won, flow.State.Phase);
                Press(flow, "Add card Pursuit");
                Press(flow, "治疗 ×0");
                Press(flow, "确认并出发");
                Assert.AreEqual(1, flow.CampaignDeck.Count(kind => kind == SCard.Heal));
                Assert.AreEqual(1, flow.CampaignMedkitCount, "带着据点的药箱进入第三关");
                AssertEnemyHp(flow, "boss", "12 / 12");

                yield return PlayCard(flow, SCard.Skill, "mage", new SPos(3, 3));
                yield return PlayCard(flow, SCard.Pursuit, "archer", new SPos(4, 3));
                Assert.AreEqual(5, flow.State.Ap, "击倒返费应可继续用牌");
                yield return Basic(flow, "vanguard", SActionKind.ShortStep, new SPos(2, 4));
                yield return PlayCard(flow, SCard.Attack, "vanguard", new SPos(2, 3));
                yield return Basic(flow, "archer", SActionKind.ShortStep, new SPos(4, 5));
                yield return PlayCard(flow, SCard.Move, "mage", new SPos(4, 4));
                yield return End(flow);
                yield return Basic(flow, "vanguard", SActionKind.ShortStep, new SPos(2, 3));
                var boss = flow.State.Find("boss").Position;
                yield return PlayCard(flow, SCard.Charge, "vanguard", new SPos(4, 3), boss);
                yield return Basic(flow, "vanguard", SActionKind.BasicAttack, boss);
                yield return Basic(flow, "archer", SActionKind.BasicAttack, boss);
                yield return End(flow);
                yield return Basic(flow, "vanguard", SActionKind.BasicAttack, boss);
                yield return Basic(flow, "archer", SActionKind.BasicAttack, boss);
                Assert.AreEqual(SPhase.Won, flow.State.Phase);
                StringAssert.Contains("接应", flow.CampaignSummary);
                StringAssert.Contains("乘胜追击", flow.CampaignSummary);
            }
            finally { Object.DestroyImmediate(host); }
        }

        static void AssertEnemyHp(SharedBattleController flow, string id, string value)
        {
            var unit = flow.Board.transform.Find("Units/Unit " + id);
            Assert.IsNotNull(unit, id);
            var label = unit.GetComponentsInChildren<TextMesh>().Single(m => m.name == "HP current and maximum");
            Assert.AreEqual(value, label.text, id);
        }

        static void Press(SharedBattleController flow, string name)
        {
            var button = flow.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == name);
            Assert.IsTrue(button.interactable, name);
            button.onClick.Invoke();
        }

        static IEnumerator Step(SharedBattleController flow, string unit, int x, int y)
        {
            return Basic(flow, unit, SActionKind.ShortStep, new SPos(x, y));
        }

        static IEnumerator PlayCard(SharedBattleController flow, SCard kind, string unit, params SPos[] cells)
        {
            var card = flow.State.Hand.First(c => c.Kind == kind);
            flow.BeginCardDrag(card.Id);
            Assert.IsTrue(flow.DropCardOn(unit), unit + " 接牌 " + kind);
            foreach (var cell in cells) flow.ClickCell(cell);
            yield return Settle(flow);
            Assert.IsFalse(flow.State.Hand.Any(c => c.Id == card.Id), kind + " 应已结算");
        }

        static IEnumerator Basic(SharedBattleController flow, string unit, SActionKind action, SPos target)
        {
            var revision = flow.State.Revision;
            flow.ChooseUnit(unit);
            flow.ChooseBasic(action);
            flow.ClickCell(target);
            yield return Settle(flow);
            Assert.Greater(flow.State.Revision, revision, unit + " " + action);
        }

        static IEnumerator End(SharedBattleController flow)
        {
            flow.BeginEndTurn();
            flow.ConfirmEndTurn();
            yield return Settle(flow);
        }

        static IEnumerator Settle(SharedBattleController flow)
        {
            var deadline = Time.realtimeSinceStartup + 15f;
            while (flow.Busy && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(flow.Busy, "战斗演出未结束");
        }

        [Test]
        public void RewardChoicesApplyOnceAndRetryRestoresTheOpening()
        {
            var host = new GameObject("Mini campaign fixture");
            try
            {
                var flow = host.AddComponent<SharedBattleController>();
                flow.StartCampaign();
                flow.ChooseTalent(SRole.Archer);
                Assert.AreEqual(1, flow.State.Stage);
                flow.State.Phase = SPhase.Won;
                flow.ChooseTalent(SRole.Archer);
                flow.ChooseTalent(SRole.Mage);
                Assert.AreEqual(2, flow.State.Stage);
                Assert.AreEqual(SRole.Archer, flow.State.Talent);
                flow.State.Phase = SPhase.Won;
                flow.ChooseDeck(SCard.Pursuit, SCard.Heal);
                Assert.AreEqual(3, flow.State.Stage);
                Assert.AreEqual(18, flow.CampaignDeck.Count());
                Assert.AreEqual(1, flow.CampaignDeck.Count(c => c == SCard.Heal));
                Assert.IsTrue(flow.State.Hand.Any(c => c.Kind == SCard.Pursuit));
                var hand = flow.State.Hand.Select(c => c.Id).ToArray();
                var order = flow.State.Deck.Select(c => c.Id).ToArray();
                flow.State.Hand.Clear();
                flow.State.Find("archer").Hp = 0;
                flow.State.Phase = SPhase.Lost;
                flow.RetryCampaignStage();
                CollectionAssert.AreEqual(hand, flow.State.Hand.Select(c => c.Id));
                CollectionAssert.AreEqual(order, flow.State.Deck.Select(c => c.Id));
                Assert.AreEqual(6, flow.State.Find("archer").Hp);
                Assert.AreEqual(SPhase.Player, flow.State.Phase);
                Assert.AreEqual(SRole.Archer, flow.State.Talent);
                flow.StartCampaign();
                Assert.AreEqual(1, flow.State.Stage);
                Assert.IsNull(flow.State.Talent);
                Assert.IsFalse(flow.CampaignDeck.Contains(SCard.Pursuit));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator MedkitUiCanCancelAndHealWithoutSpendingAp()
        {
            yield return SharedLegacyInteractionTests.EmptyScene();
            var host = new GameObject("Campaign medkit UI fixture");
            try
            {
                var flow = host.AddComponent<SharedBattleController>();
                flow.StartWithCampaign = true;
                yield return null;
                var opening = SharedCampaign.CreateStage(2, 23, null, SRole.Archer, medkitCount: 1);
                opening.Find("archer").Hp = 4;
                flow.LoadCampaignBattle(opening);
                var archer = flow.State.Find("archer");
                var ap = flow.State.Ap;
                var hand = flow.State.Hand.Select(card => card.Id).ToArray();

                Press(flow, "军需药箱");
                Press(flow, "取消");
                Assert.AreEqual(1, flow.CampaignMedkitCount, "取消选择不能消耗药箱");
                Assert.AreEqual(4, archer.Hp, "取消选择不能治疗");
                Assert.AreEqual(ap, flow.State.Ap);

                Press(flow, "军需药箱");
                Press(flow, "Medkit target archer");
                yield return Settle(flow);

                Assert.AreEqual(6, flow.State.Find("archer").Hp);
                Assert.AreEqual(0, flow.CampaignMedkitCount);
                Assert.AreEqual(ap, flow.State.Ap, "药箱不耗 AP");
                CollectionAssert.AreEqual(hand, flow.State.Hand.Select(card => card.Id));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator MedkitCountCarriesToStageThreeAndStageRetryRestoresItsOpeningSnapshot()
        {
            yield return SharedLegacyInteractionTests.EmptyScene();
            var host = new GameObject("Campaign medkit snapshot fixture");
            try
            {
                var flow = host.AddComponent<SharedBattleController>();
                yield return null;
                flow.StartCampaign();
                flow.State.Phase = SPhase.Won;
                flow.ChooseTalent(SRole.Archer);
                Assert.AreEqual(2, flow.State.Stage);
                Assert.AreEqual(0, flow.CampaignMedkitCount, "Stage2 开局尚未夺点");

                flow.State.MedkitCount = 1;
                flow.State.Phase = SPhase.Lost;
                flow.RetryCampaignStage();
                Assert.AreEqual(0, flow.CampaignMedkitCount, "Stage2 重试回到夺点前快照");
                Assert.IsFalse(flow.State.SupplyClaimed);

                // Award the campaign's one medkit as the successful Stage2 capture would.
                flow.State.MedkitCount = 1;
                flow.State.Phase = SPhase.Won;
                flow.ChooseDeck(SCard.Pursuit, null);
                Assert.AreEqual(3, flow.State.Stage);
                Assert.AreEqual(1, flow.CampaignMedkitCount, "Stage2 未使用的药箱带入 Stage3");

                var openingHp = flow.State.Find("archer").Hp;
                flow.State.Find("archer").Hp = openingHp - 2;
                Assert.IsTrue(flow.UseCampaignMedkit("archer"));
                yield return Settle(flow);
                Assert.AreEqual(0, flow.CampaignMedkitCount);
                flow.State.Phase = SPhase.Lost;
                flow.RetryCampaignStage();

                Assert.AreEqual(3, flow.State.Stage);
                Assert.AreEqual(1, flow.CampaignMedkitCount, "Stage3 重试恢复进入本关时的药箱快照");
                Assert.AreEqual(openingHp, flow.State.Find("archer").Hp);

                flow.State.Phase = SPhase.Lost;
                flow.RetryCampaignStage();
                Assert.AreEqual(1, flow.CampaignMedkitCount);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
