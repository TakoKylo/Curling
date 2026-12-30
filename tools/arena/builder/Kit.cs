using System.Numerics;
using Curling;

/// <summary>What everything is built with: colours, prints, steel sections, sheeting, small things that stand around.</summary>
abstract partial class Builder
{
    /// <summary>One after the other. With STEPS set in the environment it says how many triangles each has made.</summary>
    protected void Steps(params (string name, Action act)[] all)
    {
        bool say = Environment.GetEnvironmentVariable("STEPS") != null; int Count() => m.Parts.Values.Sum(p => p.Indices.Count / 3);
        foreach (var (name, act) in all) { int before = Count(); act(); if (say) Console.WriteLine($"    {name}: {(Count() - before) / 1000f:0.0}k"); }
    }

    protected readonly Model m;
    protected readonly List<Lamp> lamps;
    protected readonly Art art;
    protected readonly Zone zone;

    protected static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    protected const float Split = 1.4f;

    protected Builder(Model model, List<Lamp> lamps, Art art, Zone zone) { m = model; this.lamps = lamps; this.art = art; this.zone = zone; m.Zone = zone; m.Split = Split; }

    // ---- colours ----

    protected static Vector4 Rgb(int r, int g, int b, float gloss = 1f) => Model.Rgb(r, g, b, gloss);
    protected static readonly Vector4 White = Rgb(238, 241, 244), Bright = Rgb(255, 252, 246), Black = Rgb(26, 27, 30), Iron = Rgb(66, 69, 74, 0.9f), Dark = Rgb(44, 46, 50, 0.9f), Alu = Rgb(196, 200, 206), Plated = Rgb(160, 165, 172, 0.9f);
    protected static readonly Vector4 Royal = Rgb(28, 63, 196), Navy = Rgb(20, 33, 63), Crimson = Rgb(205, 22, 44), Yellow = Rgb(250, 196, 18), Orange = Rgb(236, 98, 24), Cream = Rgb(232, 222, 196);

    protected static Vector3 L(Vector4 c, float strength) => new Vector3(c.X, c.Y, c.Z) * strength;
    protected static float R(int seed, int k) => Model.Random(seed, k);

    /// <summary>To the right for somebody who looks at a wall that faces n.</summary>
    protected static Vector3 Right(Vector3 n) => Vector3.Normalize(Vector3.Cross(n, Y));

    protected void On(Mat mat, Vector4 tint) { m.Mat = mat; m.Tint = tint; m.Chart = null; m.OwnUv = null; }
    protected void On(Mat mat) => On(mat, Vector4.One);

    // ---- pictures ----

    /// <summary>A print, h high, in the middle of its place. lit: with a lamp behind it, so bright.</summary>
    protected void Print(string name, Vector3 centre, Vector3 right, Vector3 up, float h, float lit = 0f, float w = 0f)
    {
        if (w <= 0f) w = h * art.PrintAspect(name); Print(art.Print(name), centre, right, up, w, h, lit);
    }

