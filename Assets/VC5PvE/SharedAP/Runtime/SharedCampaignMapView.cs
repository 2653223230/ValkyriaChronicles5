using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VC5PvE.SharedAP
{
    /// <summary>Small scene landmarks for the three shared-AP campaign maps.</summary>
    public sealed class SharedCampaignMapView : MonoBehaviour
    {
        Transform root;
        int shownStage = int.MinValue;
        readonly List<Material> materials = new List<Material>();
        Material brushMaterial;
        Material entranceMaterial;
        string reinforcementPreviewKey;

        public IEnumerator WeaponEffect(BoardView board, SState before, SPlan plan, SAction action)
        {
            var actor = before.Find(action.ActorId);
            if (actor == null || !actor.Player || root == null) return null;
            var target = before.Find(action.TargetId);
            var card = before.Hand.FirstOrDefault(c => c.Id == action.CardId);
            bool groundSpell = actor.Role == SRole.Mage && card != null && card.Kind == SCard.Skill;
            if (target == null && !(groundSpell && action.Destination.HasValue)) return null;
            if (target != null && target.Player) return null;
            var center = groundSpell && action.Destination.HasValue ? action.Destination.Value : target.Position;
            var start = plan.After.Find(actor.Id).Position;
            var actorTransform = board.transform.Find("Units/Unit " + actor.Id);
            var actorView = actorTransform == null ? null : actorTransform.GetComponent<UnitView>();
            return PaintAttack(board, actorView, actor.Role, start, center, plan.Affected, before, plan.After);
        }

        IEnumerator PaintAttack(BoardView board, UnitView actorView, SRole role, SPos origin, SPos center, List<SPos> hits,
            SState before, SState after)
        {
            var effect = new GameObject("Watercolor " + role + " stroke").transform;
            effect.SetParent(root, false);
            Vector3 from = board.World(new GridPos(origin.X,origin.Y)) + Vector3.up * .64f;
            Vector3 to = board.World(new GridPos(center.X,center.Y)) + Vector3.up * .52f;
            Vector3 side = Vector3.Cross(Vector3.up,(to-from).normalized);
            bool sword = role == SRole.Vanguard, magic = role == SRole.Mage;
            Color ink = sword ? new Color(.78f,.24f,.12f) : magic ? new Color(.38f,.42f,.77f) : new Color(.64f,.37f,.13f);
            var stroke = Brush(effect, ink, sword ? .18f : .085f);
            var glint = Brush(effect, new Color(1f,.89f,.63f), sword ? .06f : .033f);
            var arrowhead = role == SRole.Archer ? Brush(effect, ink, .065f) : null;
            Vector3 forward=(to-from).normalized;
            float facing=Camera.main==null ? 1f : Mathf.Sign(Vector3.Dot(Camera.main.transform.right,forward));
            var blooms = new List<LineRenderer>();
            if (magic)
            {
                foreach (var cell in hits.Concat(new[] {center}).Distinct())
                {
                    var bloom = Brush(effect, cell == center ? ink : new Color(.76f,.49f,.69f), .075f);
                    bloom.transform.position = board.World(new GridPos(cell.X,cell.Y)) + Vector3.up*.18f;
                    bloom.useWorldSpace = false;
                    blooms.Add(bloom);
                }
            }
            var struck = new List<UnitView>();
            var defeated = new List<UnitView>();
            var flashes = new List<LineRenderer>();
            var eye = board.GetComponentInParent<SharedBattleController>()?.ViewCamera ?? Camera.main;
            float contact = sword ? .18f : magic ? .20f : .24f;
            bool landed = false;
            try
            {
                for (float elapsed=0; ; elapsed+=Time.deltaTime)
                {
                    if (effect == null) yield break;
                    float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.065f,contact,elapsed));
                    if (!landed && elapsed >= contact)
                    {
                        landed = true;
                        foreach (var target in before.Units)
                        {
                            var next = after.Find(target.Id);
                            if (target.Player || next == null) continue;
                            int damage = target.Hp - next.Hp;
                            int absorbed = target.Shield - next.Shield;
                            if (damage <= 0 && absorbed <= 0) continue;
                            var targetTransform = board.transform.Find("Units/Unit " + target.Id);
                            var view = targetTransform == null ? null : targetTransform.GetComponent<UnitView>();
                            if (view == null) continue;
                            struck.Add(view);
                            if (!next.Alive) defeated.Add(view);
                            view.UpdateHealthDisplay(next.Hp, next.MaxHp, next.Shield);
                            var color = damage > 0 ? new Color(.94f,.52f,.27f) : new Color(.54f,.83f,.91f);
                            view.PlayStatusEffect(color);
                            var label = damage > 0 ? "−" + damage : "格挡";
                            if (absorbed > 0) label += " 盾−" + absorbed;
                            view.ShowFloatingText(label,color);
                            Vector3 at=view.transform.position+Vector3.up*.80f;
                            Vector3 across=eye!=null?eye.transform.right:Vector3.right;
                            Vector3 up=eye!=null?eye.transform.up:Vector3.up;
                            for (int ray=0; ray<4; ray++)
                            {
                                float angle=(ray*90+28)*Mathf.Deg2Rad;
                                Vector3 direction=across*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                                var flick=Brush(effect,ray%2==0?new Color(1f,.94f,.73f):ink,.085f);
                                flick.sortingOrder=14;
                                flick.SetPositions(new[]{at+direction*.04f,at+direction*.14f,at+direction*(ray%2==0?.38f:.22f)});
                                flashes.Add(flick);
                            }
                        }
                    }
                    float recoil = Mathf.Sin(Mathf.PI * Mathf.Clamp01((elapsed-contact)/.13f));
                    foreach (var view in struck)
                        view.SetWeaponPose(new Vector3(-facing*.085f*recoil, .025f*recoil, 0), -facing*5f*recoil);
                    float fall = Mathf.SmoothStep(0,1,Mathf.InverseLerp(contact+.045f,.43f,elapsed));
                    foreach (var view in defeated)
                        view.SetWeaponPose(new Vector3(-facing*.13f*fall,-.14f*fall,0), -facing*(5f*recoil+19f*fall));
                    foreach (var flash in flashes) flash.widthMultiplier=Mathf.Clamp01(1-(elapsed-contact)/.14f);
                    float pose=Mathf.Sin(Mathf.PI*Mathf.Clamp01(elapsed/.40f));
                    if(actorView!=null)
                    {
                        float reach=sword?.26f:magic?.035f:-.09f;
                        actorView.SetWeaponPose(new Vector3(-facing*reach*pose,(magic?.14f:.04f)*pose,0),
                            facing*(sword?11f:magic?-5f:-7f)*pose);
                    }
                    Vector3 head=Vector3.Lerp(from,to,t);
                    Vector3 tail=Vector3.Lerp(from,to,Mathf.Clamp01(t-.42f));
                    if(sword)
                    {
                        head=to + side*Mathf.Lerp(-.48f,.48f,t) + Vector3.up*(.34f*Mathf.Sin(t*Mathf.PI));
                        tail=to + side*Mathf.Lerp(-.48f,.48f,Mathf.Max(0,t-.55f)) - Vector3.up*.12f;
                    }
                    float fade=Mathf.Clamp01((.43f-elapsed)/.14f);
                    stroke.widthMultiplier=fade; glint.widthMultiplier=fade;
                    stroke.SetPosition(0,tail);
                    stroke.SetPosition(1,(tail+head)*.5f + Vector3.up*(magic?.18f:.04f));
                    stroke.SetPosition(2,head);
                    glint.SetPosition(0,tail+Vector3.up*.03f);
                    glint.SetPosition(1,(tail+head)*.5f+Vector3.up*(magic?.22f:.08f));
                    glint.SetPosition(2,head);
                    if (arrowhead!=null)
                    {
                        arrowhead.widthMultiplier=fade;
                        arrowhead.SetPosition(0,head-forward*.18f+side*.075f);
                        arrowhead.SetPosition(1,head);
                        arrowhead.SetPosition(2,head-forward*.18f-side*.075f);
                    }
                    float burst=Mathf.Clamp01((elapsed-.17f)/.22f);
                    foreach(var bloom in blooms)
                    {
                        bloom.widthMultiplier=burst*fade;
                        bloom.positionCount=9;
                        for(int i=0;i<9;i++)
                        {
                            float angle=i*Mathf.PI/4f;
                            float radius=(i%2==0?.43f:.17f)*burst;
                            bloom.SetPosition(i,new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius));
                        }
                    }
                    if (elapsed >= .43f) break;
                    yield return null;
                }
            }
            finally
            {
                if(actorView!=null) actorView.SetWeaponPose(Vector3.zero,0);
                foreach (var view in struck) if (view != null) view.SetWeaponPose(Vector3.zero,0);
                if(effect!=null) Destroy(effect.gameObject);
            }
        }

        LineRenderer Brush(Transform parent, Color ink, float width)
        {
            if(brushMaterial==null)
            {
                brushMaterial=new Material(Shader.Find("Sprites/Default"));
                materials.Add(brushMaterial);
            }
            var go=new GameObject("Pigment");
            go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();
            line.sharedMaterial=brushMaterial;
            line.startColor=line.endColor=ink;
            line.widthCurve=new AnimationCurve(new Keyframe(0,.004f),new Keyframe(.66f,width),new Keyframe(1,.008f));
            line.positionCount=3;
            return line;
        }

        public void Refresh(SState state, BoardView board, Camera viewCamera = null, Texture2D[] landscapes = null)
        {
            if (state == null || board == null) return;
            if (shownStage != state.Stage)
            {
                Clear();
                shownStage = state.Stage;
                root = new GameObject("Shared campaign landmarks · stage " + state.Stage).transform;
                root.SetParent(board.transform, false);
                if (state.Stage > 0)
                    root.gameObject.AddComponent<SharedCampaignScenery>().Refresh(state, p => board.World(new GridPos(p.X,p.Y)));
                if (viewCamera != null && landscapes != null && state.Stage > 0 && state.Stage <= landscapes.Length)
                {
                    var backdrop = viewCamera.GetComponentInChildren<ScenicBackdrop>();
                    var surface = backdrop == null ? null : backdrop.GetComponent<Renderer>();
                    if (surface != null && landscapes[state.Stage-1] != null)
                    {
                        var block = new MaterialPropertyBlock();
                        surface.GetPropertyBlock(block);
                        block.SetTexture("_BaseMap",landscapes[state.Stage-1]);
                        surface.SetPropertyBlock(block);
                    }
                }
                if (state.Stage == 2) BuildOutpost(state, board);
            }
            if (state.Stage == 2)
            {
                RefreshOutpostStatus(state);
                RefreshReinforcementPreview(state, board);
            }
        }

        void BuildOutpost(SState state, BoardView board)
        {
            if (state.SupplyPoint.HasValue) BuildSupplyPoint(board, state.SupplyPoint.Value);
            if (state.TowerPosition.HasValue) BuildArrowTower(state, board, state.TowerPosition.Value);
        }

        void BuildSupplyPoint(BoardView board, SPos p)
        {
            Vector3 c = board.World(new GridPos(p.X, p.Y));
            var stone = Mat(new Color(.40f, .50f, .55f));
            var glow = Mat(new Color(.28f, .86f, .94f));
            Part(PrimitiveType.Cylinder, "Supply point plinth", c + Vector3.up * .10f, new Vector3(.84f, .17f, .84f), stone);
            var pine = Mat(new Color(.70f, .48f, .29f));
            var binding = Mat(new Color(.27f, .24f, .22f));
            var canvas = Mat(new Color(.87f, .78f, .58f));
            Vector3 load = c + new Vector3(-.24f, .34f, .21f);
            Part(PrimitiveType.Cube, "Supply crate", load, new Vector3(.45f,.28f,.32f), pine);
            Part(PrimitiveType.Cube, "Folded tarp", load + Vector3.up * .15f, new Vector3(.44f,.055f,.30f), canvas);
            foreach (float x in new[] { -.14f,.14f })
                Part(PrimitiveType.Cube, "Crate binding", load + new Vector3(x,.02f,0), new Vector3(.035f,.32f,.33f), binding);
            Vector3 mast = c + new Vector3(-.34f,0,.34f);
            Part(PrimitiveType.Cylinder,"Signal pole",mast + Vector3.up * .63f,new Vector3(.045f,.51f,.045f),pine);
            Bar(mast + new Vector3(.17f,1f,0),new Vector3(.34f,.21f,.028f),glow,0,"Supply mark");
            Ring(c, .68f, glow, "Supply point boundary");
        }

        void BuildArrowTower(SState state, BoardView board, SPos p)
        {
            Vector3 c = board.World(new GridPos(p.X, p.Y));
            var wood = Mat(new Color(.34f, .23f, .14f));
            var metal = Mat(new Color(.64f, .54f, .32f));
            var beacon = Mat(new Color(1f, .69f, .23f));
            var pine = Mat(new Color(.67f,.45f,.27f));
            for (int plank=0; plank<5; plank++)
                Part(PrimitiveType.Cube, "Arrow tower platform", c + new Vector3(0,.13f,(plank-2)*.16f), new Vector3(.82f,.10f,.145f), plank%2==0?pine:wood);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Part(PrimitiveType.Cube, "Arrow tower post", c + new Vector3(x*.38f,.30f,z*.38f), new Vector3(.075f,.63f,.075f), wood);
            // F3 is west of the platform. Leave that side and the top open.
            foreach (float z in new[] {-.38f,.38f})
                Part(PrimitiveType.Cube,"Arrow tower rail",c+new Vector3(0,.53f,z),new Vector3(.82f,.065f,.055f),pine);
            Part(PrimitiveType.Cube,"Arrow tower rail",c+new Vector3(.38f,.53f,0),new Vector3(.055f,.065f,.82f),pine);
            Vector3 post = c+new Vector3(.38f,0,.38f);
            Part(PrimitiveType.Cube,"Watch standard",post+Vector3.up*.64f,new Vector3(.055f,1.1f,.055f),wood);
            Part(PrimitiveType.Cube,"Arrow tower beacon",post+new Vector3(-.16f,1.05f,0),new Vector3(.32f,.18f,.025f),beacon);
            Part(PrimitiveType.Cylinder,"Standard finial",post+Vector3.up*1.22f,new Vector3(.075f,.04f,.075f),metal);
            Ring(c, .66f, Mat(new Color(.94f, .62f, .23f)), "Arrow tower boundary");
            BuildTowerFiringCells(state, board, p);
        }

        void BuildTowerFiringCells(SState state, BoardView board, SPos tower)
        {
            var material = Mat(new Color(.48f, .37f, .20f));
            for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++)
            {
                var cell = new SPos(x, y);
                if (cell.Distance(tower) == 0 || cell.Distance(tower) > 3 || state.Obstacles.Contains(cell) || !SharedRules.HasSight(state, tower, cell)) continue;
                var marker = new GameObject("Arrow tower firing lane"); marker.transform.SetParent(root, false);
                marker.transform.position = board.World(new GridPos(x, y)) + Vector3.up * .022f;
                var line = marker.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.loop = true;
                line.positionCount = 4; line.startWidth = .012f; line.endWidth = .012f; line.sharedMaterial = material;
                line.SetPositions(new[] { new Vector3(-.36f, 0, -.36f), new Vector3(.36f, 0, -.36f), new Vector3(.36f, 0, .36f), new Vector3(-.36f, 0, .36f) });
            }
        }

        void RefreshOutpostStatus(SState state)
        {
            if (state.SupplyPoint.HasValue)
            {
                var point = state.UnitAt(state.SupplyPoint.Value);
                bool occupiedByPlayer = point != null && point.Player;
                var mark = root == null ? null : root.Find("Supply mark");
                var supplyRenderer = mark == null ? null : mark.GetComponent<Renderer>();
                if (supplyRenderer != null && supplyRenderer.sharedMaterial != null)
                    supplyRenderer.sharedMaterial.color = state.CounterattackStarted && point != null && !point.Player
                        ? new Color(.97f, .30f, .20f) : state.SupplyClaimed ? new Color(.34f, .94f, .52f)
                        : occupiedByPlayer ? new Color(.48f, .96f, 1f) : new Color(.28f, .86f, .94f);
            }
            if (!state.TowerPosition.HasValue) return;
            var archer = state.Find("archer");
            bool occupied = archer != null && archer.Alive && archer.Position == state.TowerPosition.Value;
            // A tower-top glow reads occupancy without competing with targeting outlines.
            var beacon = root == null ? null : root.Find("Arrow tower beacon");
            var beaconRenderer = beacon == null ? null : beacon.GetComponent<Renderer>();
            if (beaconRenderer != null && beaconRenderer.sharedMaterial != null)
                beaconRenderer.sharedMaterial.color = occupied ? new Color(.25f, .88f, 1f) : new Color(1f, .69f, .23f);
        }

        void RefreshReinforcementPreview(SState state, BoardView board)
        {
            var units = state.Phase == SPhase.Player && state.CounterattackStarted && !state.ReinforcementsEntered
                ? SharedRules.ReinforcementPreview(state)
                : new List<SUnit>();
            string key = string.Join("|", units.Select(unit => unit.Id + ":" + unit.Position.X + "," + unit.Position.Y));
            if (key == reinforcementPreviewKey) return;
            reinforcementPreviewKey = key;

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                if (child.name.StartsWith("Reinforcement entrance "))
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            if (units.Count > 0 && entranceMaterial == null) entranceMaterial = Mat(new Color(1f, .55f, .20f));
            foreach (var unit in units)
            {
                Vector3 center = board.World(new GridPos(unit.Position.X, unit.Position.Y));
                var marker = new GameObject("Reinforcement entrance " + unit.Id).transform;
                marker.SetParent(root, false);
                marker.position = center + Vector3.up * .025f;
                var ring = marker.gameObject.AddComponent<LineRenderer>();
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 4;
                ring.startWidth = ring.endWidth = .035f;
                ring.sharedMaterial = entranceMaterial;
                ring.SetPositions(new[]
                {
                    new Vector3(-.34f, 0, -.34f), new Vector3(.34f, 0, -.34f),
                    new Vector3(.34f, 0, .34f), new Vector3(-.34f, 0, .34f)
                });
            }
        }

        void Ring(Vector3 center, float radius, Material material, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.loop = true;
            line.positionCount = 40; line.startWidth = .035f; line.endWidth = .035f; line.sharedMaterial = material;
            go.transform.position = center + Vector3.up * .035f;
            for (int i = 0; i < 40; i++)
            {
                float angle = i * Mathf.PI * 2f / 40f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius));
            }
        }

        void Bar(Vector3 position, Vector3 scale, Material material, float rotation, string name)
        {
            var go = Part(PrimitiveType.Cube, name, position, scale, material);
            go.transform.localRotation = Quaternion.Euler(0, rotation, 0);
        }

        GameObject Part(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(root, false);
            go.transform.position = position; go.transform.localScale = scale;
            var partRenderer = go.GetComponent<Renderer>(); if (partRenderer != null) partRenderer.sharedMaterial = material;
            var collider = go.GetComponent<Collider>(); if (collider != null) Destroy(collider);
            return go;
        }

        Material Mat(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            materials.Add(material); return material;
        }

        void Clear()
        {
            if (root != null) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
            root = null;
            reinforcementPreviewKey = null;
            entranceMaterial = null;
            foreach (var material in materials) if (material != null) Destroy(material);
            materials.Clear();
        }

        void OnDestroy() => Clear();
    }
}
