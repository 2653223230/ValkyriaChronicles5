using System;
using System.Collections.Generic;
using System.Linq;

namespace VC5PvE.SharedAP
{
    public sealed partial class SharedBattleController
    {
        public bool StartWithCampaign;
        public bool IsCampaign => State != null && State.Stage > 0;
        public int CampaignRunNumber { get; private set; }
        public IEnumerable<SCard> CampaignDeck => campaignDeck.Select(card => card.Kind);
        public string CampaignSummary { get; private set; }
        public int CampaignMedkitCount => State == null ? 0 : State.MedkitCount;

        List<SCardInstance> campaignDeck = new List<SCardInstance>();
        SState campaignOpening;
        int adventureSeed;

        public void StartCampaign()
        {
            if (Busy) return;
            adventureSeed = Guid.NewGuid().GetHashCode();
            CampaignRunNumber++;
            campaignDeck = SharedCampaign.StartingDeck();
            CampaignSummary = "";
            BeginStage(1, null);
        }

        public void ChooseTalent(SRole role)
        {
            if (!CanClaimReward(1)) return;
            var trainee = State.Units.FirstOrDefault(unit => unit.Player && unit.Role == role);
            if (trainee == null) return;
            CampaignSummary = trainee.Name + "学会「" + SharedRoleInfo.TalentName(role) + "」";
            BeginStage(2, role);
        }

        public void ChooseDeck(SCard? add, SCard? remove)
        {
            if (!CanClaimReward(2)) return;
            if (add.HasValue && add != SCard.Pursuit && add != SCard.Dash) return;
            var nextDeck = new List<SCardInstance>(campaignDeck);
            SCardInstance reward = null;
            if (add.HasValue)
            {
                reward = new SCardInstance { Id = "campaign-reward", Kind = add.Value };
                nextDeck.Add(reward);
            }
            if (remove.HasValue)
            {
                var copy = nextDeck.FirstOrDefault(card => card.Kind == remove.Value);
                if (copy == null) return;
                nextDeck.Remove(copy);
            }

            campaignDeck = nextDeck;
            CampaignSummary += "\n" + (add.HasValue ? "加入「" + SharedRules.CardName(add.Value) + "」" : "跳过加牌")
                + "，" + (remove.HasValue ? "删除一张「" + SharedRules.CardName(remove.Value) + "」" : "保留所有牌");
            BeginStage(3, State.Talent, reward != null && nextDeck.Contains(reward) ? reward.Id : null);
        }

        bool CanClaimReward(int stage)
        {
            return !Busy && IsCampaign && State.Stage == stage && State.Phase == SPhase.Won;
        }

        void BeginStage(int stage, SRole? talent, string openingRewardId = null)
        {
            int stageSeed = unchecked(adventureSeed + stage * 7919);
            var medkits = stage == 3 ? State.MedkitCount : 0;
            campaignOpening = SharedCampaign.CreateStage(stage, stageSeed, campaignDeck, talent, openingRewardId, medkits);
            LoadCampaignBattle(campaignOpening);
        }

        public void RetryCampaignStage()
        {
            if (Busy || !IsCampaign || State.Phase != SPhase.Lost || campaignOpening == null) return;
            LoadCampaignBattle(campaignOpening);
        }

        public bool CanUseCampaignMedkit(string unitId)
        {
            return !Busy && IsCampaign && State.Stage >= 2 && Stage == SharedInputStage.Idle &&
                !IsDragging && PendingCardId == null && SharedRules.CanUseMedkit(State, unitId);
        }

        public bool UseCampaignMedkit(string unitId)
        {
            if (!CanUseCampaignMedkit(unitId)) return false;
            var before = State.Clone();
            var action = new SAction { Kind = SActionKind.Medkit, ActorId = unitId };
            var plan = SharedRules.UseMedkit(State, unitId);
            if (plan == null || !plan.Valid)
            {
                Hint = plan == null ? "军需药箱无法使用。" : plan.Reason;
                Render();
                return false;
            }

            LastSummary = plan.Summary;
            Hint = plan.Summary;
            ResetInput();
            if (Board != null) StartCoroutine(PlayPlayer(before, plan, action));
            else
            {
                FinishAction();
                Render();
            }
            return true;
        }
    }
}