    protected void Print(Vector4 uv, Vector3 centre, Vector3 right, Vector3 up, float w, float h, float lit = 0f)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv);
        On(Mat.Print, lit > 0f ? new Vector4(lit, lit, lit, 0f) : Vector4.One);
        m.Picture(centre - right * (w / 2f) - up * (h / 2f), right * w, up * h, uv);
        (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }

    /// <summary>Painted letters, h high.</summary>
    protected void Painted(string name, Vector3 centre, Vector3 right, Vector3 up, float h, Vector4 color, float fat = 0.5f)
    {
        var (mat, tint, chart, own, split) = (m.Mat, m.Tint, m.Chart, m.OwnUv, m.Split); m.Split = 0f;
        On(Mat.Letters, new Vector4(color.X, color.Y, color.Z, fat)); var uv = art.Sign(name); float px = (uv.W - uv.Y) * Letters.High; h *= px / (px - 2f * Letters.Reach); float w = h * art.SignAspect(name);
        m.Picture(centre - right * (w / 2f) - up * (h / 2f), right * w, up * h, uv);
        (m.Mat, m.Tint, m.Chart, m.OwnUv, m.Split) = (mat, tint, chart, own, split);
    }

    /// <summary>Cloth that hangs from a pipe: a print on both sides, a little wavy at the bottom.</summary>
    protected void Hanging(string name, Vector3 top, Vector3 right, float h, int seed, float wave = 0.03f)
    {
        float w = h * art.PrintAspect(name); var n = Vector3.Normalize(Vector3.Cross(Y, right)); var uv = art.Print(name); float a = R(seed, 1) * 6f, b = R(seed, 2) * 6f;
        Vector3 At(float u, float v) { float down = 1f - v; return top - Y * (h * down) + right * ((u - 0.5f) * w * (1f - 0.012f * down)) + n * (wave * down * (MathF.Sin(u * 7f + a) + 0.6f * MathF.Sin(u * 13f + b + down * 2f))); }
        On(Mat.Print); m.Split = 0f; int cols = 10, rows = 5;
        for (int side = 0; side < 2; side++)
            for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++)
            {
                Model.Corner C(int x, int y) { float u = x / (float)cols, v = y / (float)rows; var p = At(u, v); var face = Vector3.Normalize(Vector3.Cross(At(u, MathF.Min(1f, v + 0.02f)) - At(u, MathF.Max(0f, v - 0.02f)), At(MathF.Min(1f, u + 0.02f), v) - At(MathF.Max(0f, u - 0.02f), v))); if (side == 1) face = -face; float k = side == 0 ? u : 1f - u; return new(p + face * 0.002f, face, new Vector2(uv.X + (uv.Z - uv.X) * k, uv.Y + (uv.W - uv.Y) * v)); }
                m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), side == 0 ? n : -n);
            }
        On(Mat.Steel, Plated); m.Rod(top - right * (w / 2f + 0.06f) + Y * 0.02f, top + right * (w / 2f + 0.06f) + Y * 0.02f, 0.02f, 6, true); m.Split = Split;
    }

    // ---- sheeting and steel ----

    /// <summary>A flat wall with its own piece of the light map, its texture running along right and up, and rectangular holes (metres along both).</summary>
    /// <summary>A floor whose light is worked out finer where things stand on it. near, holes: x0, z0, x1, z1 in the hall.</summary>
    protected void Floor(string name, float x0, float z0, float x1, float z1, float y, float density, float fine, IEnumerable<Vector4> near, params Vector4[] holes)
    {
        var spots = near.Select(n => new Vector4(MathF.Max(n.X, x0), MathF.Max(n.Y, z0), MathF.Min(n.Z, x1), MathF.Min(n.W, z1))).Where(n => n.Z - n.X > 0.05f && n.W - n.Y > 0.05f).ToArray(); float tile = 1f / Model.Tile[m.Mat]; var rest = m.NewChart(name, new(x0, y, z0), X * (x1 - x0), Z * (z1 - z0), Y, density); var charts = spots.Select(n => m.NewChart(name + " near", new(n.X, y, n.Y), X * (n.Z - n.X), Z * (n.W - n.Y), Y, fine)).ToArray();
        float[] Lines(float a, float b, Func<Vector4, float> low, Func<Vector4, float> high) => spots.Concat(holes).SelectMany(o => new[] { low(o), high(o) }).Where(v => v > a && v < b).Append(a).Append(b).Distinct().OrderBy(v => v).ToArray(); var xs = Lines(x0, x1, o => o.X, o => o.Z); var zs = Lines(z0, z1, o => o.Y, o => o.W);
        for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j + 1 < zs.Length; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f; bool Over(Vector4 o) => x > o.X && x < o.Z && z > o.Y && z < o.W; if (holes.Any(Over)) continue; int k = Array.FindIndex(spots, Over); m.Chart = k < 0 ? rest : charts[k]; Model.Corner C(float a, float b) => new(new(a, y, b), Y, new Vector2(a - x0, b - z0) * tile); m.Quad(C(xs[i], zs[j]), C(xs[i + 1], zs[j]), C(xs[i + 1], zs[j + 1]), C(xs[i], zs[j + 1]), Y);
        }
        m.Chart = null;
    }

    protected void Clad(string name, Vector3 lowerLeft, Vector3 right, Vector3 up, float density, params Vector4[] holes)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); float w = right.Length(), h = up.Length(), tile = 1f / Model.Tile[m.Mat]; Vector3 r = right / w, u = up / h;
        m.Chart = m.NewChart(name, lowerLeft, right, up, n, density);
        var xs = new List<float> { 0f, w }; var ys = new List<float> { 0f, h }; foreach (var o in holes) { xs.Add(Math.Clamp(o.X, 0f, w)); xs.Add(Math.Clamp(o.Z, 0f, w)); ys.Add(Math.Clamp(o.Y, 0f, h)); ys.Add(Math.Clamp(o.W, 0f, h)); }
        xs = xs.Distinct().OrderBy(v => v).ToList(); ys = ys.Distinct().OrderBy(v => v).ToList();
        for (int i = 0; i + 1 < xs.Count; i++) for (int j = 0; j + 1 < ys.Count; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f; if (holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W)) continue;
            Model.Corner C(float a, float b) => new(lowerLeft + r * a + u * b, n, new Vector2(a, b) * tile);
            m.Quad(C(xs[i], ys[j]), C(xs[i + 1], ys[j]), C(xs[i + 1], ys[j + 1]), C(xs[i], ys[j + 1]), n);
        }
        m.Chart = null;
    }

    /// <summary>A rolled steel section shaped like an I between two points. "deep": the way its web stands.</summary>
    protected void Section(Vector3 from, Vector3 to, Vector3 deep, float depth, float width, float flange, float web)
    {
        var along = Vector3.Normalize(to - from); deep = Vector3.Normalize(deep - along * Vector3.Dot(deep, along)); var side = Vector3.Normalize(Vector3.Cross(along, deep)); float d = depth / 2f, w = width / 2f, t = web / 2f;
        m.Extrude(from, to, side, deep, [new(-w, -d), new(w, -d), new(w, -d + flange), new(t, -d + flange), new(t, d - flange), new(w, d - flange), new(w, d), new(-w, d), new(-w, d - flange), new(-t, d - flange), new(-t, -d + flange), new(-w, -d + flange)]);
    }

    /// <summary>A steel plate with bolts. n: the way it faces.</summary>
    protected void Plate(Vector3 centre, Vector3 right, Vector3 up, float w, float h, float thick, int across, int high, float bolt = 0.028f)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); m.Oriented(centre, right, up, n, new(w / 2f, h / 2f, thick / 2f), 0.006f);
        for (int i = 0; i < across; i++) for (int j = 0; j < high; j++) m.Lathe(centre + right * ((i + 0.5f) / across - 0.5f) * w * 1.0f * 0.86f + up * ((j + 0.5f) / high - 0.5f) * h * 0.9f + n * (thick / 2f), n, [new(bolt, 0f), new(bolt, bolt * 0.7f), new(0f, bolt * 0.75f)], 6);
    }

    /// <summary>A box truss: four pipes and the lacing between them. "up": towards which its top points. joints: it is put together from pieces about this long.</summary>
    protected void Truss(Vector3 from, Vector3 to, Vector3 up, float size, float bay, float pipe = 0.026f, float joints = 0f)
    {
        var along = Vector3.Normalize(to - from); var side = Vector3.Normalize(Vector3.Cross(up, along)); float s = size / 2f, length = (to - from).Length(); int n = Math.Max(1, (int)MathF.Round(length / bay));
        Vector3 P(float t, int a, int b) => Vector3.Lerp(from, to, t) + side * (a * s) + up * (b * s);
        (int, int)[] corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; var split = m.Split; m.Split = 2.4f;
        foreach (var (a, b) in corners) m.Rod(P(0f, a, b), P(1f, a, b), pipe, 7, true); m.Split = 0f;
        for (int k = 0; k < 4; k++)
        {
            var (a, b) = corners[k]; var (c, d) = corners[(k + 1) % 4];
            for (int i = 0; i < n; i++) { float t0 = i / (float)n, t1 = (i + 0.5f) / n, t2 = (i + 1f) / n; m.Rod(P(t0, a, b), P(t1, c, d), pipe * 0.48f, 6); m.Rod(P(t1, c, d), P(t2, a, b), pipe * 0.48f, 6); }
        }
        // Where two pieces meet: a frame at the end of each, sleeves between their pipes, and pins through those
        int pieces = joints > 0f ? Math.Max(1, (int)MathF.Round(length / joints)) : 0;
        for (int i = 1; i < pieces; i++) for (int k = 0; k < 4; k++)
        {
            float t = i / (float)pieces; var (a, b) = corners[k]; var (c, d) = corners[(k + 1) % 4]; var p = P(t, a, b); foreach (int e in new[] { -1, 1 }) m.Rod(p + along * (e * 0.07f), P(t, c, d) + along * (e * 0.07f), pipe * 0.6f, 6);
            m.Lathe(p - along * 0.05f, along, [new(pipe, 0f), new(pipe * 1.3f, 0.008f), new(pipe * 1.3f, 0.044f), new(pipe * 1.08f, 0.046f), new(pipe * 1.08f, 0.054f), new(pipe * 1.3f, 0.056f), new(pipe * 1.3f, 0.092f), new(pipe, 0.1f)], 12); foreach (int e in new[] { -1, 1 }) m.Rod(p + along * (e * 0.026f) - side * (pipe * 1.75f), p + along * (e * 0.026f) + side * (pipe * 1.75f), pipe * 0.3f, 6, true);
        }
        m.Split = split;
    }
}
