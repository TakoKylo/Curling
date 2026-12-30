using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Curling
{
    /// <summary>Lines and patches of colour, all in one mesh. Between <see cref="Begin"/> and <see cref="End"/> they are drawn anew.</summary>
    internal sealed class Strokes
    {
        /// <summary>No line is thinner on the screen than this many pixels, or it would break up far away.</summary>
        private const float Thinnest = 1.6f;

        private readonly List<Vector3> corners = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> edges = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private readonly Mesh mesh = new Mesh { name = "Curling Strokes", hideFlags = HideFlags.DontSave };
        private readonly MeshRenderer renderer;
        private Vector3 eye;
        private float pixel;

        public Strokes(string name)
        {
            mesh.MarkDynamic();
            var made = new GameObject(name);
            made.transform.SetParent(HallView.Root, false);
            made.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = made.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Bundle.Mark;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.enabled = false;
        }

        public void Begin()
        {
            corners.Clear();
            colors.Clear();
            edges.Clear();
            triangles.Clear();
            var camera = Camera.main;
            if (!camera) return;
            eye = camera.transform.position;
            pixel = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
        }

        public void End()
        {
            renderer.enabled = triangles.Count > 0;
            if (!renderer.enabled) return;
            mesh.Clear();
            mesh.SetVertices(corners);
            mesh.SetColors(colors);
            mesh.SetUVs(0, edges);
            mesh.SetTriangles(triangles, 0);
        }

        public void Remove()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
        }

        /// <summary>How wide something has to be there to be seen.</summary>
        private float AtLeast(float width, Vector3 at) => Mathf.Max(width, Thinnest * pixel * Vector3.Distance(eye, at));

        /// <param name="ends">Whether it fades out at both of its ends.</param>
        public void Line(Vector3 from, Vector3 to, float width, Color color, bool ends = false)
        {
            var along = to - from;
            var beside = new Vector3(along.z, 0f, -along.x).normalized;
            var a = beside * (AtLeast(width, from) / 2f);
            var b = beside * (AtLeast(width, to) / 2f);
            float end = ends ? 1f : 0f;
            Four(from - a, from + a, to + b, to - b, color, color, new Vector2(-1f, -end), new Vector2(1f, -end), new Vector2(1f, end), new Vector2(-1f, end));
        }

        /// <summary>A line that stands up and faces you, and fades towards its top.</summary>
        public void Post(Vector3 foot, float height, float width, Color color)
        {
            var beside = Vector3.Cross(Vector3.up, foot - eye).normalized * (AtLeast(width, foot) / 2f);
            var top = foot + Vector3.up * height;
            Four(foot - beside, foot + beside, top + beside, top - beside, color, Clear(color), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 0f));
        }

        public void Ring(Vector3 middle, float radius, float width, Color color, int sides = 28)
        {
            float half = AtLeast(width, middle) / 2f;
            for (int i = 0; i < sides; i++)
            {
                var a = Quaternion.Euler(0f, 360f * i / sides, 0f) * Vector3.forward;
                var b = Quaternion.Euler(0f, 360f * (i + 1) / sides, 0f) * Vector3.forward;
                Four(middle + a * (radius - half), middle + a * (radius + half), middle + b * (radius + half), middle + b * (radius - half), color, color,
                    new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 0f));
            }
        }

        public void Disc(Vector3 middle, float radius, Color color, int sides = 28)
        {
            int first = corners.Count;
            Corner(middle, color, Vector2.zero);
            for (int i = 0; i <= sides; i++) Corner(middle + Quaternion.Euler(0f, 360f * i / sides, 0f) * Vector3.forward * radius, color, new Vector2(1f, 0f));
            for (int i = 0; i < sides; i++) Triangle(first, first + 1 + i, first + 2 + i);
        }

        /// <summary>Colour over a stretch of ice, soft at its sides, and gone at its far end.</summary>
        public void Patch(Vector3 from, Vector3 to, float width, Color color)
        {
            var beside = Vector3.Cross(Vector3.up, to - from).normalized * (width / 2f);
            Four(from - beside, from + beside, to + beside, to - beside, color, Clear(color), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, 0f));
        }

        private static Color Clear(Color color) => new Color(color.r, color.g, color.b, 0f);

        private void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color near, Color far, Vector2 ea, Vector2 eb, Vector2 ec, Vector2 ed)
        {
            int first = corners.Count;
            Corner(a, near, ea);
            Corner(b, near, eb);
            Corner(c, far, ec);
            Corner(d, far, ed);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        private void Corner(Vector3 at, Color color, Vector2 edge)
        {
            corners.Add(at);
            colors.Add(color);
            edges.Add(edge);
        }

        private void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
    }
}
