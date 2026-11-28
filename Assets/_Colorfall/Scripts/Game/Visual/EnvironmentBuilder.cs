using System.Collections.Generic;
using Colorfall.Core;
using UnityEngine;

namespace Colorfall.Visual
{
    /// <summary>
    /// Builds the miniature diorama around a board: stepped porcelain plinth, tiles, obstacles and
    /// world-specific props (Glass Garden / Brass Workshop). Props start pale and are coloured by the
    /// restoration wave (shader global), so every level visibly "comes alive" when solved.
    /// </summary>
    public sealed class EnvironmentView : MonoBehaviour
    {
        public WorldTheme Theme;
        public Bounds Bounds;
        public readonly List<Transform> Spinners = new List<Transform>();
        public readonly List<float> SpinSpeeds = new List<float>();
        public readonly List<Transform> Blooms = new List<Transform>();
        public readonly List<Renderer> Lamps = new List<Renderer>();
        public float Life; // 0 = pale & still, 1 = restored & animated

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < Spinners.Count; i++)
                if (Spinners[i] != null) Spinners[i].Rotate(0, 0, SpinSpeeds[i] * dt * (0.08f + Life), Space.Self);
        }
    }

    public static class EnvironmentBuilder
    {
        public const float TileTop = 0f;
        const float TileH = 0.12f;
        const float PlinthTop = -0.14f;

        public static Vector3 CellPos(LevelData lv, Cell c) =>
            new Vector3(c.X - (lv.Width - 1) * 0.5f, 0f, c.Y - (lv.Height - 1) * 0.5f);

        static Material Porc => Mats.Porcelain;
        static Material PorcR => Mats.PorcelainRestorable;

        public static EnvironmentView Build(LevelData lv, WorldTheme theme, Transform parent, int seed)
        {
            var root = new GameObject("Environment");
            root.transform.SetParent(parent, false);
            var env = root.AddComponent<EnvironmentView>();
            env.Theme = theme;
            var rnd = new System.Random(seed);

            float w = lv.Width, h = lv.Height;
            float marginS = 0.55f, marginSide = 0.6f, marginN = 1.55f;
            float minX = -w / 2f - marginSide, maxX = w / 2f + marginSide;
            float minZ = -h / 2f - marginS, maxZ = h / 2f + marginN;
            var center = new Vector3((minX + maxX) / 2f, 0, (minZ + maxZ) / 2f);
            var size = new Vector3(maxX - minX, 0, maxZ - minZ);

            // ---- stepped plinth (the Floating Isles have none: the board itself is an island)
            if (theme == WorldTheme.Isles) IslandBase(root.transform, lv, rnd);
            else
            {
            var plinth = new MeshBuilder();
            Color top = theme == WorldTheme.Garden ? new Color(0.83f, 0.91f, 0.86f) : theme == WorldTheme.Workshop ? new Color(0.92f, 0.81f, 0.68f) : new Color(0.72f, 0.66f, 0.84f);
            Color band = theme == WorldTheme.Garden ? new Color(0.32f, 0.61f, 0.57f) : theme == WorldTheme.Workshop ? Palette.Copper : Palette.Mul(Palette.Slate, 0.92f);
            plinth.Color = top;
            MeshKit.RoundedBox(plinth, center + new Vector3(0, PlinthTop - 0.2f, 0), new Vector3(size.x, 0.4f, size.z), 0.18f, 4);
            plinth.Color = band;
            MeshKit.RoundedBox(plinth, center + new Vector3(0, PlinthTop - 0.62f, 0), new Vector3(size.x + 0.3f, 0.5f, size.z + 0.3f), 0.22f, 4);
            plinth.Color = Palette.Mul(band, 0.85f);
            MeshKit.RoundedBox(plinth, center + new Vector3(0, PlinthTop - 0.98f, 0), new Vector3(size.x - 0.2f, 0.25f, size.z - 0.2f), 0.12f, 3);
            PieceBuilder.AddMesh(root.transform, "plinth", plinth.ToMesh("plinth"), PorcR);
            // brass trim between the layers
            var trim = new MeshBuilder();
            MeshKit.RoundedBox(trim, center + new Vector3(0, PlinthTop - 0.38f, 0), new Vector3(size.x + 0.08f, 0.06f, size.z + 0.08f), 0.03f, 2);
            // A second narrow band gives the ceramic plinth the profile of a hand-glazed toy.
            MeshKit.RoundedBox(trim, center + new Vector3(0, PlinthTop - 0.77f, 0),
                new Vector3(size.x + 0.31f, 0.047f, size.z + 0.31f), 0.022f, 3);
            PieceBuilder.AddMesh(root.transform, "trim", trim.ToMesh("trim"), Mats.Brass).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ---- tiles, voids and obstacles
            var tiles = new MeshBuilder();
            var tilesR = new MeshBuilder();
            for (int y = 0; y < lv.Height; y++)
                for (int x = 0; x < lv.Width; x++)
                {
                    var c = new Cell(x, y);
                    var p = CellPos(lv, c);
                    var kind = lv.KindAt(c);
                    if (kind == CellKind.Empty)
                    {
                        tiles.Color = ((x + y) & 1) == 0 ? new Color(0.99f, 0.97f, 0.92f) : new Color(0.91f, 0.94f, 0.87f);
                        MeshKit.RoundedBox(tiles, p + new Vector3(0, -TileH / 2f, 0), new Vector3(0.94f, TileH, 0.94f), 0.06f, 2);
                    }
                    else if (kind == CellKind.Rock)
                    {
                        tilesR.Color = theme == WorldTheme.Garden || theme == WorldTheme.Isles ? new Color(0.86f, 0.9f, 0.84f) : theme == WorldTheme.Workshop ? new Color(0.84f, 0.8f, 0.74f) : new Color(0.74f, 0.72f, 0.82f);
                        MeshKit.RoundedBox(tilesR, p + new Vector3(0, -TileH / 2f - 0.02f, 0), new Vector3(0.94f, TileH, 0.94f), 0.06f, 2);
                        Obstacle(root.transform, p, theme, rnd);
                    }
                    else
                    {
                        VoidBed(tilesR, p, theme, rnd);
                    }
                }
            tiles.GroundAO(-TileH, TileH, 0.25f);
            PieceBuilder.AddMesh(root.transform, "tiles", tiles.ToMesh("tiles"), Porc);
            if (tilesR.V.Count > 0) PieceBuilder.AddMesh(root.transform, "beds", tilesR.ToMesh("beds"), PorcR);

            // ---- props
            var props = new MeshBuilder();
            var gw = w / 2f;
            var gh = h / 2f;
            if (theme == WorldTheme.Garden) GardenProps(root.transform, env, props, rnd, gw, gh, minX, maxX, minZ, maxZ);
            else if (theme == WorldTheme.Workshop) WorkshopProps(root.transform, env, props, rnd, gw, gh, minX, maxX, minZ, maxZ);
            else if (theme == WorldTheme.Isles) IslesProps(root.transform, env, props, rnd, gw, gh, minX, maxX, minZ, maxZ);
            else CavernProps(root.transform, env, props, rnd, gw, gh, minX, maxX, minZ, maxZ);
            if (props.V.Count > 0) PieceBuilder.AddMesh(root.transform, "props", props.ToMesh("props"), PorcR);

            env.Bounds = new Bounds(center + new Vector3(0, 0.1f, 0), new Vector3(size.x + 0.3f, 1.6f, size.z + 0.3f));
            return env;
        }

        // ------------------------------------------------------------------ cells

        static void Obstacle(Transform root, Vector3 p, WorldTheme theme, System.Random rnd)
        {
            var b = new MeshBuilder();
            if (theme == WorldTheme.Caverns)
            {
                // stone boulder crowned with a crystal cluster
                b.Color = Palette.Mul(Palette.Slate, 1.25f);
                MeshKit.Ellipsoid(b, p + new Vector3(0, 0.1f, 0), new Vector3(0.38f, 0.18f, 0.34f), Quaternion.Euler(0, R(rnd, 0, 180), 0), 12, 7);
                CrystalCluster(b, p + new Vector3(0, 0.16f, 0), rnd, 4 + rnd.Next(2), 0.46f);
            }
            else if (theme == WorldTheme.Isles)
            {
                // a stone cairn with a little pennant
                for (int i = 0; i < 3; i++)
                {
                    b.Color = Color.Lerp(Palette.Stone, Palette.MutedBlue, (float)rnd.NextDouble() * 0.4f);
                    float s = 0.3f - i * 0.07f;
                    MeshKit.Ellipsoid(b, p + new Vector3(R(rnd, -0.03f, 0.03f), 0.08f + i * 0.15f, 0), new Vector3(s, 0.09f, s * 0.85f), Quaternion.Euler(0, R(rnd, 0, 90), 0), 12, 7);
                }
                b.Color = Palette.Walnut;
                MeshKit.Cylinder(b, p + new Vector3(0, 0.4f, 0), 0.015f, 0.38f, 6);
                b.Color = Palette.Magenta;
                MeshKit.RoundedBox(b, p + new Vector3(0.09f, 0.7f, 0), new Vector3(0.16f, 0.1f, 0.012f), 0.005f, 1);
            }
            else if (theme == WorldTheme.Garden)
            {
                // porcelain planter with a clipped topiary ball
                b.Color = Palette.Porcelain;
                var prof = new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.26f, 0), new Vector2(0.3f, 0.06f), new Vector2(0.33f, 0.3f), new Vector2(0.36f, 0.34f), new Vector2(0.0001f, 0.34f) };
                var tmp = new MeshBuilder { Color = Palette.Porcelain };
                MeshKit.Lathe(tmp, prof, 22);
                b.Append(tmp, Matrix4x4.Translate(p));
                b.Color = Palette.Terracotta;
                MeshKit.Torus(b, p + new Vector3(0, 0.2f, 0), Quaternion.identity, 0.325f, 0.02f, 24, 6);
                b.Color = Palette.Leaf;
                float s = 0.3f + (float)rnd.NextDouble() * 0.05f;
                MeshKit.Sphere(b, p + new Vector3(0, 0.34f + s * 0.8f, 0), s, 18, 12);
                b.Color = Palette.LeafDark;
                MeshKit.Sphere(b, p + new Vector3(0.12f, 0.42f + s * 0.9f, -0.08f), s * 0.45f, 12, 8);
            }
            else
            {
                // walnut crate with brass corners
                b.Color = Palette.Walnut;
                MeshKit.RoundedBox(b, p + new Vector3(0, 0.27f, 0), new Vector3(0.74f, 0.54f, 0.74f), 0.05f, 2);
                b.Color = Palette.Mul(Palette.Walnut, 0.8f);
                MeshKit.RoundedBox(b, p + new Vector3(0, 0.27f, -0.372f), new Vector3(0.6f, 0.08f, 0.02f), 0.01f, 1);
                MeshKit.RoundedBox(b, p + new Vector3(0, 0.27f, 0.372f), new Vector3(0.6f, 0.08f, 0.02f), 0.01f, 1);
                b.Color = Palette.BrassLight;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i & 1) == 0 ? -0.35f : 0.35f, sz = (i & 2) == 0 ? -0.35f : 0.35f;
                    MeshKit.Sphere(b, p + new Vector3(sx, 0.52f, sz), 0.05f, 10, 6);
                }
            }
            b.GroundAO(0, 0.25f);
            PieceBuilder.AddMesh(root, "obstacle", b.ToMesh("obstacle"), PorcR);
        }

        static void VoidBed(MeshBuilder b, Vector3 p, WorldTheme theme, System.Random rnd)
        {
            if (theme == WorldTheme.Isles)
            {
                // open sky: only a wisp of cloud far below
                if (rnd.NextDouble() < 0.35) Cloud(b, p + new Vector3(R(rnd, -0.2f, 0.2f), -1.3f, 0), R(rnd, 0.2f, 0.32f), rnd);
                return;
            }
            if (theme == WorldTheme.Caverns)
            {
                // still underground pool with tiny crystals at the rim
                b.Color = new Color(0.36f, 0.44f, 0.62f);
                MeshKit.RoundedBox(b, p + new Vector3(0, -0.11f, 0), new Vector3(0.94f, 0.05f, 0.94f), 0.04f, 1);
                for (int i = 0; i < 3; i++)
                {
                    var q = p + new Vector3(R(rnd, -0.36f, 0.36f), -0.09f, R(rnd, -0.36f, 0.36f));
                    b.Color = CrystalTones[rnd.Next(CrystalTones.Length)];
                    Shard(b, q, 0.035f, R(rnd, 0.08f, 0.14f), Quaternion.Euler(R(rnd, -20, 20), R(rnd, 0, 60), R(rnd, -20, 20)));
                }
                return;
            }
            if (theme == WorldTheme.Garden)
            {
                b.Color = new Color(0.62f, 0.78f, 0.6f);
                MeshKit.RoundedBox(b, p + new Vector3(0, -0.11f, 0), new Vector3(0.96f, 0.06f, 0.96f), 0.03f, 1);
                for (int i = 0; i < 5; i++)
                {
                    var q = p + new Vector3((float)rnd.NextDouble() * 0.7f - 0.35f, -0.07f, (float)rnd.NextDouble() * 0.7f - 0.35f);
                    b.Color = Palette.Leaf;
                    MeshKit.Ellipsoid(b, q, new Vector3(0.09f, 0.05f, 0.09f), Quaternion.identity, 8, 5);
                }
            }
            else
            {
                b.Color = new Color(0.45f, 0.42f, 0.4f);
                MeshKit.RoundedBox(b, p + new Vector3(0, -0.11f, 0), new Vector3(0.92f, 0.05f, 0.92f), 0.02f, 1);
                b.Color = new Color(0.32f, 0.3f, 0.29f);
                for (int i = -2; i <= 2; i++)
                    MeshKit.RoundedBox(b, p + new Vector3(i * 0.16f, -0.08f, 0), new Vector3(0.05f, 0.03f, 0.8f), 0.01f, 1);
            }
        }

        // ------------------------------------------------------------------ garden

        static readonly Color[] FlowerTones = { Palette.Magenta, Palette.Yellow, Palette.Lavender, Palette.Red, Palette.Cyan, Palette.Blue };

        static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        static void GardenProps(Transform root, EnvironmentView env, MeshBuilder b, System.Random rnd, float gw, float gh, float minX, float maxX, float minZ, float maxZ)
        {
            float backZ = gh + 0.9f;
            // hedge along the back
            b.Color = Palette.Leaf;
            for (float x = minX + 0.35f; x < maxX - 0.3f; x += 0.32f)
            {
                b.Color = rnd.NextDouble() < 0.5 ? Palette.Leaf : Palette.Mul(Palette.Leaf, 0.92f);
                MeshKit.Sphere(b, new Vector3(x, 0.02f + R(rnd, 0.12f, 0.2f), maxZ - 0.3f), R(rnd, 0.22f, 0.28f), 12, 8);
            }
            // greenhouse dome (signature prop) on one back corner
            bool left = rnd.NextDouble() < 0.5;
            var gc = new Vector3(left ? minX + 0.75f : maxX - 0.75f, PlinthTop, backZ - 0.05f);
            Greenhouse(root, gc);
            // arch on the other side
            var ac = new Vector3(left ? maxX - 0.75f : minX + 0.75f, PlinthTop, backZ);
            Arch(b, ac);
            // topiaries and flowers along the back strip
            for (float x = minX + 1.6f; x < maxX - 1.6f; x += R(rnd, 0.75f, 1.05f))
            {
                var p = new Vector3(x, PlinthTop, gh + R(rnd, 0.45f, 0.7f));
                if (rnd.NextDouble() < 0.45) Topiary(b, p, rnd);
                else FlowerClump(b, p, rnd, env, root);
            }
            // lanterns on the front corners
            Lantern(root, env, new Vector3(minX + 0.3f, PlinthTop, minZ + 0.3f));
            Lantern(root, env, new Vector3(maxX - 0.3f, PlinthTop, minZ + 0.3f));
            // pebbles and tiny flowers along the sides and front (low, never hiding the board)
            for (float z = minZ + 0.6f; z < gh; z += R(rnd, 0.5f, 0.8f))
            {
                Pebbles(b, new Vector3(minX + 0.3f, PlinthTop, z), rnd);
                if (rnd.NextDouble() < 0.6) TinyFlowers(b, new Vector3(maxX - 0.3f, PlinthTop, z + 0.2f), rnd);
                else Pebbles(b, new Vector3(maxX - 0.3f, PlinthTop, z), rnd);
            }
            for (float x = minX + 0.8f; x < maxX - 0.8f; x += R(rnd, 0.6f, 0.9f))
                if (rnd.NextDouble() < 0.5) TinyFlowers(b, new Vector3(x, PlinthTop, minZ + 0.28f), rnd);
                else Pebbles(b, new Vector3(x, PlinthTop, minZ + 0.28f), rnd);
        }

        static void Greenhouse(Transform root, Vector3 c)
        {
            var porc = new MeshBuilder { Color = Palette.Porcelain };
            MeshKit.Cylinder(porc, c, 0.56f, 0.14f, 28, 0.04f);
            porc.Color = Palette.MutedBlue;
            MeshKit.Torus(porc, c + new Vector3(0, 0.07f, 0), Quaternion.identity, 0.565f, 0.025f, 30, 6);
            // little potted plant inside
            porc.Color = Palette.Terracotta;
            MeshKit.Cylinder(porc, c + new Vector3(0, 0.14f, 0), 0.12f, 0.14f, 16, 0.02f);
            porc.Color = Palette.Leaf;
            MeshKit.Sphere(porc, c + new Vector3(0, 0.38f, 0), 0.17f, 14, 9);
            porc.Color = Palette.Magenta;
            MeshKit.Sphere(porc, c + new Vector3(0.08f, 0.5f, -0.05f), 0.06f, 10, 6);
            MeshKit.Sphere(porc, c + new Vector3(-0.09f, 0.47f, 0.03f), 0.05f, 10, 6);
            PieceBuilder.AddMesh(root, "greenhouse_base", porc.ToMesh("gh_base"), PorcR);

            var glass = new MeshBuilder();
            var prof = new List<Vector2>();
            for (int i = 0; i <= 10; i++) { float a = Mathf.PI / 2 * i / 10f; prof.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.0001f, 0.14f + Mathf.Sin(a) * 0.62f)); }
            MeshKit.Lathe(glass, prof, 28);
            var glassR = PieceBuilder.AddMesh(root, "greenhouse_glass", glass.ToMesh("gh_glass"), Mats.GlassThick);
            glassR.transform.position = c;
            var brass = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                var rib = new List<Vector3>();
                float ang = i * Mathf.PI / 3f;
                for (int k = 0; k <= 10; k++) { float a = Mathf.PI / 2 * k / 10f; rib.Add(new Vector3(Mathf.Cos(ang) * Mathf.Cos(a) * 0.505f, 0.14f + Mathf.Sin(a) * 0.625f, Mathf.Sin(ang) * Mathf.Cos(a) * 0.505f)); }
                MeshKit.Tube(brass, rib, 0.014f, 6);
            }
            MeshKit.Sphere(brass, new Vector3(0, 0.8f, 0), 0.05f, 10, 6);
            var br = PieceBuilder.AddMesh(root, "greenhouse_ribs", brass.ToMesh("gh_ribs"), Mats.Brass);
            br.transform.position = c;
        }

        static void Arch(MeshBuilder b, Vector3 c)
        {
            b.Color = Palette.Porcelain;
            MeshKit.Cylinder(b, c + new Vector3(-0.38f, 0, 0), 0.07f, 0.75f, 12, 0.02f);
            MeshKit.Cylinder(b, c + new Vector3(0.38f, 0, 0), 0.07f, 0.75f, 12, 0.02f);
            var arc = MeshKit.Arc(c + new Vector3(0, 0.75f, 0), c + new Vector3(-0.38f, 0.75f, 0), Vector3.back, 180f, 14);
            MeshKit.Tube(b, arc, 0.065f, 10);
            b.Color = Palette.Leaf;
            for (int i = 0; i < 12; i++)
            {
                var p = arc[Mathf.Min(arc.Count - 1, i + 1)];
                MeshKit.Sphere(b, p + new Vector3(0, 0, -0.04f), 0.07f + (i % 3) * 0.01f, 8, 6);
            }
            b.Color = Palette.Magenta;
            MeshKit.Sphere(b, arc[4] + new Vector3(0.02f, 0.05f, -0.1f), 0.045f, 8, 6);
            b.Color = Palette.Yellow;
            MeshKit.Sphere(b, arc[10] + new Vector3(0, 0.04f, -0.1f), 0.045f, 8, 6);
        }

        static void Topiary(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            b.Color = Palette.Porcelain;
            var tmp = new MeshBuilder { Color = Palette.Porcelain };
            MeshKit.Lathe(tmp, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.15f, 0), new Vector2(0.19f, 0.2f), new Vector2(0.21f, 0.23f), new Vector2(0.0001f, 0.23f) }, 18);
            b.Append(tmp, Matrix4x4.Translate(p));
            b.Color = Palette.Walnut;
            MeshKit.Cylinder(b, p + new Vector3(0, 0.2f, 0), 0.025f, 0.25f, 8);
            b.Color = Palette.Leaf;
            float s = R(rnd, 0.17f, 0.22f);
            if (rnd.NextDouble() < 0.5)
            {
                MeshKit.Sphere(b, p + new Vector3(0, 0.45f + s, 0), s, 14, 9);
            }
            else
            {
                MeshKit.Sphere(b, p + new Vector3(0, 0.42f + s * 0.8f, 0), s, 14, 9);
                MeshKit.Sphere(b, p + new Vector3(0, 0.42f + s * 2.2f, 0), s * 0.65f, 12, 8);
            }
        }

        static void FlowerClump(MeshBuilder b, Vector3 p, System.Random rnd, EnvironmentView env, Transform root)
        {
            var tone = FlowerTones[rnd.Next(FlowerTones.Length)];
            int n = 3 + rnd.Next(3);
            for (int i = 0; i < n; i++)
            {
                var q = p + new Vector3(R(rnd, -0.22f, 0.22f), 0, R(rnd, -0.15f, 0.15f));
                float h = R(rnd, 0.25f, 0.5f);
                b.Color = Palette.Leaf;
                MeshKit.Tube(b, new List<Vector3> { q, q + new Vector3(R(rnd, -0.04f, 0.04f), h * 0.6f, 0), q + new Vector3(0, h, 0) }, 0.014f, 6);
                MeshKit.Ellipsoid(b, q + new Vector3(0.05f, h * 0.35f, 0), new Vector3(0.06f, 0.015f, 0.03f), Quaternion.Euler(0, R(rnd, 0, 180), 20), 8, 5);
                b.Color = tone;
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f * Mathf.Deg2Rad;
                    MeshKit.Ellipsoid(b, q + new Vector3(Mathf.Cos(a) * 0.045f, h, Mathf.Sin(a) * 0.045f), new Vector3(0.04f, 0.018f, 0.03f), Quaternion.Euler(0, -k * 72f, 15), 8, 5);
                }
                b.Color = Palette.Yellow;
                MeshKit.Sphere(b, q + new Vector3(0, h + 0.012f, 0), 0.022f, 8, 5);
            }
        }

        static void TinyFlowers(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            b.Color = Palette.Leaf;
            MeshKit.Ellipsoid(b, p + new Vector3(0, 0.04f, 0), new Vector3(0.14f, 0.06f, 0.12f), Quaternion.identity, 10, 6);
            var tone = FlowerTones[rnd.Next(FlowerTones.Length)];
            b.Color = tone;
            for (int k = 0; k < 4; k++)
                MeshKit.Sphere(b, p + new Vector3(R(rnd, -0.1f, 0.1f), 0.09f, R(rnd, -0.08f, 0.08f)), 0.028f, 8, 5);
        }

        static void Pebbles(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            int n = 2 + rnd.Next(2);
            for (int i = 0; i < n; i++)
            {
                b.Color = Color.Lerp(Palette.Stone, Palette.MutedBlue, (float)rnd.NextDouble() * 0.5f);
                MeshKit.Ellipsoid(b, p + new Vector3(R(rnd, -0.12f, 0.12f), 0.025f, R(rnd, -0.1f, 0.1f)), new Vector3(R(rnd, 0.06f, 0.1f), 0.04f, R(rnd, 0.05f, 0.08f)), Quaternion.Euler(0, R(rnd, 0, 180), 0), 10, 6);
            }
        }

        static void Lantern(Transform root, EnvironmentView env, Vector3 p)
        {
            var brass = new MeshBuilder();
            MeshKit.Cylinder(brass, p, 0.08f, 0.04f, 12, 0.01f);
            MeshKit.Cylinder(brass, p + new Vector3(0, 0.04f, 0), 0.018f, 0.42f, 8);
            MeshKit.Cylinder(brass, p + new Vector3(0, 0.46f, 0), 0.06f, 0.03f, 12, 0.01f);
            MeshKit.Cylinder(brass, p + new Vector3(0, 0.62f, 0), 0.07f, 0.03f, 12, 0.01f);
            MeshKit.Sphere(brass, p + new Vector3(0, 0.68f, 0), 0.025f, 8, 5);
            PieceBuilder.AddMesh(root, "lantern", brass.ToMesh("lantern"), Mats.Brass);
            var glow = new MeshBuilder();
            MeshKit.Sphere(glow, p + new Vector3(0, 0.55f, 0), 0.07f, 12, 8);
            var r = PieceBuilder.AddMesh(root, "lantern_glow", glow.ToMesh("lantern_glow"), Mats.Ceramic(new Color(1f, 0.85f, 0.55f), 40f, 0.3f, false, 0.3f, 0.2f));
            env.Lamps.Add(r);
        }

        // ------------------------------------------------------------------ workshop

        static void WorkshopProps(Transform root, EnvironmentView env, MeshBuilder b, System.Random rnd, float gw, float gh, float minX, float maxX, float minZ, float maxZ)
        {
            // copper pipe run along the back with valves
            b.Color = Palette.Copper;
            var run = new List<Vector3> { new Vector3(minX + 0.2f, PlinthTop + 0.18f, maxZ - 0.22f), new Vector3(maxX - 0.2f, PlinthTop + 0.18f, maxZ - 0.22f) };
            MeshKit.Tube(b, run, 0.07f, 12, true, true);
            for (float x = minX + 0.6f; x < maxX - 0.4f; x += 0.9f)
            {
                b.Color = Palette.BrassLight;
                MeshKit.Torus(b, new Vector3(x, PlinthTop + 0.18f, maxZ - 0.22f), Quaternion.Euler(0, 0, 90), 0.08f, 0.02f, 16, 6);
            }

            // big standing gears (spin once restored)
            bool left = rnd.NextDouble() < 0.5;
            Gear(root, env, new Vector3(left ? minX + 0.8f : maxX - 0.8f, PlinthTop + 0.62f, maxZ - 0.55f), 0.6f, 14, 18f);
            Gear(root, env, new Vector3(left ? minX + 1.55f : maxX - 1.55f, PlinthTop + 0.38f, maxZ - 0.5f), 0.36f, 9, -30f);

            // copper tank with gauge on the other side
            var tc = new Vector3(left ? maxX - 0.75f : minX + 0.75f, PlinthTop, gh + 0.95f);
            b.Color = Palette.Copper;
            MeshKit.Cylinder(b, tc, 0.34f, 0.85f, 24, 0.06f);
            b.Color = Palette.BrassLight;
            MeshKit.Torus(b, tc + new Vector3(0, 0.2f, 0), Quaternion.identity, 0.345f, 0.02f, 26, 6);
            MeshKit.Torus(b, tc + new Vector3(0, 0.65f, 0), Quaternion.identity, 0.345f, 0.02f, 26, 6);
            MeshKit.Cylinder(b, tc + new Vector3(0, 0.85f, 0), 0.12f, 0.08f, 14, 0.02f);
            Gauge(b, tc + new Vector3(0, 0.45f, -0.35f));

            // crates and lamp posts in the back strip
            for (float x = minX + 1.9f; x < maxX - 1.9f; x += R(rnd, 0.8f, 1.1f))
            {
                var p = new Vector3(x, PlinthTop, gh + R(rnd, 0.5f, 0.75f));
                if (rnd.NextDouble() < 0.5)
                {
                    b.Color = Palette.Walnut;
                    float s = R(rnd, 0.3f, 0.42f);
                    MeshKit.RoundedBox(b, p + new Vector3(0, s / 2, 0), new Vector3(s, s, s), 0.03f, 1);
                    b.Color = Palette.BrassLight;
                    MeshKit.RoundedBox(b, p + new Vector3(0, s * 0.5f, -s / 2 - 0.005f), new Vector3(s * 0.8f, 0.04f, 0.01f), 0.005f, 1);
                }
                else
                {
                    b.Color = Palette.Copper;
                    MeshKit.Cylinder(b, p, 0.14f, 0.38f, 16, 0.03f);
                    b.Color = Palette.BrassLight;
                    MeshKit.Torus(b, p + new Vector3(0, 0.3f, 0), Quaternion.identity, 0.142f, 0.014f, 18, 6);
                }
            }
            Lantern(root, env, new Vector3(minX + 0.3f, PlinthTop, minZ + 0.3f));
            Lantern(root, env, new Vector3(maxX - 0.3f, PlinthTop, minZ + 0.3f));

            // flat cogs and rivets on the low margins
            for (float z = minZ + 0.6f; z < gh; z += R(rnd, 0.6f, 0.9f))
            {
                FlatCog(b, new Vector3(minX + 0.3f, PlinthTop, z), rnd);
                FlatCog(b, new Vector3(maxX - 0.3f, PlinthTop, z + 0.3f), rnd);
            }
            for (float x = minX + 0.8f; x < maxX - 0.8f; x += R(rnd, 0.7f, 1f))
                FlatCog(b, new Vector3(x, PlinthTop, minZ + 0.28f), rnd);
        }

        // ------------------------------------------------------------------ floating isles

        static readonly Color Grass = new Color(0.55f, 0.80f, 0.52f);
        static readonly Color Soil = new Color(0.66f, 0.50f, 0.38f);
        static readonly Color Cliff = new Color(0.62f, 0.58f, 0.62f);

        /// <summary>The board itself floats: every solid tile sits on an earth block with a rocky tip, voids are open sky.</summary>
        static void IslandBase(Transform root, LevelData lv, System.Random rnd)
        {
            var b = new MeshBuilder();
            for (int y = 0; y < lv.Height; y++)
                for (int x = 0; x < lv.Width; x++)
                {
                    var c = new Cell(x, y);
                    if (lv.KindAt(c) == CellKind.Void) continue;
                    var p = CellPos(lv, c);
                    b.Color = Grass;
                    MeshKit.RoundedBox(b, p + new Vector3(0, -0.15f, 0), new Vector3(1.04f, 0.08f, 1.04f), 0.04f, 1);
                    b.Color = Soil;
                    MeshKit.RoundedBox(b, p + new Vector3(0, -0.34f, 0), new Vector3(0.98f, 0.32f, 0.98f), 0.08f, 2);
                    b.Color = Color.Lerp(Cliff, Soil, (float)rnd.NextDouble() * 0.4f);
                    float depth = R(rnd, 0.35f, 0.95f);
                    var tip = new MeshBuilder { Color = b.Color };
                    MeshKit.Lathe(tip, new List<Vector2> { new Vector2(0.0001f, -depth), new Vector2(0.22f, -depth * 0.55f), new Vector2(0.44f, -0.06f), new Vector2(0.0001f, 0f) }, 7);
                    b.Append(tip, Matrix4x4.TRS(p + new Vector3(R(rnd, -0.08f, 0.08f), -0.5f, R(rnd, -0.08f, 0.08f)), Quaternion.Euler(0, R(rnd, 0, 60), 0), Vector3.one));
                }
            PieceBuilder.AddMesh(root, "island", b.ToMesh("island"), PorcR);
        }

        /// <summary>A small floating island (grass disc on a rocky cone). Returns the grass top centre.</summary>
        static Vector3 FloatIsland(MeshBuilder b, Vector3 c, float r, System.Random rnd)
        {
            b.Color = Grass;
            MeshKit.Cylinder(b, c + new Vector3(0, -0.06f, 0), r, 0.08f, 16, 0.03f);
            var cone = new MeshBuilder { Color = Color.Lerp(Soil, Cliff, 0.5f) };
            MeshKit.Lathe(cone, new List<Vector2> { new Vector2(0.0001f, -r * 2.2f), new Vector2(r * 0.4f, -r * 1.3f), new Vector2(r * 0.95f, -0.1f), new Vector2(0.0001f, -0.06f) }, 9);
            b.Append(cone, Matrix4x4.TRS(c, Quaternion.Euler(0, R(rnd, 0, 40), 0), Vector3.one));
            return c + new Vector3(0, 0.02f, 0);
        }

        static void Cloud(MeshBuilder b, Vector3 c, float s, System.Random rnd)
        {
            b.Color = Color.Lerp(Color.white, Palette.MutedBlue, 0.15f);
            int n = 4 + rnd.Next(3);
            for (int i = 0; i < n; i++)
            {
                float k = (i - (n - 1) * 0.5f) / n;
                MeshKit.Sphere(b, c + new Vector3(k * s * 1.6f, (1f - Mathf.Abs(k) * 2f) * s * 0.25f, R(rnd, -0.05f, 0.05f)), s * R(rnd, 0.35f, 0.5f), 12, 8);
            }
        }

        static void IslesProps(Transform root, EnvironmentView env, MeshBuilder b, System.Random rnd, float gw, float gh, float minX, float maxX, float minZ, float maxZ)
        {
            bool left = rnd.NextDouble() < 0.5;
            // windmill island (its sails turn once the level is restored)
            var wc = FloatIsland(b, new Vector3(left ? minX + 0.55f : maxX - 0.55f, PlinthTop + 0.15f, gh + 0.85f), 0.55f, rnd);
            Windmill(root, env, b, wc);
            // lighthouse island on the other side
            var lc = FloatIsland(b, new Vector3(left ? maxX - 0.6f : minX + 0.6f, PlinthTop + 0.05f, gh + 0.9f), 0.5f, rnd);
            Lighthouse(root, env, b, lc);
            // little islands with lamps at the front corners
            var fl = FloatIsland(b, new Vector3(minX + 0.15f, PlinthTop - 0.25f, minZ + 0.1f), 0.28f, rnd);
            Lantern(root, env, fl);
            var fr = FloatIsland(b, new Vector3(maxX - 0.15f, PlinthTop - 0.25f, minZ + 0.1f), 0.28f, rnd);
            Lantern(root, env, fr);
            // a hanging garden island in the middle back, and clouds drifting around the edges
            var mc = FloatIsland(b, new Vector3((minX + maxX) * 0.5f + R(rnd, -0.6f, 0.6f), PlinthTop + 0.35f, maxZ - 0.15f), 0.42f, rnd);
            if (rnd.NextDouble() < 0.5) Topiary(b, mc, rnd); else FlowerClump(b, mc, rnd, env, root);
            for (int i = 0; i < 5; i++)
            {
                float side = i % 2 == 0 ? minX - 0.2f : maxX + 0.2f;
                Cloud(b, new Vector3(side + R(rnd, -0.3f, 0.3f), R(rnd, -1.2f, -0.4f), R(rnd, minZ, maxZ)), R(rnd, 0.3f, 0.5f), rnd);
            }
        }

        static void Windmill(Transform root, EnvironmentView env, MeshBuilder b, Vector3 p)
        {
            var tower = new MeshBuilder { Color = Palette.Porcelain };
            MeshKit.Lathe(tower, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.2f, 0), new Vector2(0.14f, 0.72f), new Vector2(0.0001f, 0.72f) }, 10);
            tower.Color = Palette.Terracotta;
            var cap = new MeshBuilder { Color = Palette.Terracotta };
            MeshKit.Lathe(cap, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.18f, 0), new Vector2(0.0001f, 0.2f) }, 10);
            tower.Append(cap, Matrix4x4.Translate(new Vector3(0, 0.7f, 0)));
            b.Append(tower, Matrix4x4.Translate(p));
            // sails on a hub that faces the camera; spinning around its own axis like the workshop gears
            var go = new GameObject("windmill");
            go.transform.SetParent(root, false);
            go.transform.position = p + new Vector3(0, 0.62f, -0.17f);
            go.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var spin = new GameObject("spin").transform;
            spin.SetParent(go.transform, false);
            spin.localRotation = Quaternion.Euler(90, 0, 0);
            var holder = new GameObject("holder").transform;
            holder.SetParent(spin, false);
            holder.localRotation = Quaternion.Euler(-90, 0, 0);
            var sails = new MeshBuilder { Color = Palette.Paper };
            for (int i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(0, i * 90f + 45f, 0);
                var tmp = new MeshBuilder { Color = i % 2 == 0 ? Palette.Paper : Color.Lerp(Palette.Paper, Palette.Magenta, 0.35f) };
                MeshKit.RoundedBox(tmp, new Vector3(0, 0, 0.26f), new Vector3(0.11f, 0.015f, 0.4f), 0.01f, 1);
                sails.Append(tmp, Matrix4x4.Rotate(rot));
            }
            sails.Color = Palette.Walnut;
            MeshKit.Cylinder(sails, new Vector3(0, -0.02f, 0), 0.04f, 0.05f, 10);
            PieceBuilder.AddMesh(holder, "sails", sails.ToMesh("sails"), PorcR);
            env.Spinners.Add(spin);
            env.SpinSpeeds.Add(-45f);
        }

        static void Lighthouse(Transform root, EnvironmentView env, MeshBuilder b, Vector3 p)
        {
            var t = new MeshBuilder { Color = Palette.Porcelain };
            MeshKit.Lathe(t, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.16f, 0), new Vector2(0.11f, 0.62f), new Vector2(0.0001f, 0.62f) }, 14);
            t.Color = Palette.Red;
            MeshKit.Torus(t, new Vector3(0, 0.2f, 0), Quaternion.identity, 0.145f, 0.03f, 16, 5);
            MeshKit.Torus(t, new Vector3(0, 0.42f, 0), Quaternion.identity, 0.125f, 0.03f, 16, 5);
            t.Color = Palette.BrassLight;
            MeshKit.Cylinder(t, new Vector3(0, 0.62f, 0), 0.13f, 0.03f, 14, 0.01f);
            var roof = new MeshBuilder { Color = Palette.Red };
            MeshKit.Lathe(roof, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.12f, 0), new Vector2(0.0001f, 0.14f) }, 14);
            t.Append(roof, Matrix4x4.Translate(new Vector3(0, 0.8f, 0)));
            b.Append(t, Matrix4x4.Translate(p));
            var glow = new MeshBuilder();
            MeshKit.Sphere(glow, p + new Vector3(0, 0.72f, 0), 0.085f, 12, 8);
            var r = PieceBuilder.AddMesh(root, "lighthouse_glow", glow.ToMesh("lighthouse_glow"), Mats.Ceramic(new Color(1f, 0.88f, 0.6f), 40f, 0.3f, false, 0.3f, 0.3f));
            env.Lamps.Add(r);
        }

        // ------------------------------------------------------------------ caverns

        static readonly Color[] CrystalTones = { Palette.Violet, Palette.Orange, Palette.Cyan, Palette.Magenta, Palette.MutedBlue };

        /// <summary>A hexagonal crystal: six-sided prism with a pointed tip, standing on <paramref name="p"/>.</summary>
        public static void Shard(MeshBuilder b, Vector3 p, float r, float h, Quaternion rot)
        {
            var tmp = new MeshBuilder { Color = b.Color };
            MeshKit.Lathe(tmp, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(r, 0), new Vector2(r * 1.05f, h * 0.72f), new Vector2(0.0001f, h) }, 6);
            b.Append(tmp, Matrix4x4.TRS(p, rot, Vector3.one));
        }

        static void CrystalCluster(MeshBuilder b, Vector3 p, System.Random rnd, int n, float size)
        {
            var tone = CrystalTones[rnd.Next(CrystalTones.Length)];
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n + R(rnd, -20, 20);
                float tilt = i == 0 ? R(rnd, 0, 8) : R(rnd, 18, 38);
                float h = size * (i == 0 ? 1f : R(rnd, 0.45f, 0.75f));
                b.Color = rnd.NextDouble() < 0.75 ? tone : Color.Lerp(tone, Color.white, 0.35f);
                var rot = Quaternion.Euler(0, a, 0) * Quaternion.Euler(tilt, 0, 0);
                Shard(b, p + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, i == 0 ? 0 : 0.06f), size * 0.16f * (i == 0 ? 1.15f : 0.9f), h, rot);
            }
        }

        static void CavernProps(Transform root, EnvironmentView env, MeshBuilder b, System.Random rnd, float gw, float gh, float minX, float maxX, float minZ, float maxZ)
        {
            // low cavern wall along the back: stone humps
            for (float x = minX + 0.3f; x < maxX - 0.25f; x += 0.34f)
            {
                b.Color = Color.Lerp(Palette.Slate, Palette.Lavender, (float)rnd.NextDouble() * 0.3f);
                MeshKit.Ellipsoid(b, new Vector3(x, PlinthTop + 0.06f, maxZ - 0.28f), new Vector3(R(rnd, 0.2f, 0.27f), R(rnd, 0.22f, 0.4f), 0.2f), Quaternion.identity, 10, 7);
            }
            bool left = rnd.NextDouble() < 0.5;
            // signature prop: an open geode lined with crystals
            Geode(root, b, new Vector3(left ? minX + 0.78f : maxX - 0.78f, PlinthTop, gh + 0.9f), rnd);
            // a crystal that floats and turns once the cavern is restored
            FloatingCrystal(root, env, new Vector3(left ? maxX - 0.8f : minX + 0.8f, PlinthTop, gh + 0.95f), rnd);
            // crystal clusters and stalagmites in the back strip
            for (float x = minX + 1.7f; x < maxX - 1.7f; x += R(rnd, 0.7f, 1f))
            {
                var p = new Vector3(x, PlinthTop, gh + R(rnd, 0.45f, 0.7f));
                if (rnd.NextDouble() < 0.55) CrystalCluster(b, p, rnd, 3 + rnd.Next(3), R(rnd, 0.4f, 0.62f));
                else Stalagmite(b, p, rnd);
            }
            CrystalLamp(root, env, new Vector3(minX + 0.3f, PlinthTop, minZ + 0.3f), Palette.Violet);
            CrystalLamp(root, env, new Vector3(maxX - 0.3f, PlinthTop, minZ + 0.3f), Palette.Orange);
            // glow caps, small crystals and pebbles on the low margins (never hiding the board)
            for (float z = minZ + 0.6f; z < gh; z += R(rnd, 0.5f, 0.8f))
            {
                if (rnd.NextDouble() < 0.5) GlowCaps(b, new Vector3(minX + 0.3f, PlinthTop, z), rnd); else Pebbles(b, new Vector3(minX + 0.3f, PlinthTop, z), rnd);
                if (rnd.NextDouble() < 0.5) GlowCaps(b, new Vector3(maxX - 0.3f, PlinthTop, z + 0.2f), rnd); else CrystalCluster(b, new Vector3(maxX - 0.3f, PlinthTop, z + 0.2f), rnd, 3, 0.22f);
            }
            for (float x = minX + 0.8f; x < maxX - 0.8f; x += R(rnd, 0.6f, 0.9f))
                if (rnd.NextDouble() < 0.5) CrystalCluster(b, new Vector3(x, PlinthTop, minZ + 0.26f), rnd, 3, 0.2f);
                else Pebbles(b, new Vector3(x, PlinthTop, minZ + 0.26f), rnd);
        }

        static void Stalagmite(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            b.Color = Color.Lerp(Palette.Slate, Palette.Stone, R(rnd, 0.2f, 0.6f));
            float h = R(rnd, 0.35f, 0.6f);
            var tmp = new MeshBuilder { Color = b.Color };
            MeshKit.Lathe(tmp, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.14f, 0), new Vector2(0.11f, h * 0.3f), new Vector2(0.06f, h * 0.75f), new Vector2(0.0001f, h) }, 12);
            b.Append(tmp, Matrix4x4.Translate(p));
            if (rnd.NextDouble() < 0.6)
            {
                var tmp2 = new MeshBuilder { Color = b.Color };
                float h2 = h * 0.55f;
                MeshKit.Lathe(tmp2, new List<Vector2> { new Vector2(0.0001f, 0), new Vector2(0.08f, 0), new Vector2(0.04f, h2 * 0.7f), new Vector2(0.0001f, h2) }, 10);
                b.Append(tmp2, Matrix4x4.Translate(p + new Vector3(0.14f, 0, -0.05f)));
            }
        }

        static void GlowCaps(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            var tone = rnd.NextDouble() < 0.5 ? Palette.Cyan : Palette.Violet;
            int n = 2 + rnd.Next(2);
            for (int i = 0; i < n; i++)
            {
                var q = p + new Vector3(R(rnd, -0.1f, 0.1f), 0, R(rnd, -0.08f, 0.08f));
                float h = R(rnd, 0.06f, 0.12f);
                b.Color = Palette.Porcelain;
                MeshKit.Cylinder(b, q, 0.014f, h, 6);
                b.Color = tone;
                MeshKit.Ellipsoid(b, q + new Vector3(0, h, 0), new Vector3(0.05f, 0.025f, 0.05f), Quaternion.identity, 10, 5);
            }
        }

        static void Geode(Transform root, MeshBuilder b, Vector3 c, System.Random rnd)
        {
            // stone shell: a thick open bowl tipped toward the camera
            var shell = new MeshBuilder { Color = Palette.Mul(Palette.Slate, 1.15f) };
            var prof = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * 0.5f * i / 8f; prof.Add(new Vector2(Mathf.Sin(a) * 0.5f + 0.0001f, 0.5f - Mathf.Cos(a) * 0.5f)); }
            for (int i = 8; i >= 0; i--) { float a = Mathf.PI * 0.5f * i / 8f; prof.Add(new Vector2(Mathf.Sin(a) * 0.42f + 0.0001f, 0.5f - Mathf.Cos(a) * 0.42f + 0.04f)); }
            MeshKit.Lathe(shell, prof, 20);
            var tilt = Quaternion.Euler(-28f, 0, 0);
            const float S = 1.3f; // signature prop: a little larger than the other worlds' corner pieces
            b.Append(shell, Matrix4x4.TRS(c + new Vector3(0, 0.02f, 0), tilt, Vector3.one * S));
            // crystals inside the bowl, pointing up and out
            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f;
                var inner = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, R(rnd, 0.12f, 0.3f) * S);
                var basePt = c + tilt * (inner + new Vector3(0, 0.12f * S, 0));
                b.Color = i % 3 == 0 ? Palette.Orange : Palette.Violet;
                Shard(b, basePt, R(rnd, 0.04f, 0.065f), R(rnd, 0.2f, 0.38f), tilt * Quaternion.Euler(0, a, 0) * Quaternion.Euler(R(rnd, 10, 35), 0, 0));
            }
            // one big glass crystal in the middle
            var glass = new MeshBuilder();
            Shard(glass, Vector3.zero, 0.11f, 0.8f, Quaternion.Euler(-12, 20, 6));
            var gr = PieceBuilder.AddMesh(root, "geode_glass", glass.ToMesh("geode_glass"), Mats.GlassThick);
            gr.transform.position = c + new Vector3(0, 0.12f, 0.05f);
        }

        static void FloatingCrystal(Transform root, EnvironmentView env, Vector3 c, System.Random rnd)
        {
            // stone pedestal with a brass ring
            var ped = new MeshBuilder { Color = Palette.Mul(Palette.Slate, 1.2f) };
            MeshKit.Cylinder(ped, c, 0.24f, 0.12f, 8, 0.03f);
            MeshKit.Cylinder(ped, c + new Vector3(0, 0.12f, 0), 0.15f, 0.22f, 8, 0.02f);
            ped.Color = Palette.BrassLight;
            MeshKit.Torus(ped, c + new Vector3(0, 0.34f, 0), Quaternion.identity, 0.15f, 0.02f, 16, 6);
            PieceBuilder.AddMesh(root, "pedestal", ped.ToMesh("pedestal"), PorcR);
            // double-pointed crystal hovering above it; spins about the vertical axis (local Z of "spin")
            var spin = new GameObject("floating_crystal").transform;
            spin.SetParent(root, false);
            spin.position = c + new Vector3(0, 0.86f, 0);
            spin.rotation = Quaternion.Euler(-90, 0, 0);
            var holder = new GameObject("holder").transform;
            holder.SetParent(spin, false);
            holder.localRotation = Quaternion.Euler(90, 0, 0);
            var m = new MeshBuilder { Color = Palette.Violet };
            MeshKit.Lathe(m, new List<Vector2> { new Vector2(0.0001f, -0.38f), new Vector2(0.2f, -0.05f), new Vector2(0.2f, 0.05f), new Vector2(0.0001f, 0.38f) }, 6);
            PieceBuilder.AddMesh(holder, "mesh", m.ToMesh("float_crystal"), PorcR);
            env.Spinners.Add(spin);
            env.SpinSpeeds.Add(rnd.NextDouble() < 0.5 ? 40f : -40f);
        }

        static void CrystalLamp(Transform root, EnvironmentView env, Vector3 p, Color tone)
        {
            var stone = new MeshBuilder { Color = Palette.Mul(Palette.Slate, 1.2f) };
            MeshKit.Cylinder(stone, p, 0.09f, 0.08f, 8, 0.02f);
            stone.Color = Palette.BrassLight;
            MeshKit.Torus(stone, p + new Vector3(0, 0.08f, 0), Quaternion.identity, 0.07f, 0.015f, 12, 5);
            PieceBuilder.AddMesh(root, "lamp_base", stone.ToMesh("lamp_base"), PorcR);
            var glow = new MeshBuilder();
            Shard(glow, p + new Vector3(0, 0.07f, 0), 0.06f, 0.42f, Quaternion.identity);
            var r = PieceBuilder.AddMesh(root, "lamp_crystal", glow.ToMesh("lamp_crystal"), Mats.Ceramic(Color.Lerp(tone, Color.white, 0.25f), 60f, 0.5f, false, 0.3f, 0.35f));
            env.Lamps.Add(r);
        }

        // ------------------------------------------------------------------ workshop parts

        static void Gear(Transform root, EnvironmentView env, Vector3 c, float r, int teeth, float speed)
        {
            var g = new MeshBuilder();
            var outline = MeshKit.Gear(teeth, r, r * 0.82f, 0.45f, 6);
            MeshKit.ExtrudeXZ(g, outline, -0.04f, 0.08f, Vector2.zero);
            g.Color = Palette.Mul(Palette.Brass, 0.75f);
            MeshKit.Cylinder(g, new Vector3(0, -0.06f, 0), r * 0.25f, 0.12f, 16, 0.02f);
            var go = new GameObject("gear");
            go.transform.SetParent(root, false);
            go.transform.position = c;
            go.transform.rotation = Quaternion.Euler(-90, 0, 0); // stand up, face the camera
            var spin = new GameObject("spin").transform;
            spin.SetParent(go.transform, false);
            spin.localRotation = Quaternion.Euler(90, 0, 0);
            var holder = new GameObject("holder").transform;
            holder.SetParent(spin, false);
            holder.localRotation = Quaternion.Euler(-90, 0, 0);
            PieceBuilder.AddMesh(holder, "mesh", g.ToMesh("gear"), Mats.Brass);
            env.Spinners.Add(spin);
            env.SpinSpeeds.Add(speed);
            // stand
            var st = new MeshBuilder { Color = Palette.Walnut };
            MeshKit.RoundedBox(st, new Vector3(c.x, PlinthTop + 0.06f, c.z), new Vector3(0.3f, 0.12f, 0.22f), 0.03f, 1);
            MeshKit.Cylinder(st, new Vector3(c.x, PlinthTop + 0.1f, c.z), 0.04f, c.y - PlinthTop - 0.1f, 8);
            PieceBuilder.AddMesh(root, "gear_stand", st.ToMesh("gear_stand"), PorcR);
        }

        static void Gauge(MeshBuilder b, Vector3 p)
        {
            var rot = Quaternion.Euler(-90, 0, 0);
            var tmp = new MeshBuilder { Color = Palette.BrassLight };
            MeshKit.Cylinder(tmp, Vector3.zero, 0.13f, 0.05f, 20, 0.015f);
            tmp.Color = Palette.Porcelain;
            MeshKit.Cylinder(tmp, new Vector3(0, 0.01f, 0), 0.105f, 0.05f, 20);
            tmp.Color = Palette.Red;
            MeshKit.RoundedBox(tmp, new Vector3(0.03f, 0.065f, 0.02f), new Vector3(0.08f, 0.01f, 0.012f), 0.004f, 1);
            b.Append(tmp, Matrix4x4.TRS(p, rot, Vector3.one));
        }

        static void FlatCog(MeshBuilder b, Vector3 p, System.Random rnd)
        {
            b.Color = rnd.NextDouble() < 0.5 ? Palette.BrassLight : Palette.Copper;
            var tmp = new MeshBuilder { Color = b.Color };
            float r = R(rnd, 0.08f, 0.13f);
            MeshKit.ExtrudeXZ(tmp, MeshKit.Gear(8, r, r * 0.78f, 0.5f, 4), 0f, 0.03f, Vector2.zero);
            b.Append(tmp, Matrix4x4.TRS(p + new Vector3(R(rnd, -0.08f, 0.08f), 0, R(rnd, -0.08f, 0.08f)), Quaternion.Euler(0, R(rnd, 0, 90), 0), Vector3.one));
        }
    }
}
