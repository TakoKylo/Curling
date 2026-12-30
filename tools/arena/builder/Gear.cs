using System.Numerics;

/// <summary>Stones and brooms: those the game moves, and those that stand around in the hall.</summary>
abstract partial class Builder
{
    /// <summary>From the hollow under a stone to its top: distance from the middle, height.</summary>
    public static readonly Vector2[] StoneShape = [new(0f, 0.016f), new(0.085f, 0.014f), new(0.108f, 0.002f), new(0.116f, 0f), new(0.126f, 0.003f), new(0.168f, 0.016f), new(0.21f, 0.035f), new(0.24f, 0.062f), new(0.2515f, 0.082f), new(0.255f, 0.1025f), new(0.2515f, 0.123f), new(0.243f, 0.143f), new(0.222f, 0.168f), new(0.19f, 0.188f), new(0.155f, 0.199f), new(0.124f, 0.204f)];
    /// <summary>Polished above and below, and around the middle the rough band that takes the knocks.</summary>
    public static readonly (int from, int to, float light, float gloss)[] StoneBands = [(0, 7, 0.8f, 0.75f), (7, 11, 1.5f, 0.42f), (11, 15, 1f, 1.12f)];

    public static Vector3[] HandlePath(Vector3 foot, Vector3 d) => [foot + d * -0.072f + Y * 0.205f, foot + d * -0.082f + Y * 0.262f, foot + d * -0.07f + Y * 0.302f, foot + d * -0.034f + Y * 0.318f, foot + d * 0.03f + Y * 0.318f, foot + d * 0.1f + Y * 0.314f, foot + d * 0.142f + Y * 0.306f];

