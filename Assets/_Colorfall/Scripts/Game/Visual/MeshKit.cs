using System.Collections.Generic;
using UnityEngine;

namespace Colorfall.Visual
{
    /// <summary>
    /// Accumulates vertices for procedural meshes. Vertex colour RGB tints the albedo, alpha is ambient occlusion.
    /// </summary>
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();

        public Color Color = Color.white;

        public int Add(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(p); N.Add(n); UV.Add(uv); C.Add(Color);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        public void Append(MeshBuilder o, Matrix4x4 m, Color? tint = null)
        {
            int baseIdx = V.Count;
            var nm = m.inverse.transpose;
            for (int i = 0; i < o.V.Count; i++)
            {
                V.Add(m.MultiplyPoint3x4(o.V[i]));
                N.Add(nm.MultiplyVector(o.N[i]).normalized);
                UV.Add(o.UV[i]);
                var c = o.C[i];
                if (tint.HasValue) { var t = tint.Value; c = new Color(c.r * t.r, c.g * t.g, c.b * t.b, c.a * t.a); }
                C.Add(c);
            }
            for (int i = 0; i < o.T.Count; i++) T.Add(o.T[i] + baseIdx);
        }

        public Mesh ToMesh(string name = "cf_mesh")
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetNormals(N);
            m.SetUVs(0, UV);
            m.SetColors(C);
            m.SetTriangles(T, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Darken vertices near the ground (y below <paramref name="height"/>) for a soft contact-AO look.</summary>
        public void GroundAO(float baseY, float height, float strength = 0.45f)
        {
            for (int i = 0; i < V.Count; i++)
            {
                float t = Mathf.Clamp01((V[i].y - baseY) / Mathf.Max(0.0001f, height));
                var c = C[i];
                c.a *= Mathf.Lerp(1f - strength, 1f, t);
                C[i] = c;
            }
        }
    }

    /// <summary>Procedural shape generators (all meshes in Colorfall are built here).</summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static Mesh Cached(string key, System.Func<MeshBuilder> build)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = build().ToMesh(key);
            cache[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ tubes

        /// <summary>Sweep a circle along <paramref name="path"/>. uv.x runs 0..1 along the path, uv.y around.</summary>
        public static void Tube(MeshBuilder b, IList<Vector3> path, float radius, int sides = 14, bool capStart = false, bool capEnd = false)
        {
            int n = path.Count;
            if (n < 2) return;
            float total = 0f;
            var lens = new float[n];
            for (int i = 1; i < n; i++) { total += Vector3.Distance(path[i - 1], path[i]); lens[i] = total; }

            // Parallel-transport frames
            var tangents = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 t = i == 0 ? path[1] - path[0] : i == n - 1 ? path[n - 1] - path[n - 2] : path[i + 1] - path[i - 1];
                tangents[i] = t.normalized;
            }
            Vector3 up = Mathf.Abs(Vector3.Dot(tangents[0], Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 normal = Vector3.Cross(tangents[0], up).normalized;
            int start = b.V.Count;
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    var axis = Vector3.Cross(tangents[i - 1], tangents[i]);
                    if (axis.sqrMagnitude > 1e-8f)
                    {
                        float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(tangents[i - 1], tangents[i]), -1f, 1f)) * Mathf.Rad2Deg;
                        normal = Quaternion.AngleAxis(ang, axis.normalized) * normal;
                    }
                }
                var binormal = Vector3.Cross(tangents[i], normal);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    var dir = normal * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                    b.Add(path[i] + dir * radius, dir, new Vector2(total > 0 ? lens[i] / total : 0, s / (float)sides));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = start + i * (sides + 1) + s;
                    int a1 = a0 + 1;
                    int b0 = a0 + sides + 1;
                    int b1 = b0 + 1;
                    b.Quad(a0, a1, b1, b0);
                }
            if (capStart) Cap(b, path[0], -tangents[0], normal, radius, sides, 0f);
            if (capEnd) Cap(b, path[n - 1], tangents[n - 1], normal, radius, sides, 1f);
        }

        static void Cap(MeshBuilder b, Vector3 c, Vector3 dir, Vector3 refN, float r, int sides, float u)
        {
            var bin = Vector3.Cross(dir, refN).normalized;
            var nrm = Vector3.Cross(bin, dir).normalized;
            int ci = b.Add(c, dir, new Vector2(u, 0.5f));
            int first = b.V.Count;
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                b.Add(c + (nrm * Mathf.Cos(a) + bin * Mathf.Sin(a)) * r, dir, new Vector2(u, s / (float)sides));
            }
            for (int s = 0; s < sides; s++) b.Tri(ci, first + s + 1, first + s);
        }

        public static List<Vector3> Arc(Vector3 center, Vector3 from, Vector3 axis, float degrees, int steps)
        {
            var pts = new List<Vector3>(steps + 1);
            var off = from - center;
            for (int i = 0; i <= steps; i++)
                pts.Add(center + Quaternion.AngleAxis(degrees * i / steps, axis) * off);
            return pts;
        }

        // ------------------------------------------------------------------ lathe

        /// <summary>Revolve a profile of (radius, height) points around Y. Profile goes bottom → top.</summary>
        public static void Lathe(MeshBuilder b, IList<Vector2> profile, int sides = 24, float yOffset = 0f)
        {
            int n = profile.Count;
            int start = b.V.Count;
            var normals2 = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = profile[Mathf.Max(0, i - 1)], c = profile[Mathf.Min(n - 1, i + 1)];
                var t = (c - a).normalized;
                normals2[i] = new Vector2(t.y, -t.x); // outward for bottom->top profiles
            }
            for (int i = 0; i < n; i++)
            {
                for (int s = 0; s <= sides; s++)
                {
                    float ang = s / (float)sides * Mathf.PI * 2f;
                    float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    var p = new Vector3(profile[i].x * cs, profile[i].y + yOffset, profile[i].x * sn);
                    var nn = new Vector3(normals2[i].x * cs, normals2[i].y, normals2[i].x * sn).normalized;
                    b.Add(p, nn, new Vector2(s / (float)sides, i / (float)(n - 1)));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = start + i * (sides + 1) + s;
                    int b0 = a0 + sides + 1;
                    b.Quad(a0, b0, b0 + 1, a0 + 1);
                }
        }

        public static void Sphere(MeshBuilder b, Vector3 center, float r, int sides = 20, int rings = 12)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI / 2 + Mathf.PI * i / rings;
                prof.Add(new Vector2(Mathf.Cos(a) * r + 0.0001f, Mathf.Sin(a) * r));
            }
            int s0 = b.V.Count;
            Lathe(b, prof, sides);
            for (int i = s0; i < b.V.Count; i++)
            {
                b.N[i] = (b.V[i]).normalized;
                b.V[i] += center;
            }
        }

        public static void Ellipsoid(MeshBuilder b, Vector3 center, Vector3 radii, Quaternion rot, int sides = 14, int rings = 9)
        {
            var tmp = new MeshBuilder { Color = b.Color };
            Sphere(tmp, Vector3.zero, 1f, sides, rings);
            b.Append(tmp, Matrix4x4.TRS(center, rot, radii));
        }

        /// <summary>Closed cylinder with optional rounded rim (bevel).</summary>
        public static void Cylinder(MeshBuilder b, Vector3 baseCenter, float r, float h, int sides = 20, float bevel = 0f)
        {
            var prof = new List<Vector2>();
            prof.Add(new Vector2(0.0001f, 0));
            if (bevel > 0)
            {
                for (int i = 0; i <= 3; i++) { float a = Mathf.PI / 2 * i / 3; prof.Add(new Vector2(r - bevel + Mathf.Sin(a) * bevel, bevel - Mathf.Cos(a) * bevel)); }
                for (int i = 0; i <= 3; i++) { float a = Mathf.PI / 2 * i / 3; prof.Add(new Vector2(r - bevel + Mathf.Cos(a) * bevel, h - bevel + Mathf.Sin(a) * bevel)); }
            }
            else
            {
                prof.Add(new Vector2(r, 0)); prof.Add(new Vector2(r, 0.0001f));
                prof.Add(new Vector2(r, h - 0.0001f)); prof.Add(new Vector2(r, h));
            }
            prof.Add(new Vector2(0.0001f, h));
            var tmp = new MeshBuilder { Color = b.Color };
            Lathe(tmp, prof, sides);
            b.Append(tmp, Matrix4x4.Translate(baseCenter));
        }

        public static void Torus(MeshBuilder b, Vector3 center, Quaternion rot, float R, float r, int seg = 24, int sides = 10)
        {
            int start = b.V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg * Mathf.PI * 2f;
                var cdir = new Vector3(Mathf.Cos(u), 0, Mathf.Sin(u));
                for (int j = 0; j <= sides; j++)
                {
                    float v = j / (float)sides * Mathf.PI * 2f;
                    var n = cdir * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                    var p = cdir * R + n * r;
                    b.Add(center + rot * p, rot * n, new Vector2(i / (float)seg, j / (float)sides));
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = start + i * (sides + 1) + j;
                    int b0 = a0 + sides + 1;
                    b.Quad(a0, a0 + 1, b0 + 1, b0);
                }
        }

        // ------------------------------------------------------------------ boxes

        /// <summary>Rounded box centred at <paramref name="center"/>.</summary>
        public static void RoundedBox(MeshBuilder b, Vector3 center, Vector3 size, float radius, int seg = 3)
        {
            var h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) - 0.0001f);
            float[] Coords(float half)
            {
                var list = new List<float>();
                for (int i = 0; i <= seg; i++) { float a = Mathf.PI / 2 * (1 - i / (float)seg); list.Add(-half + radius - Mathf.Sin(a) * radius); }
                for (int i = 0; i <= seg; i++) { float a = Mathf.PI / 2 * (i / (float)seg); list.Add(half - radius + Mathf.Sin(a) * radius); }
                return list.ToArray();
            }
            var cx = Coords(h.x); var cy = Coords(h.y); var cz = Coords(h.z);
            var inner = new Vector3(h.x - radius, h.y - radius, h.z - radius);

            void Face(Vector3 axisN, Vector3 axisU, Vector3 axisV, float[] us, float[] vs, float nHalf)
            {
                int start = b.V.Count;
                for (int j = 0; j < vs.Length; j++)
                    for (int i = 0; i < us.Length; i++)
                    {
                        var p = axisN * nHalf + axisU * us[i] + axisV * vs[j];
                        var cl = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var d = p - cl;
                        var n = d.sqrMagnitude > 1e-10f ? d.normalized : axisN;
                        var pos = cl + n * radius;
                        b.Add(center + pos, n, new Vector2(i / (float)(us.Length - 1), j / (float)(vs.Length - 1)));
                    }
                for (int j = 0; j < vs.Length - 1; j++)
                    for (int i = 0; i < us.Length - 1; i++)
                    {
                        int a0 = start + j * us.Length + i;
                        b.Quad(a0, a0 + us.Length, a0 + us.Length + 1, a0 + 1);
                    }
            }
            Face(Vector3.up, Vector3.right, Vector3.forward, cx, cz, h.y);
            Face(Vector3.down, Vector3.forward, Vector3.right, cz, cx, h.y);
            Face(Vector3.right, Vector3.forward, Vector3.up, cz, cy, h.x);
            Face(Vector3.left, Vector3.up, Vector3.forward, cy, cz, h.x);
            Face(Vector3.forward, Vector3.up, Vector3.right, cy, cx, h.z);
            Face(Vector3.back, Vector3.right, Vector3.up, cx, cy, h.z);
        }

        // ------------------------------------------------------------------ extrusions

        /// <summary>Extrude a convex-or-star polygon (CCW, in XZ) upward by <paramref name="depth"/>. Uses a centre fan, so it suits star-shaped outlines.</summary>
        public static void ExtrudeXZ(MeshBuilder b, IList<Vector2> outline, float y0, float depth, Vector2? fanCenter = null)
        {
            int n = outline.Count;
            Vector2 c = fanCenter ?? Centroid(outline);
            // top
            int top = b.Add(new Vector3(c.x, y0 + depth, c.y), Vector3.up, new Vector2(0.5f, 0.5f));
            int topStart = b.V.Count;
            for (int i = 0; i < n; i++) b.Add(new Vector3(outline[i].x, y0 + depth, outline[i].y), Vector3.up, outline[i]);
            for (int i = 0; i < n; i++) b.Tri(top, topStart + (i + 1) % n, topStart + i);
            // bottom
            int bot = b.Add(new Vector3(c.x, y0, c.y), Vector3.down, new Vector2(0.5f, 0.5f));
            int botStart = b.V.Count;
            for (int i = 0; i < n; i++) b.Add(new Vector3(outline[i].x, y0, outline[i].y), Vector3.down, outline[i]);
            for (int i = 0; i < n; i++) b.Tri(bot, botStart + i, botStart + (i + 1) % n);
            // sides
            for (int i = 0; i < n; i++)
            {
                var a = outline[i]; var d = outline[(i + 1) % n];
                var e = d - a;
                var nrm = new Vector3(e.y, 0, -e.x).normalized;
                int s = b.V.Count;
                b.Add(new Vector3(a.x, y0, a.y), nrm, new Vector2(0, 0));
                b.Add(new Vector3(d.x, y0, d.y), nrm, new Vector2(1, 0));
                b.Add(new Vector3(d.x, y0 + depth, d.y), nrm, new Vector2(1, 1));
                b.Add(new Vector3(a.x, y0 + depth, a.y), nrm, new Vector2(0, 1));
                b.Quad(s, s + 3, s + 2, s + 1);
            }
        }

        public static Vector2 Centroid(IList<Vector2> pts)
        {
            Vector2 c = Vector2.zero;
            foreach (var p in pts) c += p;
            return c / pts.Count;
        }

        public static List<Vector2> RegularPolygon(int sides, float r, float rotDeg = 90f)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < sides; i++)
            {
                float a = (rotDeg + 360f * i / sides) * Mathf.Deg2Rad;
                l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return l;
        }

        public static List<Vector2> Star(int points, float r0, float r1, float rotDeg = 90f)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < points * 2; i++)
            {
                float a = (rotDeg + 180f * i / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? r0 : r1;
                l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return l;
        }

        public static List<Vector2> Gear(int teeth, float rOuter, float rInner, float toothFrac = 0.45f, int stepsPerTooth = 6)
        {
            var l = new List<Vector2>();
            int total = teeth * stepsPerTooth;
            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float a = u * Mathf.PI * 2f;
                float phase = (u * teeth) % 1f;
                float r = phase < toothFrac ? rOuter : rInner;
                l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
            return l;
        }

        public static List<Vector2> Plus(float r, float w)
        {
            return new List<Vector2>
            {
                new Vector2(w, w), new Vector2(r, w), new Vector2(r, -w), new Vector2(w, -w),
                new Vector2(w, -r), new Vector2(-w, -r), new Vector2(-w, -w), new Vector2(-r, -w),
                new Vector2(-r, w), new Vector2(-w, w), new Vector2(-w, r), new Vector2(w, r),
            };
        }

        /// <summary>A flat disc (XZ) — used for shadows, soil, rings.</summary>
        public static void Disc(MeshBuilder b, Vector3 center, float r, int sides = 24, float innerR = 0f)
        {
            int start = b.V.Count;
            if (innerR <= 0f)
            {
                int c = b.Add(center, Vector3.up, new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    b.Add(center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, Vector3.up, new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
                }
                for (int i = 0; i < sides; i++) b.Tri(c, c + i + 2, c + i + 1);
                return;
            }
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                b.Add(center + d * innerR, Vector3.up, new Vector2(i / (float)sides, 0));
                b.Add(center + d * r, Vector3.up, new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++)
            {
                int a0 = start + i * 2;
                b.Quad(a0, a0 + 2, a0 + 3, a0 + 1);
            }
        }

        /// <summary>A camera-independent quad lying in XZ, uv 0..1.</summary>
        public static void QuadXZ(MeshBuilder b, Vector3 center, Vector2 size)
        {
            var h = size * 0.5f;
            int s = b.V.Count;
            b.Add(center + new Vector3(-h.x, 0, -h.y), Vector3.up, new Vector2(0, 0));
            b.Add(center + new Vector3(-h.x, 0, h.y), Vector3.up, new Vector2(0, 1));
            b.Add(center + new Vector3(h.x, 0, h.y), Vector3.up, new Vector2(1, 1));
            b.Add(center + new Vector3(h.x, 0, -h.y), Vector3.up, new Vector2(1, 0));
            b.Quad(s, s + 1, s + 2, s + 3);
        }
    }
}
