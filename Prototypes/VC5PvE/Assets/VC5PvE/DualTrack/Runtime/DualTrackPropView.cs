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
        private ParticleSystem ambientMotes;
        private Texture2D softDotTex;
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
            EnsureAmbientMotes();
        }

        void EnsureAmbientMotes()
        {
            if (ambientMotes != null || board == null) return;
            var go = new GameObject("Ambient Sunlit Motes");
            go.transform.SetParent(fxRoot, false);
            Vector3 center = board.World(new GridPos(3, 3));
            go.transform.position = center + new Vector3(0f, 1.5f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 6.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.06f, .16f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .18f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, .92f, .62f, .42f),
                new Color(1f, .82f, .42f, .64f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = 3.4f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.4f, 2.2f, 7.4f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-.08f, .12f);
            vel.y = new ParticleSystem.MinMaxCurve(.04f, .14f);
            vel.z = new ParticleSystem.MinMaxCurve(-.06f, .06f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, .93f, .68f), 0f), new GradientColorKey(new Color(1f, .86f, .52f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.65f, .28f), new GradientAlphaKey(.55f, .72f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                var mat = new Material(Shader.Find("Sprites/Default"));
                softDotTex = CreateSoftGlowTexture();
                mat.mainTexture = softDotTex;
                generatedMaterials.Add(mat);
                rend.sharedMaterial = mat;
                rend.sortingOrder = 15;
            }
            ambientMotes = ps;
        }

        static Texture2D CreateSoftGlowTexture()
        {
            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = (size - 1) * .5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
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
            AddWorldBadge(root, "爆裂桶·4伤", new Color(1f, .86f, .42f), .96f);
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

        public IEnumerator PlayShieldShatterVfx(DPos cell, int brokenAmount)
        {
            if (board == null) yield break;
            EnsureMaterials();
            Vector3 center = board.World(new GridPos(cell.X, cell.Y)) + Vector3.up * .75f;
            var fx = new GameObject("Shield Shatter FX").transform;
            fx.SetParent(fxRoot, false);
            fx.position = center;

            var shardMat = MakeUnlit(new Color(.76f, .90f, 1f, 1f));
            const int shardCount = 8;
            var shards = new Transform[shardCount];
            var dirs = new Vector3[shardCount];
            for (int i = 0; i < shardCount; i++)
            {
                float ang = i * (Mathf.PI * 2f / shardCount) + .25f;
                var s = Part(fx, PrimitiveType.Cube, Vector3.zero, new Vector3(.16f, .24f, .05f), shardMat);
                s.localRotation = Quaternion.Euler(0f, ang * Mathf.Rad2Deg, 45f);
                shards[i] = s;
                dirs[i] = new Vector3(Mathf.Cos(ang) * 1.15f, .65f + (i % 2) * .35f, Mathf.Sin(ang) * 1.15f);
            }

            var ring = CreateFxLine(fx, "Shatter Ring", 24, loop: true, new Color(.72f, .92f, 1f, 1f));
            var label = new GameObject("Shatter Text").transform;
            label.SetParent(fx, false);
            label.localPosition = Vector3.up * .75f;
            if (viewCamera != null) label.rotation = viewCamera.transform.rotation;
            var tm = label.gameObject.AddComponent<TextMesh>();
            tm.text = brokenAmount > 0 ? ("★ 碎盾 -" + brokenAmount + "!") : "★ 夹击破防!";
            tm.fontSize = 60;
            tm.characterSize = .068f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(.80f, .95f, 1f);

            Vector3 camOrig = viewCamera != null ? viewCamera.transform.position : Vector3.zero;
            const float dur = .30f;
            for (float elapsed = 0f; elapsed < dur; elapsed += Time.deltaTime)
            {
                float k = Mathf.Clamp01(elapsed / dur);
                float r = Mathf.Lerp(.18f, 1.15f, k);
                ring.startWidth = ring.endWidth = Mathf.Lerp(.13f, .01f, k);
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI * 2f / 24f;
                    ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, -.3f, Mathf.Sin(a) * r));
                }
                for (int i = 0; i < shardCount; i++)
                {
                    if (shards[i] == null) continue;
                    Vector3 p = dirs[i] * k + Vector3.down * (k * k * .95f);
                    shards[i].localPosition = p;
                    shards[i].localScale = new Vector3(.16f, .24f, .05f) * (1f - k * .85f);
                    shards[i].Rotate(280f * Time.deltaTime, 420f * Time.deltaTime, 310f * Time.deltaTime);
                }
                label.localPosition = Vector3.up * (.75f + k * .48f);
                if (viewCamera != null && elapsed < .12f)
                {
                    float amp = (1f - elapsed / .12f) * .13f;
                    viewCamera.transform.position = camOrig + new Vector3(
                        Mathf.Sin(elapsed * 210f) * amp,
                        Mathf.Cos(elapsed * 170f) * amp,
                        0f);
                }
                else if (viewCamera != null)
                {
                    viewCamera.transform.position = camOrig;
                }
                yield return null;
            }
            if (viewCamera != null) viewCamera.transform.position = camOrig;
            if (fx != null) Destroy(fx.gameObject);
        }

        public IEnumerator PlayRoleAttackVfx(DRole role, DAttackMode mode, DPos from, DPos to)
        {
            if (board == null) yield break;
            EnsureMaterials();
            Vector3 pFrom = board.World(new GridPos(from.X, from.Y)) + Vector3.up * .55f;
            Vector3 pTo = board.World(new GridPos(to.X, to.Y)) + Vector3.up * .55f;
            Vector3 dir = (pTo - pFrom);
            dir.y = 0f;
            if (dir.sqrMagnitude < .001f) dir = Vector3.forward;
            dir.Normalize();

            switch (role)
            {
                case DRole.Vanguard:
                    if (mode == DAttackMode.Basic)
                        yield return PlaySlashArcVfx(pTo, dir, new Color(1f, .42f, .22f), new Color(1f, .86f, .42f), .85f, .18f);
                    else
                        yield return PlayShieldWaveVfx(pFrom, pTo, dir);
                    break;
                case DRole.Archer:
                    if (mode == DAttackMode.Basic)
                        yield return PlayArrowStreakVfx(pFrom, pTo, new Color(.36f, .96f, .62f), new Color(1f, .92f, .52f), .10f, .14f, withStar: false);
                    else
                        yield return PlayArrowStreakVfx(pFrom, pTo, new Color(.78f, .46f, 1f), new Color(1f, .88f, .44f), .18f, .19f, withStar: true);
                    break;
                case DRole.Mage:
                    if (mode == DAttackMode.Basic)
                        yield return PlayArcaneBoltVfx(pFrom, pTo, crossBurst: false);
                    else
                        yield return PlayArcaneBoltVfx(pFrom, pTo, crossBurst: true);
                    break;
                case DRole.Crossbow:
                    yield return PlayArrowStreakVfx(pFrom, pTo, new Color(.92f, .24f, .24f), new Color(1f, .58f, .38f), .10f, .14f, withStar: false);
                    break;
                default:
                    yield return PlaySlashArcVfx(pTo, dir, new Color(.90f, .20f, .24f), new Color(1f, .52f, .36f), .72f, .16f);
                    break;
            }
        }

        LineRenderer CreateFxLine(Transform parent, string name, int count, bool loop, Color color)
        {
            var lr = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();
            lr.transform.SetParent(parent, false);
            lr.useWorldSpace = false;
            lr.loop = loop;
            lr.positionCount = count;
            lr.sharedMaterial = lineMat;
            lr.startColor = lr.endColor = color;
            lr.numCapVertices = 3;
            return lr;
        }

        IEnumerator PlayShieldWaveVfx(Vector3 pFrom, Vector3 pTo, Vector3 dir)
        {
            var fx = new GameObject("Shield Bash Wave").transform;
            fx.SetParent(fxRoot, false);
            fx.position = Vector3.Lerp(pFrom, pTo, .45f);
            fx.rotation = Quaternion.LookRotation(dir, Vector3.up);

            var arc = CreateFxLine(fx, "Wave Arc", 15, loop: false, new Color(1f, .84f, .38f, 1f));
            var inner = CreateFxLine(fx, "Wave Steel", 15, loop: false, new Color(.62f, .88f, 1f, .95f));
            const float dur = .18f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / dur);
                float r = Mathf.Lerp(.28f, .86f, k);
                float zOff = Mathf.Lerp(-.15f, .52f, k);
                arc.startWidth = arc.endWidth = Mathf.Lerp(.18f, .02f, k);
                inner.startWidth = inner.endWidth = Mathf.Lerp(.10f, .01f, k);
                for (int i = 0; i < 15; i++)
                {
                    float a = Mathf.Lerp(-68f, 68f, i / 14f) * Mathf.Deg2Rad;
                    arc.SetPosition(i, new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r * .65f + zOff));
                    inner.SetPosition(i, new Vector3(Mathf.Sin(a) * (r * .82f), .08f, Mathf.Cos(a) * (r * .52f) + zOff - .08f));
                }
                yield return null;
            }
            if (fx != null) Destroy(fx.gameObject);
        }

        IEnumerator PlaySlashArcVfx(Vector3 center, Vector3 dir, Color startCol, Color endCol, float radius, float dur)
        {
            var fx = new GameObject("Crescent Slash").transform;
            fx.SetParent(fxRoot, false);
            fx.position = center;
            fx.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, -26f);

            var slash = CreateFxLine(fx, "Slash", 16, loop: false, startCol);
            slash.endColor = endCol;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / dur);
                float sweepStart = Mathf.Lerp(-95f, 15f, k);
                float sweepEnd = Mathf.Lerp(-20f, 105f, k);
                slash.startWidth = Mathf.Lerp(.16f, .02f, k);
                slash.endWidth = Mathf.Lerp(.04f, .01f, k);
                for (int i = 0; i < 16; i++)
                {
                    float a = Mathf.Lerp(sweepStart, sweepEnd, i / 15f) * Mathf.Deg2Rad;
                    slash.SetPosition(i, new Vector3(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius * .35f, Mathf.Cos(a) * radius * .55f));
                }
                yield return null;
            }
            if (fx != null) Destroy(fx.gameObject);
        }

        IEnumerator PlayArrowStreakVfx(Vector3 pFrom, Vector3 pTo, Color primary, Color core, float width, float dur, bool withStar)
        {
            var fx = new GameObject("Arrow Streak").transform;
            fx.SetParent(fxRoot, false);
            fx.position = Vector3.zero;

            var beam = CreateFxLine(fx, "Beam", 2, loop: false, primary);
            beam.useWorldSpace = true;
            var inner = CreateFxLine(fx, "Core", 2, loop: false, core);
            inner.useWorldSpace = true;

            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / dur);
                float head = Mathf.Clamp01(k * 1.9f);
                float tail = Mathf.Clamp01((k - .28f) * 1.4f);
                Vector3 a = Vector3.Lerp(pFrom, pTo, tail);
                Vector3 b = Vector3.Lerp(pFrom, pTo, head);
                beam.SetPosition(0, a); beam.SetPosition(1, b);
                inner.SetPosition(0, Vector3.Lerp(a, b, .25f)); inner.SetPosition(1, b);
                beam.startWidth = beam.endWidth = Mathf.Lerp(width, .015f, k);
                inner.startWidth = inner.endWidth = Mathf.Lerp(width * .45f, .008f, k);
                yield return null;
            }
            if (withStar)
            {
                var star1 = CreateFxLine(fx, "Star A", 2, loop: false, core);
                var star2 = CreateFxLine(fx, "Star B", 2, loop: false, primary);
                star1.useWorldSpace = true; star2.useWorldSpace = true;
                const float sDur = .11f;
                for (float t = 0f; t < sDur; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / sDur);
                    float len = Mathf.Lerp(.18f, .62f, k);
                    float w = Mathf.Lerp(.12f, .01f, k);
                    star1.startWidth = star1.endWidth = w;
                    star2.startWidth = star2.endWidth = w;
                    star1.SetPosition(0, pTo + new Vector3(-len, 0f, -len));
                    star1.SetPosition(1, pTo + new Vector3(len, 0f, len));
                    star2.SetPosition(0, pTo + new Vector3(-len, 0f, len));
                    star2.SetPosition(1, pTo + new Vector3(len, 0f, -len));
                    yield return null;
                }
            }
            if (fx != null) Destroy(fx.gameObject);
        }

        IEnumerator PlayArcaneBoltVfx(Vector3 pFrom, Vector3 pTo, bool crossBurst)
        {
            var fx = new GameObject("Arcane Starfire").transform;
            fx.SetParent(fxRoot, false);
            fx.position = Vector3.zero;

            var orbMat = MakeUnlit(new Color(.42f, .86f, 1f, 1f));
            var orb = Part(fx, PrimitiveType.Sphere, pFrom, Vector3.one * (crossBurst ? .30f : .22f), orbMat);
            const float flyDur = .15f;
            for (float t = 0f; t < flyDur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / flyDur);
                Vector3 p = Vector3.Lerp(pFrom, pTo, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .65f);
                orb.position = p;
                orb.localScale = Vector3.one * Mathf.Lerp(.18f, crossBurst ? .36f : .26f, k);
                yield return null;
            }
            if (orb != null) Destroy(orb.gameObject);

            // Radiant starburst (cross 5-cell bloom for Skill, single tight ring for Basic)
            var offsets = crossBurst
                ? new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }
                : new[] { Vector3.zero };
            var rings = new LineRenderer[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                rings[i] = CreateFxLine(fx, "StarRing " + i, 16, loop: true, new Color(.44f, .88f, 1f, 1f));
                rings[i].transform.position = pTo + offsets[i] * .95f + Vector3.down * .22f;
            }
            const float burstDur = .18f;
            for (float t = 0f; t < burstDur; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / burstDur);
                float r = Mathf.Lerp(.12f, crossBurst ? .56f : .48f, k);
                float w = Mathf.Lerp(.12f, .01f, k);
                for (int ri = 0; ri < rings.Length; ri++)
                {
                    rings[ri].startWidth = rings[ri].endWidth = w;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * Mathf.PI * 2f / 16f;
                        rings[ri].SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                    }
                }
                yield return null;
            }
            if (fx != null) Destroy(fx.gameObject);
        }

        private void OnDestroy()
        {
            foreach (var m in generatedMaterials)
                if (m != null) Destroy(m);
            generatedMaterials.Clear();
            if (softDotTex != null) Destroy(softDotTex);
        }
    }
}
