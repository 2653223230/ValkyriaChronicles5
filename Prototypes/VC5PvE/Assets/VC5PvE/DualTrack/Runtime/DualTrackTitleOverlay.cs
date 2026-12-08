using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Live watercolor title cover for "战场女武神5" (卡牌x战棋 · 线下试玩版v1.0).
    /// Renders over the live 3D floating island & sunlit dust motes with all 3 hero portraits
    /// and a fanned trio of iconic tactical cards so players immediately grasp the Card x SRPG identity.
    /// </summary>
    public sealed class DualTrackTitleOverlay : MonoBehaviour
    {
        static readonly Color32 PineDeep = new Color32(18, 36, 33, 232);
        static readonly Color32 PineCard = new Color32(28, 52, 46, 235);
        static readonly Color32 WarmPaper = new Color32(252, 242, 222, 255);
        static readonly Color32 GoldBright = new Color32(238, 196, 98, 255);
        static readonly Color32 GoldSoft = new Color32(250, 228, 166, 255);
        static readonly Color32 CrimsonBtn = new Color32(158, 62, 46, 255);
        static readonly Color32 InkDark = new Color32(42, 34, 30, 255);

        private DualTrackController flow;
        private Font font;
        private RectTransform root;
        private CanvasGroup cg;
        private RectTransform[] heroVisuals = new RectTransform[3];
        private Vector2[] heroBasePos = new Vector2[3];
        private RectTransform[] cardVisuals = new RectTransform[3];
        private Vector2[] cardBasePos = new Vector2[3];
        private RectTransform startBtnRect;
        private bool fadingOut;

        public bool IsVisible => root != null && root.gameObject.activeSelf;

        public void Build(DualTrackController owner, RectTransform canvasRoot, Font uiFont)
        {
            flow = owner;
            font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("Arial.ttf");

            var go = new GameObject("Title Cover Overlay", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvasRoot, false);
            root = go.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            cg = go.GetComponent<CanvasGroup>();

            // Soft full-screen backdrop letting the live sunlit island breathe through on the right
            var fullDim = BattleHud.Panel(root, "Backdrop Dim", 0, 0, 1920, 1080, new Color32(16, 32, 29, 132));
            fullDim.GetComponent<Image>().raycastTarget = true;

            // Left dark-pine editorial wing for crisp typography contrast
            var leftWing = BattleHud.Panel(root, "Left Editorial Wing", 0, 0, 920, 1080, new Color32(18, 36, 33, 214));
            leftWing.GetComponent<Image>().raycastTarget = false;
            var midFade = BattleHud.Panel(root, "Mid Transition Band", 920, 0, 180, 1080, new Color32(18, 36, 33, 96));
            midFade.GetComponent<Image>().raycastTarget = false;

            // Decorative gilt framing rails
            BattleHud.Panel(root, "Top Gilt Rail", 48, 38, 1824, 3, new Color32(238, 196, 98, 190)).GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(root, "Bottom Gilt Rail", 48, 1039, 1824, 3, new Color32(238, 196, 98, 190)).GetComponent<Image>().raycastTarget = false;
            BattleHud.Panel(root, "Left Gilt Accent", 92, 136, 6, 780, GoldBright).GetComponent<Image>().raycastTarget = false;

            BuildLeftBrandAndButtons();
            BuildRightHeroesAndCards();

            root.gameObject.SetActive(false);
        }

        void BuildLeftBrandAndButtons()
        {
            // Genre Pill
            var genrePill = BattleHud.Panel(root, "Genre Pill", 126, 146, 368, 40, PineCard, GoldBright);
            genrePill.GetComponent<Image>().raycastTarget = false;
            var genreTxt = BattleHud.Label(genrePill, "Genre Text", 12, 5, 344, 30, 19, GoldSoft, font);
            genreTxt.alignment = TextAnchor.MiddleCenter;
            genreTxt.text = "★ 策略战棋 × 构筑卡牌 · 双轨连携";
            genreTxt.raycastTarget = false;

            // Main Title + Soft Drop Shadow
            var titleShadow = BattleHud.Label(root, "Title Shadow", 130, 216, 760, 118, 88, new Color32(8, 18, 16, 210), font);
            titleShadow.fontStyle = FontStyle.Bold;
            titleShadow.text = "战场女武神5";
            titleShadow.raycastTarget = false;

            var titleMain = BattleHud.Label(root, "Title Main", 126, 210, 760, 118, 88, WarmPaper, font);
            titleMain.fontStyle = FontStyle.Bold;
            titleMain.text = "战场女武神5";
            titleMain.raycastTarget = false;

            // Subtitle & Gilt Divider
            BattleHud.Panel(root, "Title Rule", 126, 338, 560, 4, GoldBright).GetComponent<Image>().raycastTarget = false;
            var sub = BattleHud.Label(root, "Subtitle", 126, 356, 680, 46, 30, GoldBright, font);
            sub.fontStyle = FontStyle.Bold;
            sub.text = "卡牌x战棋 · 线下试玩版v1.0";
            sub.raycastTarget = false;

            var hook = BattleHud.Label(root, "Tagline", 126, 412, 700, 42, 22, new Color32(230, 238, 228, 255), font);
            hook.text = "免费战棋走位攒能量，超模战术牌改写战场地形！";
            hook.raycastTarget = false;

            // Three core-feature badges (instant Card x SRPG onboarding!)
            string[] features =
            {
                "◆ 免费战棋走位：移动攻击零耗费，分步卡位打配合",
                "◆ 战术卡牌改地形：造石柱、拉聚怪、引爆裂桶连锁",
                "◆ 以战养战引擎：撞墙重狙回能量，群伤星爆狂抽牌"
            };
            for (int i = 0; i < features.Length; i++)
            {
                var row = BattleHud.Panel(root, "Feature " + i, 126, 476 + i * 58, 668, 46, new Color32(30, 56, 50, 210), new Color32(214, 178, 102, 165));
                row.GetComponent<Image>().raycastTarget = false;
                var lbl = BattleHud.Label(row, "Text", 18, 8, 632, 30, 19, WarmPaper, font);
                lbl.text = features[i];
                lbl.raycastTarget = false;
            }

            // Primary Start Button
            var startBtn = BattleHud.ButtonAt(root, "开始游戏", 126, 694, 420, 84, font, OnStartCampaignClicked, true);
            startBtnRect = startBtn.GetComponent<RectTransform>();
            StyleCoverButton(startBtn, CrimsonBtn, GoldBright, 34, WarmPaper);
            var startHint = BattleHud.Label(startBtnRect, "Start Sub", 18, 56, 384, 22, 14, GoldSoft, font);
            startHint.alignment = TextAnchor.MiddleCenter;
            startHint.text = "从第1关三幕教学启程 · 3分钟轻松上手";
            startHint.raycastTarget = false;
            var mainStartTxt = startBtn.GetComponentInChildren<Text>(true);
            if (mainStartTxt != null && mainStartTxt != startHint)
            {
                mainStartTxt.rectTransform.anchoredPosition = new Vector2(0, 8);
                mainStartTxt.fontStyle = FontStyle.Bold;
            }

            // Secondary Skip-Tutorial Button
            var skipBtn = BattleHud.ButtonAt(root, "跳过教学 · 直接开打", 126, 798, 420, 58, font, OnStartSkipTutorialClicked, false);
            StyleCoverButton(skipBtn, PineCard, new Color32(182, 158, 106, 220), 22, GoldSoft);

            // Bottom-right Exit Button (friendly for offline .exe builds)
            var exitBtn = BattleHud.ButtonAt(root, "退出游戏", 1684, 954, 176, 52, font, OnExitClicked, false);
            StyleCoverButton(exitBtn, new Color32(32, 46, 44, 210), new Color32(170, 152, 118, 180), 20, WarmPaper);

            var footer = BattleHud.Label(root, "Footer Hint", 126, 968, 760, 32, 16, new Color32(204, 214, 200, 210), font);
            footer.text = "操作提示：左键走位/攻击 · 拖牌至棋盘释放 · 拖空白转视角 · 滚轮缩放";
            footer.raycastTarget = false;
        }

        void BuildRightHeroesAndCards()
        {
            // Soft showcase pedestal aura behind the squad
            var stageGlow = BattleHud.Panel(root, "Squad Showcase Back", 996, 132, 820, 760, new Color32(246, 232, 200, 30), new Color32(238, 196, 98, 110));
            stageGlow.GetComponent<Image>().raycastTarget = false;

            // Three Hero Portraits (Mage left-back, Archer right-back, Vanguard center-front!)
            int[] roleIndices = { (int)UnitRole.Mage, (int)UnitRole.Support, (int)UnitRole.Warrior };
            Vector2[] positions = { new Vector2(1010, -170), new Vector2(1430, -170), new Vector2(1180, -110) };
            Vector2[] sizes = { new Vector2(360, 480), new Vector2(360, 480), new Vector2(440, 560) };
            string[] names = { "Hero Mage", "Hero Archer", "Hero Vanguard" };

            for (int i = 0; i < 3; i++)
            {
                var hGo = new GameObject(names[i], typeof(RectTransform), typeof(Image));
                hGo.transform.SetParent(root, false);
                var hr = hGo.GetComponent<RectTransform>();
                hr.anchorMin = hr.anchorMax = new Vector2(0, 1);
                hr.pivot = new Vector2(0, 1);
                hr.anchoredPosition = positions[i];
                hr.sizeDelta = sizes[i];
                var img = hGo.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (flow != null && flow.UnitSprites != null && roleIndices[i] < flow.UnitSprites.Length && flow.UnitSprites[roleIndices[i]] != null)
                    img.sprite = flow.UnitSprites[roleIndices[i]];
                else
                    img.color = Color.clear;

                heroVisuals[i] = hr;
                heroBasePos[i] = positions[i];
            }

            // Three Fanned Watercolor Tactical Cards in the Foreground (Card x SRPG signature!)
            var cardSpecs = new (string Name, string Cost, string Desc, string ArtRes, Vector2 Pos, float Rot, bool Gold)[]
            {
                ("升起石柱", "1", "空地造墙挡箭\n撞墙额外+2伤", "VC5CampaignCards/card0", new Vector2(1038, -568), 9f, false),
                ("引力牵引", "1", "把周围敌人\n拉聚中心撞爆", "VC5CampaignCards/card2", new Vector2(1284, -542), 0f, false),
                ("十字夹击", "2", "左右包夹齐射\n破除护甲秒杀!", "VC5CampaignCards/card4", new Vector2(1530, -568), -9f, true)
            };

            for (int i = 0; i < cardSpecs.Length; i++)
            {
                var sp = cardSpecs[i];
                var cr = BuildCoverCard(sp.Name, sp.Cost, sp.Desc, sp.ArtRes, sp.Pos, sp.Rot, sp.Gold);
                cardVisuals[i] = cr;
                cardBasePos[i] = sp.Pos;
            }
        }

        RectTransform BuildCoverCard(string title, string cost, string desc, string artRes, Vector2 pos, float rotZ, bool goldHighlight)
        {
            Color32 edge = goldHighlight ? GoldBright : new Color32(198, 172, 126, 255);
            var card = BattleHud.Panel(root, "Cover Card " + title, pos.x, -pos.y, 216, 294, WarmPaper, edge);
            card.pivot = new Vector2(.5f, .5f);
            card.anchoredPosition = new Vector2(pos.x + 108f, pos.y - 147f);
            card.localRotation = Quaternion.Euler(0, 0, rotZ);

            var topBar = BattleHud.Panel(card, "Header", 6, 6, 204, 38, PineCard);
            var costBadge = BattleHud.Panel(topBar, "Cost", 6, 5, 28, 28, GoldBright);
            var costTxt = BattleHud.Label(costBadge, "Num", 0, 1, 28, 26, 18, InkDark, font);
            costTxt.alignment = TextAnchor.MiddleCenter;
            costTxt.fontStyle = FontStyle.Bold;
            costTxt.text = cost;

            var nameTxt = BattleHud.Label(topBar, "Name", 40, 4, 158, 30, 20, WarmPaper, font);
            nameTxt.fontStyle = FontStyle.Bold;
            nameTxt.text = title;

            var artFrame = BattleHud.Panel(card, "Art Frame", 10, 50, 196, 126, new Color32(42, 68, 60, 255), edge);
            var artSprite = Resources.Load<Sprite>(artRes);
            if (artSprite != null)
            {
                var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
                artGo.transform.SetParent(artFrame, false);
                var ar = artGo.GetComponent<RectTransform>();
                ar.anchorMin = Vector2.zero; ar.anchorMax = Vector2.one;
                ar.offsetMin = new Vector2(2, 2); ar.offsetMax = new Vector2(-2, -2);
                var img = artGo.GetComponent<Image>();
                img.sprite = artSprite;
                img.preserveAspect = false;
            }

            var bodyBg = BattleHud.Panel(card, "Body Bg", 10, 184, 196, 98, new Color32(246, 232, 204, 255));
            var descTxt = BattleHud.Label(bodyBg, "Desc", 10, 10, 176, 78, 17, InkDark, font);
            descTxt.alignment = TextAnchor.MiddleCenter;
            descTxt.text = desc;

            foreach (var g in card.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
            return card;
        }

        static void StyleCoverButton(Button btn, Color32 fill, Color32 border, int fontSize, Color32 textColor)
        {
            if (btn == null) return;
            var img = btn.targetGraphic as Image;
            if (img != null) img.color = fill;
            foreach (Transform child in btn.transform)
            {
                if (child.name.EndsWith("border", StringComparison.Ordinal))
                {
                    var bi = child.GetComponent<Image>();
                    if (bi != null) bi.color = border;
                }
            }
            var txt = btn.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.fontSize = fontSize;
                txt.color = textColor;
            }
        }

        public void ShowImmediate()
        {
            if (root == null) return;
            StopAllCoroutines();
            fadingOut = false;
            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
            root.localScale = Vector3.one;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
        }

        public void HideImmediate()
        {
            if (root == null) return;
            StopAllCoroutines();
            fadingOut = false;
            root.gameObject.SetActive(false);
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeSelf || fadingOut) return;
            root.SetAsLastSibling();
            float t = Time.unscaledTime;
            for (int i = 0; i < heroVisuals.Length; i++)
            {
                if (heroVisuals[i] == null) continue;
                float bob = Mathf.Sin(t * 1.9f + i * 1.3f) * 6f;
                heroVisuals[i].anchoredPosition = heroBasePos[i] + new Vector2(0f, bob);
            }
            for (int i = 0; i < cardVisuals.Length; i++)
            {
                if (cardVisuals[i] == null) continue;
                float bob = Mathf.Sin(t * 2.2f + i * 1.1f + .6f) * 7f;
                cardVisuals[i].anchoredPosition = new Vector2(cardBasePos[i].x + 108f, cardBasePos[i].y - 147f + bob);
            }
            if (startBtnRect != null)
            {
                float s = 1f + Mathf.Sin(t * 3.2f) * .014f;
                startBtnRect.localScale = new Vector3(s, s, 1f);
            }
        }

        void OnStartCampaignClicked()
        {
            if (fadingOut) return;
            StartCoroutine(FadeOutAndEnter(skipTutorial: false));
        }

        void OnStartSkipTutorialClicked()
        {
            if (fadingOut) return;
            StartCoroutine(FadeOutAndEnter(skipTutorial: true));
        }

        void OnExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator FadeOutAndEnter(bool skipTutorial)
        {
            fadingOut = true;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            const float dur = .34f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                cg.alpha = 1f - k;
                root.localScale = Vector3.one * Mathf.Lerp(1f, 1.04f, k);
                yield return null;
            }
            root.gameObject.SetActive(false);
            fadingOut = false;
            flow?.DismissTitleAndBegin(skipTutorial);
        }
    }
}
