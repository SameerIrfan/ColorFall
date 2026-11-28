using System.Collections.Generic;
using Colorfall.Core;
using UnityEngine;

namespace Colorfall.Visual
{
    public enum WorldTheme { Garden = 1, Workshop = 2, Caverns = 3, Isles = 4 }

    /// <summary>
    /// Builds the 3D look of every piece type (Luminous Ceramic style):
    /// glass tubes with brass collars on porcelain feet; liquid lives in separate inner meshes.
    /// Pieces are modelled at rotation 0 (local N = +Z) and the "rot" child is turned for rotation.
    /// </summary>
    public static class PieceBuilder
    {
        public const float PipeY = 0.30f;
        public const float GlassR = 0.145f;
        public const float LiquidR = 0.1f;
        const int Sides = 14;

        static Vector3 Edge(Dir d) => new Vector3(d.Dx() * 0.5f, PipeY, d.Dy() * 0.5f);
        static Vector3 DirVec(Dir d) => new Vector3(d.Dx(), 0, d.Dy());

        /// <summary>Arm path (hub → cell edge) in rotation-0 local space.</summary>
        public static List<Vector3> ArmPath(PieceType t, Dir local)
        {
            var edge = Edge(local);
            switch (t)
            {
                case PieceType.Corner:
                {
                    // Quarter arc around the NE corner; hub at the arc's midpoint.
                    var c = new Vector3(0.5f, PipeY, 0.5f);
                    var pts = new List<Vector3>();
                    int steps = 7;
                    float from = 45f, to = local == Dir.N ? 0f : 90f;
                    for (int i = 0; i <= steps; i++)
                    {
                        float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                        pts.Add(c + new Vector3(-Mathf.Cos(a) * 0.5f, 0, -Mathf.Sin(a) * 0.5f));
                    }
                    return pts;
                }
                case PieceType.Mixer:
                    return Line(DirVec(local) * 0.2f + Vector3.up * PipeY, edge);
                case PieceType.Reservoir:
                    return Line(DirVec(local) * 0.22f + Vector3.up * PipeY, edge);
                case PieceType.Source:
                    return Line(DirVec(local) * 0.18f + Vector3.up * PipeY, edge);
                case PieceType.Destination:
                    return Line(DirVec(local) * 0.16f + Vector3.up * PipeY, edge);
                default:
                    return Line(new Vector3(0, PipeY, 0), edge);
            }
        }

