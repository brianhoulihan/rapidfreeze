using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace RapidFreeze
{
    // A batch is a scratch buffer. Each stretch of the river is drawn with
    // just a few renderers, even when it contains thousands of snowy boughs.
    internal sealed class Geometry
    {
        readonly List<Vector3> positions = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();

        public static Color32 Tint(int rgb, float shade = 1, byte alpha = 255) =>
            new Color32((byte)Min(255, (rgb >> 16 & 255) * shade),
                        (byte)Min(255, (rgb >> 8 & 255) * shade),
                        (byte)Min(255, (rgb & 255) * shade), alpha);

        public static GameObject Node(string name, Transform parent, int layer = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = layer;
            return go;
        }

        public static Mesh Surface(string name, Transform parent, Material mat, int layer = 0)
        {
            var go = Node(name, parent, layer);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mesh;
        }

        public void Flush(Mesh target)
        {
            target.Clear();
            target.SetVertices(positions);
            target.SetNormals(normals);
            target.SetColors(colors);
            target.SetTriangles(indices, 0);
            positions.Clear();
            normals.Clear();
            colors.Clear();
            indices.Clear();
        }

        void Vertex(Vector3 p, Vector3 n, Color32 c)
        {
            positions.Add(p);
            normals.Add(n);
            colors.Add(c);
        }

        void Face(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        // The scenery shader draws both sides. Orient normals towards the
        // intended lit side, including on the mirrored bank of the river.
        static Vector3 Normal(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            return Vector3.Dot(n, outward) < 0 ? -n : n;
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            var n = Normal(a, b, c, Vector3.up);
            int i = positions.Count;
            Vertex(a, n, color);
            Vertex(b, n, color);
            Vertex(c, n, color);
            Face(i, i + 1, i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color, Vector3 outward = default)
        {
            var n = Normal(a, b, c, outward == default ? Vector3.up : outward);
            Patch(a,b,c,d,color,n,n,n,n);
        }

        public void Patch(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color,
                          Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd)
        {
            int i = positions.Count;
            Vertex(a, na, color);
            Vertex(b, nb, color);
            Vertex(c, nc, color);
            Vertex(d, nd, color);
            Face(i, i + 1, i + 2);
            Face(i, i + 2, i + 3);
        }

        public void Box(Vector3 center, Vector3 size, int rgb)
        {
            var l = Vector3.right * (size.x * .5f);
            var h = Vector3.up * (size.y * .5f);
            var z = Vector3.forward * (size.z * .5f);
            void Side(Vector3 w, Vector3 u, Vector3 v)
            {
                var p = center + w;
                Quad(p-u-v, p+u-v, p+u+v, p-u+v, Tint(rgb), w);
            }
            Side(l,h,z); Side(-l,h,z);
            Side(z,l,h); Side(-z,l,h);
            Side(h,l,z); Side(-h,l,z);
        }

        public void Pole(Vector3 a, Vector3 b, float r, float tip, int rgb, int sides = 6)
        {
            Vector3 v = (b-a).normalized;
            Vector3 u = Vector3.Cross(v, Abs(v.x) < .9f ? Vector3.right : Vector3.forward).normalized;
            Vector3 w = Vector3.Cross(v, u);
            var last = u;
            for (int j = 1; j <= sides; j++)
            {
                float t = 2 * PI * j / sides;
                var next = u * Cos(t) + w * Sin(t);
                Quad(a + last*r, a + next*r, b + next*tip, b + last*tip, Tint(rgb), last + next);
                if (r > .035f) Tri(a, a + last*r, a + next*r, Tint(rgb, 1.1f));
                if (tip > .035f) Tri(b, b + last*tip, b + next*tip, Tint(rgb, 1.1f));
                last = next;
            }
        }

        public void Oval(Vector3 center, Vector3 radius, int rgb, int sides = 12, int rings = 7)
        {
            int first = positions.Count;
            for (int j = 0; j <= rings; j++)
            {
                float t = PI * (j / (float)rings - .5f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2 * PI / sides;
                    var v = new Vector3(Cos(t)*Cos(angle), Sin(t), Cos(t)*Sin(angle));
                    var normal = new Vector3(v.x/radius.x, v.y/radius.y, v.z/radius.z).normalized;
                    Vertex(center + Vector3.Scale(v, radius), normal, Tint(rgb));
                    if (j == 0) continue;
                    int a = first + (j - 1)*sides + i, b = first + (j - 1)*sides + (i + 1) % sides;
                    Face(a, a + sides, b);
                    Face(b, a + sides, b + sides);
                }
            }
        }

        public void Disc(Vector3 center, float rx, float rz, Color32 color, int count = 16)
        {
            Vector3 edge = center + Vector3.right * rx;
            for (int i = 1; i <= count; i++)
            {
                float t = i * 2 * PI / count;
                var next = center + new Vector3(Cos(t)*rx, 0, Sin(t)*rz);
                Tri(center, edge, next, color);
                edge = next;
            }
        }
    }
}
