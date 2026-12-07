using System.Collections.Generic;
using System.Linq;
using VC5PvE.SharedAP;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Hand-holding 8-step spotlight tutorial overlay for Stage 1.
    /// Highlights exact board cells, units, and drag-from-card-to-cell paths with golden frames.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class DualTrackTutorialOverlay : MonoBehaviour
    {
        private DualTrackController flow;
        private DualTrackHud hud;
        private RectTransform canvasRoot, root, promptCard;
        private SharedFocusGraphic graphic;
        private PreviewGeometry arrowGeometry;
        private Image modalBlocker;
        private Text titleText, bodyText;
        private Button primaryBtn, secondaryBtn;
        private RectTransform dragStartTag, dragEndTag;

        private readonly List<Rect> targets = new List<Rect>();
        private readonly List<Rect> holes = new List<Rect>();
        private readonly List<Vector2[]> polygons = new List<Vector2[]>();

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
            modalBlocker.color = Color.clear;
            modalBlocker.raycastTarget = true;

            promptCard = BattleHud.Panel(root, "Tutorial Prompt Box", 1180, 140, 680, 224, new Color32(255, 246, 228, 255), new Color32(218, 172, 84, 255));
            var header = BattleHud.Panel(promptCard, "Prompt Header", 0, 0, 680, 48, new Color32(36, 62, 56, 255));
            header.GetComponent<Image>().raycastTarget = false;
            titleText = BattleHud.Label(header, "Title", 18, 7, 644, 34, 23, new Color32(242, 204, 118, 255), font);
            bodyText = BattleHud.Label(promptCard, "Body", 20, 60, 640, 96, 20, new Color32(44, 38, 34, 255), font);
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.raycastTarget = false;
            bodyText.raycastTarget = false;

            primaryBtn = BattleHud.ButtonAt(promptCard, "Primary", 20, 164, 640, 48, font, OnPrimaryClicked, true);
            secondaryBtn = BattleHud.ButtonAt(promptCard, "Secondary", 20, 164, 308, 48, font, OnSecondaryClicked);
            primaryBtn.targetGraphic.color = new Color32(118, 62, 48, 255);
            secondaryBtn.targetGraphic.color = new Color32(36, 62, 56, 255);
            primaryBtn.GetComponentInChildren<Text>().color = Color.white;
            secondaryBtn.GetComponentInChildren<Text>().color = Color.white;

            dragStartTag = BuildCueTag("按住此牌", new Color32(36, 62, 56, 255), font);
            dragEndTag = BuildCueTag("拖到 D2 松手!", new Color32(168, 76, 42, 255), font);

            root.gameObject.SetActive(false);
        }

        RectTransform BuildCueTag(string text, Color bg, Font font)
        {
            var tag = BattleHud.Panel(root, "Cue " + text, 0, 0, 164, 34, bg, new Color32(240, 198, 96, 255));
            var lbl = BattleHud.Label(tag, "Text", 6, 4, 152, 26, 17, Color.white, font);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.text = text;
            foreach (var g in tag.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            tag.gameObject.SetActive(false);
            return tag;
        }

        void OnPrimaryClicked()
        {
            if (flow.TutorialModalConfirmSkip) flow.ConfirmSkipTutorial();
            else if (flow.TutorialStep == 1) flow.AdvanceIntroStep1();
            else if (flow.TutorialStep == 11) flow.FinishStep11Tutorial();
        }

        void OnSecondaryClicked()
        {
            if (flow.TutorialModalConfirmSkip) flow.CancelSkipTutorial();
        }

        void LateUpdate()
        {
            if (root == null || flow == null || flow.State == null) return;
            bool active = flow.TutorialStep > 0 && flow.State.Stage == 1 &&
                          flow.State.Phase != DPhase.Won && flow.State.Phase != DPhase.Lost;
            root.gameObject.SetActive(active);
            if (!active) return;

            root.SetAsLastSibling();
            targets.Clear();
            holes.Clear();
            polygons.Clear();
            arrowGeometry.Lines.Clear();
            dragStartTag.gameObject.SetActive(false);
            dragEndTag.gameObject.SetActive(false);

            bool modal = flow.TutorialModalConfirmSkip;
            modalBlocker.gameObject.SetActive(modal);

            if (!modal && !flow.Busy)
                PopulateStepTargets(flow.TutorialStep);

            // Progressive UI illumination: reveal energy/hand/party/infocard right when introduced!
            AddReadableUi("energy");
            AddReadableUi("skip");
            if (flow.TutorialStep >= 3) AddReadableUi("infocard");
            if (flow.TutorialStep >= 2) AddReadableUi("party");

            // Keep whole board crisp & bright during action/combo/free steps so badges & blue shield pop!
            if (flow.IsDraggingCard || flow.TutorialStep == 1 || flow.TutorialStep >= 3)
                UncoverWholeBoard();

            UpdatePromptCard(modal);
            arrowGeometry.SetVerticesDirty();

            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6f);
            Color gold = Color.Lerp(new Color32(226, 178, 72, 255), Color.white, pulse * .35f);
            graphic.SetGeometry(holes, targets, polygons, gold);
        }

        void PopulateStepTargets(int step)
        {
            switch (step)
            {
                case 1:
                    AddUnitTarget("captain");
                    AddCellTarget(new DPos(3, 2)); // D3
                    AddUiTarget("hand");
                    AddUiTarget("energy");
                    break;
                case 2:
                    AddUiTarget("party");
                    AddUnitTarget("vanguard");
                    AddCellTarget(new DPos(1, 4)); // B5
                    break;
                case 3:
                    ShowCardDragGuide("cardkind:RaisePillar", new DPos(1, 1), "按住石柱牌", "拖到 B2 松手!");
                    break;
                case 4:
                    AddCellTarget(new DPos(1, 3)); // B4
                    break;
                case 5:
                    AddUnitTarget("scout_a");
                    AddCellTarget(new DPos(1, 2)); // B3
                    break;
                case 6:
                    AddCellTarget(new DPos(2, 2)); // C3
                    break;
                case 7:
                    if (flow.SelectedUnitId != "mage")
                    {
                        AddUnitTarget("mage");
                        AddCellTarget(new DPos(3, 4)); // D5
                    }
                    else
                    {
                        AddUnitTarget("captain");
                        AddCellTarget(new DPos(3, 2)); // D3
                    }
                    break;
                case 8:
                    if (flow.SelectedUnitId != "archer")
                    {
                        AddUnitTarget("archer");
                        AddCellTarget(new DPos(4, 4)); // E5
                    }
                    else
                    {
                        AddUnitTarget("crossbow_a");
                        AddCellTarget(new DPos(4, 2)); // E3
                    }
                    break;
                case 9:
                    AddCellTarget(new DPos(4, 2)); // E3 golden flank cell
                    break;
                case 10:
                    ShowCardDragGuide("cardkind:CrossPincer", new DPos(3, 2), "按住破盾牌", "拖到队长松手!");
                    break;
                case 11:
                    AddUiTarget("hand");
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
                dragStartTag.anchoredPosition = new Vector2(Mathf.Clamp(cCanvas.center.x - 82f, 20f, 1720f), -(cCanvas.yMin + 8f));
            }
            AddCellTarget(targetCell);
            if (hasCell)
            {
                var cellCanvas = ToCanvasTopLeft(cellScreen);
                dragEndTag.gameObject.SetActive(true);
                dragEndTag.GetComponentInChildren<Text>().text = endLabel;
                dragEndTag.anchoredPosition = new Vector2(cellCanvas.center.x - 82f, -(cellCanvas.yMin - 44f));

                if (!flow.IsDraggingCard && hasCard)
                    DrawGuideArrow(cardScreen.center, cellScreen.center);
            }
        }

        void DrawGuideArrow(Vector2 fromScreen, Vector2 toScreen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(arrowGeometry.rectTransform, fromScreen, null, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(arrowGeometry.rectTransform, toScreen, null, out var b);
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Color col = new Color(1f, .86f, .34f, .95f);
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = a, B = b, Color = col, Width = 5f });
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 22f + side * 12f, Color = col, Width = 5f });
            arrowGeometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 22f - side * 12f, Color = col, Width = 5f });
        }

        void UpdatePromptCard(bool modal)
        {
            if (modal)
            {
                titleText.text = "跳过新手引导？";
                bodyText.text = "跳过后将直接解锁手牌与全部操作，保留当前战局让你自由发挥。";
                primaryBtn.gameObject.SetActive(true);
                secondaryBtn.gameObject.SetActive(true);
                primaryBtn.GetComponentInChildren<Text>().text = "确认跳过，自由战斗";
                secondaryBtn.GetComponentInChildren<Text>().text = "继续教学";
                var pr = (RectTransform)primaryBtn.transform;
                var sr = (RectTransform)secondaryBtn.transform;
                sr.anchoredPosition = new Vector2(20, -162);
                sr.sizeDelta = new Vector2(306, 48);
                pr.anchoredPosition = new Vector2(354, -162);
                pr.sizeDelta = new Vector2(306, 48);
                promptCard.sizeDelta = new Vector2(680, 226);
                FitCardBorders(promptCard);
                promptCard.anchoredPosition = new Vector2(620, -400);
                return;
            }

            DualTrackCopy.TutorialCopy(flow.TutorialStep, out string t, out string b);
            titleText.text = t;
            bodyText.text = b;
            secondaryBtn.gameObject.SetActive(false);

            bool showActionBtn = flow.TutorialStep == 1 || flow.TutorialStep == 11;
            primaryBtn.gameObject.SetActive(showActionBtn);
            if (showActionBtn)
            {
                primaryBtn.GetComponentInChildren<Text>().text = flow.TutorialStep == 1 ? "明白，开始赚能量！" : "太棒了，开始自由练手！";
                var pr = (RectTransform)primaryBtn.transform;
                pr.anchoredPosition = new Vector2(20, -168);
                pr.sizeDelta = new Vector2(640, 48);
            }

            promptCard.sizeDelta = new Vector2(680, showActionBtn ? 232 : 176);
            FitCardBorders(promptCard);
            promptCard.anchoredPosition = new Vector2(1208, -96);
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

        void UncoverWholeBoard()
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
                r.yMin -= 140f;
                r.xMin -= 30f;
                r.xMax += 30f;
                holes.Add(r);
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
            holes.Add(Bounds(canvasPoly));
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