        static List<Vector3> Line(Vector3 a, Vector3 b)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= 3; i++) l.Add(Vector3.Lerp(a, b, i / 3f));
            return l;
        }

        static IEnumerable<Dir> PortDirs(PieceType t)
        {
            foreach (var d in DirUtil.All)
                if (PieceCatalog.GetPort(t, 0, d) != PortKind.None) yield return d;
        }

        // ------------------------------------------------------------------ build

        public static PieceView Build(PieceInstance p, WorldTheme theme, Transform parent)
        {
            var go = new GameObject(p.Type + (p.Label != null ? "_" + p.Label : ""));
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<PieceView>();
            var rot = new GameObject("rot").transform;
            rot.SetParent(go.transform, false);
            view.Init(p, rot);

            string key = p.Type + "_" + theme + (p.Locked ? "_L" : "");
            AddMesh(rot, "glass", MeshKit.Cached("glass_" + key, () => GlassMesh(p.Type)), Mats.Glass);
            AddMesh(rot, "brass", MeshKit.Cached("brass_" + key, () => BrassMesh(p.Type, p.Locked)), Mats.Brass);
            var porc = MeshKit.Cached("porc_" + key, () => PorcelainMesh(p.Type, theme));
            if (porc.vertexCount > 0) AddMesh(rot, "porcelain", porc, Mats.Porcelain);

            // Liquid arms
            foreach (var d in PortDirs(p.Type))
            {
                var mesh = MeshKit.Cached("liq_" + p.Type + "_" + d, () =>
                {
                    var b = new MeshBuilder();
                    MeshKit.Tube(b, ArmPath(p.Type, d), LiquidR, 10);
                    return b;
                });
                var r = AddMesh(rot, "liquid_" + d, mesh, Mats.Liquid);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.SetArm(d, new LiquidSurface(r, false));
            }

            // Hub volumes
            switch (p.Type)
            {
                case PieceType.Tee:
                case PieceType.Cross:
                case PieceType.Splitter:
                    view.SetHub(HubVolume(rot, MeshKit.Cached("liqhub_small", () => { var b = new MeshBuilder(); MeshKit.Sphere(b, new Vector3(0, PipeY, 0), 0.135f, 16, 10); return b; }), PipeY - 0.135f, PipeY + 0.135f));
                    break;
                case PieceType.Mixer:
                    view.SetHub(HubVolume(rot, MeshKit.Cached("liqhub_mixer", () => { var b = new MeshBuilder(); MeshKit.Sphere(b, new Vector3(0, MixerY, 0), 0.235f, 22, 14); return b; }), MixerY - 0.235f, MixerY + 0.235f));
                    break;
                case PieceType.Reservoir:
                    view.SetHub(HubVolume(rot, MeshKit.Cached("liqhub_res", () => { var b = new MeshBuilder(); MeshKit.Cylinder(b, new Vector3(0, 0.08f, 0), 0.245f, 0.52f, 22); return b; }), 0.08f, 0.58f));
                    break;
                case PieceType.Source:
                    view.SetHub(HubVolume(rot, MeshKit.Cached("liqhub_src", () => { var b = new MeshBuilder(); MeshKit.Sphere(b, new Vector3(0, SourceOrbY, 0), 0.15f, 18, 12); return b; }), SourceOrbY - 0.15f, SourceOrbY + 0.15f));
                    break;
                case PieceType.Destination:
                    view.SetHub(HubVolume(rot, MeshKit.Cached("liqhub_dst", () => { var b = new MeshBuilder(); MeshKit.Sphere(b, new Vector3(0, DestGlobeY, 0), 0.205f, 20, 12); return b; }), DestGlobeY - 0.205f, DestGlobeY + 0.205f));
                    break;
            }

            // Port markers (open / connected / incompatible feedback)
            foreach (var d in PortDirs(p.Type))
            {
                var m = new GameObject("port_" + d);
                m.transform.SetParent(rot, false);
                m.transform.localPosition = Edge(d);
                m.transform.localRotation = Quaternion.LookRotation(DirVec(d), Vector3.up);
                var mf = m.AddComponent<MeshFilter>();
                mf.sharedMesh = MeshKit.Cached("portring", () =>
                {
                    var b = new MeshBuilder();
                    MeshKit.Torus(b, Vector3.zero, Quaternion.Euler(90, 0, 0), 0.15f, 0.012f, 20, 6);
                    return b;
                });
                var mr = m.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mats.Unlit(new Color(1f, 0.95f, 0.8f, 0.9f), true, 0.6f);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                view.SetPortMarker(d, mr);
            }

            if (p.Type == PieceType.Source || p.Type == PieceType.Destination)
            {
                view.Badge = BuildBadge(go.transform, p.Color);
            }
            if (p.Type == PieceType.Destination)
            {
                view.Crown = theme == WorldTheme.Garden ? BuildFlower(rot, p.Color) : theme == WorldTheme.Workshop ? BuildLamp(rot)
                    : theme == WorldTheme.Caverns ? BuildCrystal(rot) : BuildBalloon(rot);
            }

            view.SetRotation(p.Rotation, false);
            view.ResetLiquid();
            return view;
        }

        /// <summary>Camera pitch used to tilt camera-facing details (keep in sync with CameraRig).</summary>
        public const float CameraPitch = 52f;
        public const float MixerY = 0.40f;
        public const float SourceOrbY = 0.86f;
        public const float DestGlobeY = 0.55f;

        static LiquidSurface HubVolume(Transform parent, Mesh mesh, float min, float max)
        {
            var r = AddMesh(parent, "liquid_hub", mesh, Mats.Liquid);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new LiquidSurface(r, true, min, max);
        }

        public static MeshRenderer AddMesh(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        // ------------------------------------------------------------------ glass

        static MeshBuilder GlassMesh(PieceType t)
        {
            var b = new MeshBuilder();
            foreach (var d in PortDirs(t)) MeshKit.Tube(b, ArmPath(t, d), GlassR, Sides);
            switch (t)
            {
                case PieceType.Tee:
                case PieceType.Cross:
                    MeshKit.Sphere(b, new Vector3(0, PipeY, 0), 0.17f, 20, 12);
                    break;
                case PieceType.Splitter:
                    MeshKit.Sphere(b, new Vector3(0, PipeY, 0), 0.18f, 20, 12);
                    break;
                case PieceType.Mixer:
                    MeshKit.Sphere(b, new Vector3(0, MixerY, 0), 0.27f, 26, 16);
                    break;
                case PieceType.Reservoir:
                    MeshKit.Cylinder(b, new Vector3(0, 0.05f, 0), 0.28f, 0.56f, 26);
                    break;
                case PieceType.Source:
                    MeshKit.Sphere(b, new Vector3(0, SourceOrbY, 0), 0.18f, 20, 12);
                    break;
                case PieceType.Destination:
                    MeshKit.Sphere(b, new Vector3(0, DestGlobeY, 0), 0.24f, 24, 14);
                    break;
            }
            return b;
        }

        // ------------------------------------------------------------------ brass

        static void Collar(MeshBuilder b, List<Vector3> path, float atFromEnd = 0.07f, float r = 0.022f)
        {
            int n = path.Count;
            var end = path[n - 1];
            var dir = (path[n - 1] - path[n - 2]).normalized;
            var pos = end - dir * atFromEnd;
            var rot = Quaternion.FromToRotation(Vector3.up, dir);
            MeshKit.Torus(b, pos, rot, GlassR + 0.008f, r, 22, 8);
            MeshKit.Torus(b, pos + dir * 0.029f, rot, GlassR + 0.004f, r * 0.47f, 22, 6);
        }

        static void Foot(MeshBuilder b, Vector3 at, float h)
        {
            // slim brass post with a disc foot holding the glass
            MeshKit.Cylinder(b, new Vector3(at.x, 0.0f, at.z), 0.075f, 0.025f, 18, 0.01f);
            MeshKit.Cylinder(b, new Vector3(at.x, 0.02f, at.z), 0.028f, h, 10);
        }

        static void Arrow(MeshBuilder b, Vector3 from, Vector3 to, float y = 0.012f)
        {
            var dir = to - from; dir.y = 0;
            float len = dir.magnitude;
            dir /= len;
            var side = new Vector3(dir.z, 0, -dir.x);
            var outline = new List<Vector2>();
            Vector2 V(Vector3 p) => new Vector2(p.x, p.z);
            float w = 0.028f, hw = 0.07f, hl = 0.09f;
            var tip = to;
            var neck = to - dir * hl;
            outline.Add(V(from + side * w)); outline.Add(V(neck + side * w)); outline.Add(V(neck + side * hw));
            outline.Add(V(tip)); outline.Add(V(neck - side * hw)); outline.Add(V(neck - side * w)); outline.Add(V(from - side * w));
            // ensure CCW
            float area = 0;
            for (int i = 0; i < outline.Count; i++) { var a = outline[i]; var c = outline[(i + 1) % outline.Count]; area += a.x * c.y - c.x * a.y; }
            if (area < 0) outline.Reverse();
            MeshKit.ExtrudeXZ(b, outline, y - 0.006f, 0.012f, V((from + to) * 0.5f));
        }

        static MeshBuilder BrassMesh(PieceType t, bool locked)
        {
            var b = new MeshBuilder();
            foreach (var d in PortDirs(t)) Collar(b, ArmPath(t, d));
            switch (t)
            {
                case PieceType.Straight:
                    Foot(b, Vector3.zero, PipeY - GlassR);
                    break;
                case PieceType.Corner:
                {
                    var hub = ArmPath(t, Dir.N)[0];
                    Foot(b, hub, PipeY - GlassR);
                    break;
                }
                case PieceType.Tee:
                case PieceType.Cross:
                    Foot(b, Vector3.zero, PipeY - 0.17f);
                    MeshKit.Torus(b, new Vector3(0, PipeY, 0), Quaternion.identity, 0.172f, 0.022f, 26, 8);
                    break;
                case PieceType.Splitter:
                    Foot(b, Vector3.zero, PipeY - 0.18f);
                    MeshKit.Torus(b, new Vector3(0, PipeY, 0), Quaternion.identity, 0.182f, 0.02f, 26, 8);
                    // a small brass cap with a split blade
                    MeshKit.Cylinder(b, new Vector3(0, PipeY + 0.16f, 0), 0.05f, 0.06f, 14, 0.015f);
                    Arrow(b, new Vector3(0, 0, -0.44f), new Vector3(0, 0, -0.2f));
                    Arrow(b, new Vector3(0.2f, 0, 0), new Vector3(0.44f, 0, 0));
                    Arrow(b, new Vector3(-0.2f, 0, 0), new Vector3(-0.44f, 0, 0));
                    break;
                case PieceType.Mixer:
                    // three-legged ring stand and crown
                    MeshKit.Torus(b, new Vector3(0, MixerY - 0.17f, 0), Quaternion.identity, 0.21f, 0.025f, 28, 8);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = (90 + i * 120) * Mathf.Deg2Rad + 0.5f;
                        var top = new Vector3(Mathf.Cos(a) * 0.21f, MixerY - 0.17f, Mathf.Sin(a) * 0.21f);
                        var bottom = new Vector3(Mathf.Cos(a) * 0.3f, 0.0f, Mathf.Sin(a) * 0.3f);
                        MeshKit.Tube(b, new[] { bottom, top }, 0.02f, 8, true, true);
                        MeshKit.Cylinder(b, bottom, 0.045f, 0.02f, 12);
                    }
                    MeshKit.Cylinder(b, new Vector3(0, MixerY + 0.25f, 0), 0.07f, 0.05f, 16, 0.02f);
                    MeshKit.Sphere(b, new Vector3(0, MixerY + 0.33f, 0), 0.04f, 12, 8);
                    MeshKit.Torus(b, new Vector3(0, MixerY + 0.13f, 0), Quaternion.identity, 0.235f, 0.015f, 28, 6);
                    Arrow(b, new Vector3(0.45f, 0, 0), new Vector3(0.24f, 0, 0));
                    Arrow(b, new Vector3(-0.45f, 0, 0), new Vector3(-0.24f, 0, 0));
                    Arrow(b, new Vector3(0, 0, 0.24f), new Vector3(0, 0, 0.45f));
                    break;
                case PieceType.Reservoir:
                    MeshKit.Cylinder(b, new Vector3(0, 0.0f, 0), 0.31f, 0.06f, 26, 0.02f);
                    MeshKit.Cylinder(b, new Vector3(0, 0.6f, 0), 0.31f, 0.05f, 26, 0.02f);
                    MeshKit.Cylinder(b, new Vector3(0, 0.65f, 0), 0.08f, 0.05f, 16, 0.02f);
                    for (int i = 1; i <= 3; i++)
                        MeshKit.Torus(b, new Vector3(0, 0.06f + i * 0.13f, 0), Quaternion.identity, 0.284f, 0.006f, 30, 4);
                    // valve wheel on the outlet
                    {
                        var c = new Vector3(0, PipeY + 0.17f, 0.36f);
                        MeshKit.Cylinder(b, new Vector3(0, PipeY, 0.36f), 0.015f, 0.17f, 8);
                        MeshKit.Torus(b, c, Quaternion.identity, 0.07f, 0.014f, 18, 6);
                        MeshKit.Tube(b, new[] { c + Vector3.left * 0.07f, c + Vector3.right * 0.07f }, 0.01f, 6);
                        MeshKit.Tube(b, new[] { c + Vector3.back * 0.07f, c + Vector3.forward * 0.07f }, 0.01f, 6);
                    }
                    Arrow(b, new Vector3(0, 0, 0.3f), new Vector3(0, 0, 0.46f));
                    break;
                case PieceType.Source:
                    MeshKit.Torus(b, new Vector3(0, 0.56f, 0), Quaternion.identity, 0.2f, 0.025f, 26, 8);
                    MeshKit.Torus(b, new Vector3(0, SourceOrbY - 0.17f, 0), Quaternion.identity, 0.11f, 0.02f, 20, 8);
                    MeshKit.Sphere(b, new Vector3(0, SourceOrbY + 0.19f, 0), 0.035f, 10, 6);
                    break;
                case PieceType.Destination:
                    MeshKit.Torus(b, new Vector3(0, DestGlobeY - 0.21f, 0), Quaternion.identity, 0.13f, 0.024f, 22, 8);
                    MeshKit.Torus(b, new Vector3(0, DestGlobeY + 0.215f, 0), Quaternion.identity, 0.1f, 0.022f, 22, 8);
                    break;
            }
            if (locked)
            {
                // Locked pieces wear a brass rivet plate on their foot
                MeshKit.Cylinder(b, new Vector3(0.32f, 0, -0.32f), 0.06f, 0.03f, 6, 0.008f);
            }
            return b;
        }

        // ------------------------------------------------------------------ porcelain

        static MeshBuilder PorcelainMesh(PieceType t, WorldTheme theme)
        {
            var b = new MeshBuilder();
            switch (t)
            {
                case PieceType.Source:
                {
                    b.Color = Color.white;
                    var prof = new List<Vector2>
                    {
                        new Vector2(0.0001f, 0), new Vector2(0.2f, 0), new Vector2(0.22f, 0.03f), new Vector2(0.2f, 0.07f),
                        new Vector2(0.25f, 0.2f), new Vector2(0.29f, 0.33f), new Vector2(0.27f, 0.45f), new Vector2(0.2f, 0.55f),
                        new Vector2(0.13f, 0.62f), new Vector2(0.12f, 0.66f), new Vector2(0.15f, 0.69f), new Vector2(0.0001f, 0.69f),
                    };
                    MeshKit.Lathe(b, prof, 28);
                    b.GroundAO(0, 0.25f);
                    break;
                }
                case PieceType.Destination:
                {
                    var prof = new List<Vector2>
                    {
                        new Vector2(0.0001f, 0), new Vector2(0.24f, 0), new Vector2(0.26f, 0.03f), new Vector2(0.22f, 0.07f),
                        new Vector2(0.15f, 0.12f), new Vector2(0.12f, 0.2f), new Vector2(0.14f, 0.28f), new Vector2(0.17f, 0.31f), new Vector2(0.0001f, 0.33f),
                    };
                    MeshKit.Lathe(b, prof, 26);
                    b.GroundAO(0, 0.2f);
                    break;
                }
                case PieceType.Reservoir:
                    break;
                default:
                    break;
            }
            return b;
        }

        // ------------------------------------------------------------------ badge & crowns

        /// <summary>Porcelain coin with the colour's symbol, tilted toward the camera on the cell's front-left corner.</summary>
        public static Transform BuildBadge(Transform parent, LiquidColor color)
        {
            var root = new GameObject("badge").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(-0.31f, 0.05f, -0.33f);
            // Face the camera: the disc's axis is tilted up/back to match the camera pitch.
            root.localRotation = Quaternion.Euler(CameraPitch, 0, 0);
            var disc = MeshKit.Cached("badge_disc", () =>
            {
                var b = new MeshBuilder();
                MeshKit.Cylinder(b, new Vector3(0, -0.02f, 0), 0.115f, 0.04f, 22, 0.015f);
                return b;
            });
            var dr = AddMesh(root, "disc", disc, Mats.Porcelain);
            dr.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var sym = MeshKit.Cached("sym_" + Palette.SymbolOf(color), () => SymbolMesh(Palette.SymbolOf(color)));
            var sr = AddMesh(root, "symbol", sym, Mats.Ceramic(Palette.Liquid(color), 80f, 0.7f, false, 0.3f, 0.25f));
            sr.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            sr.transform.localPosition = new Vector3(0, 0, -0.022f);
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        /// <summary>Teardrop (Orange's symbol): a circle that narrows to a point at the top.</summary>
        static List<Vector2> DropOutline(float r)
        {
            var pts = new List<Vector2>();
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                // circle of radius 0.62r centred slightly low, pulled into a point at +y
                float x = Mathf.Sin(t), y = -Mathf.Cos(t);
                float k = Mathf.Max(0f, y);
                pts.Add(new Vector2(x * r * 0.62f * (1f - 0.75f * k * k), y * r * 0.62f - r * 0.18f + k * k * r * 0.55f));
            }
            return pts;
        }

        public static MeshBuilder SymbolMesh(Palette.Symbol s)
        {
            var b = new MeshBuilder();
            List<Vector2> outline;
            const float r = 0.072f;
            switch (s)
            {
                case Palette.Symbol.Circle: outline = MeshKit.RegularPolygon(24, r * 0.9f); break;
                case Palette.Symbol.Triangle: outline = MeshKit.RegularPolygon(3, r * 1.1f); break;
                case Palette.Symbol.Square: outline = MeshKit.RegularPolygon(4, r * 1.05f, 45f); break;
                case Palette.Symbol.Diamond: outline = MeshKit.RegularPolygon(4, r * 1.1f, 90f); break;
                case Palette.Symbol.Plus: outline = MeshKit.Plus(r, r * 0.36f); break;
                case Palette.Symbol.Hexagon: outline = MeshKit.RegularPolygon(6, r); break;
                case Palette.Symbol.Star: outline = MeshKit.Star(5, r * 1.1f, r * 0.48f); break;
                default: outline = DropOutline(r * 1.05f); break;
            }
            MeshKit.ExtrudeXZ(b, outline, 0f, 0.02f, Vector2.zero);
            return b;
        }

        /// <summary>World 1 crown: a porcelain flower whose petals open when the pot is satisfied.</summary>
        static Transform BuildFlower(Transform rot, LiquidColor budColor)
        {
            var root = new GameObject("flower").transform;
            root.SetParent(rot.parent, false); // not rotated with the piece
            root.localPosition = new Vector3(0, DestGlobeY + 0.24f, 0);
            var stem = MeshKit.Cached("flower_stem", () =>
            {
                var b = new MeshBuilder { Color = Palette.Leaf };
                MeshKit.Tube(b, new List<Vector3> { Vector3.zero, new Vector3(0.01f, 0.1f, 0), new Vector3(-0.01f, 0.2f, 0.01f), new Vector3(0, 0.27f, 0) }, 0.018f, 8, false, true);
                MeshKit.Ellipsoid(b, new Vector3(0.07f, 0.1f, 0), new Vector3(0.075f, 0.018f, 0.04f), Quaternion.Euler(0, 0, 25), 10, 6);
                MeshKit.Ellipsoid(b, new Vector3(-0.065f, 0.16f, 0.01f), new Vector3(0.065f, 0.016f, 0.035f), Quaternion.Euler(0, 20, -25), 10, 6);
                return b;
            });
            AddMesh(root, "stem", stem, Mats.Ceramic(Color.white, 50f, 0.4f, false));
            var head = new GameObject("head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 0.27f, 0);
            var budMat = Mats.Ceramic(Color.Lerp(Palette.Porcelain, Palette.Liquid(budColor), 0.45f), 70f, 0.6f, false, 0.35f);
            var petalMesh = MeshKit.Cached("petal", () =>
            {
                var b = new MeshBuilder();
                MeshKit.Ellipsoid(b, new Vector3(0, 0.07f, 0), new Vector3(0.045f, 0.075f, 0.018f), Quaternion.identity, 12, 8);
                return b;
            });
            for (int i = 0; i < 6; i++)
            {
                var pivot = new GameObject("petal" + i).transform;
                pivot.SetParent(head, false);
                pivot.localRotation = Quaternion.Euler(0, i * 60f, 0);
                var petal = AddMesh(pivot, "p", petalMesh, budMat);
                petal.transform.localRotation = Quaternion.Euler(-12f, 0, 0); // closed bud
                petal.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var center = MeshKit.Cached("flower_center", () => { var b = new MeshBuilder { Color = Palette.BrassLight }; MeshKit.Sphere(b, Vector3.zero, 0.035f, 12, 8); return b; });
            AddMesh(head, "center", center, Mats.Brass).transform.localPosition = new Vector3(0, 0.03f, 0);
            return root;
        }

        /// <summary>World 4 crown: a little hot-air balloon whose envelope fills with the delivered colour.</summary>
        static Transform BuildBalloon(Transform rot)
        {
            var root = new GameObject("balloon").transform;
            root.SetParent(rot.parent, false);
            root.localPosition = new Vector3(0, DestGlobeY + 0.2f, 0);
            var basket = MeshKit.Cached("balloon_basket", () =>
            {
                var b = new MeshBuilder();
                MeshKit.Cylinder(b, Vector3.zero, 0.045f, 0.05f, 10, 0.01f);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2 + 0.785f;
                    MeshKit.Tube(b, new List<Vector3> { new Vector3(Mathf.Cos(a) * 0.04f, 0.05f, Mathf.Sin(a) * 0.04f), new Vector3(Mathf.Cos(a) * 0.07f, 0.13f, Mathf.Sin(a) * 0.07f) }, 0.006f, 4);
                }
                return b;
            });
            AddMesh(root, "basket", basket, Mats.Brass);
            var head = new GameObject("head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 0.22f, 0);
            var env = MeshKit.Cached("balloon_envelope", () =>
            {
                var b = new MeshBuilder();
                var prof = new List<Vector2>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    float y = Mathf.Lerp(-0.1f, 0.13f, t);
                    float r = t < 0.25f ? Mathf.Lerp(0.035f, 0.1f, t / 0.25f) : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((t - 0.55f) / 0.45f, 2f))) * 0.11f;
                    prof.Add(new Vector2(Mathf.Max(0.0001f, r), y));
                }
                MeshKit.Lathe(b, prof, 16);
                return b;
            });
            var br = AddMesh(head, "bulb", env, Mats.Ceramic(Color.white, 90f, 0.8f, false, 0.4f));
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        /// <summary>World 3 crown: a closed crystal cluster that fans open and glows in the delivered colour.</summary>
        static Transform BuildCrystal(Transform rot)
        {
            var root = new GameObject("crystal").transform;
            root.SetParent(rot.parent, false);
            root.localPosition = new Vector3(0, DestGlobeY + 0.2f, 0);
            var collar = MeshKit.Cached("crystal_collar", () =>
            {
                var b = new MeshBuilder();
                MeshKit.Cylinder(b, Vector3.zero, 0.07f, 0.04f, 12, 0.012f);
                MeshKit.Torus(b, new Vector3(0, 0.04f, 0), Quaternion.identity, 0.06f, 0.012f, 14, 5);
                return b;
            });
            AddMesh(root, "collar", collar, Mats.Brass);
            var head = new GameObject("head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 0.04f, 0);
            var shard = MeshKit.Cached("crown_shard", () =>
            {
                var b = new MeshBuilder();
                EnvironmentBuilder.Shard(b, Vector3.zero, 0.026f, 0.2f, Quaternion.identity);
                return b;
            });
            var mat = Mats.Ceramic(Color.white, 90f, 0.8f, false, 0.4f);
            for (int i = 0; i < 5; i++)
            {
                var pivot = new GameObject("shard" + i).transform;
                pivot.SetParent(head, false);
                pivot.localRotation = Quaternion.Euler(0, i * 72f, 0);
                var c = AddMesh(pivot, "c", shard, mat);
                c.transform.localRotation = Quaternion.Euler(-6f, 0, 0);
                c.transform.localScale = Vector3.one * (i == 0 ? 1.25f : 0.9f);
                c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        /// <summary>World 2 crown: a brass lamp cage whose bulb lights up in the delivered colour.</summary>
        static Transform BuildLamp(Transform rot)
        {
            var root = new GameObject("lamp").transform;
            root.SetParent(rot.parent, false);
            root.localPosition = new Vector3(0, DestGlobeY + 0.23f, 0);
            var cage = MeshKit.Cached("lamp_cage", () =>
            {
                var b = new MeshBuilder();
                MeshKit.Cylinder(b, Vector3.zero, 0.06f, 0.05f, 14, 0.015f);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI / 2 + 0.785f;
                    var p0 = new Vector3(Mathf.Cos(a) * 0.05f, 0.05f, Mathf.Sin(a) * 0.05f);
                    var p1 = new Vector3(Mathf.Cos(a) * 0.09f, 0.14f, Mathf.Sin(a) * 0.09f);
                    var p2 = new Vector3(Mathf.Cos(a) * 0.03f, 0.25f, Mathf.Sin(a) * 0.03f);
                    MeshKit.Tube(b, new List<Vector3> { p0, p1, p2 }, 0.01f, 6);
                }
                MeshKit.Cylinder(b, new Vector3(0, 0.24f, 0), 0.045f, 0.04f, 12, 0.012f);
                MeshKit.Torus(b, new Vector3(0, 0.31f, 0), Quaternion.Euler(90, 0, 0), 0.03f, 0.008f, 12, 6);
                return b;
            });
            AddMesh(root, "cage", cage, Mats.Brass);
            var head = new GameObject("head").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0, 0.14f, 0);
            var bulb = MeshKit.Cached("lamp_bulb", () => { var b = new MeshBuilder(); MeshKit.Sphere(b, Vector3.zero, 0.06f, 14, 10); return b; });
            var br = AddMesh(head, "bulb", bulb, Mats.Ceramic(Color.white, 90f, 0.8f, false, 0.4f));
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }
    }
}
