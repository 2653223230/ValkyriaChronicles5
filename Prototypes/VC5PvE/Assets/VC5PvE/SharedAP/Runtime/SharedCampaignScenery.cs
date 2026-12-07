using System;
using System.Collections.Generic;
using UnityEngine;

namespace VC5PvE.SharedAP
{
    /// <summary>
    /// Adds lightweight, non-interactive scenery around the shared campaign board.
    /// Cell surfaces, obstacle rules, colliders and unit visibility remain owned by SharedBoardView.
    /// </summary>
    public sealed class SharedCampaignScenery : MonoBehaviour
    {
        Texture2D terrainAtlas;
        readonly List<Material> materials = new List<Material>();
        Transform sceneryRoot;
        int shownStage = int.MinValue;
        Func<SPos, Vector3> cellWorld;
        Vector3 axisX, axisZ, center;

        /// <summary>
        /// Rebuilds the scenery when the campaign stage changes. Pass the board's existing
        /// grid-to-world mapping; the method only reads cell centers and never edits the board.
        /// </summary>
        public void Refresh(SState state, Func<SPos, Vector3> worldForCell)
        {
            if (state == null || worldForCell == null) return;
            if (shownStage == state.Stage && sceneryRoot != null) return;

            Clear();
            shownStage = state.Stage;
            cellWorld = worldForCell;
            terrainAtlas = Resources.Load<Texture2D>("CampaignPaintedTerrain");
            Vector3 origin = cellWorld(new SPos(0, 0));
            axisX = cellWorld(new SPos(1, 0)) - origin;
            axisZ = cellWorld(new SPos(0, 1)) - origin;
            center = cellWorld(new SPos(3, 3));

            sceneryRoot = new GameObject("Shared campaign scenery · stage " + state.Stage).transform;
            sceneryRoot.SetParent(transform, false);
            switch (state.Stage)
            {
                case 1: BuildCrossroads(); break;
                case 2: BuildOutpostApproach(); break;
                case 3: BuildDuskGate(); break;
            }
        }

        /// <summary>Destroys generated objects and their runtime materials. Safe to call repeatedly.</summary>
        public void Clear()
        {
            if (sceneryRoot != null)
            {
                sceneryRoot.gameObject.SetActive(false);
                Destroy(sceneryRoot.gameObject);
            }
            sceneryRoot = null;
            cellWorld = null;
            foreach (Material material in materials)
                if (material != null) Destroy(material);
            materials.Clear();
        }

        void BuildCrossroads()
        {
            var edge = Mat(new Color(.50f, .43f, .31f));
            var gravel = new[]
            {
                Masonry(new Color(.86f,.81f,.70f)), Masonry(new Color(.72f,.70f,.62f)),
                Masonry(new Color(.85f,.82f,.69f)), Masonry(new Color(.68f,.68f,.58f))
            };
            var moss = Mat(new Color(.36f, .43f, .29f));

            AddEdgeStones(gravel, moss, 31);

            // Two shallow wheel marks curve past the south verge; the playable cells stay clear.
            Vector3 south = Cell(3, 6) + axisZ.normalized * .76f;
            Vector3[] rutA = new Vector3[9];
            Vector3[] rutB = new Vector3[9];
            for (int i = 0; i < rutA.Length; i++)
            {
                float t = i / 8f;
                float lateral = Mathf.Sin(t * Mathf.PI) * .13f;
                Vector3 along = axisX.normalized * Mathf.Lerp(-3.25f, 3.25f, t);
                rutA[i] = south + along + axisZ.normalized * lateral + Vector3.up * .008f;
                rutB[i] = south + along + axisZ.normalized * (lateral + .22f) + Vector3.up * .008f;
            }
            Line("Wheel rut · outer", rutA, Mat(new Color(.28f, .22f, .16f)), .024f);
            Line("Wheel rut · inner", rutB, Mat(new Color(.31f, .24f, .17f)), .018f);
            AddDirtSmudges(south, edge, 12);
            BuildRoadSign(south + axisZ.normalized * .65f);
        }

        void AddEdgeStones(Material[] gravel, Material moss, int seed)
        {
            var random = new System.Random(seed);
            for (int side = 0; side < 4; side++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float t = (float)random.NextDouble() * 6f;
                    float x = side < 2 ? (side == 0 ? -4.25f : 4.25f) : t - 3f;
                    float z = side < 2 ? t - 3f : (side == 2 ? -4.25f : 4.25f);
                    Vector3 pos = center + axisX.normalized * x + axisZ.normalized * z;
                    float size = .07f + (float)random.NextDouble() * .13f;
                    Part("Verge gravel", pos + Vector3.up * .018f,
                        new Vector3(size * 1.35f, .035f, size), gravel[random.Next(gravel.Length)],
                        Quaternion.Euler(0, (float)random.NextDouble() * 50f, 0));
                    if (i % 4 == 0)
                        Part("Small moss stain", pos + Vector3.up * .003f,
                            new Vector3(size * 1.9f, .008f, size * .85f), moss, Quaternion.identity);
                }
            }
        }

        void AddDirtSmudges(Vector3 origin, Material dirt, int count)
        {
            var random = new System.Random(77);
            for (int i = 0; i < count; i++)
            {
                float x = (float)random.NextDouble() * 6.5f - 3.25f;
                float z = (float)random.NextDouble() * .36f;
                float size = .15f + (float)random.NextDouble() * .22f;
                Part("Roadside soil fleck", origin + axisX.normalized * x + axisZ.normalized * z + Vector3.up * .004f,
                    new Vector3(size, .012f, size * .46f), dirt, Quaternion.identity);
            }
        }

