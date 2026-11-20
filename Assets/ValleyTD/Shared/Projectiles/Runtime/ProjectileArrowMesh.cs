using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.ProjectileLab
{
    // Local +Z is forward. The tip sits at the origin so contact matches the flight path.
    internal static class ProjectileArrowMesh
    {
        static readonly Mesh[] meshes = new Mesh[2];
        static readonly int[] users = new int[2];

        public static float TailZ(bool heavy) => heavy ? -4.8f : -3.3f;
        public static readonly Vector3 JavelinShoulder = new Vector3(.98f, 0f, -1.36f);

        public static Mesh Acquire(bool heavy)
        {
            int slot = heavy ? 1 : 0;
            if (meshes[slot] == null) meshes[slot] = Build(heavy);
            users[slot]++;
            return meshes[slot];
        }

        public static void Release(bool heavy)
        {
            int slot = heavy ? 1 : 0;
            if (--users[slot] != 0) return;
            ProjectileLabLifetime.Release(meshes[slot]);
            meshes[slot] = null;
        }

        static Mesh Build(bool heavy)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
            {
                triangles.Add(vertices.Count);
                triangles.Add(vertices.Count + 1);
                triangles.Add(vertices.Count + 2);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(color); colors.Add(color); colors.Add(color);
            }

            Mesh Complete(string name)
            {
                var result = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                result.SetVertices(vertices);
                result.SetColors(colors);
                result.SetTriangles(triangles, 0);
                result.RecalculateNormals();
                return result;
            }

            if (heavy)
            {
                BuildJavelin(Triangle);
                return Complete("Ballista javelin");
            }

            Color32 wood = new Color32(133, 83, 46, 255);
            Color32 metal = new Color32(255, 248, 231, 255);
            Color32 feather = new Color32(207, 150, 93, 255);
            const float shaftRadius = .095f;
            float tail = TailZ(heavy);
            const float shaftFront = -.71f;
            for (int i = 0; i < 6; i++)
            {
                float angleA = i * Mathf.PI / 3f;
                float angleB = (i + 1) * Mathf.PI / 3f;
                var a = new Vector3(Mathf.Cos(angleA), Mathf.Sin(angleA), 0f) * shaftRadius;
                var b = new Vector3(Mathf.Cos(angleB), Mathf.Sin(angleB), 0f) * shaftRadius;
                Vector3 backA = a + Vector3.forward * tail, backB = b + Vector3.forward * tail;
                Vector3 frontA = a + Vector3.forward * shaftFront, frontB = b + Vector3.forward * shaftFront;
                Triangle(backA, backB, frontB, wood);
                Triangle(backA, frontB, frontA, wood);
                Triangle(Vector3.forward * tail, backB, backA, wood);
            }

            var shoulder = new[]
            {
                new Vector3(.31f, 0f, -.68f), new Vector3(0f, .115f, -.54f),
                new Vector3(-.31f, 0f, -.68f), new Vector3(0f, -.115f, -.54f)
            };
            var socket = new Vector3(0f, 0f, -.85f);
            for (int i = 0; i < shoulder.Length; i++)
            {
                Vector3 a = shoulder[i], b = shoulder[(i + 1) % shoulder.Length];
                Triangle(a, b, Vector3.zero, metal);
                Triangle(b, a, socket, metal);
            }

            for (int i = 0; i < 3; i++)
            {
                var rotation = Quaternion.AngleAxis(90f + 120f * i, Vector3.forward);
                Vector3 a = rotation * new Vector3(.07f, 0f, -2.29f);
                Vector3 b = rotation * new Vector3(.31f, 0f, -2.84f);
                Vector3 c = rotation * new Vector3(.26f, 0f, -3.2f);
                Vector3 d = rotation * new Vector3(.07f, 0f, -3.22f);
                Triangle(a, b, c, feather);
                Triangle(a, c, d, feather);
            }

            return Complete("Low-poly arrow");
        }

        static void BuildJavelin(System.Action<Vector3, Vector3, Vector3, Color32> triangle)
        {
            var steel = new Color32(130, 146, 161, 255);
            var brightSteel = new Color32(177, 193, 207, 255);
            var cuttingEdge = new Color32(240, 244, 247, 255);
            var iron = new Color32(91, 101, 112, 255);
            var wood = new Color32(116, 73, 45, 255);
            var silhouette = new[]
            {
                Vector3.zero,
                new Vector3(-JavelinShoulder.x, JavelinShoulder.y, JavelinShoulder.z), new Vector3(-.24f, 0f, -1.28f),
                new Vector3(-.15f, 0f, -1.59f), new Vector3(.15f, 0f, -1.59f),
                new Vector3(.24f, 0f, -1.28f), JavelinShoulder
            };
            var ridgeFoot = new Vector3(0f, 0f, -.97f);
            for (int face = -1; face <= 1; face += 2)
            {
                Vector3 ridge = ridgeFoot + Vector3.up * (.19f * face);
                for (int i = 0; i < silhouette.Length; i++)
                {
                    int next = (i + 1) % silhouette.Length;
                    Vector3 edgeA = silhouette[i], edgeB = silhouette[next];
                    Vector3 insetA = Vector3.Lerp(edgeA, ridgeFoot, .11f) + Vector3.up * (.043f * face);
                    Vector3 insetB = Vector3.Lerp(edgeB, ridgeFoot, .11f) + Vector3.up * (.043f * face);
                    Face(edgeA, edgeB, insetB, cuttingEdge);
                    Face(edgeA, insetB, insetA, cuttingEdge);
                    Face(insetA, insetB, ridge, i < 3 ? steel : brightSteel);
                }

                void Face(Vector3 a, Vector3 b, Vector3 c, Color32 color)
                {
                    if (face > 0) triangle(a, b, c, color);
                    else triangle(a, c, b, color);
                }
            }

            Sleeve(TailZ(true), -1.40f, .095f, .168f, wood);
            Sleeve(-1.98f, -1.43f, .20f, .18f, iron);
            Sleeve(-1.76f, -1.69f, .211f, .207f, brightSteel);
            Sleeve(TailZ(true), -4.43f, .128f, .142f, iron);

            void Sleeve(float rear, float front, float rearRadius, float frontRadius, Color32 color)
            {
                const int sides = 8;
                for (int i = 0; i < sides; i++)
                {
                    float angleA = i * (2f * Mathf.PI / sides);
                    float angleB = (i + 1) * (2f * Mathf.PI / sides);
                    Vector3 a = new Vector3(Mathf.Cos(angleA), Mathf.Sin(angleA), 0f);
                    Vector3 b = new Vector3(Mathf.Cos(angleB), Mathf.Sin(angleB), 0f);
                    Vector3 back = Vector3.forward * rear, forward = Vector3.forward * front;
                    Vector3 backA = back + a * rearRadius, backB = back + b * rearRadius;
                    Vector3 frontA = forward + a * frontRadius, frontB = forward + b * frontRadius;
                    triangle(backA, backB, frontB, color);
                    triangle(backA, frontB, frontA, color);
                    if (Mathf.Approximately(rear, TailZ(true))) triangle(back, backB, backA, color);
                }
            }
        }
    }
}
