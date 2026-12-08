using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Warm watercolor HUD for Dual-Track PvE:
    /// - Simplified 3-line plain-Chinese Unit/Enemy/Prop Info Card + 5x5 range grid
    /// - 5-Crystal Command Energy (⚡) bar + flying energy orb animation
    /// - One-step card hand with gesture tags & golden combo highlight
    /// - Stage 1 -> Stage 2 Three-Choose-One Card Reward modal & Stage 2 Victory/Retry modal
    /// </summary>
    public sealed class DualTrackHud : MonoBehaviour
    {
        static readonly Color32 WarmPaper = new Color32(255, 245, 226, 255);
        static readonly Color32 PineDark = new Color32(36, 62, 56, 255);
        static readonly Color32 GoldBright = new Color32(236, 194, 98, 255);
        static readonly Color32 GoldPreviewCost = new Color32(204, 108, 58, 255);
        static readonly Color32 JadeGain = new Color32(72, 208, 146, 255);
        static readonly Color32 InkDark = new Color32(46, 38, 34, 255);

        private DualTrackController flow;
        private Font font;
        private CanvasScaler scaler;
        public BattleHud Legacy { get; private set; }
        public CardHandView Hand { get; private set; }
        public DualTrackTutorialOverlay TutorialOverlay { get; private set; }
        public DualTrackTitleOverlay TitleOverlay { get; private set; }

        private Text missionTitle, missionSubtitle;
        private RectTransform hintBanner;
        private Text hintLabel;

        // Redesigned Action Switcher & Clean Inspect Card (Left sidebar)
        private RectTransform infoCard, heroActionRoot, inspectRoot, passiveBox;
        private Text infoTitle, infoStats;
        private Image movePillBg, actPillBg;
        private Text movePillText, actPillText;
        private Button basicCardBtn, skillCardBtn;
        private Image basicCardBg, basicCardBorder, skillCardBg, skillCardBorder;
        private RectTransform basicLockOverlay;
        private Text basicRadioText, basicTitleText, basicRangeText, basicNoteText;
        private Text skillRadioText, skillTitleText, skillRangeText, skillNoteText;
        private Image basicRangeBg, skillRangeBg;
        private readonly Image[] basicBadgeBgs = new Image[3];
        private readonly Text[] basicBadgeTexts = new Text[3];
        private readonly Image[] skillBadgeBgs = new Image[3];
        private readonly Text[] skillBadgeTexts = new Text[3];
        private Image orBadgeBg;
        private Text orBadgeText, passiveText, passiveProgress;
        private readonly Image[] inspectBadgeBgs = new Image[3];
        private readonly Text[] inspectBadgeTexts = new Text[3];
        private Text inspectLine1, inspectLine2;

        // Bottom Energy & Deck Bar
        private RectTransform energyBar, handContainer, roundStatusPanel, cameraHintPill;
        private CanvasGroup energyBarCg;
        private bool wasHandVisible, wasEnergyVisible;
        private readonly Vector2 handRestPos = new Vector2(392, -852);
        private readonly Vector2 energyRestPos = new Vector2(392, -792);
        private Text energyTitle, energyCountText, energyDeltaText, deckCountText, roundStatusText;
        private readonly Image[] energyPips = new Image[DState.MaxEnergy];

        private Button endTurnBtn, cancelBtn, skipTutorialBtn;

        // Intermission / Settlement Screen & Stage 2 Unlock Popup
        private RectTransform modalScreen, unlockPopup;
        private RectTransform cutInBanner;
        private CanvasGroup cutInCg;
        private Text cutInTitle, cutInSub;
        private Image cutInLeftPortrait, cutInRightPortrait;
        private Text modalTitle, modalSubtitle;
        private readonly Button[] rewardButtons = new Button[3];
        private readonly Text[] rewardTitles = new Text[3];
        private readonly Text[] rewardTags = new Text[3];
        private readonly Text[] rewardBodies = new Text[3];
        private Button confirmRewardBtn, retryBtn, restartBtn, replayStage2RewardBtn;
        private DCard? selectedReward;

        private string lastHandSignature;
        private bool rebuildingHand;
        private bool queuedDragCancel;

        void LateUpdate()
        {
            if (queuedDragCancel)
            {
                queuedDragCancel = false;
                if (flow != null && flow.isActiveAndEnabled && !rebuildingHand)
                    flow.OnCardDragCancelled();
            }
        }

        public void Build(DualTrackController owner)
        {
            flow = owner;
            font = owner.UiFont != null ? owner.UiFont : Resources.GetBuiltinResource<Font>("Arial.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();

            var root = (RectTransform)transform;

            // Reuse PartyPanelView for consistent character portraits & HP bars
            Legacy = gameObject.AddComponent<BattleHud>();
            Legacy.Build(root, font);
            Legacy.ConfigureParty(owner.UnitSprites);
            Legacy.SelectUnit = flow.SelectPartyUnit;
            Legacy.DeploymentRoot.gameObject.SetActive(false);
            Legacy.PreviewRoot.gameObject.SetActive(false);
            Legacy.ActionMenu.gameObject.SetActive(false);
            Legacy.End.gameObject.SetActive(false);
            Legacy.Exchange.gameObject.SetActive(false);
            Legacy.Header.gameObject.SetActive(false);
            foreach (var name in new[] { "Top rail", "Hint backing", "Active growth", "Intent panel", "Current acting unit", "Target preview", "Piece action menu", "Deploy controls" })
                Legacy.transform.Find(name)?.gameObject.SetActive(false);

            Legacy.PartyPanel.transform.SetParent(root, false);
            Legacy.PartyPanel.ConfigureWatercolorLayout();

            // Hand View
            handContainer = Legacy.HandRoot;
            handContainer.SetParent(root, false);
            handContainer.anchorMin = handContainer.anchorMax = new Vector2(0, 1);
            handContainer.pivot = new Vector2(0, 1);
            handContainer.anchoredPosition = new Vector2(392, -852);
            handContainer.sizeDelta = new Vector2(1188, 206);
            handContainer.GetComponent<Image>().color = Color.clear;
            handContainer.GetComponent<Image>().raycastTarget = false;

            Hand = gameObject.AddComponent<CardHandView>();
            Hand.Build(handContainer, font, owner.UnitSprites);
            Hand.WatercolorCampaign = true;
            Hand.CostSuffix = " 能量";
            Hand.Selected = flow.OnCardClicked;
            Hand.DragStarted = flow.OnCardBeginDrag;
            Hand.CanDrop = flow.CanCardDropAtScreen;
            Hand.Dropped = (id, pos) => flow.OnCardDroppedAtScreen(pos);
            Hand.DragCancelled = id => { if (!rebuildingHand) queuedDragCancel = true; };
            Hand.SharedDragSummary = () => flow.DragGhostSummary;

            BuildMissionAndInfoSidebar(root);
            BuildTopHintAndBottomControls(root);
            BuildModalScreen(root);
            BuildStage2UnlockPopup(root);
            BuildCrossPincerCutIn(root);

            TutorialOverlay = gameObject.AddComponent<DualTrackTutorialOverlay>();
            TutorialOverlay.Build(flow, this, font);

            TitleOverlay = gameObject.AddComponent<DualTrackTitleOverlay>();
            TitleOverlay.Build(flow, root, font);
        }

        void BuildMissionAndInfoSidebar(RectTransform root)
        {
            var mission = BattleHud.Panel(root, "Mission Plaque", 26, 18, 348, 108, PineDark);
            mission.GetComponent<Image>().raycastTarget = false;
            var gilt = BattleHud.Panel(mission, "Gilt Edge", 0, 0, 8, 108, new Color32(216, 176, 112, 255));
            gilt.GetComponent<Image>().raycastTarget = false;

            missionTitle = BattleHud.Label(mission, "Mission Title", 18, 6, 316, 42, 26, WarmPaper, font);
            missionTitle.verticalOverflow = VerticalWrapMode.Overflow;
            missionSubtitle = BattleHud.Label(mission, "Mission Goal", 18, 50, 318, 52, 16, new Color32(242, 206, 162, 255), font);
            missionSubtitle.verticalOverflow = VerticalWrapMode.Overflow;

            // Redesigned Bottom-Left Action Switcher Card (No 5x5 grid, no prose wall!)
            infoCard = BattleHud.Panel(root, "Action Switcher Card", 26, 420, 348, 476, WarmPaper, new Color32(204, 176, 130, 255));
            infoCard.GetComponent<Image>().raycastTarget = true;
            var headerBar = BattleHud.Panel(infoCard, "Info Header", 0, 0, 348, 48, PineDark);
            headerBar.GetComponent<Image>().raycastTarget = false;
            infoTitle = BattleHud.Label(headerBar, "Info Title", 14, 7, 194, 34, 21, WarmPaper, font);
            infoTitle.raycastTarget = false;
            infoStats = BattleHud.Label(headerBar, "Info Stats", 206, 9, 128, 30, 16, GoldBright, font);
            infoStats.alignment = TextAnchor.MiddleRight;
            infoStats.raycastTarget = false;

            // --- Hero Action Switcher Body ---
            heroActionRoot = BattleHud.Rect(infoCard, "Hero Action Body", 0, 48, 348, 428);

            // Row 1: Dual Status Pills (Move + Attack)
            var mvPill = BattleHud.Panel(heroActionRoot, "Move Pill", 12, 10, 158, 30, new Color32(29, 111, 138, 255));
            movePillBg = mvPill.GetComponent<Image>();
            movePillBg.raycastTarget = false;
            movePillText = BattleHud.Label(mvPill, "Move Pill Text", 6, 3, 146, 24, 15, new Color32(236, 249, 255, 255), font);
            movePillText.alignment = TextAnchor.MiddleCenter;
            movePillText.raycastTarget = false;

            var atkPill = BattleHud.Panel(heroActionRoot, "Act Pill", 178, 10, 158, 30, new Color32(158, 90, 26, 255));
            actPillBg = atkPill.GetComponent<Image>();
            actPillBg.raycastTarget = false;
            actPillText = BattleHud.Label(atkPill, "Act Pill Text", 6, 3, 146, 24, 15, new Color32(255, 244, 220, 255), font);
            actPillText.alignment = TextAnchor.MiddleCenter;
            actPillText.raycastTarget = false;

            // Row 2: Basic Attack Radio Card (+ Stage 1 Metallic Padlock Overlay!)
            BuildActionOptionCard(heroActionRoot, "Basic Attack Card", 12, 48, () => flow.SetSelectedAttackMode(DAttackMode.Basic),
                out basicCardBtn, out basicCardBg, out basicCardBorder, out basicRadioText, out basicTitleText,
                out basicRangeBg, out basicRangeText, basicBadgeBgs, basicBadgeTexts, out basicNoteText);
            basicLockOverlay = BuildBasicLockOverlay(basicCardBg.rectTransform);

            // Row 3: Center "OR / 二选一" Divider Badge
            var divLine = BattleHud.Panel(heroActionRoot, "Or Line", 16, 185, 316, 2, new Color32(214, 192, 156, 255));
            divLine.GetComponent<Image>().raycastTarget = false;
            var orPill = BattleHud.Panel(heroActionRoot, "Or Pill", 44, 174, 260, 24, new Color32(233, 218, 192, 255));
            orBadgeBg = orPill.GetComponent<Image>();
            orBadgeBg.raycastTarget = false;
            orBadgeText = BattleHud.Label(orPill, "Or Text", 4, 2, 252, 20, 13, new Color32(90, 70, 52, 255), font);
            orBadgeText.alignment = TextAnchor.MiddleCenter;
            orBadgeText.raycastTarget = false;

            // Row 4: Tactical Skill Radio Card
            BuildActionOptionCard(heroActionRoot, "Skill Attack Card", 12, 206, () => flow.SetSelectedAttackMode(DAttackMode.Skill),
                out skillCardBtn, out skillCardBg, out skillCardBorder, out skillRadioText, out skillTitleText,
                out skillRangeBg, out skillRangeText, skillBadgeBgs, skillBadgeTexts, out skillNoteText);

            // Row 5: Prominent Core Passive Highlight Box (F15: clear badge + full trigger tag + 2-line rule!)
            passiveBox = BattleHud.Panel(heroActionRoot, "Core Passive Box", 12, 338, 324, 78,
                new Color32(248, 236, 204, 255), new Color32(214, 146, 36, 255));
            passiveBox.GetComponent<Image>().raycastTarget = false;
            var passiveBadge = BattleHud.Panel(passiveBox, "Passive Badge", 8, 6, 108, 24, new Color32(28, 96, 74, 255));
            passiveBadge.GetComponent<Image>().raycastTarget = false;
            var passiveBadgeTxt = BattleHud.Label(passiveBadge, "Badge Text", 4, 2, 100, 20, 13, new Color32(255, 244, 204, 255), font);
            passiveBadgeTxt.alignment = TextAnchor.MiddleCenter;
            passiveBadgeTxt.text = "★ 核心被动";
            passiveBadgeTxt.raycastTarget = false;

            passiveProgress = BattleHud.Label(passiveBox, "Passive Progress", 122, 6, 194, 24, 13, new Color32(158, 84, 16, 255), font);
            passiveProgress.alignment = TextAnchor.MiddleRight;
            passiveProgress.raycastTarget = false;

            passiveText = BattleHud.Label(passiveBox, "Passive Copy", 10, 32, 304, 42, 14, new Color32(34, 46, 38, 255), font);
            passiveText.verticalOverflow = VerticalWrapMode.Overflow;
            passiveText.raycastTarget = false;

            // --- Enemy / Prop Clean Inspect Body (No 5x5 grid!) ---
            inspectRoot = BattleHud.Rect(infoCard, "Clean Inspect Body", 0, 48, 348, 250);
            for (int i = 0; i < 3; i++)
            {
                var badge = BattleHud.Panel(inspectRoot, "Inspect Badge " + i, 12 + i * 108, 14, 102, 30, new Color32(229, 213, 183, 255));
                inspectBadgeBgs[i] = badge.GetComponent<Image>();
                inspectBadgeBgs[i].raycastTarget = false;
                inspectBadgeTexts[i] = BattleHud.Label(badge, "Text", 4, 3, 94, 24, 14, InkDark, font);
                inspectBadgeTexts[i].alignment = TextAnchor.MiddleCenter;
                inspectBadgeTexts[i].resizeTextForBestFit = true;
                inspectBadgeTexts[i].resizeTextMinSize = 11;
                inspectBadgeTexts[i].resizeTextMaxSize = 14;
                inspectBadgeTexts[i].raycastTarget = false;
            }
            var inspectBox = BattleHud.Panel(inspectRoot, "Inspect Box", 12, 56, 324, 176, new Color32(245, 232, 206, 255));
            inspectBox.GetComponent<Image>().raycastTarget = false;
            inspectLine1 = BattleHud.Label(inspectBox, "Inspect Line 1", 12, 10, 300, 74, 16, InkDark, font);
            inspectLine1.verticalOverflow = VerticalWrapMode.Overflow;
            inspectLine1.raycastTarget = false;
            inspectLine2 = BattleHud.Label(inspectBox, "Inspect Line 2", 12, 92, 300, 76, 16, new Color32(138, 42, 32, 255), font);
            inspectLine2.verticalOverflow = VerticalWrapMode.Overflow;
            inspectLine2.raycastTarget = false;
        }

        void BuildActionOptionCard(
            RectTransform parent, string name, float x, float y, Action onClick,
            out Button button, out Image bgImg, out Image borderImg,
            out Text radioLbl, out Text titleLbl, out Image rangeBg, out Text rangeLbl,
            Image[] badgeBgs, Text[] badgeLbls, out Text noteLbl)
        {
            var outer = BattleHud.Panel(parent, name + " Frame", x, y, 324, 120, new Color32(215, 193, 157, 255));
            borderImg = outer.GetComponent<Image>();
            borderImg.raycastTarget = false;

            var inner = BattleHud.Panel(outer, name, 3, 3, 318, 114, Color.white);
            bgImg = inner.GetComponent<Image>();
            bgImg.raycastTarget = true;
            button = inner.gameObject.AddComponent<Button>();
            button.targetGraphic = bgImg;
            button.onClick.AddListener(() => onClick?.Invoke());

            radioLbl = BattleHud.Label(inner, "Radio", 10, 8, 56, 26, 13, new Color32(194, 65, 12, 255), font);
            radioLbl.raycastTarget = false;
            titleLbl = BattleHud.Label(inner, "Title", 66, 6, 158, 28, 18, InkDark, font);
            titleLbl.raycastTarget = false;

            var rng = BattleHud.Panel(inner, "Range Pill", 226, 8, 82, 24, new Color32(253, 232, 208, 255));
            rangeBg = rng.GetComponent<Image>();
            rangeBg.raycastTarget = false;
            rangeLbl = BattleHud.Label(rng, "Range Text", 3, 2, 76, 20, 13, new Color32(90, 62, 40, 255), font);
            rangeLbl.alignment = TextAnchor.MiddleCenter;
            rangeLbl.resizeTextForBestFit = true;
            rangeLbl.resizeTextMinSize = 11;
            rangeLbl.resizeTextMaxSize = 13;
            rangeLbl.raycastTarget = false;

            for (int i = 0; i < 3; i++)
            {
                var b = BattleHud.Panel(inner, "Badge " + i, 10 + i * 100, 42, 94, 28, new Color32(201, 59, 43, 255));
                badgeBgs[i] = b.GetComponent<Image>();
                badgeBgs[i].raycastTarget = false;
                badgeLbls[i] = BattleHud.Label(b, "Text", 4, 2, 86, 24, 14, Color.white, font);
                badgeLbls[i].alignment = TextAnchor.MiddleCenter;
                badgeLbls[i].resizeTextForBestFit = true;
                badgeLbls[i].resizeTextMinSize = 11;
                badgeLbls[i].resizeTextMaxSize = 14;
                badgeLbls[i].raycastTarget = false;
            }

            noteLbl = BattleHud.Label(inner, "Note", 10, 72, 298, 38, 13, new Color32(78, 66, 56, 255), font);
            noteLbl.verticalOverflow = VerticalWrapMode.Overflow;
            noteLbl.raycastTarget = false;
        }

        RectTransform BuildBasicLockOverlay(RectTransform parent)
        {
            var ov = BattleHud.Panel(parent, "Basic Lock Overlay", 0, 0, 318, 114, new Color32(44, 50, 48, 246));
            ov.GetComponent<Image>().raycastTarget = true;

            // Pure-UI Metallic Padlock Icon (zero font-emoji dependency!)
            var iconHost = BattleHud.Rect(ov, "Padlock Icon", 22, 26, 48, 56);
            Color32 metalLight = new Color32(230, 206, 146, 255);
            Color32 metalBody = new Color32(204, 174, 108, 255);
            Color32 keyholeDark = new Color32(42, 46, 44, 255);
            // U-shaped shackle
            BattleHud.Panel(iconHost, "Shackle Top", 12, 2, 24, 6, metalLight).GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(iconHost, "Shackle Left", 12, 8, 6, 16, metalLight).GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(iconHost, "Shackle Right", 30, 8, 6, 16, metalLight).GetComponent<Image>().raycastTarget = false;
            // Lock body + keyhole
            var body = BattleHud.Panel(iconHost, "Lock Body", 6, 22, 36, 30, metalBody, new Color32(246, 228, 176, 255));
            body.GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(body, "Keyhole Top", 14, 7, 8, 8, keyholeDark).GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(body, "Keyhole Stem", 16, 14, 4, 9, keyholeDark).GetComponent<Image>().raycastTarget = false;

            var lockTitle = BattleHud.Label(ov, "Lock Title", 82, 26, 224, 30, 18, GoldBright, font);
            lockTitle.text = "普通攻击 · 暂未解锁";
            lockTitle.raycastTarget = false;
            var lockSub = BattleHud.Label(ov, "Lock Sub", 82, 58, 224, 32, 14, WarmPaper, font);
            lockSub.text = "第 2 关解锁【普攻 / 战技】切换";
            lockSub.raycastTarget = false;

            ov.gameObject.SetActive(false);
            return ov;
        }

        void BuildStage2UnlockPopup(RectTransform root)
        {
            unlockPopup = BattleHud.Panel(root, "Stage 2 Unlock Popup", 440, 220, 1040, 560, WarmPaper, GoldBright);
            var hdr = BattleHud.Panel(unlockPopup, "Header", 0, 0, 1040, 84, PineDark);
            hdr.GetComponent<Image>().raycastTarget = false;
            var hTxt = BattleHud.Label(hdr, "Title", 32, 16, 976, 52, 32, GoldBright, font);
            hTxt.text = "小队战术进阶 · 解锁【普攻 / 战技】二选一！";
            hTxt.alignment = TextAnchor.MiddleCenter;

            var sub = BattleHud.Label(unlockPopup, "Sub", 40, 104, 960, 58, 20, InkDark, font);
            sub.text = "普通攻击的锁头已解开！面对高难第 2 关，每回合点左下角卡片（或按 Tab 键）即可自由切换：";
            sub.alignment = TextAnchor.MiddleCenter;
            sub.verticalOverflow = VerticalWrapMode.Overflow;

            var specs = new (string Name, string Basic, string Tip)[]
            {
                ("先锋 · 新解锁【重斩】", "近身 1格 · 4 伤害 · 不推人", "稳砍高伤收割，不再把包围好的敌人推跑！"),
                ("射手 · 新解锁【速射】", "射程 3格 · 3 伤害 · 走步可用", "走位躲避伤害后，依然能稳稳射出 3 伤！"),
                ("术师 · 新解锁【星弹】", "射程 2格 · 3 伤害 · 引爆星痕", "残局单体高伤，更能亲手点爆敌方【星痕】！")
            };
            for (int i = 0; i < specs.Length; i++)
            {
                var box = BattleHud.Panel(unlockPopup, "Unlock Hero " + i, 36 + i * 330, 180, 308, 244, new Color32(36, 62, 56, 255), GoldBright);
                box.GetComponent<Image>().raycastTarget = false;
                var nLbl = BattleHud.Label(box, "Name", 16, 18, 276, 38, 22, GoldBright, font);
                nLbl.text = specs[i].Name;
                var bLbl = BattleHud.Label(box, "Basic", 16, 68, 276, 44, 17, JadeGain, font);
                bLbl.text = specs[i].Basic;
                var tLbl = BattleHud.Label(box, "Tip", 16, 126, 276, 96, 18, WarmPaper, font);
                tLbl.text = specs[i].Tip;
                tLbl.verticalOverflow = VerticalWrapMode.Overflow;
                foreach (var g in box.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }

            var okBtn = BattleHud.ButtonAt(unlockPopup, "太棒了，开始第 2 关！", 330, 456, 380, 72, font, () => flow.DismissStage2BasicUnlockPopup(), true);
            StyleMainButton(okBtn, new Color32(118, 62, 48, 255));
            unlockPopup.gameObject.SetActive(false);
        }

        void BuildTopHintAndBottomControls(RectTransform root)
        {
            hintBanner = BattleHud.Panel(root, "Top Operation Banner", 540, 18, 880, 56, WarmPaper, new Color32(214, 186, 138, 255));
            hintBanner.GetComponent<Image>().raycastTarget = false;
            hintLabel = BattleHud.Label(hintBanner, "Hint Text", 20, 8, 840, 40, 21, InkDark, font);
            hintLabel.alignment = TextAnchor.MiddleCenter;
            hintLabel.resizeTextForBestFit = true;
            hintLabel.resizeTextMinSize = 16;
            hintLabel.resizeTextMaxSize = 22;

            // F11: Permanent subtle top-right camera control hint pill (non-blocking)
            cameraHintPill = BattleHud.Panel(root, "Camera Hint Pill", 1510, 18, 384, 42, new Color32(28, 38, 35, 186), new Color32(216, 176, 112, 160));
            cameraHintPill.GetComponent<Image>().raycastTarget = false;
            var camLbl = BattleHud.Label(cameraHintPill, "Camera Hint Text", 10, 6, 364, 30, 17, new Color32(248, 238, 214, 235), font);
            camLbl.alignment = TextAnchor.MiddleCenter;
            camLbl.text = "拖空白转视角 · 滚轮/双指缩放";
            foreach (var g in cameraHintPill.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            // Energy Bar (5 crystals + Deck/Discard counts)
            energyBar = BattleHud.Panel(root, "Command Energy Bar", 392, 792, 872, 50, PineDark);
            energyBar.GetComponent<Image>().raycastTarget = false;
            energyBarCg = energyBar.gameObject.AddComponent<CanvasGroup>();
            energyBarCg.blocksRaycasts = false;
            energyTitle = BattleHud.Label(energyBar, "Energy Label", 16, 8, 120, 34, 21, WarmPaper, font);
            energyTitle.text = "指挥能量";

            for (int i = 0; i < energyPips.Length; i++)
            {
                var pip = BattleHud.Panel(energyBar, "Energy Crystal " + i, 144 + i * 32, 13, 22, 24, GoldBright);
                pip.localRotation = Quaternion.Euler(0, 0, 45);
                pip.pivot = new Vector2(.5f, .5f);
                pip.anchoredPosition = new Vector2(154 + i * 33, -25);
                pip.sizeDelta = new Vector2(19, 19);
                energyPips[i] = pip.GetComponent<Image>();
                foreach (var g in pip.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }

            energyCountText = BattleHud.Label(energyBar, "Energy Number", 328, 6, 92, 38, 25, GoldBright, font);
            energyCountText.verticalOverflow = VerticalWrapMode.Overflow;
            energyDeltaText = BattleHud.Label(energyBar, "Energy Delta", 422, 9, 244, 32, 17, JadeGain, font);
            deckCountText = BattleHud.Label(energyBar, "Deck Status", 668, 9, 190, 32, 17, new Color32(218, 206, 184, 255), font);
            deckCountText.alignment = TextAnchor.MiddleRight;

            roundStatusPanel = BattleHud.Panel(root, "Round Status", 1276, 792, 304, 50, new Color32(36, 62, 56, 225));
            roundStatusPanel.GetComponent<Image>().raycastTarget = false;
            roundStatusText = BattleHud.Label(roundStatusPanel, "Round Label", 14, 9, 266, 32, 19, WarmPaper, font);
            roundStatusText.alignment = TextAnchor.MiddleCenter;

            endTurnBtn = BattleHud.ButtonAt(root, "结束回合", 1604, 898, 276, 76, font, flow.OnEndTurnClicked, true);
            StyleMainButton(endTurnBtn, new Color32(118, 62, 48, 255));

            cancelBtn = BattleHud.ButtonAt(root, "取消选择", 1604, 986, 276, 58, font, flow.CancelActiveInput);
            StyleMainButton(cancelBtn, PineDark);

            skipTutorialBtn = BattleHud.ButtonAt(root, "跳过教学", 26, 996, 216, 54, font, flow.RequestSkipTutorial);
            StyleMainButton(skipTutorialBtn, PineDark);
        }

        void StyleMainButton(Button btn, Color fill)
        {
            btn.targetGraphic.color = fill;
            foreach (Transform child in btn.transform)
                if (child.name.EndsWith("border", StringComparison.Ordinal)) child.gameObject.SetActive(false);
            var txt = btn.GetComponentInChildren<Text>(true);
            txt.color = WarmPaper;
            txt.fontSize = 24;
        }

        void BuildModalScreen(RectTransform root)
        {
            modalScreen = BattleHud.Panel(root, "Intermission Modal", 370, 140, 1180, 780, WarmPaper, new Color32(188, 152, 98, 255));
            var topBand = BattleHud.Panel(modalScreen, "Modal Header", 0, 0, 1180, 96, PineDark);
            topBand.GetComponent<Image>().raycastTarget = false;

            modalTitle = BattleHud.Label(topBand, "Title", 36, 16, 1108, 64, 36, GoldBright, font);
            modalSubtitle = BattleHud.Label(modalScreen, "Subtitle", 42, 116, 1096, 86, 22, InkDark, font);
            modalSubtitle.verticalOverflow = VerticalWrapMode.Overflow;

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var cardRect = BattleHud.Panel(modalScreen, "Reward Card " + i, 42 + i * 372, 224, 352, 396, new Color32(34, 58, 53, 255), GoldBright);
                var btn = cardRect.gameObject.AddComponent<Button>();
                btn.targetGraphic = cardRect.GetComponent<Image>();
                btn.onClick.AddListener(() =>
                {
                    if (flow.CurrentRewardChoices.Count > idx)
                    {
                        selectedReward = flow.CurrentRewardChoices[idx];
                        Render();
                    }
                });
                rewardButtons[i] = btn;

                rewardTitles[i] = BattleHud.Label(cardRect, "Card Name", 22, 22, 308, 44, 30, GoldBright, font);
                rewardTags[i] = BattleHud.Label(cardRect, "Card Cost & Tag", 22, 72, 308, 34, 20, JadeGain, font);
                var line = BattleHud.Panel(cardRect, "Rule", 22, 118, 308, 2, new Color(1f, .88f, .62f, .4f));
                line.GetComponent<Image>().raycastTarget = false;
                rewardBodies[i] = BattleHud.Label(cardRect, "Card Copy", 22, 138, 308, 220, 22, WarmPaper, font);
                rewardBodies[i].verticalOverflow = VerticalWrapMode.Overflow;
                foreach (var g in cardRect.GetComponentsInChildren<Graphic>())
                    g.raycastTarget = g == cardRect.GetComponent<Image>();
            }

            confirmRewardBtn = BattleHud.ButtonAt(modalScreen, "收下新牌，前往第 2 关！", 390, 668, 400, 74, font, () =>
            {
                if (selectedReward.HasValue)
                {
                    var chosen = selectedReward.Value;
                    selectedReward = null;
                    if (flow.ChoosingStage2ReplayReward) flow.ReplayStage2WithReward(chosen);
                    else flow.ChooseStage1Reward(chosen);
                }
            }, true);
            StyleMainButton(confirmRewardBtn, new Color32(118, 62, 48, 255));

            retryBtn = BattleHud.ButtonAt(modalScreen, "重试本关", 240, 668, 310, 74, font, flow.RetryCurrentStage, true);
            StyleMainButton(retryBtn, PineDark);

            replayStage2RewardBtn = BattleHud.ButtonAt(modalScreen, "换张奖励重打第 2 关", 190, 668, 390, 74, font, () =>
            {
                selectedReward = null;
                flow.OpenStage2RewardRepick();
            }, true);
            StyleMainButton(replayStage2RewardBtn, new Color32(118, 62, 48, 255));

            restartBtn = BattleHud.ButtonAt(modalScreen, "从第 1 关重新游玩", 630, 668, 340, 74, font, () => flow.StartNewCampaign(false));
            StyleMainButton(restartBtn, PineDark);

            modalScreen.gameObject.SetActive(false);
        }

        void BuildCrossPincerCutIn(RectTransform root)
        {
            cutInBanner = BattleHud.Panel(root, "CrossPincer Cut-In", 0, 396, 1920, 168, new Color32(20, 40, 36, 238));
            cutInCg = cutInBanner.gameObject.AddComponent<CanvasGroup>();
            cutInCg.blocksRaycasts = false;
            cutInCg.interactable = false;

            // Upper & lower metallic gold trim lines
            BattleHud.Panel(cutInBanner, "Top Gold Line", 0, 0, 1920, 5, GoldBright);
            BattleHud.Panel(cutInBanner, "Top Accent", 0, 7, 1920, 2, new Color32(255, 234, 168, 180));
            BattleHud.Panel(cutInBanner, "Bottom Gold Line", 0, 163, 1920, 5, GoldBright);
            BattleHud.Panel(cutInBanner, "Bottom Accent", 0, 159, 1920, 2, new Color32(255, 234, 168, 180));

            // Center warm highlight band
            BattleHud.Panel(cutInBanner, "Center Glow", 420, 14, 1080, 140, new Color32(44, 82, 72, 165));

            // Left & Right watercolor hero portrait badges
            var leftFrame = BattleHud.Panel(cutInBanner, "Left Portrait Frame", 270, 16, 136, 136, new Color32(34, 62, 54, 255), GoldBright);
            var leftGo = new GameObject("Left Portrait", typeof(RectTransform), typeof(Image));
            leftGo.transform.SetParent(leftFrame, false);
            var lr = leftGo.GetComponent<RectTransform>();
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(4, 4); lr.offsetMax = new Vector2(-4, -4);
            cutInLeftPortrait = leftGo.GetComponent<Image>();
            cutInLeftPortrait.preserveAspect = true;

            var rightFrame = BattleHud.Panel(cutInBanner, "Right Portrait Frame", 1514, 16, 136, 136, new Color32(34, 62, 54, 255), GoldBright);
            var rightGo = new GameObject("Right Portrait", typeof(RectTransform), typeof(Image));
            rightGo.transform.SetParent(rightFrame, false);
            var rr = rightGo.GetComponent<RectTransform>();
            rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one;
            rr.offsetMin = new Vector2(4, 4); rr.offsetMax = new Vector2(-4, -4);
            cutInRightPortrait = rightGo.GetComponent<Image>();
            cutInRightPortrait.preserveAspect = true;

            cutInTitle = BattleHud.Label(cutInBanner, "CutIn Title", 440, 22, 1040, 68, 48, new Color32(255, 236, 156, 255), font);
            cutInTitle.alignment = TextAnchor.MiddleCenter;
            cutInTitle.fontStyle = FontStyle.Bold;
            cutInTitle.text = "★ 十字夹击 · 破盾一击！";

            cutInSub = BattleHud.Label(cutInBanner, "CutIn Sub", 440, 96, 1040, 44, 26, new Color32(236, 248, 240, 255), font);
            cutInSub.alignment = TextAnchor.MiddleCenter;
            cutInSub.text = "左右包夹触发全队合击！";

            foreach (var g in cutInBanner.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
            cutInBanner.gameObject.SetActive(false);
        }

        public IEnumerator PlayCrossPincerCutIn(int shieldBroken)
        {
            if (cutInBanner == null || cutInCg == null) yield break;
            if (flow != null && flow.UnitSprites != null)
            {
                int vIdx = (int)UnitRole.Warrior;
                int aIdx = (int)UnitRole.Support;
                if (vIdx < flow.UnitSprites.Length && flow.UnitSprites[vIdx] != null)
                    cutInLeftPortrait.sprite = flow.UnitSprites[vIdx];
                if (aIdx < flow.UnitSprites.Length && flow.UnitSprites[aIdx] != null)
                    cutInRightPortrait.sprite = flow.UnitSprites[aIdx];
            }

            cutInTitle.text = shieldBroken > 0 ? "★ 十字夹击 · 破盾一击！" : "★ 十字夹击 · 合击连携！";
            cutInSub.text = shieldBroken > 0
                ? ("★ 彻底击碎 " + shieldBroken + " 点护甲！全队火力倾泻！")
                : "左右包夹触发额外重击并返还能量！";

            cutInBanner.gameObject.SetActive(true);
            cutInBanner.SetAsLastSibling();

            Vector2 restPos = new Vector2(0f, -396f);
            Vector2 startPos = new Vector2(-420f, -396f);
            Vector2 exitPos = new Vector2(220f, -396f);

            // 0.12s rapid sweep-in
            const float inDur = .12f;
            for (float t = 0f; t < inDur; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / inDur);
                cutInBanner.anchoredPosition = Vector2.Lerp(startPos, restPos, k);
                cutInBanner.localScale = Vector3.one * Mathf.Lerp(.94f, 1.0f, k);
                cutInCg.alpha = k;
                yield return null;
            }
            cutInBanner.anchoredPosition = restPos;
            cutInCg.alpha = 1f;

            // 0.24s punchy hold with subtle swell
            const float holdDur = .24f;
            for (float t = 0f; t < holdDur; t += Time.unscaledDeltaTime)
            {
                float k = t / holdDur;
                cutInBanner.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.035f, k);
                yield return null;
            }

            // 0.12s fade-out sweep
            const float outDur = .12f;
            for (float t = 0f; t < outDur; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / outDur);
                cutInBanner.anchoredPosition = Vector2.Lerp(restPos, exitPos, k);
                cutInCg.alpha = 1f - k;
                yield return null;
            }
            cutInBanner.gameObject.SetActive(false);
        }

        public string PartyUnitAtScreen(Vector2 screenPos) => Legacy == null ? null : Legacy.PartyUnitAtScreen(screenPos);
        public void CancelDragVisuals() => Hand?.CancelDragVisuals();

        public bool TryGetFocusRect(string key, out Rect screenRect)
        {
            RectTransform target = null;
            if (key == "energy") target = energyBar;
            else if (key == "infocard") target = infoCard;
            else if (key == "passive") target = passiveBox;
            else if (key == "party") target = Legacy?.PartyPanel?.transform.Find("Party panel") as RectTransform;
            else if (key.StartsWith("party:"))
            {
                string unitId = key.Substring(6);
                var partyRoot = Legacy?.PartyPanel?.transform.Find("Party panel");
                if (partyRoot != null)
                {
                    target = partyRoot.Find("Party row " + unitId) as RectTransform;
                    if (target == null && flow.State != null)
                    {
                        int rowIdx = 0;
                        foreach (var u in flow.State.Units)
                        {
                            if (!u.Player) continue;
                            if (u.Id == unitId)
                            {
                                target = partyRoot.Find("Party row " + rowIdx) as RectTransform;
                                break;
                            }
                            rowIdx++;
                        }
                    }
                }
            }
            else if (key == "endturn") target = endTurnBtn.transform as RectTransform;
            else if (key == "skip") target = skipTutorialBtn.transform as RectTransform;
            else if (key == "hand") target = handContainer;
            else if (key.StartsWith("card:"))
            {
                string id = key.Substring(5);
                var input = handContainer.GetComponentsInChildren<CardDragInput>().FirstOrDefault(c => c.CardId == id);
                if (input != null) target = input.transform as RectTransform;
            }
            else if (key.StartsWith("cardkind:"))
            {
                string kindStr = key.Substring(9);
                var match = flow.State?.Hand.FirstOrDefault(c => c.Kind.ToString() == kindStr);
                if (match != null)
                {
                    var input = handContainer.GetComponentsInChildren<CardDragInput>().FirstOrDefault(c => c.CardId == match.Id);
                    if (input != null) target = input.transform as RectTransform;
                }
            }

            screenRect = default;
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var c in corners)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(null, c);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return screenRect.width > 1f && screenRect.height > 1f;
        }

        public IEnumerator PlayEnergyFlyOrb(Vector3 worldOrigin, int gainedAmount)
        {
            if (gainedAmount <= 0 || energyBar == null || flow.ViewCamera == null) yield break;
            var root = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, flow.ViewCamera.WorldToScreenPoint(worldOrigin), null, out var startLocal);
            Vector2 endLocal = new Vector2(energyBar.anchoredPosition.x + 220f, energyBar.anchoredPosition.y - 25f);

            var orb = BattleHud.Panel(root, "Flying Energy Orb", 0, 0, 28, 28, GoldBright);
            orb.pivot = new Vector2(.5f, .5f);
            orb.localRotation = Quaternion.Euler(0, 0, 45);
            orb.GetComponent<Image>().raycastTarget = false;

            float dur = .28f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                Vector2 mid = (startLocal + endLocal) * .5f + Vector2.up * 110f;
                Vector2 p = Vector2.Lerp(Vector2.Lerp(startLocal, mid, k), Vector2.Lerp(mid, endLocal, k), k);
                orb.localPosition = new Vector3(p.x, p.y, 0f);
                yield return null;
            }
            if (orb != null) Destroy(orb.gameObject);
        }

        public IEnumerator PlayCardDrawEffect(int count)
        {
            if (count <= 0 || energyBar == null || handContainer == null) yield break;
            int spawnCount = Mathf.Min(count, 4);
            var root = (RectTransform)transform;
            Vector2 startLocal = new Vector2(energyBar.anchoredPosition.x + 740f, energyBar.anchoredPosition.y - 24f);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector2 endLocal = new Vector2(handContainer.anchoredPosition.x + 180f + i * 170f, handContainer.anchoredPosition.y - 102f);
                StartCoroutine(FlySingleCardToHand(root, startLocal, endLocal));
                if (i + 1 < spawnCount) yield return new WaitForSeconds(.08f);
            }
        }

        IEnumerator FlySingleCardToHand(RectTransform root, Vector2 startLocal, Vector2 endLocal)
        {
            var card = BattleHud.Panel(root, "Flying Drawn Card", 0, 0, 108, 146, WarmPaper, GoldBright);
            card.pivot = new Vector2(.5f, .5f);
            var badge = BattleHud.Label(card, "Draw Tag", 6, 48, 96, 46, 18, PineDark, font);
            badge.alignment = TextAnchor.MiddleCenter;
            badge.text = "抽牌 +1";
            foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            const float dur = .24f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (card == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                Vector2 mid = (startLocal + endLocal) * .5f + Vector2.up * 130f;
                Vector2 p = Vector2.Lerp(Vector2.Lerp(startLocal, mid, k), Vector2.Lerp(mid, endLocal, k), k);
                card.anchoredPosition = p;
                card.localScale = Vector3.one * Mathf.Lerp(.42f, 1.10f, k);
                card.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-16f, 0f, k));
                yield return null;
            }
            if (card != null)
            {
                card.localScale = Vector3.one * 1.14f;
                yield return new WaitForSeconds(.06f);
                if (card != null) Destroy(card.gameObject);
            }
        }

        IEnumerator PlayPanelReveal(RectTransform target, CanvasGroup cg, Vector2 restPos)
        {
            if (target == null || cg == null) yield break;
            Vector2 startPos = restPos + new Vector2(0f, -28f);
            cg.alpha = 0f;
            target.anchoredPosition = startPos;
            const float dur = .32f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                if (target == null || cg == null) yield break;
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                cg.alpha = k;
                target.anchoredPosition = Vector2.Lerp(startPos, restPos, k);
                yield return null;
            }
            if (target != null) target.anchoredPosition = restPos;
            if (cg != null) cg.alpha = 1f;
        }

        public void Render()
        {
            if (flow == null || flow.State == null) return;
            var s = flow.State;
            bool playerInteractive = !flow.Busy && (s.Phase == DPhase.Player || s.Phase == DPhase.DiscardingForCard);

            missionTitle.text = DualTrackCopy.StageTitle(s.Stage);
            missionSubtitle.text = DualTrackCopy.StageSubtitle(s);
            hintLabel.text = flow.TopBannerHint;

            // 1. Party Sidebar (enable active slots BEFORE RenderPresentation!)
            int allyCount = s.Units.Count(u => u.Player);
            var partyRoot = Legacy.PartyPanel.transform.Find("Party panel");
            if (partyRoot != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var row = partyRoot.Find("Party row " + i);
                    if (row != null) row.gameObject.SetActive(i < allyCount);
                }
            }
            var visual = DualTrackVisualAdapter.ToBattleState(s);
            var selectedVisual = visual.FindUnit(flow.SelectedUnitId);
            Legacy.PartyPanel.RenderPresentation(
                visual,
                selectedVisual,
                !playerInteractive,
                id => s.FindUnit(id)?.Name ?? "",
                id => DualTrackCopy.PartySubtitle(s.FindUnit(id)),
                id => DualTrackCopy.PartyStatusAndPassive(s.FindUnit(id), s));
            Legacy.PartyPanel.SetSharedExecutors(flow.HighlightedAllyIds);

            // 2. Simplified Info Card (Ally / Enemy / Prop)
            RenderSimplifiedInfoCard(s);

            // 3. Energy & Hand visibility (F13: Hidden in Act 1 & Step 6, smoothly slide-up fade-in at Step 7 & Step 8!)
            bool showCards = flow.IsHudHandVisible;
            bool showEnergy = flow.IsHudEnergyVisible;
            energyBar.gameObject.SetActive(showEnergy);
            if (roundStatusPanel != null) roundStatusPanel.gameObject.SetActive(showEnergy);
            handContainer.gameObject.SetActive(showCards);

            if (showCards && !wasHandVisible && flow.TutorialStep > 0)
            {
                var handCg = handContainer.GetComponent<CanvasGroup>() ?? handContainer.gameObject.AddComponent<CanvasGroup>();
                StartCoroutine(PlayPanelReveal(handContainer, handCg, handRestPos));
            }
            if (showEnergy && !wasEnergyVisible && flow.TutorialStep > 0)
                StartCoroutine(PlayPanelReveal(energyBar, energyBarCg, energyRestPos));
            wasHandVisible = showCards;
            wasEnergyVisible = showEnergy;

            int costPreview = flow.PreviewEnergyCost;
            int gainPreview = flow.PreviewEnergyGain;
            int afterPreview = Mathf.Clamp(s.Energy - costPreview + gainPreview, 0, DState.MaxEnergy);

            for (int i = 0; i < energyPips.Length; i++)
            {
                if (costPreview > 0 && i >= s.Energy - costPreview && i < s.Energy)
                    energyPips[i].color = GoldPreviewCost;
                else if (gainPreview > 0 && i >= s.Energy - costPreview && i < afterPreview)
                    energyPips[i].color = JadeGain;
                else if (i < s.Energy)
                    energyPips[i].color = GoldBright;
                else
                    energyPips[i].color = new Color(.35f, .42f, .40f, .65f);
            }
            energyCountText.text = s.Energy + " / " + DState.MaxEnergy;
            energyDeltaText.text = costPreview > 0 && gainPreview > 0
                ? "出牌 -" + costPreview + " · 回充 +" + gainPreview
                : costPreview > 0 ? "预计消耗 -" + costPreview + " 能量"
                : gainPreview > 0 ? "★预计充能 +" + gainPreview + " 能量!"
                : "未用能量跨回合保留";
            deckCountText.text = showCards ? ("牌库 " + s.Deck.Count + " · 弃牌 " + s.Discard.Count) : "战术卡匣待解锁";

            roundStatusText.text = s.Phase == DPhase.DiscardingForCard
                ? "请点击 1 张手牌弃置"
                : flow.InEndTurnDiscardMode
                    ? ("已选弃牌 " + flow.EndTurnDiscardIds.Count + " 张")
                    : ("第 " + s.Round + " 回合 · " + (flow.Busy ? "行动演出中" : "我方行动"));

            // 4. Hand Cards
            if (showCards)
            {
                string sig = string.Join("|", s.Hand.Select(c => c.Id + ":" + flow.IsCardPlayableNow(c) + ":" + flow.DoesCardHaveGoldCombo(c))) +
                    "/active:" + flow.ActiveCardId + "/phase:" + s.Phase + "/ret:" + flow.InEndTurnDiscardMode +
                    "/tut:" + flow.TutorialStep + "/en:" + s.Energy + "/int:" + playerInteractive;
                if (!flow.IsDraggingCard && sig != lastHandSignature)
                {
                    lastHandSignature = sig;
                    rebuildingHand = true;
                    bool anyShieldedEnemy = s.Units.Any(u => !u.Player && u.Alive && u.Shield > 0);
                    var list = s.Hand.Select(c =>
                    {
                        bool usable = s.Phase == DPhase.DiscardingForCard || flow.InEndTurnDiscardMode ||
                                      (flow.IsCardPlayableNow(c) && flow.TutorialAllowsCard(c));
                        bool gold = flow.DoesCardHaveGoldCombo(c);
                        string label = s.Phase == DPhase.DiscardingForCard ? "点击弃置此牌"
                            : flow.InEndTurnDiscardMode ? "点击勾选弃牌"
                            : gold ? (c.Kind == DCard.CrossPincer ? "★夹击破盾就绪!" : "★完美条件就绪!")
                            : (c.Kind == DCard.CrossPincer && anyShieldedEnemy ? "★可破盾(左右/前后夹)" : DualTrackCopy.CardGestureTag(c.Kind));
                        return new CardHandView.Presentation
                        {
                            Id = c.Id,
                            Name = DualTrackCopy.CardName(c.Kind),
                            Cost = DualTrackRules.CardCost(c.Kind),
                            WatercolorMotif = c.Kind.ToString(),
                            UserLabel = label,
                            Description = DualTrackCopy.CardBodyText(c.Kind),
                            Usable = usable,
                            Draggable = s.Phase == DPhase.Player && !flow.InEndTurnDiscardMode && usable,
                            HighlightGold = gold || (c.Kind == DCard.CrossPincer && anyShieldedEnemy)
                        };
                    }).ToList();
                    Hand.RenderPresentation(list, flow.InEndTurnDiscardMode ? null : flow.ActiveCardId, playerInteractive);
                    rebuildingHand = false;
                }

                if (flow.InEndTurnDiscardMode)
                {
                    Hand.SetSelections(flow.EndTurnDiscardIds);
                    foreach (var drag in handContainer.GetComponentsInChildren<CardDragInput>())
                        drag.SetUsable(false);
                }
                else if (s.Phase == DPhase.DiscardingForCard)
                {
                    foreach (var drag in handContainer.GetComponentsInChildren<CardDragInput>())
                        drag.SetUsable(false);
                }
                else
                {
                    Hand.SetSelection(flow.ActiveCardId);
                }
            }

            // 5. Action Buttons
            bool showEndTurn = playerInteractive && s.Phase == DPhase.Player && flow.TutorialAllowsEndTurn;
            endTurnBtn.gameObject.SetActive(showEndTurn);
            endTurnBtn.GetComponentInChildren<Text>().text = flow.InEndTurnDiscardMode
                ? (flow.EndTurnDiscardIds.Count == 0 ? "确认结束（全留）" : "弃 " + flow.EndTurnDiscardIds.Count + " 张并结束")
                : (s.Hand.Count > DState.HandCap ? "选弃超限手牌..." : "结束回合");

            cancelBtn.gameObject.SetActive(playerInteractive && (flow.ActiveCardId != null || flow.InEndTurnDiscardMode));
            skipTutorialBtn.gameObject.SetActive(flow.TutorialStep > 0 && !flow.TutorialModalConfirmSkip && s.Phase != DPhase.Won && s.Phase != DPhase.Lost);

            // 6. Victory / Reward / Defeat Modal & Stage 2 Unlock Popup
            RenderModal(s);
            if (unlockPopup != null)
            {
                bool showUnlock = flow.ShowStage2BasicUnlockPopup && s.Stage >= 2 && s.Phase == DPhase.Player;
                unlockPopup.gameObject.SetActive(showUnlock);
                if (showUnlock) unlockPopup.SetAsLastSibling();
            }
        }

        void RenderSimplifiedInfoCard(DState s)
        {
            // 1. Tactical Prop inspect
            if (flow.InspectedPropCell.HasValue)
            {
                var prop = s.PropsAt(flow.InspectedPropCell.Value).FirstOrDefault();
                if (prop != null)
                {
                    infoCard.gameObject.SetActive(true);
                    infoCard.sizeDelta = new Vector2(348, 298);
                    heroActionRoot.gameObject.SetActive(false);
                    inspectRoot.gameObject.SetActive(true);
                    infoTitle.text = DualTrackCopy.PropName(prop.Kind);
                    infoStats.text = prop.Position.Coord;
                    string[] propBadges = prop.Kind == DPropKind.ExplosiveBarrel
                        ? new[] { "1 耐久", "十字 4伤", "一碰就炸" }
                        : prop.Kind == DPropKind.StonePillar
                            ? new[] { "耐久 " + prop.Hp + "/" + prop.MaxHp, "挡路挡箭", "撞墙 +2伤" }
                            : prop.Kind == DPropKind.WindZone
                                ? new[] { "剩 " + prop.RemainingRounds + " 回合", "顺风滑2格" }
                                : new[] { "永久障碍", "挡路挡箭", "撞墙 +2伤" };
                    RenderBadgeRow(inspectBadgeBgs, inspectBadgeTexts, propBadges, isSkill: false, dimmed: false);
                    inspectLine1.text = DualTrackCopy.PropInspectCopy(prop);
                    inspectLine2.text = "提示：点击任意己方队员切回行动面板。";
                    return;
                }
            }

            var unit = s.FindUnit(flow.InspectedUnitId ?? flow.SelectedUnitId);
            if (unit == null || !unit.Alive)
            {
                infoCard.gameObject.SetActive(false);
                return;
            }

            infoCard.gameObject.SetActive(true);
            infoTitle.text = DualTrackCopy.RoleTitle(unit.Role);
            infoStats.text = "HP " + unit.Hp + "/" + unit.MaxHp + (unit.Shield > 0 ? " · 盾" + unit.Shield : "");

            // 2. Enemy inspect (clean stat badges, zero 5x5 grid!)
            if (!unit.Player)
            {
                infoCard.sizeDelta = new Vector2(348, 298);
                heroActionRoot.gameObject.SetActive(false);
                inspectRoot.gameObject.SetActive(true);
                DualTrackCopy.EnemyInspectBadges(unit, out string[] badges, out string intent, out string tip);
                RenderBadgeRow(inspectBadgeBgs, inspectBadgeTexts, badges, isSkill: false, dimmed: false);
                inspectLine1.text = intent;
                inspectLine2.text = tip;
                return;
            }

            // 3. Friendly Hero Action Switcher ([普攻] vs [战技] radio cards + Prominent Core Passive Box)
            infoCard.sizeDelta = new Vector2(348, 476);
            heroActionRoot.gameObject.SetActive(true);
            inspectRoot.gameObject.SetActive(false);

            int moveRange = DualTrackRules.MoveRange(unit);
            movePillBg.color = unit.MoveRemaining > 0 ? new Color32(29, 111, 138, 255) : new Color32(72, 92, 86, 255);
            movePillText.text = unit.MoveRemaining > 0
                ? ("● 移动力 " + unit.MoveRemaining + "/" + moveRange)
                : ("移动力 0/" + moveRange);

            actPillBg.color = unit.AttackUsed ? new Color32(72, 92, 86, 255) : new Color32(158, 90, 26, 255);
            actPillText.text = unit.AttackUsed ? "本回合已出手" : "● 可出手 1 次";

            bool basicUnlocked = DualTrackRules.IsBasicAttackUnlocked(s);
            bool canSwitch = basicUnlocked && !flow.Busy && s.Phase == DPhase.Player && flow.TutorialStep == 0 && !unit.AttackUsed;
            bool skillLocked = !DualTrackRules.CanUseAttackMode(unit, DAttackMode.Skill, s);
            DAttackMode activeMode = flow.GetAttackModeForUnit(unit.Id);
            bool basicActive = basicUnlocked && !unit.AttackUsed && activeMode == DAttackMode.Basic;
            bool skillActive = !unit.AttackUsed && (!basicUnlocked || (activeMode == DAttackMode.Skill && !skillLocked));

            // Basic card (locked with metallic padlock overlay in Stage 1!)
            DualTrackCopy.HeroActionInfo(unit.Role, DAttackMode.Basic, out string bTitle, out string bRange, out string[] bBadges, out string bNote);
            basicTitleText.text = bTitle;
            basicRangeText.text = bRange;
            basicNoteText.text = bNote;
            basicCardBtn.interactable = canSwitch;
            if (basicLockOverlay != null) basicLockOverlay.gameObject.SetActive(!basicUnlocked);
            StyleActionCard(basicCardBg, basicCardBorder, basicRangeBg, basicRadioText,
                basicActive, locked: !basicUnlocked, acted: unit.AttackUsed);
            RenderBadgeRow(basicBadgeBgs, basicBadgeTexts, bBadges, isSkill: false, dimmed: unit.AttackUsed || !basicUnlocked);

            // Skill card (in Stage 1, if Archer moved, smoothly auto-display 3-dmg Quick Shot so she never dead-ends!)
            bool stage1ArcherFallback = !basicUnlocked && unit.Role == DRole.Archer && unit.MoveUsed;
            DAttackMode displaySkillMode = stage1ArcherFallback ? DAttackMode.Basic : DAttackMode.Skill;
            DualTrackCopy.HeroActionInfo(unit.Role, displaySkillMode, out string sTitle, out string sRange, out string[] sBadges, out string sNote);
            bool canPureAim = !flow.Busy && s.Phase == DPhase.Player && flow.TutorialStep == 0 && !unit.AttackUsed &&
                              unit.Role == DRole.Mage && !skillLocked && activeMode == DAttackMode.Skill;
            bool inPureAim = canPureAim && flow.PureAimMode;
            skillTitleText.text = stage1ArcherFallback ? "招牌 · 鹰眼速射" : sTitle;
            skillRangeText.text = (!stage1ArcherFallback && skillLocked) ? "已移动·改速射" : sRange;
            skillNoteText.text = inPureAim
                ? "纯瞄准态：已隐藏脚印，点任意橙圈空地施法（再点恢复走位）"
                : stage1ArcherFallback
                    ? "本回合已移动，自动切换为3格3伤速射（下回合恢复5伤架狙）"
                    : ((!stage1ArcherFallback && skillLocked) ? "本回合已移动，请用上方3伤【速射】（下回合恢复5伤架狙）" : sNote);
            skillCardBtn.interactable = (canSwitch || canPureAim) && !skillLocked;
            StyleActionCard(skillCardBg, skillCardBorder, skillRangeBg, skillRadioText,
                skillActive, locked: !stage1ArcherFallback && skillLocked, acted: unit.AttackUsed);
            if (inPureAim)
            {
                skillCardBorder.color = new Color32(246, 152, 24, 255);
                skillRadioText.text = "★ 瞄准";
                skillRadioText.color = new Color32(214, 92, 12, 255);
            }
            RenderBadgeRow(skillBadgeBgs, skillBadgeTexts, sBadges, isSkill: !stage1ArcherFallback, dimmed: unit.AttackUsed || (!stage1ArcherFallback && skillLocked));

            // Center OR divider
            if (unit.AttackUsed)
            {
                orBadgeBg.color = new Color32(214, 232, 220, 255);
                orBadgeText.color = new Color32(30, 86, 56, 255);
                orBadgeText.text = "本回合已出手 · 打【战术再动】可再攻";
            }
            else if (!basicUnlocked)
            {
                orBadgeBg.color = new Color32(233, 218, 192, 255);
                orBadgeText.color = new Color32(90, 70, 52, 255);
                orBadgeText.text = "第 1 关先用下方【招牌战技】作战";
            }
            else
            {
                orBadgeBg.color = new Color32(233, 218, 192, 255);
                orBadgeText.color = new Color32(90, 70, 52, 255);
                orBadgeText.text = flow.TutorialStep > 0 ? "每回合二选一（当前按教学锁定）" : "每回合二选一 · 点击或按 Tab 切换";
            }

            // Bottom 1-line passive strip
            passiveText.text = DualTrackCopy.HeroPassiveStrip(unit, s, out string prog);
            passiveProgress.text = prog;
        }

        static void StyleActionCard(Image bg, Image border, Image rangeBg, Text radio, bool active, bool locked, bool acted)
        {
            if (acted)
            {
                bg.color = new Color32(236, 226, 207, 255);
                border.color = new Color32(210, 194, 166, 255);
                rangeBg.color = new Color32(222, 210, 188, 255);
                radio.text = "已用";
                radio.color = new Color32(124, 112, 98, 255);
            }
            else if (locked)
            {
                bg.color = new Color32(234, 223, 206, 255);
                border.color = new Color32(202, 184, 156, 255);
                rangeBg.color = new Color32(214, 203, 184, 255);
                radio.text = "锁定";
                radio.color = new Color32(138, 112, 92, 255);
            }
            else if (active)
            {
                bg.color = Color.white;
                border.color = new Color32(218, 122, 12, 255);
                rangeBg.color = new Color32(253, 232, 208, 255);
                radio.text = "● 当前";
                radio.color = new Color32(194, 65, 12, 255);
            }
            else
            {
                bg.color = new Color32(245, 234, 214, 255);
                border.color = new Color32(213, 193, 157, 255);
                rangeBg.color = new Color32(229, 214, 188, 255);
                radio.text = "○ 切换";
                radio.color = new Color32(120, 102, 82, 255);
            }
        }

        static void RenderBadgeRow(Image[] bgs, Text[] lbls, string[] tags, bool isSkill, bool dimmed)
        {
            int count = tags == null ? 0 : tags.Length;
            for (int i = 0; i < bgs.Length; i++)
            {
                bool show = i < count && !string.IsNullOrEmpty(tags[i]);
                bgs[i].gameObject.SetActive(show);
                if (!show) continue;
                string t = tags[i];
                lbls[i].text = t;
                Color bgCol;
                Color fgCol = Color.white;
                if (dimmed)
                {
                    bgCol = new Color32(188, 178, 162, 255);
                    fgCol = new Color32(94, 86, 76, 255);
                }
                else if (t.Contains("星痕") || t.Contains("星爆"))
                {
                    bgCol = new Color32(108, 59, 170, 255);
                }
                else if (t.Contains("推"))
                {
                    bgCol = new Color32(40, 102, 122, 255);
                }
                else if (t.Contains("护盾") || t.Contains("盾"))
                {
                    bgCol = new Color32(46, 111, 86, 255);
                }
                else if (t.Contains("伤害") || t.Contains("伤"))
                {
                    bgCol = isSkill ? new Color32(217, 107, 39, 255) : new Color32(201, 59, 43, 255);
                }
                else
                {
                    bgCol = new Color32(228, 211, 182, 255);
                    fgCol = new Color32(74, 60, 49, 255);
                }
                bgs[i].color = bgCol;
                lbls[i].color = fgCol;
            }
        }

        void RenderModal(DState s)
        {
            if (flow.Busy || (s.Phase != DPhase.Won && s.Phase != DPhase.Lost))
            {
                modalScreen.gameObject.SetActive(false);
                return;
            }

            modalScreen.gameObject.SetActive(true);
            modalScreen.SetAsLastSibling();

            bool rewardPick = (s.Phase == DPhase.Won && s.Stage == 1) || flow.ChoosingStage2ReplayReward;
            foreach (var b in rewardButtons) b.gameObject.SetActive(rewardPick);
            confirmRewardBtn.gameObject.SetActive(rewardPick);
            retryBtn.gameObject.SetActive(!rewardPick && s.Phase == DPhase.Lost);
            replayStage2RewardBtn.gameObject.SetActive(!rewardPick && s.Phase == DPhase.Won && s.Stage >= 2);
            restartBtn.gameObject.SetActive(!rewardPick);

            if (rewardPick)
            {
                var choices = flow.CurrentRewardChoices;
                if (!selectedReward.HasValue && choices.Count > 0)
                    selectedReward = choices[0];

                modalTitle.text = flow.ChoosingStage2ReplayReward
                    ? "换一张空间玩具，再战【第 2 关 · 乱石山谷】！"
                    : "第 1 关大捷！选择 1 张超模战术牌加入牌组";
                modalSubtitle.text = flow.ChoosingStage2ReplayReward
                    ? "直接挑选另一张超模空间牌开打第 2 关（无需重走教学，新牌首回合保底上手）："
                    : "你已掌握「免费战棋攒电 + 卡牌改写地形」的核心配合！\n挑选一张空间玩具带进【第 2 关 · 乱石山谷】（新牌将在下关首回合保底上手）：";

                for (int i = 0; i < 3; i++)
                {
                    if (i >= choices.Count) { rewardButtons[i].gameObject.SetActive(false); continue; }
                    DCard kind = choices[i];
                    bool picked = selectedReward == kind;
                    rewardButtons[i].GetComponent<Image>().color = picked
                        ? new Color32(52, 92, 78, 255)
                        : new Color32(32, 52, 48, 255);
                    rewardTitles[i].text = (picked ? "★ " : "") + DualTrackCopy.CardName(kind);
                    rewardTags[i].text = DualTrackRules.CardCost(kind) + " 能量 · " + DualTrackCopy.CardGestureTag(kind);
                    rewardBodies[i].text = DualTrackCopy.CardBodyText(kind);
                }
                confirmRewardBtn.interactable = selectedReward.HasValue;
            }
            else if (s.Phase == DPhase.Won)
            {
                modalTitle.text = "第 2 关 · 乱石山谷 通关大捷！";
                modalSubtitle.text = "漂亮！你成功利用爆裂桶、地形碰撞与星痕连锁击溃了全部敌军与重甲护卫！\n\n" +
                    "当前迷你版【第 1～2 关先行体验】已全部达成！（共耗时 " + s.Round + " 回合）\n" +
                    "想趁热试试另外两张空间玩具？点左下直接换奖励重打第 2 关！";
                replayStage2RewardBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(190, -668);
                restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(620, -668);
            }
            else
            {
                modalTitle.text = "小队全灭 · 战术受挫";
                modalSubtitle.text = "别灰心！试试利用【升起石柱】挡住敌方远程视线，或让先锋把敌人撞上墙壁与爆裂桶快速充能。";
                restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(630, -668);
            }
        }
    }
}
