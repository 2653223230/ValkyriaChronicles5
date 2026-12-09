using System.Collections.Generic;
using System.Linq;
using VC5PvE.SharedAP;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Stage 1 three-act, 16-step spotlight tutorial overlay:
    /// - Single-element golden spotlight + soft dim cutout mask
    /// - Compact hero-portrait speech bubble (Vanguard/Mage/Archer speak in turn, <=35 chars)
    /// - Smooth pop-in & gliding dock transitions
    /// - 6-slot zero-occlusion auto-docking + non-blocking action-step bubbles
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class DualTrackTutorialOverlay : MonoBehaviour
    {
        private DualTrackController flow;
        private DualTrackHud hud;
        private RectTransform canvasRoot, root, promptCard;
        private CanvasGroup promptCg;
        private Image promptBg;
        private SharedFocusGraphic graphic;
        private PreviewGeometry arrowGeometry;
        private Image modalBlocker;

        // Hero-portrait bubble elements
        private RectTransform portraitBox;
        private Image portraitBg, portraitImg, speakerTagBg;
        private Text speakerNameText, tagText, progressText, bodyText, actionHintText;
        private Button primaryBtn, secondaryBtn;
        private RectTransform dragStartTag, dragEndTag;

        private readonly List<Rect> targets = new List<Rect>();
        private readonly List<Rect> holes = new List<Rect>();
        private readonly List<Vector2[]> polygons = new List<Vector2[]>();
        private readonly List<Rect> avoidRects = new List<Rect>();

        private int lastVisualStep = -1;
        private bool lastVisualModal;
        private float popElapsed = 1f;
        private bool hasBubblePos;
        private Vector2 bubblePos;

        public void Build(DualTrackController controller, DualTrackHud hudView, Font font)
        {
            flow = controller;
            hud = hudView;
            canvasRoot = (RectTransform)transform;

            var go = new GameObject("DualTrack Tutorial Overlay", typeof(RectTransform));
            root = (RectTransform)go.transform;
            root.SetParent(canvasRoot, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            var shade = new GameObject("Spotlight Mask", typeof(RectTransform), typeof(CanvasRenderer));
            shade.transform.SetParent(root, false);
            var sr = (RectTransform)shade.transform;
            sr.anchorMin = Vector2.zero;
            sr.anchorMax = Vector2.one;
            sr.offsetMin = sr.offsetMax = Vector2.zero;
            graphic = shade.AddComponent<SharedFocusGraphic>();
            graphic.raycastTarget = false;

            var arrowGo = new GameObject("Drag Guide Arrow", typeof(RectTransform), typeof(CanvasRenderer), typeof(PreviewGeometry));
            arrowGo.transform.SetParent(root, false);
            arrowGeometry = arrowGo.GetComponent<PreviewGeometry>();
            var ar = arrowGeometry.rectTransform;
            ar.anchorMin = Vector2.zero;
            ar.anchorMax = Vector2.one;
            ar.offsetMin = ar.offsetMax = Vector2.zero;
            arrowGeometry.raycastTarget = false;

            var blocker = new GameObject("Modal Blocker", typeof(RectTransform), typeof(Image));
            blocker.transform.SetParent(root, false);
            var br = (RectTransform)blocker.transform;
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = br.offsetMax = Vector2.zero;
            modalBlocker = blocker.GetComponent<Image>();
            modalBlocker.color = new Color(0.08f, 0.06f, 0.04f, 0.45f);
            modalBlocker.raycastTarget = true;

            // Compact Hero-Portrait Speech Bubble
            promptCard = BattleHud.Panel(root, "Tutorial Speech Bubble", 1320, 120, 520, 166,
                new Color32(255, 248, 234, 250), new Color32(218, 168, 72, 255));
            promptBg = promptCard.GetComponent<Image>();
            promptCg = promptCard.gameObject.AddComponent<CanvasGroup>();

            // Left Hero Portrait Frame (masked crop showing hero face/shoulders!)
            portraitBox = BattleHud.Panel(promptCard, "Hero Portrait Frame", 14, 14, 82, 104,
                new Color32(156, 62, 48, 255), new Color32(238, 206, 134, 255));
            portraitBg = portraitBox.GetComponent<Image>();
            portraitBg.raycastTarget = false;
            var crop = BattleHud.Rect(portraitBox, "Portrait Crop", 3, 3, 76, 72);
            crop.gameObject.AddComponent<RectMask2D>();
            var imgRect = BattleHud.Rect(crop, "Hero Sprite", -34, -14, 144, 210);
            portraitImg = imgRect.gameObject.AddComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            var nameStrip = BattleHud.Panel(portraitBox, "Speaker Name Strip", 0, 76, 82, 28, new Color32(34, 54, 48, 244));
            speakerTagBg = nameStrip.GetComponent<Image>();
            speakerTagBg.raycastTarget = false;
            speakerNameText = BattleHud.Label(nameStrip, "Speaker Name", 0, 0, 82, 28, 15, new Color32(255, 242, 208, 255), font);
            speakerNameText.alignment = TextAnchor.MiddleCenter;
            speakerNameText.verticalOverflow = VerticalWrapMode.Overflow;
            speakerNameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            speakerNameText.raycastTarget = false;

            // Right Header Strip (Tag + mini progress)
            tagText = BattleHud.Label(promptCard, "Bubble Tag", 108, 12, 316, 28, 17, new Color32(166, 92, 16, 255), font);
            tagText.raycastTarget = false;
            progressText = BattleHud.Label(promptCard, "Bubble Progress", 428, 12, 74, 28, 15, new Color32(138, 114, 78, 255), font);
            progressText.alignment = TextAnchor.MiddleRight;
            progressText.horizontalOverflow = HorizontalWrapMode.Overflow;
            progressText.raycastTarget = false;

            // Short Spoken Body (1-2 lines, natural wrap)
            bodyText = BattleHud.Label(promptCard, "Bubble Body", 108, 42, 396, 66, 20, new Color32(42, 34, 24, 255), font);
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.raycastTarget = false;

            // Action-step subtle cue (shown when no Continue button)
            actionHintText = BattleHud.Label(promptCard, "Action Hint", 108, 96, 376, 24, 15, new Color32(182, 86, 14, 255), font);
            actionHintText.alignment = TextAnchor.MiddleRight;
            actionHintText.text = "● 点击金色高亮目标继续";
            actionHintText.raycastTarget = false;

            // Intro Continue button + Skip-modal buttons
            primaryBtn = BattleHud.ButtonAt(promptCard, "Primary", 344, 112, 160, 40, font, OnPrimaryClicked, true);
            secondaryBtn = BattleHud.ButtonAt(promptCard, "Secondary", 20, 148, 240, 44, font, OnSecondaryClicked);
            primaryBtn.targetGraphic.color = new Color32(198, 122, 24, 255);
            secondaryBtn.targetGraphic.color = new Color32(36, 62, 56, 255);
            primaryBtn.GetComponentInChildren<Text>().color = Color.white;
            secondaryBtn.GetComponentInChildren<Text>().color = Color.white;
            primaryBtn.GetComponentInChildren<Text>().fontSize = 19;
            secondaryBtn.GetComponentInChildren<Text>().fontSize = 19;

            dragStartTag = BuildCueTag("按住此牌", new Color32(36, 62, 56, 255), font);
            dragEndTag = BuildCueTag("拖到敌人身后松手!", new Color32(168, 76, 42, 255), font);

            root.gameObject.SetActive(false);
        }

        RectTransform BuildCueTag(string text, Color bg, Font font)
        {
            var tag = BattleHud.Panel(root, "Cue " + text, 0, 0, 188, 34, bg, new Color32(240, 198, 96, 255));
            var lbl = BattleHud.Label(tag, "Text", 6, 4, 176, 26, 17, Color.white, font);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.text = text;
            foreach (var g in tag.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            tag.gameObject.SetActive(false);
            return tag;
        }

        void OnPrimaryClicked()
        {
            if (flow.TutorialModalConfirmSkip) flow.ConfirmSkipTutorial();
            else flow.AdvanceTutorialIntroStep();
        }

        void OnSecondaryClicked()
        {
            if (flow.TutorialModalConfirmSkip) flow.CancelSkipTutorial();
        }

        void LateUpdate()
        {
            if (root == null || flow == null || flow.State == null) return;
            bool active = !flow.IsTitleScreenOpen && flow.TutorialStep > 0 && flow.State.Stage == 1 &&
                          flow.State.Phase != DPhase.Won && flow.State.Phase != DPhase.Lost;
            root.gameObject.SetActive(active);
            if (!active)
            {
                lastVisualStep = -1;
                hasBubblePos = false;
                return;
            }

            root.SetAsLastSibling();
            targets.Clear();
            holes.Clear();
            polygons.Clear();
            avoidRects.Clear();
            arrowGeometry.Lines.Clear();
            dragStartTag.gameObject.SetActive(false);
            dragEndTag.gameObject.SetActive(false);

            bool modal = flow.TutorialModalConfirmSkip;
            modalBlocker.gameObject.SetActive(modal);

            if (!modal && !flow.Busy)
                PopulateStepTargets(flow.TutorialStep);

            // Always keep Skip button readable; progressively uncover UI as introduced
            AddReadableUi("skip");
            if (flow.TutorialStep >= 2) AddReadableUi("party");
            if (flow.TutorialStep >= 3) AddReadableUi("infocard");
            if (flow.TutorialStep >= 7) AddReadableUi("hand");
            if (flow.TutorialStep >= 8) AddReadableUi("energy");

            // Keep board bright during gameplay/combat beats so shields, footprints & previews shine!
            if (flow.IsDraggingCard || flow.TutorialStep == 1 || flow.TutorialStep == 4 ||
                flow.TutorialStep == 5 || flow.TutorialStep == 6 || flow.TutorialStep >= 9)
                UncoverWholeBoard(addTargetFrame: flow.TutorialStep == 1);

            UpdatePromptCard(modal);
            arrowGeometry.SetVerticesDirty();

            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5.5f);
            Color gold = Color.Lerp(new Color32(236, 186, 72, 255), Color.white, pulse * .38f);
            graphic.SetGeometry(holes, targets, polygons, gold);
        }

        void PopulateStepTargets(int step)
        {
            switch (step)
            {
                case 1:
                    // Whole board spotlight handled in UncoverWholeBoard(addTargetFrame: true)
                    break;
                case 2:
                    AddUiTarget("party");
                    break;
                case 3:
                    AddUiTarget("infocard");
                    break;
                case 4:
                    if (flow.SelectedUnitId != "vanguard")
                    {
                        AddUnitTarget("vanguard");
                        AddCellTarget(new DPos(1, 4)); // B5
                        AddUiTarget("party:vanguard");
                    }
                    else
                    {
                        AddCellTarget(new DPos(1, 3)); // B4
                    }
                    break;
                case 5:
                    AddUnitTarget("scout_intro");
                    AddCellTarget(new DPos(1, 2)); // B3
                    break;
                case 6:
                    AddUnitTarget("captain");
                    AddCellTarget(new DPos(3, 2)); // D3
                    break;
                case 7:
                    AddUiTarget("hand");
                    break;
                case 8:
                    AddUiTarget("energy");
                    break;
                case 9:
                    ShowCardDragGuide("cardkind:RaisePillar", new DPos(1, 1), "按住石柱牌", "拖到敌人身后松手!");
                    break;
                case 10:
                    AddCellTarget(new DPos(1, 3)); // B4
                    break;
                case 11:
                    AddUnitTarget("scout_a");
                    AddCellTarget(new DPos(1, 2)); // B3
                    break;
                case 12:
                    AddCellTarget(new DPos(2, 2)); // C3
                    break;
                case 13:
                    if (flow.SelectedUnitId != "mage")
                    {
                        AddUnitTarget("mage");
                        AddCellTarget(new DPos(3, 4)); // D5
                        AddUiTarget("party:mage");
                    }
                    else
                    {
                        AddUnitTarget("captain");
                        AddCellTarget(new DPos(3, 2)); // D3
                    }
                    break;
                case 14:
                    if (flow.SelectedUnitId != "archer")
                    {
                        AddUnitTarget("archer");
                        AddCellTarget(new DPos(4, 4)); // E5
                        AddUiTarget("party:archer");
                    }
                    else
                    {
                        AddUnitTarget("crossbow_a");
                        AddCellTarget(new DPos(4, 2)); // E3
                    }
                    break;
                case 15:
                    AddCellTarget(new DPos(4, 2)); // E3 golden flank cell
                    break;
                case 16:
                    ShowCardDragGuide("cardkind:CrossPincer", new DPos(3, 2), "按住破盾牌", "拖到队长松手!");
                    break;
            }
        }

        void ShowCardDragGuide(string cardKey, DPos targetCell, string startLabel, string endLabel)
        {
            bool hasCard = hud.TryGetFocusRect(cardKey, out Rect cardScreen);
            bool hasCell = TryGetCellScreenBounds(targetCell, out Rect cellScreen);
            if (!flow.IsDraggingCard && hasCard)
            {
                AddScreenTarget(cardScreen);
                var cCanvas = ToCanvasTopLeft(cardScreen);
                dragStartTag.gameObject.SetActive(true);
                dragStartTag.GetComponentInChildren<Text>().text = startLabel;
                float sx = Mathf.Clamp(cCanvas.center.x - 82f, 20f, 1720f);
                float sy = cCanvas.yMin + 8f;
                dragStartTag.anchoredPosition = new Vector2(sx, -sy);
                avoidRects.Add(new Rect(sx, sy, 164f, 34f));
            }
            AddCellTarget(targetCell);
            if (hasCell)
            {
                var cellCanvas = ToCanvasTopLeft(cellScreen);
                dragEndTag.gameObject.SetActive(true);
                dragEndTag.GetComponentInChildren<Text>().text = endLabel;
                float ex = Mathf.Clamp(cellCanvas.center.x - 82f, 20f, 1720f);
                float ey = Mathf.Max(84f, cellCanvas.yMin - 44f);
                dragEndTag.anchoredPosition = new Vector2(ex, -ey);
                avoidRects.Add(new Rect(ex, ey, 164f, 34f));
                // Also protect the drag-hover card preview area beside the target cell!
                avoidRects.Add(new Rect(cellCanvas.xMax, cellCanvas.yMin - 30f, 290f, 160f));

                if (!flow.IsDraggingCard && hasCard)
                {
                    DrawGuideArrow(cardScreen.center, cellScreen.center);
                    var midCanvas = (ToCanvasPoint(cardScreen.center) + ToCanvasPoint(cellScreen.center)) * .5f;
                    avoidRects.Add(new Rect(midCanvas.x - 90f, midCanvas.y - 90f, 180f, 180f));
                }
            }
        }

        void DrawGuideArrow(Vector2 fromScreen, Vector2 toScreen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(arrowGeometry.rectTransform, fromScreen, null, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(arrowGeometry.rectTransform, toScreen, null, out var b);
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            float pulse = .75f + .25f * Mathf.Sin(Time.unscaledTime * 7f);
            Color col = new Color(1f, .86f, .34f, pulse);
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = a, B = b, Color = col, Width = 5f });
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 22f + side * 12f, Color = col, Width = 5f });
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 22f - side * 12f, Color = col, Width = 5f });
        }

        void UpdatePromptCard(bool modal)
        {
            if (lastVisualStep != flow.TutorialStep || lastVisualModal != modal)
            {
                lastVisualStep = flow.TutorialStep;
                lastVisualModal = modal;
                popElapsed = 0f;
            }
            popElapsed = Mathf.Min(1f, popElapsed + Time.unscaledDeltaTime / .22f);
            float ease = Mathf.SmoothStep(0f, 1f, popElapsed);
            promptCg.alpha = ease;
            promptCard.localScale = Vector3.one * Mathf.Lerp(.93f, 1f, ease);

            if (modal)
            {
                portraitBox.gameObject.SetActive(false);
                tagText.rectTransform.anchoredPosition = new Vector2(22, -16);
                tagText.text = "跳过新手引导？";
                progressText.text = "";
                bodyText.rectTransform.anchoredPosition = new Vector2(22, -52);
                bodyText.rectTransform.sizeDelta = new Vector2(516, 76);
                bodyText.text = "跳过后将直接进入第 2 幕并解锁全部卡牌与自由操作，你可以随时自由发挥。";
                actionHintText.gameObject.SetActive(false);

                promptBg.raycastTarget = true;
                primaryBtn.gameObject.SetActive(true);
                secondaryBtn.gameObject.SetActive(true);
                primaryBtn.GetComponentInChildren<Text>().text = "确认跳过，自由战斗";
                secondaryBtn.GetComponentInChildren<Text>().text = "继续教学";
                var sr = (RectTransform)secondaryBtn.transform;
                var pr = (RectTransform)primaryBtn.transform;
                sr.anchoredPosition = new Vector2(22, -140);
                sr.sizeDelta = new Vector2(246, 46);
                pr.anchoredPosition = new Vector2(292, -140);
                pr.sizeDelta = new Vector2(246, 46);

                promptCard.sizeDelta = new Vector2(560, 206);
                FitCardBorders(promptCard);
                promptCard.anchoredPosition = new Vector2(680, -410);
                return;
            }

            DualTrackCopy.TutorialBeat(flow.TutorialStep, out DRole speaker, out string tag, out string body, out bool isIntro);
            bool awaitingHeroSelect =
                (flow.TutorialStep == 4 && flow.SelectedUnitId != "vanguard") ||
                (flow.TutorialStep == 13 && flow.SelectedUnitId != "mage") ||
                (flow.TutorialStep == 14 && flow.SelectedUnitId != "archer");
            if (awaitingHeroSelect)
            {
                string selectHint = DualTrackCopy.TutorialSelectUnitHint(flow.TutorialStep);
                if (!string.IsNullOrEmpty(selectHint)) body = selectHint;
            }
            portraitBox.gameObject.SetActive(true);
            ApplySpeakerPortrait(speaker);

            tagText.rectTransform.anchoredPosition = new Vector2(108, -12);
            tagText.text = tag;
            secondaryBtn.gameObject.SetActive(false);
            primaryBtn.gameObject.SetActive(isIntro);
            actionHintText.gameObject.SetActive(!isIntro);

            // Non-blocking on action steps so the bubble NEVER intercepts board clicks or card drops!
            promptBg.raycastTarget = isIntro;
            float w = isIntro ? 536f : 512f;
            float h = isIntro ? 168f : 132f;
            progressText.rectTransform.anchoredPosition = new Vector2(w - 90f, -12f);
            progressText.rectTransform.sizeDelta = new Vector2(74f, 28f);
            progressText.text = flow.TutorialStep + "/16";
            bodyText.rectTransform.anchoredPosition = new Vector2(108, -42);
            bodyText.rectTransform.sizeDelta = new Vector2(w - 124f, 68f);
            bodyText.text = body;
            actionHintText.rectTransform.anchoredPosition = new Vector2(108, -(h - 32f));
            actionHintText.rectTransform.sizeDelta = new Vector2(w - 124f, 24f);
            if (isIntro)
            {
                primaryBtn.GetComponentInChildren<Text>().text = "继续 >";
                var pr = (RectTransform)primaryBtn.transform;
                pr.anchoredPosition = new Vector2(w - 174f, -(h - 52f));
                pr.sizeDelta = new Vector2(158f, 38f);
            }

            promptCard.sizeDelta = new Vector2(w, h);
            FitCardBorders(promptCard);

            Vector2 desired = ChooseNonOccludingBubblePos(w, h, flow.TutorialStep);
            if (!hasBubblePos)
            {
                bubblePos = desired;
                hasBubblePos = true;
            }
            else
            {
                bubblePos = Vector2.Lerp(bubblePos, desired, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
            }
            promptCard.anchoredPosition = new Vector2(bubblePos.x, -bubblePos.y);
        }

        void ApplySpeakerPortrait(DRole speaker)
        {
            Color32 bg;
            string name;
            int spriteIdx;
            switch (speaker)
            {
                case DRole.Mage:
                    bg = new Color32(42, 108, 174, 255);
                    name = "术师";
                    spriteIdx = (int)UnitRole.Mage;
                    break;
                case DRole.Archer:
                    bg = new Color32(124, 68, 172, 255);
                    name = "射手";
                    spriteIdx = (int)UnitRole.Support;
                    break;
                default:
                    bg = new Color32(174, 62, 46, 255);
                    name = "先锋";
                    spriteIdx = (int)UnitRole.Warrior;
                    break;
            }
            portraitBg.color = bg;
            speakerNameText.text = name;
            if (flow.UnitSprites != null && spriteIdx >= 0 && spriteIdx < flow.UnitSprites.Length && flow.UnitSprites[spriteIdx] != null)
            {
                portraitImg.enabled = true;
                portraitImg.sprite = flow.UnitSprites[spriteIdx];
            }
            else
            {
                portraitImg.enabled = false;
            }
        }

        /// <summary>
        /// Zero-occlusion near-target auto-docking (F17):
        /// - Left-sidebar UI steps dock directly to the RIGHT of the sidebar panel.
        /// - Bottom Hand/Energy steps dock directly ABOVE the bottom bar.
        /// - Battlefield steps protect ALL alive units (heroes, enemies, HP bars, shield badges) + target cell,
        ///   preferring the closest zero-overlap spot right outside the combat cluster (e.g., lower meadow or right flank).
        /// </summary>
        Vector2 ChooseNonOccludingBubblePos(float w, float h, int step)
        {
            const float minX = 24f, maxX = 1896f, minY = 86f, gap = 24f;
            float maxY = (flow.IsHudHandVisible || flow.IsHudEnergyVisible) ? 772f : 1036f;

            // Step 1 highlights whole board -> dock cleanly at top-right safe area
            if (step == 1)
                return new Vector2(Mathf.Clamp(maxX - w, minX, maxX - w), 92f);

            Rect primary = default;
            bool hasPrimary = false;
            if (targets.Count > 0)
            {
                primary = targets[0];
                hasPrimary = true;
            }
            else if (polygons.Count > 0)
            {
                primary = Bounds(polygons[0]);
                hasPrimary = true;
            }

            // Left-sidebar UI intro steps (2, 3): dock right beside the highlighted panel!
            if (hasPrimary && (step == 2 || step == 3))
            {
                float x = Mathf.Clamp(primary.xMax + 26f, 396f, maxX - w);
                float y = Mathf.Clamp(primary.center.y - h * .5f, minY, 1036f - h);
                return new Vector2(x, y);
            }

            // Bottom hand / energy reveal steps (7, 8): dock cleanly directly above the bottom bar!
            if (hasPrimary && (step == 7 || step == 8))
            {
                float x = Mathf.Clamp(primary.center.x - w * .5f, 396f, maxX - w);
                float y = Mathf.Clamp(primary.yMin - 24f - h, minY, 760f - h);
                return new Vector2(x, y);
            }

            // Battlefield steps: protect EVERY alive unit + HP/shield bar so we NEVER cover heroes or enemies!
            Rect unitsUnion = default;
            bool hasUnitsUnion = false;
            if (flow.Board != null && flow.ViewCamera != null && flow.State != null)
            {
                foreach (var u in flow.State.Units)
                {
                    if (!u.Alive) continue;
                    if (!TryGetUnitCanvasRect(u.Id, out var ur)) continue;
                    // Pad upward to protect HP bar + Hearthstone armor shield badge
                    ur.yMin -= 54f;
                    ur.xMin -= 16f;
                    ur.xMax += 16f;
                    ur.yMax += 14f;
                    avoidRects.Add(ur);
                    if (!hasUnitsUnion) { unitsUnion = ur; hasUnitsUnion = true; }
                    else unitsUnion = Rect.MinMaxRect(
                        Mathf.Min(unitsUnion.xMin, ur.xMin), Mathf.Min(unitsUnion.yMin, ur.yMin),
                        Mathf.Max(unitsUnion.xMax, ur.xMax), Mathf.Max(unitsUnion.yMax, ur.yMax));
                }
            }

            float boardMinX = 396f; // Never overlap left party/action sidebar!
            var candidates = new List<Vector2>();
            if (hasUnitsUnion && hasPrimary)
            {
                // 1. Directly below the combat cluster (user's preferred lower meadow!), centered near target
                candidates.Add(new Vector2(primary.center.x - w * .5f, unitsUnion.yMax + gap));
                // 2. Directly right of the combat cluster, vertically near target
                candidates.Add(new Vector2(unitsUnion.xMax + gap, primary.center.y - h * .5f));
                // 3. Directly left of the combat cluster (if room right of sidebar)
                candidates.Add(new Vector2(unitsUnion.xMin - gap - w, primary.center.y - h * .5f));
                // 4. Directly above the combat cluster
                candidates.Add(new Vector2(primary.center.x - w * .5f, unitsUnion.yMin - gap - h));
            }
            if (hasPrimary)
            {
                candidates.Add(new Vector2(primary.center.x - w * .5f, primary.yMax + 110f));
                candidates.Add(new Vector2(primary.xMax + 120f, primary.center.y - h * .5f));
                candidates.Add(new Vector2(primary.xMin - 120f - w, primary.center.y - h * .5f));
            }
            // Guaranteed clear meadow / scenic flank fallbacks
            candidates.Add(new Vector2(720f, maxY - h));
            candidates.Add(new Vector2(maxX - w, 420f));
            candidates.Add(new Vector2(maxX - w, 96f));

            Vector2 best = candidates[0];
            float bestScore = float.MaxValue;
            foreach (var raw in candidates)
            {
                float x = Mathf.Clamp(raw.x, boardMinX, maxX - w);
                float y = Mathf.Clamp(raw.y, minY, maxY - h);
                var rect = new Rect(x, y, w, h);

                float overlap = 0f;
                for (int i = 0; i < avoidRects.Count; i++)
                    overlap += OverlapArea(rect, avoidRects[i]);

                float dist = hasPrimary ? Vector2.Distance(rect.center, primary.center) : 0f;
                // Strictly prefer 0 overlap, then pick the closest spot to the player's click target!
                float score = overlap * 1000f + dist * .25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = new Vector2(x, y);
                }
            }
            return best;
        }

        bool TryGetUnitCanvasRect(string unitId, out Rect canvasRect)
        {
            canvasRect = default;
            if (flow.Board == null || flow.ViewCamera == null) return false;
            var view = flow.Board.GetComponentsInChildren<UnitView>().FirstOrDefault(v => v.UnitId == unitId);
            if (view == null) return false;
            var sr = view.transform.Find("HD-2D unit billboard")?.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return false;
            var b = sr.sprite.bounds;
            var corners = new[]
            {
                new Vector3(b.min.x, b.min.y),
                new Vector3(b.min.x, b.max.y),
                new Vector3(b.max.x, b.max.y),
                new Vector3(b.max.x, b.min.y)
            };
            var pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                var p = flow.ViewCamera.WorldToScreenPoint(sr.transform.TransformPoint(corners[i]));
                if (p.z <= 0) return false;
                pts[i] = p;
            }
            canvasRect = ToCanvasTopLeft(Bounds(pts));
            return true;
        }

        static float OverlapArea(Rect a, Rect b)
        {
            float ox = Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
            float oy = Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
            return ox * oy;
        }

        static void FitCardBorders(RectTransform r)
        {
            var top = r.Find("Top border") as RectTransform;
            var bottom = r.Find("Bottom border") as RectTransform;
            var left = r.Find("Left border") as RectTransform;
            var right = r.Find("Right border") as RectTransform;
            if (top != null) top.sizeDelta = new Vector2(r.sizeDelta.x, 2);
            if (bottom != null) { bottom.sizeDelta = new Vector2(r.sizeDelta.x, 2); bottom.anchoredPosition = new Vector2(0, -r.sizeDelta.y + 2); }
            if (left != null) left.sizeDelta = new Vector2(2, r.sizeDelta.y);
            if (right != null) { right.sizeDelta = new Vector2(2, r.sizeDelta.y); right.anchoredPosition = new Vector2(r.sizeDelta.x - 2, 0); }
        }

        void UncoverWholeBoard(bool addTargetFrame = false)
        {
            var pts = new List<Vector2>();
            foreach (var c in new[] { new DPos(0, 0), new DPos(0, 6), new DPos(6, 0), new DPos(6, 6) })
            {
                if (TryGetCellPolygon(c, out var poly))
                    pts.AddRange(poly.Select(ToCanvasPoint));
            }
            if (pts.Count > 0)
            {
                var r = Bounds(pts);
                r.yMin -= 120f;
                r.xMin -= 24f;
                r.xMax += 24f;
                holes.Add(r);
                if (addTargetFrame) targets.Add(r);
            }
        }

        void AddReadableUi(string key)
        {
            if (hud.TryGetFocusRect(key, out var r))
                holes.Add(ToCanvasTopLeft(r));
        }

        void AddUiTarget(string key)
        {
            if (hud.TryGetFocusRect(key, out var r))
                AddScreenTarget(r);
        }

        void AddScreenTarget(Rect screenRect)
        {
            var c = ToCanvasTopLeft(screenRect);
            c.xMin -= 5; c.xMax += 5; c.yMin -= 5; c.yMax += 5;
            targets.Add(c);
            holes.Add(c);
            avoidRects.Add(c);
        }

        void AddUnitTarget(string unitId)
        {
            if (flow.Board == null || flow.ViewCamera == null) return;
            var view = flow.Board.GetComponentsInChildren<UnitView>().FirstOrDefault(v => v.UnitId == unitId);
            if (view == null) return;
            var sr = view.transform.Find("HD-2D unit billboard")?.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            var corners = new[]
            {
                new Vector3(b.min.x, b.min.y),
                new Vector3(b.min.x, b.max.y),
                new Vector3(b.max.x, b.max.y),
                new Vector3(b.max.x, b.min.y)
            };
            var pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                var p = flow.ViewCamera.WorldToScreenPoint(sr.transform.TransformPoint(corners[i]));
                if (p.z <= 0) return;
                pts[i] = p;
            }
            AddScreenTarget(Bounds(pts));
        }

        void AddCellTarget(DPos pos)
        {
            if (!TryGetCellPolygon(pos, out var pts)) return;
            var canvasPoly = pts.Select(ToCanvasPoint).ToArray();
            polygons.Add(canvasPoly);
            var b = Bounds(canvasPoly);
            holes.Add(b);
            avoidRects.Add(new Rect(b.xMin - 18f, b.yMin - 18f, b.width + 36f, b.height + 36f));
        }

        bool TryGetCellScreenBounds(DPos pos, out Rect rect)
        {
            rect = default;
            if (!TryGetCellPolygon(pos, out var pts)) return false;
            rect = Bounds(pts);
            return true;
        }

        bool TryGetCellPolygon(DPos pos, out Vector2[] pts)
        {
            pts = null;
            if (flow.Board == null || flow.ViewCamera == null) return false;
            Vector3 center = flow.Board.World(new GridPos(pos.X, pos.Y)) + Vector3.up * .085f;
            var offsets = new[]
            {
                new Vector3(-.46f, 0, -.46f),
                new Vector3(-.46f, 0, .46f),
                new Vector3(.46f, 0, .46f),
                new Vector3(.46f, 0, -.46f)
            };
            pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                var p = flow.ViewCamera.WorldToScreenPoint(center + offsets[i]);
                if (p.z <= 0) return false;
                pts[i] = p;
            }
            return true;
        }

        Vector2 ToCanvasPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, screen, null, out var local);
            return new Vector2(local.x - canvasRoot.rect.xMin, canvasRoot.rect.yMax - local.y);
        }

        Rect ToCanvasTopLeft(Rect screen)
        {
            var tl = ToCanvasPoint(new Vector2(screen.xMin, screen.yMax));
            var br = ToCanvasPoint(new Vector2(screen.xMax, screen.yMin));
            return Rect.MinMaxRect(tl.x, tl.y, br.x, br.y);
        }

        static Rect Bounds(IEnumerable<Vector2> pts)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var p in pts) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
