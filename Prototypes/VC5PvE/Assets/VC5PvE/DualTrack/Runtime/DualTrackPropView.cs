using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VC5PvE.DualTrack
{
    /// <summary>
    /// Renders dynamic tactical props (NaturalRock, StonePillar, ExplosiveBarrel, WindZone)
    /// and plays snappy collision slams, chain explosions, and camera micro-shakes.
    /// </summary>
    public sealed class DualTrackPropView : MonoBehaviour
    {
        private BoardView board;
        private Camera viewCamera;
        private Transform propRoot;
        private Transform fxRoot;
        private readonly Dictionary<string, Transform> propObjects = new Dictionary<string, Transform>();
        private readonly List<Transform> windArrows = new List<Transform>();
        private readonly List<Material> generatedMaterials = new List<Material>();
        private Material stoneMat, pillarMat, pillarRunesMat, woodMat, bandMat, sparkMat, windMat, lineMat;

        public void Configure(BoardView boardView, Camera cam)
        {
            board = boardView;
            viewCamera = cam != null ? cam : Camera.main;
            EnsureMaterials();
            if (propRoot == null)
            {
                propRoot = new GameObject("DualTrack Tactical Props").transform;
                propRoot.SetParent(transform, false);
            }
            if (fxRoot == null)
            {
                fxRoot = new GameObject("DualTrack Combat FX").transform;
                fxRoot.SetParent(transform, false);
            }
        }

        void EnsureMaterials()
        {
            if (stoneMat != null) return;
            stoneMat = MakeLit(new Color(.74f, .73f, .64f));
            pillarMat = MakeLit(new Color(.63f, .75f, .74f));
            pillarRunesMat = MakeUnlit(new Color(.36f, .92f, .88f));
            woodMat = MakeLit(new Color(.62f, .33f, .19f));
            bandMat = MakeLit(new Color(.82f, .20f, .16f));
            sparkMat = MakeUnlit(new Color(1f, .86f, .28f));
            windMat = MakeUnlit(new Color(.35f, .95f, .85f));
            lineMat = new Material(Shader.Find("Sprites/Default"));
            generatedMaterials.Add(lineMat);
        }

        Material MakeLit(Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            var m = new Material(s) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .15f);
            generatedMaterials.Add(m);
            return m;
        }

        Material MakeUnlit(Color color)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(s) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            generatedMaterials.Add(m);
            return m;
        }

        public void SyncProps(DState state)
        {
            if (board == null || state == null) return;
            EnsureMaterials();
            if (propRoot == null) Configure(board, viewCamera);

            foreach (var kv in propObjects)
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            propObjects.Clear();
            windArrows.Clear();

            foreach (var p in state.Props)
            {
                if (p.Kind != DPropKind.WindZone && p.Hp <= 0) continue;
                if (p.Kind == DPropKind.WindZone && p.RemainingRounds <= 0) continue;

                Vector3 world = board.World(new GridPos(p.Position.X, p.Position.Y));
                Transform node;
                switch (p.Kind)
                {
                    case DPropKind.NaturalRock:
                        node = BuildNaturalRock(world, p.Id);
                        break;
                    case DPropKind.StonePillar:
                        node = BuildStonePillar(world, p);
                        break;
                    case DPropKind.ExplosiveBarrel:
                        node = BuildExplosiveBarrel(world, p);
                        break;
                    default:
                        node = BuildWindZone(world, p);
                        break;
                }
                propObjects[p.Id] = node;
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < windArrows.Count; i++)
            {
                var arrow = windArrows[i];
                if (arrow == null) continue;
                float pulse = Mathf.Repeat(t * 1.4f + i * .35f, 1f);
                arrow.localPosition = new Vector3(0f, .06f, Mathf.Lerp(-.24f, .24f, pulse));
            }
            if (viewCamera != null)
            {
                foreach (var kv in propObjects)
                {
                    if (kv.Value == null) continue;
                    var badge = kv.Value.Find("Prop Badge");
                    if (badge != null) badge.rotation = viewCamera.transform.rotation;
                }
            }
        }

        Transform BuildNaturalRock(Vector3 world, string id)
        {
            var root = new GameObject("Rock " + id).transform;
            root.SetParent(propRoot, false);
            root.position = world;
            Part(root, PrimitiveType.Cube, new Vector3(0, .06f, 0), new Vector3(.92f, .12f, .92f), stoneMat);
            Part(root, PrimitiveType.Cube, new Vector3(-.03f, .29f, .02f), new Vector3(.80f, .36f, .78f), stoneMat);
            Part(root, PrimitiveType.Cube, new Vector3(.04f, .57f, -.03f), new Vector3(.64f, .26f, .62f), stoneMat);
            return root;
        }

        Transform BuildStonePillar(Vector3 world, DProp p)
        {
            var root = new GameObject("Pillar " + p.Id).transform;
            root.SetParent(propRoot, false);
            root.position = world;
            Part(root, PrimitiveType.Cube, new Vector3(0, .07f, 0), new Vector3(.82f, .14f, .82f), stoneMat);
            Part(root, PrimitiveType.Cube, new Vector3(0, .46f, 0), new Vector3(.60f, .68f, .60f), pillarMat);
            Part(root, PrimitiveType.Cube, new Vector3(0, .84f, 0), new Vector3(.70f, .10f, .70f), stoneMat);
            Part(root, PrimitiveType.Cube, new Vector3(0, .46f, -.31f), new Vector3(.12f, .46f, .03f), pillarRunesMat);
            Part(root, PrimitiveType.Cube, new Vector3(-.31f, .46f, 0), new Vector3(.03f, .46f, .12f), pillarRunesMat);
            AddWorldBadge(root, "石柱 " + p.Hp + "/" + p.MaxHp, new Color(.78f, .98f, .95f), 1.15f);
            return root;
        }

        Transform BuildExplosiveBarrel(Vector3 world, DProp p)
        {
            var root = new GameObject("Barrel " + p.Id).transform;
            root.SetParent(propRoot, false);
            root.position = world;
            Part(root, PrimitiveType.Cylinder, new Vector3(0, .30f, 0), new Vector3(.54f, .29f, .54f), woodMat);
            Part(root, PrimitiveType.Cylinder, new Vector3(0, .42f, 0), new Vector3(.57f, .045f, .57f), bandMat);
            Part(root, PrimitiveType.Cylinder, new Vector3(0, .18f, 0), new Vector3(.57f, .045f, .57f), bandMat);
            Part(root, PrimitiveType.Sphere, new Vector3(0, .64f, 0), new Vector3(.15f, .15f, .15f), sparkMat);
            AddWorldBadge(root, "爆裂桶·3伤", new Color(1f, .86f, .42f), .96f);
            return root;
        }

        Transform BuildWindZone(Vector3 world, DProp p)
        {
            var root = new GameObject("Wind " + p.Id).transform;
            root.SetParent(propRoot, false);
            root.position = world;
            // BoardView.World maps +X -> +world.x and +Y -> -world.z
            Vector3 dir = new Vector3(p.DirX, 0f, -p.DirY).normalized;
            if (dir.sqrMagnitude > .01f)
                root.rotation = Quaternion.LookRotation(dir, Vector3.up);

            var pad = Part(root, PrimitiveType.Cylinder, new Vector3(0, .02f, 0), new Vector3(.82f, .01f, .82f), windMat);
            pad.GetComponent<Renderer>().sharedMaterial = MakeUnlit(new Color(.24f, .86f, .78f, .45f));

            var chevron = new GameObject("Chevron").transform;
            chevron.SetParent(root, false);
            var left = Part(chevron, PrimitiveType.Cube, new Vector3(-.12f, 0, 0), new Vector3(.28f, .02f, .06f), sparkMat);
            left.localRotation = Quaternion.Euler(0, 35f, 0);
            var right = Part(chevron, PrimitiveType.Cube, new Vector3(.12f, 0, 0), new Vector3(.28f, .02f, .06f), sparkMat);
            right.localRotation = Quaternion.Euler(0, -35f, 0);
            windArrows.Add(chevron);
            return root;
        }

        void AddWorldBadge(Transform parent, string text, Color color, float height)
        {
            var badge = new GameObject("Prop Badge").transform;
            badge.SetParent(parent, false);
            badge.localPosition = new Vector3(0f, height, 0f);
            if (viewCamera != null) badge.rotation = viewCamera.transform.rotation;
            var tm = badge.gameObject.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 42;
            tm.characterSize = .052f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
        }

        static Transform Part(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return go.transform;
        }

        public IEnumerator AnimatePopIn(DPos pos)
        {
            foreach (var kv in propObjects)
            {
                if (kv.Value == null) continue;
                Vector3 target = board.World(new GridPos(pos.X, pos.Y));
                if ((kv.Value.position - target).sqrMagnitude < .05f)
                {
                    var tr = kv.Value;
                    Vector3 basePos = tr.position;
                    for (float t = 0; t < .16f; t += Time.deltaTime)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, t / .16f);
                        tr.position = basePos + Vector3.down * (1f - k) * .65f;
                        tr.localScale = new Vector3(1f, Mathf.Max(.1f, k), 1f);
                        yield return null;
                    }
                    tr.position = basePos;
                    tr.localScale = Vector3.one;
                    break;
                }
            }
        }

        public IEnumerator PlayImpactBurst(DPos cell, Color color, string popup, float radius = .65f, bool shakeCamera = true)
        {
            if (board == null) yield break;
            EnsureMaterials();
            Vector3 center = board.World(new GridPos(cell.X, cell.Y)) + Vector3.up * .35f;
            var fx = new GameObject("Impact Burst").transform;
            fx.SetParent(fxRoot, false);
            fx.position = center;

            var ring = new GameObject("Ring", typeof(LineRenderer)).GetComponent<LineRenderer>();
            ring.transform.SetParent(fx, false);
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 24;
            ring.sharedMaterial = lineMat;
            ring.startColor = ring.endColor = color;

            if (!string.IsNullOrEmpty(popup))
            {
                var label = new GameObject("Burst Text").transform;
                label.SetParent(fx, false);
                label.localPosition = Vector3.up * .65f;
                if (viewCamera != null) label.rotation = viewCamera.transform.rotation;
                var tm = label.gameObject.AddComponent<TextMesh>();
                tm.text = popup;
                tm.fontSize = 56;
                tm.characterSize = .065f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.fontStyle = FontStyle.Bold;
                tm.color = color;
            }

            Vector3 camOrig = viewCamera != null ? viewCamera.transform.position : Vector3.zero;
            float duration = .22f;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float k = Mathf.Clamp01(elapsed / duration);
                float r = Mathf.Lerp(.12f, radius, k);
                ring.startWidth = ring.endWidth = Mathf.Lerp(.11f, .01f, k);
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI * 2f / 24f;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
                if (shakeCamera && viewCamera != null && elapsed < .09f)
                {
                    float amp = (1f - elapsed / .09f) * .09f;
                    viewCamera.transform.position = camOrig + new Vector3(
                        Mathf.Sin(elapsed * 190f) * amp,
                        Mathf.Cos(elapsed * 150f) * amp,
                        0f);
                }
                else if (shakeCamera && viewCamera != null)
                {
                    viewCamera.transform.position = camOrig;
                }
                yield return null;
            }
            if (shakeCamera && viewCamera != null) viewCamera.transform.position = camOrig;
            if (fx != null) Destroy(fx.gameObject);
        }

        private void OnDestroy()
        {
            foreach (var m in generatedMaterials)
                if (m != null) Destroy(m);
            generatedMaterials.Clear();
        }
    }
}