    /// <summary>A curling stone. Its handle points along z. fine: with three times as many rings.</summary>
    protected void CurlingStone(bool fine, int sides, int around, int along, Vector4 team, Vector4 bolt, Mat paint = Mat.Granite, Mat metal = Mat.Granite)
    {
        var shape = fine ? Finer(StoneShape) : StoneShape; int scale = fine ? 3 : 1;
        foreach (var (from, to, light, gloss) in StoneBands) { On(Mat.Granite, new(light, light, light, gloss)); m.Lathe(P(0f, 0f, 0f), D(Y), shape[(from * scale)..(to * scale + 1)], sides); }
        // The plate under the handle, and the handle: a neck that bends forward into a flattened grip
        On(paint, team); m.Lathe(P(0f, 0.2f, 0f), D(Y), fine ? [new(0.13f, 0.002f), new(0.131f, 0.007f), new(0.128f, 0.0115f), new(0.118f, 0.014f), new(0.06f, 0.0165f), new(0f, 0.0165f)] : [new(0.13f, 0f), new(0.127f, 0.0125f), new(0f, 0.0165f)], fine ? 40 : Math.Min(sides, 14));
        var path = HandlePath(default, Z); Vector3 Curve(float t) { float k = Math.Clamp(t, 0f, 1f) * (path.Length - 1); int i = Math.Min((int)k, path.Length - 2); float f = k - i; Vector3 a = path[Math.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Math.Min(path.Length - 1, i + 2)]; return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f); }
        m.Sheet(around, along, (u, v) =>
        {
            // Most of its rows are where it bends most: at its foot, and around its end
            float t = v < 0.27f ? 0.17f * MathF.Pow(v / 0.27f, 1.3f) : v < 0.75f ? 0.17f + 0.76f * (v - 0.27f) / 0.48f : 0.93f + 0.07f * MathF.Sin((v - 0.75f) / 0.25f * MathF.PI / 2f), a = -u * MathF.Tau; var c = Curve(t); var on = Vector3.Normalize(Curve(MathF.Min(1f, t + 0.01f)) - Curve(MathF.Max(0f, t - 0.01f))); var up = Vector3.Normalize(Vector3.Cross(on, X)); if (up.Y < 0f && t > 0.4f) up = -up;
            float end = t > 0.93f ? MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow((t - 0.93f) / 0.07f, 2f))) : 1f, foot = MathF.Exp(-t * 16f), wide = (0.0235f + 0.012f * foot + 0.002f * MathF.Sin(MathF.PI * Math.Clamp((t - 0.45f) / 0.5f, 0f, 1f))) * end, high = (0.0165f + 0.013f * foot) * end;
            return P(c + X * (MathF.Cos(a) * wide) + up * (MathF.Sin(a) * high));
        }, new(1f, 1f), false);
        On(metal, bolt); m.Lathe(P(0f, 0.2165f, 0.062f), D(Y), fine ? [new(0.019f, 0f), new(0.019f, 0.005f), new(0.016f, 0.0075f), new(0.008f, 0.0075f), new(0.007f, 0.0045f), new(0f, 0.0045f)] : [new(0.019f, 0f), new(0f, 0.008f)], fine ? 18 : 6);
    }

    /// <summary>A stone of the hall's own, that nobody plays.</summary>
    protected void Rock(Vector4 paint, int sides = 32) => CurlingStone(false, Few(sides), Few(12), Few(16), paint, Chromed, Mat.Paint, Mat.Steel);

    /// <summary>Twice as many corners again between those of an outline, on a curve through them.</summary>
    static Vector2[] Finer(Vector2[] p)
    {
        var made = new List<Vector2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 3; k++) { float f = k / 3f; Vector2 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; made.Add(0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f)); } made.Add(p[^1]); return made.ToArray();
    }

    /// <summary>The head of a broom, flat on the ice, long in x. The shaft goes in above its middle.</summary>
    protected void BroomHead(Vector4 team, Vector4 bolt)
    {
        const float hx = 0.185f, hz = 0.066f; int n = Rough ? 12 : 28;
        // Foam with a waterproof cloth over it, stretched around its edge
        Vector2[] Oval(float x, float z, float k) => Enumerable.Range(0, n).Select(i => { float a = i * MathF.Tau / n, c = MathF.Cos(a), s = MathF.Sin(a); float r = MathF.Pow(MathF.Pow(MathF.Abs(c), k) + MathF.Pow(MathF.Abs(s), k), -1f / k); return new Vector2(c * r * x, s * r * z); }).ToArray();
        void Body((float y, float x, float z)[] rings, Vector4 tint) { On(Mat.Paint, tint); for (int r = 0; r + 1 < rings.Length; r++) { var a = Oval(rings[r].x, rings[r].z, 4f); var b = Oval(rings[r + 1].x, rings[r + 1].z, 4f); float rise = rings[r + 1].y - rings[r].y, closer = rings[r].x - rings[r + 1].x; for (int i = 0; i < n; i++) { int j = (i + 1) % n; Vector3 N(Vector2 p) => D(new Vector3(p.X / hx * hz, 0f, p.Y / hz * hx) * (rise / 0.1f) + Y * closer); Model.Corner C(Vector2 p, float y) => new(P(p.X, y, p.Y), N(p), new Vector2(p.X * 4f + y * 3f, p.Y * 4f)); m.Quad(C(a[i], rings[r].y), C(a[j], rings[r].y), C(b[j], rings[r + 1].y), C(b[i], rings[r + 1].y), N(a[i]) + N(a[j])); } } }
        Body([(0.0f, hx - 0.012f, hz - 0.012f), (0.004f, hx - 0.002f, hz - 0.002f), (0.014f, hx, hz), (0.026f, hx - 0.001f, hz - 0.001f), (0.029f, hx - 0.006f, hz - 0.006f)], Rgb(240, 206, 60, 0.25f)); On(Mat.Paint, Rgb(240, 206, 60, 0.25f)); m.Fill(Outline.Of(Oval(hx - 0.012f, hz - 0.012f, 4f)), p => P(p.X, 0f, p.Y), D(-Y));
        // The plate that holds it, in the team's colour, with a ridge along its back
        Body([(0.028f, hx - 0.004f, hz - 0.004f), (0.033f, hx - 0.001f, hz - 0.001f), (0.044f, hx - 0.006f, hz - 0.006f), (0.052f, hx - 0.03f, hz - 0.024f), (0.058f, hx - 0.06f, hz - 0.036f)], team); On(Mat.Paint, team); m.Fill(Outline.Of(Oval(hx - 0.06f, hz - 0.036f, 4f)), p => P(p.X, 0.058f, p.Y), D(Y));
        On(Mat.Paint, Rgb(28, 29, 32, 0.9f)); foreach (int s in new[] { -1, 1 }) { Block(s * 0.034f - 0.006f, 0.052f, -0.02f, s * 0.034f + 0.006f, 0.094f, 0.02f, 0.003f); m.Lathe(P(s * 0.041f, 0.078f, 0f), D(X * s), [new(0.012f, -0.002f), new(0.012f, 0.004f), new(0f, 0.006f)], Few(10)); }
        On(Mat.Paint, bolt); Bar(V(-0.045f, 0.078f, 0f), V(0.045f, 0.078f, 0f), 0.006f, 8);
        foreach (int s in new[] { -1, 1 }) { On(Mat.Paint, Rgb(236, 240, 244, 0.8f)); Block(s * 0.11f - 0.03f, 0.047f, -0.032f, s * 0.11f + 0.03f, 0.0512f, 0.032f, 0.002f); }
    }

    /// <summary>The shaft: along y, from its joint on the head at 0 to its end. Those of the game are 1 long, and the game stretches them.</summary>
    protected void BroomShaft(Vector4 team, float length = 1f)
    {
        var carbon = Rgb(30, 31, 35, 1.25f); const float r = 0.0165f; int n = Few(14);
        void Tube(float y0, float y1, float r0, float r1, Vector4 tint) { On(Mat.Paint, tint); int rows = Rough ? 1 : Math.Max(1, (int)((y1 - y0) / 0.12f)); for (int k = 0; k < rows; k++) { float a = y0 + (y1 - y0) * k / rows, b = y0 + (y1 - y0) * (k + 1) / rows, ra = r0 + (r1 - r0) * k / rows, rb = r0 + (r1 - r0) * (k + 1) / rows; for (int i = 0; i < n; i++) { Model.Corner C(int j, float y, float rr) { float t = j * MathF.Tau / n; var d = new Vector3(MathF.Cos(t), 0f, MathF.Sin(t)); return new(P(d * rr + Y * (y * length)), D(d), new Vector2(j / (float)n * 0.2f, y * 1.4f)); } m.Quad(C(i, a, ra), C(i + 1, a, ra), C(i + 1, b, rb), C(i, b, rb), C(i, a, ra).N + C(i + 1, a, ra).N); } } }
        void Cap(float y, float radius, Vector4 tint, float up) { On(Mat.Paint, tint); m.Lathe(P(0f, y * length, 0f), D(Y * up), [new(radius, 0f), new(0f, 0.0001f)], n); }
        Tube(0f, 0.012f, 0.021f, 0.022f, Rgb(28, 29, 32, 0.9f)); Cap(0f, 0.021f, Rgb(28, 29, 32, 0.9f), -1f); Tube(0.012f, 0.07f, 0.022f, r + 0.0015f, Rgb(28, 29, 32, 0.9f)); Tube(0.07f, 0.20f, r, r, carbon); Tube(0.20f, 0.205f, r + 0.0006f, r + 0.0006f, Rgb(236, 240, 244)); Tube(0.205f, 0.40f, r + 0.0004f, r + 0.0004f, team); Tube(0.40f, 0.405f, r + 0.0006f, r + 0.0006f, Rgb(236, 240, 244)); Tube(0.405f, 0.72f, r, r, carbon);
        // Tape where the hands go, wound around it
        int windings = Rough ? 1 : 22; for (int k = 0; k < windings; k++) { float y = 0.72f + k * 0.26f / windings; Tube(y, y + 0.26f / windings, r + 0.0022f, r + 0.0012f, Rgb(40, 42, 47, 0.3f)); } Tube(0.98f, 0.997f, r + 0.003f, r + 0.003f, team); Cap(0.997f, r + 0.003f, team, 1f);
    }

    /// <summary>A whole broom, standing on its head.</summary>
    protected void Broom(Vector4 team, float length = 1.32f) { BroomHead(team, Chromed); In(Move(0f, 0.078f, 0f), () => BroomShaft(team, length)); }
    static readonly Vector4 Chromed = Rgb(206, 210, 216, 1.35f);
}