        void BuildRoadSign(Vector3 basePoint)
        {
            var wood = Mat(new Color(.31f, .22f, .14f));
            var sunwood = Mat(new Color(.58f, .40f, .24f));
            Vector3 post = basePoint + Vector3.up * .58f;
            Part("Crossroads sign post", post, new Vector3(.075f, 1.16f, .075f), wood, Quaternion.identity);
            Vector3 face = basePoint + Vector3.up * .88f;
            Part("Crossroads sign board", face, new Vector3(.70f, .20f, .075f), sunwood,
                Quaternion.Euler(0, 0, -5f));
            Part("Crossroads arrow board", face + axisX.normalized * .16f + Vector3.up * .24f,
                new Vector3(.48f, .16f, .07f), wood, Quaternion.Euler(0, 0, 4f));
            Part("Sign foot stone", basePoint + Vector3.up * .045f,
                new Vector3(.34f, .09f, .30f), Mat(new Color(.43f, .43f, .37f)), Quaternion.identity);
        }

        void BuildOutpostApproach()
        {
            var stone = Masonry(new Color(.66f, .68f, .63f));
            var stoneLight = Masonry(new Color(.83f, .76f, .64f));
            var timber = Mat(new Color(.36f, .25f, .16f));
            var canvas = Mat(new Color(.70f, .53f, .34f));

            // Low stone gate piers frame the route from the north edge without standing on any cell.
            Vector3 gate = Cell(3, 0) - axisZ.normalized * .86f;
            foreach (float side in new[] { -1.45f, 1.45f })
            {
                Vector3 p = gate + axisX.normalized * side;
                Part("Outpost gate pier", p + Vector3.up * .26f,
                    new Vector3(.34f, .52f, .34f), stoneLight, Quaternion.identity);
                Part("Gate timber cap", p + Vector3.up * .55f,
                    new Vector3(.40f, .07f, .40f), timber, Quaternion.identity);
            }
            Part("Outpost gate lintel", gate + Vector3.up * .92f,
                new Vector3(3.15f, .14f, .16f), timber, Quaternion.identity);
            Part("Outpost pennant", gate + axisX.normalized * .92f + Vector3.up * 1.19f,
                new Vector3(.34f, .25f, .035f), canvas, Quaternion.Euler(0, 0, -8f));

            // Corner stones and timber braces echo the supply cache and arrow platform landmarks.
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -3.72f : 3.72f;
                float z = i % 2 == 0 ? -2.55f : 2.55f;
                Vector3 p = center + axisX.normalized * x + axisZ.normalized * z;
                Part("Outpost boundary stone", p + Vector3.up * .19f,
                    new Vector3(.30f, .38f, .30f), i % 2 == 0 ? stone : stoneLight, Quaternion.identity);
            }
        }

        void BuildDuskGate()
        {
            var slate = Masonry(new Color(.53f, .54f, .61f));
            var blueStone = Masonry(new Color(.67f, .68f, .75f));
            var warmStone = Masonry(new Color(.78f, .66f, .55f));
            var ember = Mat(new Color(1f, .48f, .19f));

            // A quiet gate silhouette sits behind the enemy line. It is scenery outside the grid.
            Vector3 gate = Cell(3, 0) - axisZ.normalized * 1.05f;
            foreach (float x in new[] { -2.35f, 2.35f })
            {
                Vector3 p = gate + axisX.normalized * x;
                for (int course=0; course<5; course++)
                    Part("Dressed gate stone",p+Vector3.up*(.34f+course*.30f),
                        new Vector3(.47f+(course%2)*.04f,.29f,.53f),blueStone,Quaternion.Euler(0,course%2*3,0));
                Part("Pillar cap",p+Vector3.up*1.72f,new Vector3(.66f,.18f,.66f),warmStone,Quaternion.identity);
                Part("Dusk gate ember", p + axisZ.normalized*.29f + Vector3.up * .92f,
                    new Vector3(.14f, .18f, .10f), ember, Quaternion.identity);
                Part("Gate masonry foot", p + Vector3.up * .15f,
                    new Vector3(.70f, .30f, .72f), warmStone, Quaternion.identity);
            }
            for (int i=-3; i<=3; i++)
                Part("Dusk gate lintel block", gate + axisX.normalized*(i*.70f) + Vector3.up*1.92f,
                    new Vector3(.69f,.24f,.43f), i==0?warmStone:slate, Quaternion.identity);
            Part("Dusk gate crest", gate + Vector3.up * 2.08f,
                new Vector3(.65f, .28f, .20f), warmStone, Quaternion.identity);

            // Small muted perimeter stones keep attention on the boss and occupied cells.
            var rim = Mat(new Color(.34f, .32f, .35f));
            AddEdgeStones(new[] { rim, blueStone, warmStone }, Mat(new Color(.24f, .30f, .31f)), 93);
        }

        Vector3 Cell(int x, int y) { return cellWorld(new SPos(x, y)); }

        GameObject Part(string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(sceneryRoot, true);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return go;
        }

        void Line(string name, Vector3[] points, Material material, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(sceneryRoot, true);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            line.startWidth = line.endWidth = width;
            line.sharedMaterial = material;
            line.startColor = line.endColor = Color.white;
            line.numCapVertices = 2;
            line.SetPositions(points);
        }

        Material Mat(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            materials.Add(material);
            return material;
        }

        Material Masonry(Color tint)
        {
            var material=Mat(tint);
            if (terrainAtlas != null)
            {
                material.SetTexture("_BaseMap",terrainAtlas);
                material.SetTextureScale("_BaseMap",new Vector2(.325f,.98f));
                material.SetTextureOffset("_BaseMap",new Vector2(.337f,.01f));
            }
            return material;
        }

        void OnDestroy() { Clear(); }
    }
}
