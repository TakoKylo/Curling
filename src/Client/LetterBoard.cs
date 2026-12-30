using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Curling
{
    /// <summary>
    /// Shining letters on one of the hall's boards. Each is a card cut out of the picture of letters that came
    /// with the hall. Places on a board are in metres from its middle, as somebody in front of it reads it.
    /// </summary>
    internal sealed class LetterBoard
    {
        private const float Off = 0.012f;       // in front of the board
        private const float Between = 0.03f;    // letters, in their own height
        private const float Space = 0.30f;

        private struct Glyph
        {
            public Rect Uv;
            public float Lead, Drop, Width, Height, Advance;
        }

        private static readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();

        private readonly Transform place;
        private readonly GameObject holder;
        private readonly Mesh mesh;
        private readonly List<Vector3> corners = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<Vector4> tangents = new List<Vector4>(), lights = new List<Vector4>();
        private readonly List<Vector2> uvs = new List<Vector2>(), spots = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        public float Width => place.localScale.x;
        public float Height => place.localScale.y;

        private LetterBoard(Transform place)
        {
            this.place = place;
            holder = new GameObject("Letters " + place.name);
            holder.transform.SetParent(HallView.Root, false);
            mesh = new Mesh { name = "Curling " + place.name };
            mesh.MarkDynamic();
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Bundle.Board;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Null if the hall has no such board.</summary>
        public static LetterBoard At(string name)
        {
            var place = HallView.Place(name);
            if (!place || !Bundle.Board) return null;
            if (glyphs.Count == 0) ReadGlyphs();
            return new LetterBoard(place);
        }

        private static void ReadGlyphs()
        {
            foreach (var line in (Bundle.Glyphs ?? "").Split('\n'))
            {
                var part = line.Trim().Split(' ');
                if (part.Length != 10 || part[0].Length != 1) continue;
                var n = part.Skip(1).Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
                glyphs[part[0][0]] = new Glyph { Uv = Rect.MinMaxRect(n[0], n[1], n[2], n[3]), Lead = n[4], Drop = n[5], Width = n[6], Height = n[7], Advance = n[8] };
            }
        }

        public static bool Has(char letter) => glyphs.ContainsKey(letter);

        public static float Wide(string text, float height) => text.Sum(c => Advance(c)) * height;

        private static float Advance(char c) => (glyphs.TryGetValue(c, out var glyph) ? glyph.Advance : Space) + Between;

        // ---- writing ----

        /// <param name="align">Where of the text x is: 0 its beginning, 0.5 its middle, 1 its end.</param>
        /// <param name="y">The foot of the letters.</param>
        /// <param name="room">If it is wider than this it gets smaller.</param>
        public void Write(string text, float x, float y, float height, Color color, float align = 0.5f, float room = 0f, float bright = 1.15f)
        {
            float wide = Wide(text, height);
            if (room > 0f && wide > room)
            {
                y += height * (1f - room / wide) / 2f;
                height *= room / wide;
                wide = room;
            }
            x -= wide * align;
            foreach (char c in text)
            {
                if (glyphs.TryGetValue(c, out var glyph))
                {
                    float x0 = x + glyph.Lead * height, y0 = y + glyph.Drop * height, x1 = x0 + glyph.Width * height, y1 = y0 + glyph.Height * height;
                    int first = corners.Count;
                    Corner(x0, y0, new Vector2(glyph.Uv.xMin, glyph.Uv.yMin), color, bright);
                    Corner(x0, y1, new Vector2(glyph.Uv.xMin, glyph.Uv.yMax), color, bright);
                    Corner(x1, y1, new Vector2(glyph.Uv.xMax, glyph.Uv.yMax), color, bright);
                    Corner(x1, y0, new Vector2(glyph.Uv.xMax, glyph.Uv.yMin), color, bright);
                    triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
                x += Advance(c) * height;
            }
        }

        /// <summary>A filled shape, its corners clockwise.</summary>
        public void Shape(Color color, float bright, params Vector2[] outline)
        {
            // Any spot in the middle of a stroke is full all over.
            if (!glyphs.TryGetValue('I', out var solid)) return;
            int first = corners.Count;
            foreach (var p in outline) Corner(p.x, p.y, solid.Uv.center, color, bright);
            for (int i = 2; i < outline.Length; i++) triangles.AddRange(new[] { first, first + i - 1, first + i });
        }

        public void Box(float x, float y, float width, float height, Color color, float bright = 1f) =>
            Shape(color, bright, new Vector2(x - width / 2f, y - height / 2f), new Vector2(x - width / 2f, y + height / 2f), new Vector2(x + width / 2f, y + height / 2f), new Vector2(x + width / 2f, y - height / 2f));

        public void Dot(float x, float y, float radius, Color color, float bright = 1f)
        {
            const int steps = 20;
            var ring = new Vector2[steps];
            for (int i = 0; i < steps; i++)
            {
                float turn = -2f * Mathf.PI * i / steps;
                ring[i] = new Vector2(x + Mathf.Cos(turn) * radius, y + Mathf.Sin(turn) * radius);
            }
            Shape(color, bright, ring);
        }

        /// <summary>The sign for who has the last stone.</summary>
        public void Hammer(float x, float y, float height, Color color, float bright = 1.1f)
        {
            Box(x, y + height * 0.32f, height * 0.72f, height * 0.36f, color, bright);
            Box(x, y - height * 0.18f, height * 0.17f, height * 0.66f, color, bright * 0.8f);
        }

        private void Corner(float x, float y, Vector2 uv, Color color, float bright)
        {
            var facing = place.forward;
            var along = -place.right;
            corners.Add(place.position + along * x + place.up * y + facing * Off);
            normals.Add(facing);
            tangents.Add(new Vector4(along.x, along.y, along.z, 1f));
            uvs.Add(uv);
            spots.Add(Vector2.zero);
            lights.Add(new Vector4(bright, bright, bright, 0f));
            var tint = color.linear;
            // The shader squares the colour, and cuts the letter out where the picture is brighter than twice the alpha.
            colors.Add(new Color(Mathf.Sqrt(tint.r), Mathf.Sqrt(tint.g), Mathf.Sqrt(tint.b), 0.25f));
        }

        /// <summary>Puts up what was written since the last time, in place of what was there.</summary>
        public void Show()
        {
            if (!mesh) return;
            mesh.Clear();
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, spots);
            mesh.SetUVs(2, lights);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            corners.Clear();
            normals.Clear();
            tangents.Clear();
            colors.Clear();
            uvs.Clear();
            spots.Clear();
            lights.Clear();
            triangles.Clear();
        }

        public void Remove()
        {
            if (holder) Object.Destroy(holder);
            if (mesh) Object.Destroy(mesh);
        }

        public static void Forget() => glyphs.Clear();
    }
}
