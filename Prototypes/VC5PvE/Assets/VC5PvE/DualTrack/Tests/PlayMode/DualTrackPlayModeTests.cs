using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VC5PvE.DualTrack.PlayTests
{
    public sealed class DualTrackPlayModeTests
    {
        private GameObject root;
        private DualTrackController ctrl;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator Stage1Tutorial_ThroughRewardSelection_ToStage2_WorksEndToEnd()
        {
            root = new GameObject("DualTrack PlayTest Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.StartNewCampaign(skipTutorial: false);
            ctrl.BuildPresentation();
            yield return null;

            // Step 1: Full HUD visible (3 allies, 2 opening cards, 1 energy), Step 1 intro card active!
            Assert.That(ctrl.TutorialStep, Is.EqualTo(1));
            Assert.That(ctrl.State.HandHidden, Is.False);
            Assert.That(ctrl.State.Energy, Is.EqualTo(1));
            Assert.That(DualTrackRules.IsBasicAttackUnlocked(ctrl.State), Is.False);

            // Step 1 -> 2 -> 3
            ctrl.AdvanceIntroStep1();
            Assert.That(ctrl.TutorialStep, Is.EqualTo(2));
            ctrl.SelectPartyUnit("vanguard");
            yield return null;
            Assert.That(ctrl.TutorialStep, Is.EqualTo(3));

            // Execute full 3-hero Act 1 loop -> Act 2 free practice (2 pursuers)
            var pillar = ctrl.State.Hand.First(c => c.Kind == DCard.RaisePillar);
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.PlayCard, CardId = pillar.Id, TargetCell = new DPos(1, 1) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_a" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(2, 2) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = new DPos(3, 2) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "crossbow_a" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "archer", TargetCell = new DPos(4, 2) });
            var pincer = ctrl.State.Hand.First(c => c.Kind == DCard.CrossPincer);
            var act2Plan = DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.PlayCard, CardId = pincer.Id, TargetId = "captain" });
            Assert.That(act2Plan.TriggeredAct2Transition, Is.True);
            Assert.That(ctrl.State.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(2));

            // Clear Act 2 free-practice pursuers -> Stage 1 Won!
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "scout_free" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(3, 1) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "patrol_free" });
            ctrl.State.FindUnit("patrol_free").Hp = 0;
            ctrl.State.Phase = DPhase.Won;

            // Claim Stage 1 Reward -> Enter Stage 2 with Basic Attack Unlocked & Popup shown!
            ctrl.ChooseStage1Reward(DCard.DropBarrel);
            yield return null;

            Assert.That(ctrl.State.Stage, Is.EqualTo(2));
            Assert.That(DualTrackRules.IsBasicAttackUnlocked(ctrl.State), Is.True);
            Assert.That(ctrl.ShowStage2BasicUnlockPopup, Is.True);
            ctrl.DismissStage2BasicUnlockPopup();
            Assert.That(ctrl.ShowStage2BasicUnlockPopup, Is.False);
            Assert.That(ctrl.State.Hand.Any(c => c.Kind == DCard.DropBarrel), Is.True);
            Assert.That(ctrl.State.Props.Count(p => p.Kind == DPropKind.ExplosiveBarrel), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Stage1_Step3_RaisePillarCardIsDraggableAfterBusyTransition()
        {
            root = new GameObject("DualTrack Step3 Drag Test Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.StartNewCampaign(skipTutorial: false);
            ctrl.BuildPresentation();
            yield return null;

            typeof(DualTrackController).GetProperty("TutorialStep").SetValue(ctrl, 3);
            typeof(DualTrackController).GetProperty("Busy").SetValue(ctrl, true);
            ctrl.Hud.Render();
            yield return null;

            typeof(DualTrackController).GetProperty("Busy").SetValue(ctrl, false);
            ctrl.Hud.Render();
            yield return null;

            var handCg = ctrl.Hud.Legacy.HandRoot.GetComponent<CanvasGroup>();
            Assert.That(handCg.interactable, Is.True);
            Assert.That(handCg.blocksRaycasts, Is.True);

            var pillarCard = ctrl.State.Hand.First(c => c.Kind == DCard.RaisePillar);
            var dragInput = ctrl.Hud.Legacy.HandRoot.GetComponentsInChildren<CardDragInput>()
                .First(c => c.CardId == pillarCard.Id);
            Assert.That(dragInput.Enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator ActionSwitcher_LockedInStage1_UnlocksInStage2AndAutoLocksArcherSniper()
        {
            root = new GameObject("DualTrack Action Switcher Test Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.StartNewCampaign(skipTutorial: true);
            ctrl.BuildPresentation();
            yield return null;

            // Stage 1: Basic Attack stays locked for Vanguard
            ctrl.SelectPartyUnit("vanguard");
            Assert.That(ctrl.SelectedAttackMode, Is.EqualTo(DAttackMode.Skill));
            ctrl.SetSelectedAttackMode(DAttackMode.Basic);
            Assert.That(ctrl.SelectedAttackMode, Is.EqualTo(DAttackMode.Skill));

            // Stage 2: Basic Attack unlocked!
            ctrl.LoadBattleState(DualTrackCampaign.CreateStage2(17, DualTrackCampaign.CreateInitialDeck()), startTutorial: false);
            yield return null;
            ctrl.SelectPartyUnit("vanguard");
            ctrl.SetSelectedAttackMode(DAttackMode.Basic);
            Assert.That(ctrl.SelectedAttackMode, Is.EqualTo(DAttackMode.Basic));

            ctrl.SelectPartyUnit("archer");
            Assert.That(ctrl.SelectedAttackMode, Is.EqualTo(DAttackMode.Skill));
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "archer", TargetCell = new DPos(4, 4) });
            ctrl.Hud.Render();
            yield return null;

            Assert.That(DualTrackRules.CanUseAttackMode(ctrl.State.FindUnit("archer"), DAttackMode.Skill, ctrl.State), Is.False);
            Assert.That(ctrl.SelectedAttackMode, Is.EqualTo(DAttackMode.Basic));
        }
    }
}
