using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.SharedAP
{
    public sealed partial class SharedHud
    {
        RectTransform campaignIntro, campaignScreen, campaignMedkitPanel;
        Font campaignFont;
        Text campaignIntroBody, campaignTitle, campaignBody, campaignDeckStatus;
        readonly Button[] talentChoices = new Button[3];
        readonly Button[] campaignAddChoices = new Button[2];
        Button[] campaignRemoveChoices;
        Button campaignSkipAdd, campaignConfirm, campaignRetry, campaignNew;
        Text campaignMedkitTitle, campaignMedkitHint;
        Button campaignMedkitUse;
        readonly Button[] campaignMedkitTargets = new Button[4];
        readonly SRole[] talentRoles = { SRole.Archer, SRole.Vanguard, SRole.Mage };
        readonly SCard[] addCards = { SCard.Pursuit, SCard.Dash };
        SRole? chosenTalent;
        SCard? chosenCampaignAdd, chosenCampaignRemove;
        int introRunNumber = int.MinValue;
        bool introDismissed, introCollapsed, campaignMedkitSelecting;
        int medkitSelectionStage = int.MinValue;
        Text campaignApNumber;
        static readonly Color32 CampaignPaper = new Color32(255,245,226,255);
        static readonly Color32 CampaignGreen = new Color32(53,73,66,255);
        static readonly Color32 CampaignGold = new Color32(231,200,138,255);
        static readonly Color32 CampaignPreviewPip = new Color32(196,112,68,255);

        // The review frame is 1280 × 720; the shared input canvas uses 1920 × 1080.
        static void SetCampaignRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x,-y)*1.5f;
            rect.sizeDelta = new Vector2(width,height)*1.5f;
        }

        static void SetCampaignText(Text label, float x, float y, float width, float height, int size, Color color)
        {
            SetCampaignRect(label.rectTransform,x,y,width,height);
            label.fontSize = Mathf.RoundToInt(size*1.5f);
            label.color = color;
        }

        void ApplyWatercolorHud()
        {
            var mission = (RectTransform)encounterTitle.transform.parent;
            SetCampaignRect(mission,17,15,227,65);
            mission.GetComponent<Image>().color = new Color32(36,62,56,255);
            var binding = BattleHud.Panel(mission,"Mission gilt edge",0,0,6,97.5f,new Color32(212,173,114,255));
            binding.GetComponent<Image>().raycastTarget = false;
            SetCampaignText(encounterTitle,12,5,209,32,21,CampaignPaper);
            SetCampaignText(encounterObjective,13,37,208,26,14,new Color32(240,204,160,255));
            Legacy.PartyPanel.ConfigureWatercolorLayout();
            SetCampaignRect(campaignIntro,18,283,222,82);
            SetCampaignRect(campaignMedkitPanel,18,88,222,82);
            var rolePanel = transform.Find("Shared role information/Role diagram") as RectTransform;
            if(rolePanel!=null) rolePanel.anchoredPosition = new Vector2(27,-424.5f);

            var hintPanel = (RectTransform)transform.Find("Shared hint backing");
            SetCampaignRect(hintPanel,385,12,512,35);
            hintPanel.GetComponent<Image>().color = CampaignPaper;
            SetCampaignText(operationHint,399,17,487,26,15,new Color32(56,46,43,255));
            operationHint.resizeTextForBestFit = true;
            operationHint.resizeTextMinSize = 16;
            operationHint.resizeTextMaxSize = 23;
            operationHint.verticalOverflow = VerticalWrapMode.Truncate;

            SetCampaignRect(apRow,220,530,593,33);
            apRow.GetComponent<Image>().color = new Color32(37,62,57,255);
            apRow.GetComponent<Image>().raycastTarget = false;
            SetCampaignText(apText,12,6,72,23,15,CampaignPaper);
            campaignApNumber = BattleHud.Label(apRow,"Available shared AP",330,3,96,42,23,CampaignPaper,campaignFont);
            campaignApNumber.verticalOverflow = VerticalWrapMode.Overflow;
            campaignApNumber.alignment = TextAnchor.MiddleLeft;
            for(int i=0;i<apPips.Length;i++)
                SetCampaignRect(apPips[i].rectTransform,86+i*20,10,14,13);
            SetCampaignText(apPreview,276,6,156,24,13,CampaignPaper);
            apPreview.resizeTextForBestFit=true;
            apPreview.resizeTextMinSize=14;
            apPreview.resizeTextMaxSize=20;
            var turnSlip = (RectTransform)statusText.transform.parent;
            SetCampaignRect(turnSlip,666,530,147,33);
            turnSlip.GetComponent<Image>().color = Color.clear;
            SetCampaignText(statusText,2,6,145,25,15,CampaignPaper);
            statusText.resizeTextForBestFit=true;
            statusText.resizeTextMinSize=15;
            statusText.resizeTextMaxSize=21;

            SetCampaignRect(Legacy.HandRoot,221,570,817,137);
            hand.WatercolorCampaign = true;
            SetCampaignButton(confirm,606,new Color32(112,63,50,255));
            var buttonGlint = BattleHud.Panel(confirm.transform,"Gilt upper edge",0,0,273,4.5f,new Color32(206,172,119,255));
            buttonGlint.GetComponent<Image>().raycastTarget = false;
            SetCampaignButton(cancel,661,CampaignGreen);
        }

        static void SetCampaignButton(Button button,int top,Color fill)
        {
            var rect=(RectTransform)button.transform;
            SetCampaignRect(rect,1071,top,182,50);
            button.targetGraphic.color=fill;
            foreach(Transform child in rect)
                if(child.name.EndsWith("border",StringComparison.Ordinal)) child.gameObject.SetActive(false);
            var label=button.GetComponentInChildren<Text>(true);
            SetCampaignText(label,3,2,175,44,21,CampaignPaper);
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=19;
            label.resizeTextMaxSize=32;
        }

        void BuildCampaignUi(RectTransform root, Font font)
        {
            campaignFont = font;
            campaignIntro = BattleHud.Panel(root, "Campaign operation note", 24, 410, 332, 122, SharedPaper.Paper, SharedPaper.Edge);
            BattleHud.Label(campaignIntro, "Campaign note title", 12, 7, 308, 24, 15, SharedPaper.Green, font).text = "路口交锋 · 操作提示";
            campaignIntroBody = BattleHud.Label(campaignIntro, "Campaign note copy", 12, 31, 308, 42, 13, SharedPaper.Ink, font);
            campaignIntroBody.text = "免费短步与普攻由队员执行。拖牌到队员看效果，再选目标或落点；全队共用 6 AP。";
            campaignIntroBody.verticalOverflow = VerticalWrapMode.Overflow;
            var collapse = BattleHud.ButtonAt(campaignIntro, "收起提示", 12, 76, 144, 38, font, () =>
            {
                introCollapsed = !introCollapsed;
                RenderCampaignUi();
            });
            var skipIntro = BattleHud.ButtonAt(campaignIntro, "跳过说明", 164, 76, 156, 38, font, () =>
            {
                introDismissed = true;
                RenderCampaignUi();
            }, true);
            // The operation note is informational: it never captures or gates board input.
            foreach (var graphic in campaignIntro.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            foreach (var button in campaignIntro.GetComponentsInChildren<Button>()) button.GetComponent<Image>().raycastTarget = true;
            collapse.interactable = true;
            skipIntro.interactable = true;

            campaignMedkitPanel = BattleHud.Panel(root, "Campaign medkit panel", 24, 410, 332, 122, SharedPaper.Paper, SharedPaper.Edge);
            campaignMedkitTitle = BattleHud.Label(campaignMedkitPanel, "Campaign medkit title", 12, 7, 308, 24, 15, SharedPaper.Green, font);
            campaignMedkitHint = BattleHud.Label(campaignMedkitPanel, "Campaign medkit instructions", 12, 31, 308, 40, 13, SharedPaper.Ink, font);
            campaignMedkitHint.verticalOverflow = VerticalWrapMode.Overflow;
            campaignMedkitUse = BattleHud.ButtonAt(campaignMedkitPanel, "军需药箱", 12, 76, 308, 38, font, ToggleCampaignMedkitSelection);
            campaignMedkitUse.GetComponentInChildren<Text>().text = "使用军需药箱";
            for (int i = 0; i < campaignMedkitTargets.Length; i++)
            {
                int index = i;
                campaignMedkitTargets[i] = BattleHud.ButtonAt(campaignMedkitPanel, "Medkit target slot " + i,
                    12, 74 + i * 38, 308, 34, font, () => UseCampaignMedkitTarget(index));
            }
            campaignMedkitPanel.gameObject.SetActive(false);

            campaignScreen = BattleHud.Panel(root, "Campaign intermission", 460, 116, 1000, 824, SharedPaper.Paper, SharedPaper.Edge);
            campaignTitle = BattleHud.Label(campaignScreen, "Campaign screen title", 34, 22, 932, 54, 32, SharedPaper.Green, font);
            campaignBody = BattleHud.Label(campaignScreen, "Campaign screen details", 34, 82, 932, 92, 19, SharedPaper.Ink, font);
            campaignBody.verticalOverflow = VerticalWrapMode.Overflow;

            for (int i = 0; i < talentChoices.Length; i++)
            {
                int index = i;
                talentChoices[i] = CampaignChoice(campaignScreen, "Talent choice " + i, 34, 184 + i * 154, 932, 136,
                    TalentChoiceName(talentRoles[i]), SharedRoleInfo.TalentShort(talentRoles[i]), () => SelectCampaignTalent(index));
            }

            for (int i = 0; i < campaignAddChoices.Length; i++)
            {
                int index = i;
                SCard card = addCards[i];
                campaignAddChoices[i] = CampaignChoice(campaignScreen, "Add card " + card, 34 + i * 474, 190, 458, 82,
                    SharedRules.CardName(card), SharedRules.Cost(card) + " AP · " + SharedRules.CardText(card), () => ToggleCampaignAdd(index));
            }
            campaignSkipAdd = BattleHud.ButtonAt(campaignScreen, "跳过加牌", 34, 282, 220, 50, font, () =>
            {
                chosenCampaignAdd = null;
                EnsureCampaignRemovalStillAvailable();
                RenderCampaignUi();
            });
            campaignDeckStatus = BattleHud.Label(campaignScreen, "Deck edit status", 270, 286, 690, 44, 18, SharedPaper.Green, font);
            campaignDeckStatus.verticalOverflow = VerticalWrapMode.Overflow;
            var kinds = (SCard[])Enum.GetValues(typeof(SCard));
            campaignRemoveChoices = new Button[kinds.Length];
            for (int i = 0; i < campaignRemoveChoices.Length; i++)
            {
                int index = i;
                string label = i < kinds.Length ? SharedRules.CardName(kinds[i]) : string.Empty;
                campaignRemoveChoices[i] = BattleHud.ButtonAt(campaignScreen, label + " ×0",
                    34 + (i % 2) * 474, 344 + (i / 2) * 58, 458, 50, font, () => ToggleCampaignRemove(index));
            }
            campaignConfirm = BattleHud.ButtonAt(campaignScreen, "确认并出发", 664, 754, 300, 58, font, ConfirmCampaignChoice, true);

            campaignRetry = BattleHud.ButtonAt(campaignScreen, "重试本关", 34, 754, 280, 58, font, () => flow.RetryCampaignStage(), true);
            campaignNew = BattleHud.ButtonAt(campaignScreen, "新冒险", 664, 754, 300, 58, font, () => flow.StartCampaign());
            campaignIntro.gameObject.SetActive(false);
            campaignScreen.gameObject.SetActive(false);
        }

        Button CampaignChoice(RectTransform parent, string name, float x, float y, float width, float height,
            string heading, string details, Action onClick)
        {
            var panel = BattleHud.Panel(parent, name, x, y, width, height, new Color(.06f, .17f, .18f, .96f), SharedPaper.Green);
            var button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.2f, 1.17f, 1.05f);
            colors.pressedColor = new Color(.7f, .9f, .9f);
            colors.disabledColor = new Color(.35f, .4f, .4f, .5f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());
            var title = BattleHud.Label(panel, name + " title", 14, 6, width - 28, 30, 21, SharedPaper.Gold, campaignFont);
            title.text = heading;
            var body = BattleHud.Label(panel, name + " details", 14, 37, width - 28, height - 42, 16, SharedPaper.Paper, campaignFont);
            body.text = details;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            panel.GetComponent<Image>().raycastTarget = true;
            return button;
        }

        void RenderCampaignUi()
        {
            if (campaignScreen == null || flow == null || flow.State == null) return;
            bool campaign = flow.IsCampaign;
            if (!campaign)
            {
                campaignIntro.gameObject.SetActive(false);
                campaignMedkitPanel.gameObject.SetActive(false);
                campaignScreen.gameObject.SetActive(false);
                return;
            }

            if (introRunNumber != flow.CampaignRunNumber)
            {
                introRunNumber = flow.CampaignRunNumber;
                introDismissed = false;
                introCollapsed = false;
            }

            var state = flow.State;
            if (medkitSelectionStage != state.Stage)
            {
                medkitSelectionStage = state.Stage;
                campaignMedkitSelecting = false;
            }
            bool won = state.Phase == SPhase.Won;
            bool lost = state.Phase == SPhase.Lost;
            bool showIntro = state.Stage == 1 && state.Phase == SPhase.Player && !introDismissed && !flow.ShowRoleDetails;
            campaignIntro.gameObject.SetActive(showIntro);
            if (showIntro) campaignIntro.SetAsLastSibling();
            campaignIntro.sizeDelta = new Vector2(332, introCollapsed ? 58 : 122);
            campaignIntroBody.gameObject.SetActive(!introCollapsed);
            var introButtons = campaignIntro.GetComponentsInChildren<Button>(true);
            foreach (var child in introButtons) child.gameObject.SetActive(!introCollapsed || child.name == "收起提示");
            var collapseRect = introButtons.FirstOrDefault(b => b.name == "收起提示")?.transform as RectTransform;
            if (collapseRect != null) collapseRect.anchoredPosition = new Vector2(12, introCollapsed ? -7 : -76);
            if (introCollapsed)
            {
                var button = introButtons.FirstOrDefault(b => b.name == "收起提示");
                if (button != null) button.GetComponentInChildren<Text>().text = "展开说明";
            }
            else
            {
                var button = introButtons.FirstOrDefault(b => b.name == "收起提示");
                if (button != null) button.GetComponentInChildren<Text>().text = "收起提示";
            }

            RenderCampaignMedkit(state);

            bool screen = !flow.Busy && (lost || won);
            campaignScreen.gameObject.SetActive(screen);
            if (!screen) return;
            campaignScreen.SetAsLastSibling();
            int stage = state.Stage;
            campaignRetry.gameObject.SetActive(lost);
            campaignNew.gameObject.SetActive(lost || (won && stage == 3));
            campaignConfirm.gameObject.SetActive(false);
            campaignSkipAdd.gameObject.SetActive(false);
            campaignDeckStatus.gameObject.SetActive(false);
            foreach (var choice in talentChoices) choice.gameObject.SetActive(false);
            foreach (var choice in campaignAddChoices) choice.gameObject.SetActive(false);
            foreach (var choice in campaignRemoveChoices) choice.gameObject.SetActive(false);

            if (lost)
            {
                campaignTitle.text = "第 " + stage + " 关 · 挑战未完成";
                string loss = stage == 2 && state.SupplyBreachCount >= 2
                    ? "据点连续两次失守。" : "小队全员倒下。";
                campaignBody.text = flow.CampaignSummary + "\n" + CampaignObjective(stage) +
                    (stage == 2 ? "\n" + SupplyDefenseSummary(state) : string.Empty) +
                    "\n" + loss + "重试从本关开局快照重来，并保留已选本领与牌组。";
                campaignNew.GetComponentInChildren<Text>().text = "新冒险";
                return;
            }

            if (stage == 1)
            {
                campaignTitle.text = "路口交锋已通过 · 选择一项本领";
                campaignBody.text = chosenTalent.HasValue
                    ? SharedRoleInfo.TalentDetails(chosenTalent.Value) + "\n确认后生效，并持续到本轮冒险结束。"
                    : "三项本领会持续到本轮冒险结束。选定后确认；确认前可以更换。";
                for (int i = 0; i < talentChoices.Length; i++)
                {
                    talentChoices[i].gameObject.SetActive(true);
                    talentChoices[i].GetComponentInChildren<Text>().text = TalentChoiceName(talentRoles[i]) +
                        (chosenTalent == talentRoles[i] ? " · 已选" : " · 选择");
                }
                campaignConfirm.gameObject.SetActive(true);
                campaignConfirm.GetComponentInChildren<Text>().text = "确认本领并出发";
                campaignConfirm.interactable = chosenTalent.HasValue;
            }
            else if (stage == 2)
            {
                campaignTitle.text = "补给点已守住 · 突破封锁简报";
                campaignBody.text = flow.CampaignSummary + "\n" + SupplyDefenseSummary(state) +
                    "\n" + CampaignObjective(3) + " 先选一张牌加入或跳过，再删一张；确认前可更换，也可全留。";
                for (int i = 0; i < campaignAddChoices.Length; i++) campaignAddChoices[i].gameObject.SetActive(true);
                campaignSkipAdd.gameObject.SetActive(true);
                campaignDeckStatus.gameObject.SetActive(true);
                var deck = flow.CampaignDeck == null ? new List<SCard>() : flow.CampaignDeck.ToList();
                if (chosenCampaignAdd.HasValue) deck.Add(chosenCampaignAdd.Value);
                var available = deck.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
                var kinds = (SCard[])Enum.GetValues(typeof(SCard));
                for (int i = 0; i < campaignRemoveChoices.Length; i++)
                {
                    bool exists = i < kinds.Length && available.ContainsKey(kinds[i]);
                    campaignRemoveChoices[i].gameObject.SetActive(exists);
                    if (!exists) continue;
                    var choice = campaignRemoveChoices[i];
                    choice.GetComponentInChildren<Text>().text = SharedRules.CardName(kinds[i]) + " ×" + available[kinds[i]] +
                        (chosenCampaignRemove == kinds[i] ? " · 已选删除（再点取消）" : " · 删除 1 张");
                }
                for (int i = 0; i < campaignAddChoices.Length; i++)
                {
                    SCard card = addCards[i];
                    campaignAddChoices[i].GetComponentInChildren<Text>().text = SharedRules.CardName(card) +
                        (chosenCampaignAdd == card ? " · 已选加入" : " · 加入牌组");
                }
                campaignDeckStatus.text = "加入：" + (chosenCampaignAdd.HasValue ? SharedRules.CardName(chosenCampaignAdd.Value) : "跳过") +
                    "　　删除：" + (chosenCampaignRemove.HasValue ? SharedRules.CardName(chosenCampaignRemove.Value) : "不删除");
                campaignConfirm.gameObject.SetActive(true);
                campaignConfirm.GetComponentInChildren<Text>().text = "确认牌组并出发";
                campaignConfirm.interactable = true;
            }
            else
            {
                campaignTitle.text = "突破封锁完成 · 冒险总结";
                campaignBody.text = flow.CampaignSummary + "\n三关结束。本次的本领、牌组选择与剩余军需药箱 " +
                    flow.CampaignMedkitCount + " 个已经记录在冒险总结中。";
                campaignNew.GetComponentInChildren<Text>().text = "开始新冒险";
            }
        }

        void RenderCampaignMedkit(SState state)
        {
            bool visible = state.Stage >= 2 && state.Stage <= 3 && flow.CampaignMedkitCount > 0 &&
                state.Phase == SPhase.Player;
            campaignMedkitPanel.gameObject.SetActive(visible);
            if (!visible)
            {
                campaignMedkitSelecting = false;
                return;
            }
            bool inputReady = !flow.Busy && !flow.IsDragging && flow.Stage == SharedInputStage.Idle &&
                string.IsNullOrEmpty(flow.PendingCardId);
            if (!inputReady) campaignMedkitSelecting = false;
            bool canUse = inputReady;
            campaignMedkitTitle.text = "军需药箱 ×" + flow.CampaignMedkitCount;
            campaignMedkitHint.text = campaignMedkitSelecting
                ? "选择一名受伤且存活的队员；取消不消耗药箱。"
                : "回复一名队员 3 生命，可留到下一关。";
            campaignMedkitUse.gameObject.SetActive(!campaignMedkitSelecting);
            campaignMedkitUse.interactable = canUse && flow.CampaignMedkitCount > 0 &&
                state.Units.Any(unit => flow.CanUseCampaignMedkit(unit.Id));
            campaignMedkitUse.GetComponentInChildren<Text>().text = !canUse
                ? "当前行动完成后可用" : campaignMedkitUse.interactable ? "选择受伤队员使用" : "暂无可治疗的受伤队员";

            var injured = state.Units.Where(unit => flow.CanUseCampaignMedkit(unit.Id)).ToList();
            for (int i = 0; i < campaignMedkitTargets.Length; i++)
            {
                var button = campaignMedkitTargets[i];
                if (i < injured.Count)
                {
                    var unit = injured[i];
                    button.gameObject.SetActive(campaignMedkitSelecting);
                    button.name = "Medkit target " + unit.Id;
                    button.GetComponentInChildren<Text>().text = unit.Name + " · " + unit.Hp + "/" + unit.MaxHp + " 生命";
                    button.interactable = canUse;
                }
                else button.gameObject.SetActive(false);
            }
            if (campaignApNumber != null)
                SetCampaignRect(campaignMedkitPanel,18,88,222,campaignMedkitSelecting?160:82);
            else campaignMedkitPanel.sizeDelta = new Vector2(332,campaignMedkitSelecting?240:122);
            if (campaignMedkitSelecting)
            {
                var cancel = campaignMedkitTargets[campaignMedkitTargets.Length - 1];
                cancel.gameObject.SetActive(true);
                cancel.name = "取消";
                cancel.GetComponentInChildren<Text>().text = "取消";
                cancel.interactable = canUse;
            }
        }

        void ToggleCampaignMedkitSelection()
        {
            if (flow == null || flow.State == null || flow.CampaignMedkitCount <= 0 ||
                flow.State.Phase != SPhase.Player || flow.Busy) return;
            campaignMedkitSelecting = true;
            RenderCampaignUi();
        }

        void UseCampaignMedkitTarget(int index)
        {
            if (index == campaignMedkitTargets.Length - 1)
            {
                campaignMedkitSelecting = false;
                RenderCampaignUi();
                return;
            }
            var injured = flow.State.Units.Where(unit => flow.CanUseCampaignMedkit(unit.Id)).ToList();
            if (index < 0 || index >= injured.Count) return;
            if (flow.UseCampaignMedkit(injured[index].Id)) campaignMedkitSelecting = false;
            RenderCampaignUi();
        }

        string SupplyDefenseSummary(SState state)
        {
            string point = state.SupplyPoint.HasValue ? SharedRules.Coord(state.SupplyPoint.Value) : "补给点";
            string objective = "夺点顺序不限；清光守军并让队员占据 " + point + "。";
            if (!state.CounterattackStarted) return objective + " 占点后会预告援军入口。";
            if (state.SupplyBreachCount > 0)
                return "据点告急：敌军已连续 " + state.SupplyBreachCount + " 个敌方回合占据 " + point + "。下一次失守判定前推开或击倒占点者。";
            if (!state.ReinforcementsEntered)
            {
                var incoming = SharedRules.ReinforcementPreview(state);
                string entries = string.Join("、", incoming.Select(unit => SharedRules.Coord(unit.Position)));
                return "已夺点并获得军需药箱 ×" + flow.CampaignMedkitCount + "；" + point + " 需要防守。援军入口：" +
                    (string.IsNullOrEmpty(entries) ? "等待入场" : entries) + "。完整布防回合结束后入场并行动。";
            }
            int remaining = state.Units.Count(unit => !unit.Player && unit.Alive &&
                (unit.Id == "light1" || unit.Id == "assault1" || unit.Id == "crossbow2"));
            bool playerAtPoint = state.SupplyPoint.HasValue && state.UnitAt(state.SupplyPoint.Value)?.Player == true;
            return "援军已全部到场；剩余 " + remaining + " 名。" +
                (playerAtPoint ? "我方仍守在点上。" : "清除援军后让队员回到 " + point + " 收尾。") +
                "共击倒三名援军并由我方占点即可胜利。";
        }


        void SelectCampaignTalent(int index)
        {
            if (index < 0 || index >= talentRoles.Length) return;
            chosenTalent = chosenTalent == talentRoles[index] ? (SRole?)null : talentRoles[index];
            RenderCampaignUi();
        }

        void ToggleCampaignAdd(int index)
        {
            if (index < 0 || index >= addCards.Length) return;
            SCard card = addCards[index];
            chosenCampaignAdd = chosenCampaignAdd == card ? (SCard?)null : card;
            EnsureCampaignRemovalStillAvailable();
            RenderCampaignUi();
        }

        void EnsureCampaignRemovalStillAvailable()
        {
            if (!chosenCampaignRemove.HasValue || flow == null || flow.CampaignDeck == null) return;
            bool available = flow.CampaignDeck.Any(card => card == chosenCampaignRemove.Value) ||
                chosenCampaignAdd == chosenCampaignRemove;
            if (!available) chosenCampaignRemove = null;
        }

        void ToggleCampaignRemove(int index)
        {
            var kinds = (SCard[])Enum.GetValues(typeof(SCard));
            if (index < 0 || index >= kinds.Length) return;
            chosenCampaignRemove = chosenCampaignRemove == kinds[index] ? (SCard?)null : kinds[index];
            RenderCampaignUi();
        }

        void ConfirmCampaignChoice()
        {
            if (flow.State.Stage == 1 && chosenTalent.HasValue)
            {
                flow.ChooseTalent(chosenTalent.Value);
                chosenTalent = null;
                return;
            }
            if (flow.State.Stage == 2)
            {
                EnsureCampaignRemovalStillAvailable();
                flow.ChooseDeck(chosenCampaignAdd, chosenCampaignRemove);
                chosenCampaignAdd = null;
                chosenCampaignRemove = null;
            }
        }

        static string TalentChoiceName(SRole role)
        {
            return role == SRole.Archer ? "射手 · " + SharedRoleInfo.TalentName(role) :
                role == SRole.Vanguard ? "先锋 · " + SharedRoleInfo.TalentName(role) :
                "术师 · " + SharedRoleInfo.TalentName(role);
        }

        string CampaignObjective(int stage)
        {
            if (stage == 1) return "目标：击败巡兵 C4 与弩手 E4。";
            if (stage == 2)
            {
                string point = flow != null && flow.State != null && flow.State.SupplyPoint.HasValue
                    ? SharedRules.Coord(flow.State.SupplyPoint.Value) : "补给点";
                return "目标：清光三名守军并由队员占据 " + point + "，随后守住反攻。";
            }
            return "首领 D2：12 生命、最多移动 2 格；巡兵 C4、弩手 E4。击败首领即胜；清理侧翼可创造击倒返 AP 的机会。";
        }
    }
}
