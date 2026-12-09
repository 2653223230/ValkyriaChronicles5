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

            // Act 1 (Steps 1-3): Hand & Energy completely hidden; 1 intro scout (2 HP) on board!
            Assert.That(ctrl.TutorialStep, Is.EqualTo(1));
            Assert.That(ctrl.State.Act, Is.EqualTo(1));
            Assert.That(ctrl.State.HandHidden, Is.True);
            Assert.That(ctrl.IsHudHandVisible, Is.False);
            Assert.That(ctrl.IsHudEnergyVisible, Is.False);
            Assert.That(DualTrackRules.IsBasicAttackUnlocked(ctrl.State), Is.False);

            // F22: All 16 tutorial beats must be free of grid coordinates (B2/B4/C3/D3/E3)
            string[] forbiddenCoords = { "B2", "B4", "C3", "D3", "E3" };
            for (int s = 1; s <= 16; s++)
            {
                DualTrackCopy.TutorialBeat(s, out _, out _, out string body, out _);
                foreach (var coord in forbiddenCoords)
                    Assert.That(body.Contains(coord), Is.False, "Tutorial step " + s + " still contains coordinate " + coord);
            }

            // Step 1 -> 2 -> 3 -> 4 (F23: Step 4 clears selection so player hands-on selects Vanguard!)
            ctrl.AdvanceTutorialIntroStep();
            Assert.That(ctrl.TutorialStep, Is.EqualTo(2));
            ctrl.AdvanceTutorialIntroStep();
            Assert.That(ctrl.TutorialStep, Is.EqualTo(3));
            ctrl.AdvanceTutorialIntroStep();
            Assert.That(ctrl.TutorialStep, Is.EqualTo(4));
            Assert.That(ctrl.SelectedUnitId, Is.Null);
            Assert.That(ctrl.Hud.TryGetFocusRect("party:vanguard", out _), Is.True);
            Assert.That(ctrl.Hud.TryGetFocusRect("party:mage", out _), Is.True);
            Assert.That(ctrl.Hud.TryGetFocusRect("party:archer", out _), Is.True);
            ctrl.SelectPartyUnit("vanguard");
            Assert.That(ctrl.SelectedUnitId, Is.EqualTo("vanguard"));

            // Act 1 hands-on: Vanguard moves B4 & bashes 2HP scout_intro -> Act 2!
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            var act2 = DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_intro" });
            Assert.That(act2.TriggeredAct2Transition, Is.True);
            Assert.That(ctrl.State.Act, Is.EqualTo(2));

            // Simulate Step 6 (Boss arrives, cards still hidden!) -> Step 7 (Hand reveals!) -> Step 8 (Energy reveals!) -> Step 9
            typeof(DualTrackController).GetProperty("TutorialStep").SetValue(ctrl, 6);
            ctrl.Hud.Render();
            yield return null;
            Assert.That(ctrl.IsHudHandVisible, Is.False);
            Assert.That(ctrl.IsHudEnergyVisible, Is.False);

            ctrl.AdvanceTutorialIntroStep(); // Step 7: Hand reveals!
            Assert.That(ctrl.TutorialStep, Is.EqualTo(7));
            Assert.That(ctrl.IsHudHandVisible, Is.True);
            Assert.That(ctrl.IsHudEnergyVisible, Is.False);

            ctrl.AdvanceTutorialIntroStep(); // Step 8: Energy reveals!
            Assert.That(ctrl.TutorialStep, Is.EqualTo(8));
            Assert.That(ctrl.IsHudEnergyVisible, Is.True);

            ctrl.AdvanceTutorialIntroStep(); // Step 9: RaisePillar
            Assert.That(ctrl.TutorialStep, Is.EqualTo(9));

            // Execute full 3-hero Act 2 loop -> Act 3 free practice (2 pursuers)
            var pillar = ctrl.State.Hand.First(c => c.Kind == DCard.RaisePillar);
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.PlayCard, CardId = pillar.Id, TargetCell = new DPos(1, 1) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(1, 3) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "scout_a" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(2, 2) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "mage", TargetCell = new DPos(3, 2) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "crossbow_a" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "archer", TargetCell = new DPos(4, 2) });
            var pincer = ctrl.State.Hand.First(c => c.Kind == DCard.CrossPincer);
            var act3Plan = DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.PlayCard, CardId = pincer.Id, TargetId = "captain" });
            Assert.That(act3Plan.TriggeredAct3Transition, Is.True);
            Assert.That(ctrl.State.Act, Is.EqualTo(3));
            Assert.That(ctrl.State.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(2));

            // Clear Act 3 free-practice pursuers -> Stage 1 Won!
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "archer", TargetId = "scout_free" });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeMove, ActorId = "vanguard", TargetCell = new DPos(3, 1) });
            DualTrackRules.Apply(ctrl.State, new DAction { Kind = DActionKind.FreeAttack, ActorId = "vanguard", TargetId = "patrol_free" });
            ctrl.State.FindUnit("patrol_free").Hp = 0;
            ctrl.State.Phase = DPhase.Won;

            // Claim Stage 1 Reward -> Enter Stage 2 with Basic Attack Unlocked, Popup shown, HeavyGuard 6HP+8Shield & Director Shuffle!
            ctrl.ChooseStage1Reward(DCard.DropBarrel);
            yield return null;

            Assert.That(ctrl.State.Stage, Is.EqualTo(2));
            Assert.That(DualTrackRules.IsBasicAttackUnlocked(ctrl.State), Is.True);
            Assert.That(ctrl.ShowStage2BasicUnlockPopup, Is.True);
            ctrl.DismissStage2BasicUnlockPopup();
            Assert.That(ctrl.ShowStage2BasicUnlockPopup, Is.False);
            Assert.That(ctrl.State.Hand.Any(c => c.Kind == DCard.DropBarrel), Is.True);
            Assert.That(ctrl.State.Hand.Any(c => c.Kind == DCard.FieldWit), Is.True);
            Assert.That(ctrl.State.Deck.Take(2).Any(c => c.Kind == DCard.CrossPincer), Is.True);
            Assert.That(ctrl.State.FindUnit("heavy_guard")?.Hp, Is.EqualTo(6));
            Assert.That(ctrl.State.FindUnit("heavy_guard")?.Shield, Is.EqualTo(8));
            Assert.That(ctrl.State.Units.Count(u => !u.Player && u.Alive), Is.EqualTo(6));

            // F21: Stage 2 Victory -> Replay Stage 2 directly with another reward card!
            ctrl.State.Phase = DPhase.Won;
            ctrl.OpenStage2RewardRepick();
            Assert.That(ctrl.ChoosingStage2ReplayReward, Is.True);
            ctrl.ReplayStage2WithReward(DCard.WindPad);
            yield return null;
            Assert.That(ctrl.ChoosingStage2ReplayReward, Is.False);
            Assert.That(ctrl.State.Stage, Is.EqualTo(2));
            Assert.That(ctrl.State.Hand.Any(c => c.Kind == DCard.WindPad), Is.True);
        }

        [UnityTest]
        public IEnumerator Stage1_Step9_RaisePillarCardIsDraggableAfterBusyTransition()
        {
            root = new GameObject("DualTrack Step9 Drag Test Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.StartNewCampaign(skipTutorial: false);
            DualTrackCampaign.AdvanceStage1ToAct2(ctrl.State);
            ctrl.BuildPresentation();
            yield return null;

            typeof(DualTrackController).GetProperty("TutorialStep").SetValue(ctrl, 9);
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

        [UnityTest]
        public IEnumerator Mage_EmptyFloorStarfire_AndPureAimMode_WorkCleanly()
        {
            root = new GameObject("DualTrack F10 PureAim Test Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.StartNewCampaign(skipTutorial: true);
            ctrl.BuildPresentation();
            yield return null;

            // Place Mage at D4(3,3) with 2 enemies at C2(2,1) and E2(4,1); empty center D2(3,1) is distance 2!
            ctrl.State.Units.RemoveAll(u => !u.Player);
            ctrl.State.FindUnit("mage").Position = new DPos(3, 3);
            ctrl.State.FindUnit("mage").MoveRemaining = 1; // D2 is outside move range (distance 2), D3 is inside move range (distance 1)!
            ctrl.State.Units.Add(new DUnit { Id = "e1", Role = DRole.Scout, Name = "斥候1", Player = false, Hp = 4, MaxHp = 4, Position = new DPos(2, 1) });
            ctrl.State.Units.Add(new DUnit { Id = "e2", Role = DRole.Patrol, Name = "巡兵2", Player = false, Hp = 6, MaxHp = 6, Position = new DPos(4, 1) });

            ctrl.SelectPartyUnit("mage");
            yield return null;

            // Non-footprint empty floor D2(3,1) must be in freeAttackCells so clicking casts Starfire!
            var attackSet = (System.Collections.Generic.HashSet<DPos>)typeof(DualTrackController)
                .GetField("freeAttackCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(ctrl);
            var moveSet = (System.Collections.Generic.HashSet<DPos>)typeof(DualTrackController)
                .GetField("freeMoveCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(ctrl);

            Assert.That(attackSet.Contains(new DPos(3, 1)), Is.True, "Non-footprint splashable empty floor D2 must be attackable!");
            Assert.That(moveSet.Contains(new DPos(3, 2)), Is.True, "Adjacent empty floor D3 is a normal move tile");

            // Clicking already-active Mage Skill toggles PureAimMode -> hides footprints & exposes all splashable tiles!
            ctrl.SetSelectedAttackMode(DAttackMode.Skill);
            Assert.That(ctrl.PureAimMode, Is.True);
            Assert.That(moveSet.Count, Is.EqualTo(0));
            Assert.That(attackSet.Contains(new DPos(3, 1)), Is.True);

            // Clicking Skill again exits PureAimMode
            ctrl.SetSelectedAttackMode(DAttackMode.Skill);
            Assert.That(ctrl.PureAimMode, Is.False);
            Assert.That(moveSet.Count, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator TitleCover_ShowsOnStart_AndTransitionsCleanlyIntoBattle()
        {
            root = new GameObject("DualTrack F25 Title Test Host");
            ctrl = root.AddComponent<DualTrackController>();
            ctrl.AutoStartOnAwake = false;
            ctrl.BuildPresentation();
            ctrl.StartNewCampaign(skipTutorial: false, showTitle: true);
            yield return null;

            Assert.That(ctrl.IsTitleScreenOpen, Is.True);
            Assert.That(ctrl.Hud.TitleOverlay.IsVisible, Is.True);

            ctrl.DismissTitleAndBegin(skipTutorial: false);
            yield return null;
            Assert.That(ctrl.IsTitleScreenOpen, Is.False);
            Assert.That(ctrl.Hud.TitleOverlay.IsVisible, Is.False);
            Assert.That(ctrl.TutorialStep, Is.EqualTo(1));

            ctrl.StartNewCampaign(skipTutorial: false, showTitle: true);
            ctrl.DismissTitleAndBegin(skipTutorial: true);
            yield return null;
            Assert.That(ctrl.IsTitleScreenOpen, Is.False);
            Assert.That(ctrl.TutorialStep, Is.EqualTo(0));
            Assert.That(ctrl.State.Act, Is.EqualTo(2));
        }
    }
}
