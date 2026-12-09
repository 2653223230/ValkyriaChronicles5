using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Zero-actor-restriction live preview overlay: draws knockback/pull arrows, AoE cells,
    /// and crystal-clear static callout pills (💥碰撞-2, ✦星爆-2, ⚡+1, 🃏+1, HP changes).
    /// </summary>
    public sealed class DualTrackPreviewOverlay : MonoBehaviour
    {
        private RectTransform root;
        private BoardView board;
        private Camera viewCamera;
        private Font font;
        private PreviewGeometry geometry;
        private readonly List<GameObject> tags = new List<GameObject>();
        private readonly List<GameObject> reticleTags = new List<GameObject>();
        private readonly List<Rect> placedRects = new List<Rect>();
        private readonly List<DPos> flankHintCells = new List<DPos>();
        private readonly List<DPos> attackableCells = new List<DPos>();
        private readonly List<DPos> enemyThreatCells = new List<DPos>();

        public void Initialize(RectTransform canvasRoot, BoardView boardView, Camera cam, Font uiFont)
        {
            board = boardView;
            viewCamera = cam;
            font = uiFont;
            root = BattleHud.Rect(canvasRoot, "DualTrack Live Preview", 0, 0, 1920, 1080);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            var geoGo = new GameObject("Preview Lines", typeof(RectTransform), typeof(CanvasRenderer), typeof(PreviewGeometry));
            geoGo.transform.SetParent(root, false);
            geometry = geoGo.GetComponent<PreviewGeometry>();
            var gr = geometry.rectTransform;
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = gr.offsetMax = Vector2.zero;
            geometry.raycastTarget = false;
        }

        public void Hide()
        {
            foreach (var go in tags)
                if (go != null) { go.SetActive(false); Destroy(go); }
            tags.Clear();
            placedRects.Clear();
            if (geometry != null)
            {
                geometry.Lines.Clear();
                DrawPersistedOverlays();
                geometry.SetVerticesDirty();
            }
        }

        public void SetFlankHintCells(IEnumerable<DPos> cells)
        {
            flankHintCells.Clear();
            if (cells != null) flankHintCells.AddRange(cells.Distinct());
            Hide();
        }

        public void ClearFlankHintCells()
        {
            if (flankHintCells.Count == 0) return;
            flankHintCells.Clear();
            Hide();
        }

        public void SetAttackableTargets(IEnumerable<DPos> cells)
        {
            attackableCells.Clear();
            if (cells != null) attackableCells.AddRange(cells.Distinct());
            RebuildReticleTags();
        }

        public void ClearAttackableTargets()
        {
            if (attackableCells.Count == 0 && reticleTags.Count == 0) return;
            attackableCells.Clear();
            RebuildReticleTags();
        }

        public void SetEnemyThreatCells(IEnumerable<DPos> cells)
        {
            enemyThreatCells.Clear();
            if (cells != null) enemyThreatCells.AddRange(cells.Distinct());
            Hide();
        }

        public void ClearEnemyThreatCells()
        {
            if (enemyThreatCells.Count == 0) return;
            enemyThreatCells.Clear();
            Hide();
        }

        void RebuildReticleTags()
        {
            foreach (var go in reticleTags)
                if (go != null) { go.SetActive(false); Destroy(go); }
            reticleTags.Clear();
            if (attackableCells.Count == 0 || board == null || viewCamera == null || root == null) return;

            foreach (var cell in attackableCells)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    root, viewCamera.WorldToScreenPoint(World(cell, 2.02f)), null, out var p);
                const float w = 78f, h = 28f;
                float x = Mathf.Clamp(p.x - root.rect.xMin - w * .5f, 386f, 1920f - w - 20f);
                float y = Mathf.Clamp(root.rect.yMax - p.y - h - 4f, 78f, 760f);

                var pill = BattleHud.Panel(root, "Attackable Reticle", x, y, w, h,
                    new Color32(198, 62, 24, 236), new Color32(255, 218, 120, 255));
                pill.GetComponent<Image>().raycastTarget = false;
                var lbl = BattleHud.Label(pill, "Text", 2, 2, w - 4, h - 4, 15, Color.white, font);
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.text = "◆ 可攻";
                lbl.raycastTarget = false;
                foreach (var g in pill.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                reticleTags.Add(pill.gameObject);
            }
        }

        void DrawPersistedOverlays()
        {
            if (board == null || viewCamera == null) return;
            if (enemyThreatCells.Count > 0)
            {
                Color threat = new Color(.95f, .26f, .22f, .78f);
                foreach (var cell in enemyThreatCells)
                    DrawCellOutline(cell, threat, .44f, 3.2f);
            }
            if (flankHintCells.Count > 0)
            {
                Color gold = new Color(1f, .82f, .24f, .96f);
                int tagBudget = 2;
                foreach (var cell in flankHintCells)
                {
                    DrawCellOutline(cell, gold, .46f, 4.2f);
                    DrawCellOutline(cell, new Color(1f, .95f, .65f, .75f), .36f, 2.2f);
                    if (tagBudget-- > 0)
                        SpawnTag(World(cell, .65f), "站此格可破盾!");
                }
            }
        }

        public void ShowPlan(DState before, DPlan plan)
        {
            Hide();
            if (before == null || plan == null || !plan.Valid || plan.After == null || board == null || viewCamera == null)
                return;

            // 1. Movement path
            if (plan.Path != null && plan.Path.Count > 1)
            {
                for (int i = 0; i < plan.Path.Count - 1; i++)
                    DrawWorldLine(World(plan.Path[i], .16f), World(plan.Path[i + 1], .16f), new Color(.28f, .96f, .88f), 4.5f);
                DrawCellOutline(plan.Path[plan.Path.Count - 1], new Color(.28f, .96f, .88f), .42f, 3.5f);
            }

            // 2. Affected AoE / target cells
            foreach (var cell in plan.AffectedCells.Distinct())
                DrawCellOutline(cell, new Color(1f, .70f, .24f, .9f), .45f, 3f);

            // 3. Displacements & Collisions arrows
            var cellBadges = new Dictionary<DPos, List<string>>();
            void AddBadge(DPos p, string text)
            {
                if (!DualTrackRules.Inside(p)) return;
                if (!cellBadges.TryGetValue(p, out var list))
                {
                    list = new List<string>();
                    cellBadges[p] = list;
                }
                if (!list.Contains(text)) list.Add(text);
            }

            foreach (var ev in plan.Events)
            {
                if (ev.Kind == DEventKind.Displace)
                {
                    DrawWorldArrow(World(ev.From, .24f), World(ev.To, .24f), new Color(1f, .78f, .28f), 4f);
                }
                else if (ev.Kind == DEventKind.Collision)
                {
                    DPos showAt = DualTrackRules.Inside(ev.To) ? ev.To : ev.From;
                    DrawWorldArrow(World(ev.From, .26f), World(showAt, .26f), new Color(1f, .40f, .20f), 5f);
                    AddBadge(showAt, "★碰撞 -2");
                }
                else if (ev.Kind == DEventKind.StarExplosion)
                {
                    AddBadge(ev.To, "★星爆 -2");
                }
                else if (ev.Kind == DEventKind.BarrelExplosion)
                {
                    AddBadge(ev.To, "★爆炸 -" + ev.Amount);
                }
                else if (ev.Kind == DEventKind.PropSpawned)
                {
                    DrawCellOutline(ev.To, new Color(.34f, .96f, .62f, .95f), .45f, 4f);
                    AddBadge(ev.To, "+ " + ev.Label);
                }
            }

            // 4. Unit HP / StarMark delta badges (only for units present in `before` so wave spawns aren't spoiled!)
            foreach (var oldU in before.Units)
            {
                if (!oldU.Alive) continue;
                var newU = plan.After.FindUnit(oldU.Id);
                if (newU == null) continue;
                DPos badgePos = newU.Alive ? newU.Position : oldU.Position;

                if (oldU.Hp != newU.Hp)
                {
                    string hpLine = "HP " + oldU.Hp + "→" + newU.Hp + (newU.Hp <= 0 ? " 击败!" : "");
                    AddBadge(badgePos, hpLine);
                }
                else if (oldU.Shield != newU.Shield)
                {
                    AddBadge(badgePos, "护盾 " + oldU.Shield + "→" + newU.Shield);
                }
                if (!oldU.StarMark && newU.StarMark && newU.Alive)
                    AddBadge(badgePos, "+ 【星痕】");
            }

            // 5. Global resource gain banner on primary target cell!
            var resourceNotes = new List<string>();
            if (plan.EnergyGained > 0) resourceNotes.Add("能量+" + plan.EnergyGained);
            if (plan.CardsDrawn > 0) resourceNotes.Add("抽牌+" + plan.CardsDrawn);
            if (plan.FlankedBonus)
                resourceNotes.Insert(0, plan.ShieldBroken > 0 ? ("★夹击破盾 -" + plan.ShieldBroken + "!") : "★夹击 +3伤!");
            if (resourceNotes.Count > 0)
            {
                DPos anchor = plan.AffectedCells.Count > 0
                    ? plan.AffectedCells[0]
                    : (plan.Path.Count > 0 ? plan.Path[plan.Path.Count - 1] : new DPos(3, 3));
                AddBadge(anchor, string.Join("  ", resourceNotes));
            }

            foreach (var kv in cellBadges)
                SpawnTag(World(kv.Key, 1.85f), string.Join("\n", kv.Value));

            geometry.SetVerticesDirty();
        }

        Vector3 World(DPos p, float y) => board.World(new GridPos(p.X, p.Y)) + Vector3.up * y;

        Vector2 ToScreenLocal(Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                geometry.rectTransform, viewCamera.WorldToScreenPoint(world), null, out var pt);
            return pt;
        }

        void DrawWorldLine(Vector3 a, Vector3 b, Color color, float width)
        {
            geometry.Lines.Add(new PreviewGeometry.Segment
            {
                A = ToScreenLocal(a),
                B = ToScreenLocal(b),
                Color = color,
                Width = width
            });
        }

        void DrawWorldArrow(Vector3 fromWorld, Vector3 toWorld, Color color, float width)
        {
            Vector2 a = ToScreenLocal(fromWorld);
            Vector2 b = ToScreenLocal(toWorld);
            if ((b - a).sqrMagnitude < 4f) return;
            Vector2 dir = (b - a).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x);
            geometry.Lines.Add(new PreviewGeometry.Segment { A = a, B = b, Color = color, Width = width });
            geometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 16f + side * 9f, Color = color, Width = width });
            geometry.Lines.Add(new PreviewGeometry.Segment { A = b, B = b - dir * 16f - side * 9f, Color = color, Width = width });
        }

        void DrawCellOutline(DPos cell, Color color, float size, float width)
        {
            if (!DualTrackRules.Inside(cell)) return;
            Vector3 c = World(cell, .09f);
            var corners = new[]
            {
                c + new Vector3(-size, 0, -size),
                c + new Vector3(size, 0, -size),
                c + new Vector3(size, 0, size),
                c + new Vector3(-size, 0, size)
            };
            for (int i = 0; i < 4; i++)
                DrawWorldLine(corners[i], corners[(i + 1) % 4], color, width);
        }

        void SpawnTag(Vector3 world, string text)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, viewCamera.WorldToScreenPoint(world), null, out var p);
            int lines = text.Split('\n').Length;
            float width = 208f;
            float height = 14f + lines * 24f;
            float x = Mathf.Clamp(p.x - root.rect.xMin - width * .5f, 390f, 1920f - width - 36f);
            float y = Mathf.Clamp(root.rect.yMax - p.y - height - 8f, 96f, 745f);

            var rect = new Rect(x, y, width, height);
            int guard = 0;
            while (placedRects.Any(r => r.Overlaps(rect)) && guard++ < 6)
            {
                rect.y = Mathf.Max(82f, rect.y - (height + 6f));
                if (rect.y <= 84f) rect.x = Mathf.Clamp(rect.x + width + 8f, 390f, 1920f - width - 36f);
            }
            placedRects.Add(rect);

            var panel = BattleHud.Panel(root, "Preview Badge", rect.x, rect.y, width, height, new Color(.10f, .17f, .16f, .95f), new Color(.92f, .76f, .38f));
            panel.GetComponent<Image>().raycastTarget = false;
            var label = BattleHud.Label(panel, "Copy", 10, 5, width - 20, height - 10, 18, new Color(1f, .94f, .76f), font);
            label.text = text;
            label.alignment = TextAnchor.MiddleCenter;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            foreach (var g in panel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            tags.Add(panel.gameObject);
        }
    }
}
