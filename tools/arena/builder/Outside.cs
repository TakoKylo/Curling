using System.Numerics;
using Curling;

/// <summary>
/// What is outside, for the windows and for whoever flies out: a winter's evening in a small town. On one side (+x) the
/// car park, the street and houses with a church behind them, on the other (-x) a pond somebody has painted rings on, and
/// the woods. Hills all around, the sky, and snow that falls. The game's own sky is a bright day for most of the year.
/// </summary>
sealed class Outside : Builder
{
    public Outside(Model model, List<Lamp> lamps, Art art) : base(model, lamps, art, Zone.Outside) { }

    /// <summary>How thick the hall's walls are, and where its outer sides stand.</summary>
    public const float Wall = 0.30f; const float WX = Plan.HangarX + Wall, WZ = Plan.HangarZ + Wall, Low = -0.16f;
    static readonly Vector4 Snowy = Rgb(236, 241, 248), Warm = Rgb(255, 196, 118), Lit = Rgb(255, 208, 138), Bark = Rgb(70, 56, 46, 0.4f);

    public void Build()
    {
        Steps(("sky", Dome), ("land", Land), ("hills", Far), ("hall", Shell), ("street", Street), ("village", Village), ("pond", Pond), ("woods", Woods), ("flakes", Falling)); m.Split = Split;
        // What is stuck in the ground gets the light that is above it
        foreach (var part in m.Parts.Values) if (part.Zone == Zone.Outside && part.Mat is not (Mat.Sky or Mat.Flake or Mat.Halo or Mat.Hill)) for (int i = 0; i < part.Vertices.Count; i++) { var v = part.Vertices[i]; float ground = Height(v.P.X, v.P.Z) + 0.07f; if (v.Probe.Y < ground && (MathF.Abs(v.P.X) > WX - 0.01f || MathF.Abs(v.P.Z) > WZ - 0.01f)) { v.Probe.Y = ground; part.Vertices[i] = v; } }
    }

    // ---- the lie of the land ----

    static float Smooth(float a, float b, float v) { float t = Math.Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    static float Noise(float x, float z, int seed) => Hills.Noise(x, z, seed);
    static float Rough(float x, float z, int seed) => 0.55f * Noise(x, z, seed) + 0.3f * Noise(x * 2.1f, z * 2.1f, seed + 1) + 0.15f * Noise(x * 4.3f, z * 4.3f, seed + 2);

    const float ParkFrom = WX + 3.2f, ParkTo = WX + 27f, RoadFrom = WX + 33f, RoadTo = WX + 40.5f, ParkEnd = 57f, PondX = -WX - 21f, PondZ = 1f, PondRX = 11.5f, PondRZ = 16f;
    /// <summary>How far from the middle the staff's doors are.</summary>
    const float DoorAt = 19.4f;
    /// <summary>1 on what has been cleared, 0 off it.</summary>
    static float Cleared(float x, float z)
    {
        float park = Smooth(ParkFrom - 0.5f, ParkFrom + 0.3f, x) * (1f - Smooth(ParkTo - 0.3f, ParkTo + 0.5f, x)) * (1f - Smooth(ParkEnd - 0.4f, ParkEnd + 0.4f, MathF.Abs(z))), road = Smooth(RoadFrom - 0.5f, RoadFrom + 0.4f, x) * (1f - Smooth(RoadTo - 0.4f, RoadTo + 0.5f, x));
        float gate = Smooth(ParkTo - 1f, ParkTo, x) * (1f - Smooth(RoadFrom, RoadFrom + 1f, x)) * (1f - Smooth(3.6f, 4.4f, MathF.Abs(z - 12f))); return MathF.Max(park, MathF.Max(road, gate));
    }
    static float OnPond(float x, float z) { float a = (x - PondX) / PondRX, b = (z - PondZ) / PondRZ, wave = 0.05f * MathF.Sin(MathF.Atan2(b, a) * 3f + 1f) + 0.03f * MathF.Sin(MathF.Atan2(b, a) * 7f); return MathF.Sqrt(a * a + b * b) - wave; }

    static float Height(float x, float z)
    {
        float beside = MathF.Max(0f, MathF.Max(MathF.Abs(x) - WX, MathF.Abs(z) - WZ)), along = MathF.Abs(x) > WX ? z : x, y = Low;
        // Blown against the walls, and soft waves further off
        float drift = (0.16f + 0.62f * Noise(along * 0.23f, x > 0f ? 1f : 2f, 5)) * MathF.Exp(-beside / 0.95f), open = Smooth(1f, 14f, beside);
        // In front of the doors at its ends somebody has shovelled it to the sides
        if (MathF.Abs(x) < WX) { float off = MathF.Abs(MathF.Abs(x) - DoorAt), before = 1f - Smooth(1.9f, 3.1f, beside); drift = drift * (1f - before * (1f - Smooth(1.25f, 1.75f, off))) + 0.42f * MathF.Exp(-MathF.Pow((off - 2.15f) / 0.5f, 2f)) * before; }
        y += drift;
        // Only waves that the net is fine enough for
        float far = Smooth(48f, 92f, beside); y += open * (0.75f * Rough(x / 17f, z / 17f, 9) * (1f - far) + 0.10f * Rough(x / 2.6f, z / 2.6f, 12) * (1f - Smooth(30f, 48f, beside)) - 0.15f + far * (0.30f + 2.4f * (Noise(x / 85f, z / 85f, 14) - 0.4f)));
        float cleared = Cleared(x, z); if (x > 0f)
        {
            // What the plough has pushed to the sides
            float Heap(float at, float wide, float high, int seed) => high * (0.45f + 0.9f * Noise(z * 0.31f, at, seed)) * MathF.Exp(-MathF.Pow((x - at) / wide, 2f)); float inPark = 1f - Smooth(ParkEnd + 1f, ParkEnd + 4f, MathF.Abs(z)), gate = Smooth(3.4f, 5.4f, MathF.Abs(z - 12f));
            y += (Heap(ParkTo + 1.7f, 1.35f, 1.15f, 21) * inPark + Heap(RoadFrom - 1.3f, 0.95f, 0.75f, 22)) * gate + Heap(RoadTo + 1.3f, 0.95f, 0.7f, 23) + Heap(ParkFrom - 1.0f, 0.55f, 0.28f, 24) * inPark;
        }
        else if (x < 0f) { float k = Smooth(1.0f, 1.16f, OnPond(x, z)); y = y * k + (Low - 0.22f) * (1f - k); }
        y = y * (1f - cleared) + (Low - 0.04f + 0.02f * Noise(x * 0.5f, z * 0.2f, 33)) * cleared;
        float r = MathF.Sqrt(x * x + z * z * 0.8f); return y + 30f * MathF.Pow(Smooth(110f, 420f, r), 1.35f) * (0.55f + 0.9f * Noise(x / 120f, z / 120f, 41));
    }
    static Vector3 At(float x, float z, float lift = 0f) => new(x, Height(x, z) + lift, z);
    static Vector3 Up(float x, float z, float e = 0.35f) => Vector3.Normalize(new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)));

    /// <summary>Its colour. Where people walk and drive it is grey, and what lies under it comes through.</summary>
    static Vector4 Ground(float x, float z) { float k = Cleared(x, z), worn = 0.6f * Noise(x * 0.33f, z * 0.13f, 51) + 0.4f * Noise(x * 1.1f, z * 0.6f, 52); return new Vector4(Vector3.Lerp(new(Snowy.X, Snowy.Y, Snowy.Z), Vector3.Lerp(new(0.27f, 0.285f, 0.31f), new(0.66f, 0.69f, 0.735f), worn), k), 1f + 0.7f * k); }

    /// <summary>One net over all of it, close-meshed where the lamps shine, with a hole where the hall stands.</summary>
    void Land()
    {
        static float[] Lines(float from, float fine, float step, float to, float grow) { var made = new List<float> { from }; while (made[^1] < to) made.Add(made[^1] + (made[^1] < fine ? step : MathF.Max(step, (made[^1] - made[^2]) * grow))); return made.ToArray(); }
        var right = new List<float> { WX - 0.02f, WX + 0.35f, WX + 0.8f, WX + 1.4f, WX + 2.1f }; right.AddRange(Lines(WX + 2.9f, WX + 44f, 1.05f, 372f, 1.16f)); var left = new List<float> { WX - 0.02f, WX + 0.35f, WX + 0.8f, WX + 1.4f, WX + 2.1f }; left.AddRange(Lines(WX + 2.9f, WX + 36f, 1.05f, 372f, 1.16f));
        float[] ends = [4f, 8f, 12f, DoorAt - 3.2f, DoorAt - 2.6f, DoorAt - 2.15f, DoorAt - 1.75f, DoorAt - 1.25f, DoorAt, DoorAt + 1.25f, DoorAt + 1.75f, DoorAt + 2.15f, DoorAt + 2.6f, DoorAt + 3.2f, 26f, 30f]; float[] xs = left.Select(v => -v).Reverse().Concat(ends.Reverse().Select(v => -v)).Concat([0f]).Concat(ends).Concat(right).ToArray(); var half = new List<float>(); for (float z = 0.6f; z < WZ - 0.6f; z += 1.2f) half.Add(z); half.AddRange([WZ - 0.02f, WZ + 0.35f, WZ + 0.75f, WZ + 1.3f, WZ + 1.9f, WZ + 2.5f]); half.AddRange(Lines(WZ + 3.1f, 62f, 1.6f, 372f, 1.2f)); float[] zs = half.Select(v => -v).Reverse().Concat(half).ToArray();
        m.Split = 0f; int nx = xs.Length, nz = zs.Length; var at = new Vector3[nx, nz]; var up = new Vector3[nx, nz]; Parallel.For(0, nx, i => { for (int j = 0; j < nz; j++) { at[i, j] = At(xs[i], zs[j]); up[i, j] = Up(xs[i], zs[j], xs[i] is > -90f and < 90f ? 0.4f : 6f); } });
        for (int i = 0; i + 1 < nx; i++) for (int j = 0; j + 1 < nz; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f; if (MathF.Abs(x) < WX - 0.1f && MathF.Abs(z) < WZ - 0.1f || x * x + z * z > 385f * 385f) continue;
            Model.Corner C(int a, int b) => new(at[a, b], up[a, b], new Vector2(at[a, b].X, at[a, b].Z) / Model.Tile[Mat.Snow]); On(Mat.Snow); Shaded(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), Y, c => Ground(c.P.X, c.P.Z));
        }
        m.Split = Split;
    }

    void Tinted(Vector3 @out, params (Model.Corner at, Vector4 tint)[] four)
    {
        m.Quad(four[0].at, four[1].at, four[2].at, four[3].at, @out); var made = m.Parts[(m.Zone, m.Mat, m.Own)].Vertices; for (int i = made.Count - 4; i < made.Count; i++) { var v = made[i]; foreach (var (at, tint) in four) if (at.P == v.P) { v.Tint = tint; break; } made[i] = v; }
    }

    /// <summary>A piece with a tint of its own at each corner.</summary>
    void Shaded(Model.Corner a, Model.Corner b, Model.Corner c, Model.Corner d, Vector3 @out, Func<Model.Corner, Vector4> tint)
    {
        var part = m.Parts.GetValueOrDefault((m.Zone, m.Mat, m.Own)); int from = part?.Vertices.Count ?? 0; float split = m.Split; m.Split = 0f; m.Quad(a, b, c, d, @out); m.Split = split; part = m.Parts[(m.Zone, m.Mat, m.Own)];
        for (int i = from; i < part.Vertices.Count; i++) { var v = part.Vertices[i]; v.Tint = tint(new(v.P, v.N, v.Uv)); part.Vertices[i] = v; }
    }

    /// <summary>
    /// What closes the view: wooded hills, and mountains whose tops still have the last sun on them. Pushed together, and smaller
    /// for that: from here it looks the same, but whatever is beyond 800 m the game paints its own sky over.
    /// </summary>
    void Far()
    {
        const int around = 620, rows = 27; On(Mat.Hill); m.Split = 0f; var p = new Vector3[around + 1, rows + 1]; var n = new Vector3[around + 1, rows + 1]; float R1(int j) => Hills.From + (Hills.To - Hills.From) * MathF.Pow(j / (float)rows, 0.94f);
        float High(float x, float z) { float r = MathF.Sqrt(x * x + z * z), k = Smooth(Hills.From, Hills.From + 60f, r); return k >= 1f ? Hills.Height(x, z) : Hills.Height(x, z) * k + (Height(x, z) - 6f) * (1f - k); }
        Parallel.For(0, around + 1, i => { float a = MathF.Tau * (i % around) / around, c = MathF.Cos(a), d = MathF.Sin(a); for (int j = 0; j <= rows; j++) { float r = R1(j), x = c * r, z = d * r; float near = Hills.From + (r - Hills.From) * 0.42f, k = near / r; p[i, j] = new(x * k, 2f + (High(x, z) - 2f) * k, z * k); n[i, j] = Vector3.Normalize(new(High(x - 3f, z) - High(x + 3f, z), 6f, High(x, z - 3f) - High(x, z + 3f))); } });
        for (int i = 0; i < around; i++) for (int j = 0; j < rows; j++) { Model.Corner C(int a, int b) => new(p[a, b], n[a, b], new(a / (float)around, (R1(b) - Hills.From) / (Hills.To - Hills.From))); m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), Y); }
        m.Split = Split;
    }

    /// <summary>The shader moves it along with whoever looks.</summary>
    void Dome()
    {
        On(Mat.Sky); m.Split = 0f; const int around = 32, rows = 10; Vector3 P(int i, int j) { float a = MathF.Tau * i / around, b = -0.12f + (MathF.PI / 2f + 0.12f) * j / rows; return new(MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)); }
        for (int i = 0; i < around; i++) for (int j = 0; j < rows; j++) { Model.Corner C(int a, int b) => new(P(a, b), -P(a, b), default); m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), -P(i, j)); }
        m.Split = Split;
    }

    // ---- the hall from outside ----

    /// <summary>A flat wall with holes (metres along right and up), without a light map.</summary>
    void Sheeting(Vector3 lowerLeft, Vector3 right, Vector3 up, params Vector4[] holes)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); float w = right.Length(), h = up.Length(), tile = 1f / Model.Tile[m.Mat]; Vector3 r = right / w, u = up / h; float[] Cuts(float to, Func<Vector4, float> a, Func<Vector4, float> b) => holes.SelectMany(o => new[] { a(o), b(o) }).Append(0f).Append(to).Select(v => Math.Clamp(v, 0f, to)).Distinct().OrderBy(v => v).ToArray();
        float[] xs = Cuts(w, o => o.X, o => o.Z), ys = Cuts(h, o => o.Y, o => o.W); float split = m.Split; m.Split = 2.6f; Model.Corner C(float a, float b) => new(lowerLeft + r * a + u * b, n, new Vector2(a, b) * tile);
        for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j + 1 < ys.Length; j++) { float x = (xs[i] + xs[i + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f; if (!holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W)) m.Quad(C(xs[i], ys[j]), C(xs[i + 1], ys[j]), C(xs[i + 1], ys[j + 1]), C(xs[i], ys[j + 1]), n); }
        m.Split = split;
    }

    void Shell()
    {
        const float eaves = Plan.Eaves + 0.22f, ridge = Plan.Ridge + 0.32f, over = 0.75f; float Roof(float x) => ridge - MathF.Abs(x) * (ridge - eaves) / WX; var red = Rgb(112, 34, 38, 0.8f); var trim = Rgb(208, 212, 218);
        foreach (int s in new[] { -1, 1 })
        {
            var n = X * s; var right = Right(n); On(Mat.Corrugated, red); Sheeting(new(s * WX, Low - 0.4f, right.Z > 0f ? -WZ : WZ), right * (2f * WZ), Y * (eaves - Low + 0.4f), Hall.Panes.Select(p => { float a = right.Z > 0f ? WZ + p.from : WZ - p.to; return new Vector4(a, Hall.PaneLow - Low + 0.4f, a + p.to - p.from, Hall.PaneHigh - Low + 0.4f); }).ToArray());
            On(Mat.Paint, trim); m.Split = 2.6f; foreach (float z in new[] { -WZ, WZ }) m.Box(new(s * (WX - 0.02f), Low - 0.4f, z - 0.16f), new(s * (WX + 0.05f), eaves, z + 0.16f)); m.Box(new(s * WX, eaves - 0.34f, -WZ), new(s * (WX + 0.04f), eaves, WZ)); m.Split = Split;
            // The ends: a gable, the big door, and the club's name in lights
            n = Z * s; right = Right(n); On(Mat.Corrugated, red); Sheeting(new(right.X > 0f ? -WX : WX, Low - 0.4f, s * WZ), right * (2f * WX), Y * (eaves - Low + 0.4f)); m.Split = 0f; for (int k = 0; k < 12; k++) { float a = -WX + 2f * WX * k / 12f, b = -WX + 2f * WX * (k + 1) / 12f; Model.Corner C(float x, float y) => new(new(x, y, s * WZ), n, new Vector2(x * right.X, y) / Model.Tile[Mat.Corrugated]); m.Quad(C(a, eaves), C(b, eaves), C(b, MathF.Max(eaves + 0.001f, Roof(b))), C(a, MathF.Max(eaves + 0.001f, Roof(a))), n); }
            On(Mat.Paint, Rgb(150, 154, 160)); for (int k = 0; k < 13; k++) m.Box(new(-4.6f, Low + k * 0.48f, s * WZ), new(4.6f, Low + k * 0.48f + 0.455f, s * (WZ + 0.05f)), 0.015f); On(Mat.Paint, trim); foreach (int e in new[] { -1, 1 }) m.Box(new(e * 4.6f, Low, s * WZ), new(e * 4.85f, 6.3f, s * (WZ + 0.12f)), 0.02f); m.Box(new(-4.85f, 6.1f, s * WZ), new(4.85f, 6.35f, s * (WZ + 0.12f)), 0.02f);
            m.Split = 0f; var name = Outline.Text("PUCK CURLING CLUB", "Anton", 0.05f); const float size = 1.15f; var start = new Vector3(0f, 7.35f, s * (WZ + 0.03f)) - right * (name.Size.X * size / 2f); m.Raise(name, start, right, Y, size, 0.09f, () => m.Shining(Rgb(255, 244, 222), 1.15f), () => On(Mat.Paint, Dark)); lamps.Add(Lamp.Panel(zone, new(0f, 7.9f, s * (WZ + 0.25f)), right * 5.6f, Vector3.Cross(n, right) * 0.4f, L(Rgb(255, 236, 206), 1.1f)));
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * DoorAt; In(Stand(new(x, Low, s * WZ), Z * -s), () => SideDoor(e * s)); m.Split = 0f; On(Mat.Paint, trim); m.Box(new(x - 0.9f, 2.45f, s * WZ), new(x + 0.9f, 2.55f, s * (WZ + 1.1f)), 0.02f); Lump(new(x, 2.55f, s * (WZ + 0.55f)), 0.92f, 0.5f, 0.2f);
                m.Shining(Lit, 1.5f); m.Box(new(x - 0.18f, 2.34f, s * (WZ + 0.1f)), new(x + 0.18f, 2.42f, s * (WZ + 0.22f)), 0.02f); m.Halo(new(x, 2.36f, s * (WZ + 0.2f)), 1.1f, Lit, 0.4f); lamps.Add(Lamp.Bulb(zone, new(x, 2.25f, s * (WZ + 0.3f)), 0.08f, L(Warm, 110f)));
            }
        }
        // Snow on the sills of the windows, blown against the panes, and icicles above them
        foreach (int s in new[] { -1, 1 }) foreach (var (from, to) in Hall.Panes)
        {
            m.Split = 0f; On(Mat.Snow, Snowy); float High(float z) => 0.012f + 0.13f * MathF.Pow(Noise(z * 1.1f, s * 3f, 91), 1.6f) + 0.05f * Noise(z * 4.7f, s, 92); float inner = Plan.HangarX + 0.157f, outer = WX + 0.085f;
            m.Sheet(150, 5, (u, v) => { float z = from + 0.01f + (to - from - 0.02f) * u, h = High(z), t = v * 5f, x = t < 4f ? inner + (outer - inner) * MathF.Pow(t / 4f, 0.8f) : outer, y = Hall.PaneLow + 0.035f - 0.05f * (x - inner) / (outer - inner) + (t < 4f ? h * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(t / 4.25f, 3f))) * (1f + 0.25f * (1f - t / 4f)) : -0.012f); return new(s * x, y, z); }, new((to - from) / 1.3f, 0.2f), false, Y);
            for (int k = 0; k < 17; k++) { int seed = (int)(from * 7f) + k * 13 + s * 5; float z = from + (to - from) * (k + R(seed, 93)) / 17f; Icicle(new(s * (WX - 0.03f - 0.05f * R(seed, 94)), Hall.PaneHigh + 0.004f, z), 0.05f + 0.24f * MathF.Pow(R(seed, 95), 2.4f)); }
        }
        // The roof lies under snow that hangs over its edges
        On(Mat.Snow, Snowy); m.Split = 0f; const float thick = 0.34f; float EndZ(float v) => (WZ + over) * (2f * v - 1f);
        foreach (int s in new[] { -1, 1 })
        {
            // From the ridge down, around the lip, and back under it
            Vector2[] line = [new(0f, ridge + thick), .. Enumerable.Range(1, 12).Select(k => new Vector2(WX * k / 12f, Roof(WX * k / 12f) + thick)), new(WX + over - 0.2f, Roof(WX + over) + thick * 0.98f), new(WX + over - 0.04f, Roof(WX + over) + thick * 0.72f), new(WX + over, Roof(WX + over) + thick * 0.35f), new(WX + over - 0.08f, Roof(WX + over) - 0.02f), new(WX + over - 0.3f, Roof(WX + over) - 0.04f)];
            int rows = 60; m.Sheet(rows, line.Length - 1, (u, v) => { float k = v * (line.Length - 1); int i = Math.Min((int)k, line.Length - 2); var p = Vector2.Lerp(line[i], line[i + 1], k - i); float z = EndZ(s > 0 ? 1f - u : u), wave = 0.09f * (Noise(z * 0.4f, p.X * 0.3f, 81) - 0.5f) * (i < 12 ? 1f : 0.5f), lip = i >= 12 ? 0.14f * (Noise(z * 0.55f, s, 83) - 0.5f) : 0f; return new(s * (p.X + lip), p.Y + wave, z); }, new(2f * WZ / 2.6f, 16f), false);
            // Its boards along the eaves, and icicles
            On(Mat.Paint, trim); m.Split = 2.6f; m.Box(new(s * (WX + over - 0.12f), Roof(WX + over) - 0.3f, -WZ - over + 0.1f), new(s * (WX + over - 0.06f), Roof(WX + over) + 0.02f, WZ + over - 0.1f)); m.Flat(new(s * WX, eaves - 0.02f, -WZ - over + 0.1f), new(s * (WX + over - 0.1f), Roof(WX + over) - 0.04f, -WZ - over + 0.1f), new(s * (WX + over - 0.1f), Roof(WX + over) - 0.04f, WZ + over - 0.1f), new(s * WX, eaves - 0.02f, WZ + over - 0.1f), -Y);
            m.Split = 0f; for (int k = 0; k < 190; k++) { float z = (R(k, 90) * 2f - 1f) * WZ, l = 0.10f + 0.55f * MathF.Pow(R(k, 91), 2.2f); Icicle(new(s * (WX + over - 0.05f), Roof(WX + over) - 0.28f, z), l); } On(Mat.Snow, Snowy);
        }
        // Its two ends
        foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 24; k++) { float a = (WX + over) * (k / 12f - 1f), b = (WX + over) * ((k + 1) / 12f - 1f); var n = Z * e; Model.Corner C(float x, float up, Vector3 f) => new(new(x, Roof(x) + up, e * (WZ + over)), f, new Vector2(x, up) / 2.6f); m.Quad(C(a, -0.05f, n), C(b, -0.05f, n), C(b, thick, Vector3.Normalize(n + Y)), C(a, thick, Vector3.Normalize(n + Y)), n); m.Quad(new(new(a, Roof(a) - 0.05f, e * WZ), -Y, default), new(new(b, Roof(b) - 0.05f, e * WZ), -Y, default), new(new(b, Roof(b) - 0.05f, e * (WZ + over)), -Y, default), new(new(a, Roof(a) - 0.05f, e * (WZ + over)), -Y, default), -Y); }
        m.Split = Split;
        // The plant that keeps the ice cold hums away between the windows
        foreach (float z in new[] { -15.8f, 15.8f }) for (int k = 0; k < 2; k++) { var c = new Vector3(WX + 0.95f, 0.75f, z + (k - 0.5f) * 1.9f); On(Mat.Paint, Rgb(196, 200, 204)); m.Box(c - new Vector3(0.5f, 0.72f, 0.8f), c + new Vector3(0.5f, 0.6f, 0.8f), 0.03f); On(Mat.Paint, Dark); foreach (int f in new[] { -1, 1 }) for (int g = 0; g < 9; g++) m.Oriented(c + new Vector3(0.505f, -0.42f + g * 0.1f, f * 0.38f), Z, Y, X, new(0.32f, 0.03f, 0.008f)); Lump(c + new Vector3(0f, 0.6f, 0f), 0.5f, 0.82f, 0.24f); }
    }

    /// <summary>A door for the staff as it looks from outside: steel, a window with light behind it, a grid to knock the snow off, a shovel beside it.</summary>
    void SideDoor(int hung)
    {
        var steel = Rgb(74, 79, 87, 0.9f); On(Mat.Paint, Rgb(46, 49, 55, 0.9f)); foreach (int s in new[] { -1, 1 }) Block(s * 0.565f - 0.055f, 0f, -0.1f, s * 0.565f + 0.055f, 2.2f, 0f, 0.008f); Block(-0.62f, 2.1f, -0.1f, 0.62f, 2.21f, 0f, 0.008f);
        Vector4 pane = new(-0.13f, 1.35f, 0.13f, 1.82f); On(Mat.Paint, steel); Board(-0.51f, 0.02f, 0.51f, 2.1f, -0.06f, pane); Hollow(pane.X, pane.Y, pane.Z, pane.W, -0.06f, -0.02f, false); m.Shining(Lit, 0.62f); Block(pane.X, pane.Y, -0.021f, pane.Z, pane.W, -0.02f, 0f, Model.Side.Back);
        On(Mat.Rubber, Rgb(20, 21, 24)); foreach (var (a, b) in new[] { (V(pane.X, pane.Y, -0.064f), V(pane.Z, pane.Y, -0.064f)), (V(pane.X, pane.W, -0.064f), V(pane.Z, pane.W, -0.064f)), (V(pane.X, pane.Y, -0.064f), V(pane.X, pane.W, -0.064f)), (V(pane.Z, pane.Y, -0.064f), V(pane.Z, pane.W, -0.064f)) }) Strip(a, b, 0.018f, 0.012f, 0.003f); On(Mat.Steel, Dark); for (int k = 1; k < 4; k++) Bar(V(pane.X, pane.Y + 0.118f * k, -0.03f), V(pane.Z, pane.Y + 0.118f * k, -0.03f), 0.0035f, 5); for (int k = 1; k < 3; k++) Bar(V(pane.X + 0.087f * k, pane.Y, -0.031f), V(pane.X + 0.087f * k, pane.W, -0.031f), 0.0035f, 5);
        On(Mat.Steel, Alu); Block(-0.47f, 0.06f, -0.0625f, 0.47f, 0.32f, -0.06f, 0.0008f); foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { 0.085f, 0.295f }) for (int k = 0; k < 2; k++) Screw(a * (0.45f - 0.3f * k), y, -0.0625f, -Z, 0.006f);
        float grip = hung * 0.41f; Panel(grip, 1.03f, 0.075f, 0.32f, 0.008f, -0.064f, -0.06f, 0.001f, false); On(Mat.Steel, Plated); Pipe(0.0115f, 10, false, V(grip, 0.93f, -0.063f), V(grip, 0.93f, -0.1f), V(grip, 0.945f, -0.118f), V(grip, 1.115f, -0.118f), V(grip, 1.13f, -0.1f), V(grip, 1.13f, -0.063f)); Turned(V(grip, 0.895f, -0.064f), -Z, 14, V(0.0135f, 0f), V(0.0125f, 0.006f), V(0f, 0.007f)); foreach (float y in new[] { 0.3f, 1.05f, 1.8f }) { Bar(V(-hung * 0.512f, y - 0.055f, -0.066f), V(-hung * 0.512f, y + 0.055f, -0.066f), 0.012f, 10); Block(-hung * 0.512f - 0.035f, y - 0.05f, -0.0635f, -hung * 0.512f + 0.035f, y + 0.05f, -0.0605f, 0.0008f); }
        On(Mat.Paint, Rgb(60, 64, 70)); Block(-0.12f - hung * 0.25f, 2.005f, -0.115f, 0.12f - hung * 0.25f, 2.065f, -0.06f, 0.008f); On(Mat.Steel, Plated); Strip(V(-hung * 0.2f, 2.035f, -0.12f), V(hung * 0.06f, 2.05f, -0.27f), 0.022f, 0.007f, 0.001f); Strip(V(hung * 0.06f, 2.05f, -0.27f), V(hung * 0.12f, 2.14f, -0.105f), 0.022f, 0.007f, 0.001f); Small("staff", V(0f, 1.2f, -0.0606f), X, Y, 0.3f);
        // The grid, its bars across the way, and a mat of trodden snow around it
        On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { Block(s * 0.5f - 0.012f, 0f, -0.82f, s * 0.5f + 0.012f, 0.075f, -0.14f, 0.002f); Block(-0.5f, 0f, -0.48f + s * 0.34f - 0.012f, 0.5f, 0.075f, -0.48f + s * 0.34f + 0.012f, 0.002f); } for (int k = 0; k < 17; k++) Block(-0.49f, 0.04f, -0.785f + 0.038f * k, 0.49f, 0.072f, -0.781f + 0.038f * k); for (int k = 0; k < 8; k++) Block(-0.44f + 0.125f * k, 0.055f, -0.81f, -0.434f + 0.125f * k, 0.071f, -0.15f);
        // A shovel that is needed every morning, and a bucket of grit
        float side = -hung; Vector3 low = V(side * 0.86f, 0.3f, -0.2f), top = V(side * 0.95f, 1.32f, -0.03f); On(Mat.Wood, Oak_); Bar(low, top, 0.0165f, 10); On(Mat.Paint, Rgb(186, 32, 38)); Bar(top - V(0.075f, 0f, 0f), top + V(0.075f, 0f, 0f), 0.0165f, 10); m.BothSides(() => m.Sheet(8, 5, (u, v) => { float a = 2f * u - 1f; return P(low.X + a * 0.21f - side * 0.02f * v, 0.36f - 0.36f * v, -0.19f - 0.07f * v + 0.045f * (1f - a * a)); }, new(0.4f, 0.35f))); On(Mat.Steel, Alu); Strip(V(side * 0.88f - 0.21f, 0.004f, -0.258f), V(side * 0.88f + 0.21f, 0.004f, -0.258f), 0.004f, 0.03f);
        On(Mat.Paint, Rgb(36, 74, 160)); m.BothSides(() => Turned(side * 1.35f, 0f, -0.3f, 18, V(0.105f, 0f), V(0.14f, 0.27f))); Turned(side * 1.35f, 0.26f, -0.3f, 18, V(0.139f, 0f), V(0.147f, 0.004f), V(0.147f, 0.014f), V(0.139f, 0.018f)); On(Mat.Concrete, Rgb(150, 140, 126)); Turned(side * 1.35f, 0.19f, -0.3f, 18, V(0.13f, 0f), V(0.07f, 0.035f), V(0f, 0.05f)); On(Mat.Steel, Plated); Pipe(0.0035f, 6, false, Enumerable.Range(0, 9).Select(k => { float a = k * MathF.PI / 8f; return V(side * 1.35f + MathF.Cos(a) * 0.146f, 0.265f - MathF.Sin(a) * 0.05f, -0.3f - MathF.Sin(a) * 0.135f); }).ToArray());
    }

    static readonly Vector4 Oak_ = Rgb(172, 128, 82, 0.8f);

    void Icicle(Vector3 top, float length) { On(Mat.Paint, Rgb(206, 222, 240, 1.6f)); var d = Vector3.Normalize(new Vector3(0.03f * (R((int)(top.Z * 91f), 1) - 0.5f), -1f, 0f)); m.Lathe(top, d, [new(0.010f + 0.026f * length, 0f), new(0.007f + 0.016f * length, length * 0.45f), new(0f, length)], 5); }

    /// <summary>Snow that lies on something: a cushion with soft sides, so far out both ways and so high.</summary>
    void Lump(Vector3 at, float hx, float hz, float high, float turn = 0f)
    {
        var (mat, tint, split) = (m.Mat, m.Tint, m.Split); On(Mat.Snow, Snowy); m.Split = 0f; float c = MathF.Cos(turn), s = MathF.Sin(turn); int seed = (int)(at.X * 31f + at.Z * 17f);
        m.Sheet(10, 10, (u, v) =>
        {
            float a = 2f * u - 1f, b = 2f * v - 1f, edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(a), 5f)) * MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(b), 5f)), 0.42f); float x = a * hx * (1f + 0.03f * MathF.Sin(b * 5f + seed)), z = b * hz * (1f + 0.03f * MathF.Sin(a * 6f + seed));
            return at + new Vector3(x * c - z * s, edge * high * (0.82f + 0.36f * Noise(a * 1.7f + seed, b * 1.7f, 85)), x * s + z * c);
        }, new(hx * 0.8f, hz * 0.8f), false, Y); (m.Mat, m.Tint, m.Split) = (mat, tint, split);
    }

    // ---- the side of the street ----

    void Street()
    {
        // Tyres have been here: along the lanes, and into every place
        void Track(Func<float, Vector2> way, float aside, int steps, float wide, float dark)
        {
            On(Mat.Snow); m.Split = 0f; Vector2 To(float t) { t = Math.Clamp(t, 0.012f, 0.988f); return Vector2.Normalize(way(t + 0.01f) - way(t - 0.01f)); } Vector2 P(float t) { var d = To(t); return way(t) + new Vector2(-d.Y, d.X) * aside; }
            (Vector2 at, Vector2 to)[] line = Enumerable.Range(0, steps + 1).Select(k => { float t = k / (float)steps; return (P(t), To(t)); }).ToArray(); float[] off = [-0.9f, -0.42f, 0.42f, 0.9f];
            (Model.Corner, Vector4) C(int k, int o)
            {
                var (at, to) = line[k]; float x = at.X - to.Y * off[o] * wide, z = at.Y + to.X * off[o] * wide, edge = MathF.Min(1f, MathF.Min(k, steps - k) / 2f), away = MathF.Max(0f, x - WX); var ground = Ground(x, z); var worn = Vector4.Lerp(ground, new Vector4(0.125f, 0.140f, 0.165f, 2.2f), (o is 1 or 2 ? 1f : 0f) * edge * dark * (0.55f + 0.45f * Noise(x * 0.7f, z * 0.7f, 53)));
                return (new(At(x, z, 0.010f + 0.0004f * away), Up(x, z), new Vector2(x, z) / 2.6f), worn);
            }
            for (int k = 0; k < steps; k++) for (int o = 0; o < 3; o++) Tinted(Y, C(k, o), C(k, o + 1), C(k + 1, o + 1), C(k + 1, o));
        }
        void Car2(Func<float, Vector2> way, int steps, float dark) { foreach (float o in new[] { -0.74f, 0.74f }) Track(way, o, steps, 0.21f, dark); }
        static Vector2 Bend(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) { t = Math.Clamp(t, 0f, 1f); float s = 1f - t; return a * (s * s * s) + b * (3f * s * s * t) + c * (3f * s * t * t) + d * (t * t * t); }
        float lane = (ParkFrom + ParkTo) / 2f; Car2(t => new(lane - 2.1f + 0.35f * MathF.Sin(t * 7f), -57f + 114f * t), 50, 0.6f); Car2(t => new(lane + 1.9f + 0.4f * MathF.Sin(t * 6f + 2f), -57f + 114f * t), 50, 0.7f); foreach (float o in new[] { 2.0f, 5.4f }) { Car2(t => new(RoadFrom + o + 0.10f * MathF.Sin(t * 30f + o), -330f + 660f * t), 170, 0.9f); Car2(t => new(RoadFrom + o + 0.3f * MathF.Sin(t * 23f + o * 2f), -330f + 660f * t), 170, 0.45f); }
        // Through the gate onto the road, both ways, and back
        foreach (int s in new[] { -1, 1 }) { Car2(t => Bend(new(lane + 1.9f, 12f - s * 14f), new(lane + 1.9f, 12f + s * 1f), new(lane + 6f, 12f + s * 1.2f), new(ParkTo + 1f, 12f + s * 1.3f), t), 14, 0.7f); Car2(t => Bend(new(ParkTo, 12f + s * 1.3f), new(RoadFrom, 12f + s * 1.3f), new(RoadFrom + (s > 0 ? 5.4f : 2f), 12f + s * 1.5f), new(RoadFrom + (s > 0 ? 5.4f : 2f), 12f + s * 15f), t), 14, 0.8f); }
        // Two rows of places. The snow lies as high as each has stood there long
        (int kind, Vector4 paint)[] all = [(0, Rgb(150, 20, 28)), (1, Rgb(34, 66, 110)), (2, Rgb(188, 192, 198)), (0, Rgb(40, 44, 50)), (1, Rgb(214, 216, 220)), (0, Rgb(28, 84, 74)), (2, Rgb(70, 74, 82)), (1, Rgb(176, 120, 30)), (0, Rgb(196, 200, 206)), (2, Rgb(118, 26, 32)), (1, Rgb(52, 56, 64)), (0, Rgb(44, 74, 130)), (0, Rgb(210, 212, 214)), (1, Rgb(96, 30, 60))]; int number = 0;
        foreach (int row in new[] { 0, 1 }) for (int k = 0; k < 34; k++)
        {
            float z = -49.5f + k * 3f, x = row == 0 ? ParkFrom + 3.1f : ParkTo - 3.1f; int seed = row * 50 + k; if (R(seed, 95) > (MathF.Abs(z) < 24f ? 0.62f : 0.36f) || row == 1 && MathF.Abs(z - 12f) < 5.5f) continue; var (kind, paint) = all[number++ % all.Length]; bool nose = R(seed, 96) < 0.6f; float yaw = (row == 0 ? 1f : -1f) * (nose ? 1f : -1f) * MathF.PI / 2f + 0.06f * (R(seed, 97) - 0.5f);
            Car(new(x + 0.4f * (R(seed, 98) - 0.5f), Low - 0.03f, z), yaw, kind, paint, R(seed, 99), number == 5); int way = R(seed, 104) < 0.5f ? -1 : 1; float line = lane + (row == 0 ? -2.1f : 1.9f); Car2(t => Bend(new(line, z + way * 9.5f), new(line, z + way * 3f), new(line + (x - line) * 0.45f, z), new(x, z), t), 12, 0.85f); if (R(seed, 105) < 0.5f) Car2(t => Bend(new(line, z - way * 8f), new(line, z - way * 2.4f), new(line + (x - line) * 0.5f, z + 0.15f), new(x, z), t), 12, 0.55f);
        }
        // Lamps on tall masts, an arm to each side
        foreach (float z in new[] { -44f, -15f, 15f, 44f })
        {
            float x = lane; var foot = new Vector3(x, Low, z); On(Mat.Concrete, Rgb(150, 152, 156)); m.Lathe(foot, Y, [new(0.34f, 0f), new(0.32f, 0.62f), new(0.26f, 0.7f), new(0f, 0.7f)], 12); Lump(foot + Y * 0.7f, 0.24f, 0.24f, 0.12f); On(Mat.Paint, Rgb(56, 60, 66)); m.Split = 0f; m.Tube([foot + Y * 0.6f, foot + Y * 4f, foot + Y * 8.2f], 0.075f, 9);
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube([foot + Y * 7.9f, foot + new Vector3(s * 0.5f, 8.45f, 0f), foot + new Vector3(s * 1.4f, 8.65f, 0f), foot + new Vector3(s * 2.0f, 8.66f, 0f)], 0.045f, 7, false, true); var head = foot + new Vector3(s * 2.25f, 8.6f, 0f); On(Mat.Paint, Rgb(56, 60, 66)); m.Oriented(head, X, Y, Z, new(0.42f, 0.07f, 0.17f), 0.05f); Lump(head + Y * 0.07f, 0.4f, 0.16f, 0.12f);
                m.Shining(Warm, 1.9f); m.Oriented(head - Y * 0.075f, X, Y, Z, new(0.32f, 0.02f, 0.12f), 0.01f); m.Halo(head - Y * 0.12f, 3.4f, Warm, 0.42f); lamps.Add(Lamp.Spot(zone, head - Y * 0.12f, -Y, 42f, 84f, L(Warm, 230f), 0.12f)); On(Mat.Paint, Rgb(56, 60, 66));
            }
            m.Split = Split;
        }
        // Along the street older ones, and the wires between the poles
        for (int k = -5; k <= 5; k++)
        {
            float x = RoadTo + 2.2f, z = k * 27f + 5f; var foot = At(x, z, -0.3f); On(Mat.Wood, Rgb(84, 70, 58, 0.6f)); m.Split = 0f; m.Lathe(foot, Y, [new(0.15f, 0f), new(0.11f, 9.2f), new(0f, 9.25f)], 8); m.Beam(foot + new Vector3(0f, 8.5f, -0.9f), foot + new Vector3(0f, 8.5f, 0.9f), 0.1f, 0.12f); Lump(foot + Y * 9.22f, 0.13f, 0.13f, 0.1f);
            for (int w = -1; w <= 1; w++) { On(Mat.Paint, Rgb(120, 124, 130)); m.Lathe(foot + new Vector3(0f, 8.56f, w * 0.75f), Y, [new(0.04f, 0f), new(0.055f, 0.06f), new(0.03f, 0.12f), new(0f, 0.13f)], 6); if (k == 5) continue; var next = At(x, z + 27f, -0.3f); On(Mat.Paint, Rgb(24, 26, 30)); Vector3 a = foot + new Vector3(0f, 8.68f, w * 0.75f), b = next + new Vector3(0f, 8.68f, w * 0.75f); m.Tube(Enumerable.Range(0, 9).Select(i => { float t = i / 8f; return Vector3.Lerp(a, b, t) - Y * (3.2f * t * (1f - t)); }).ToArray(), 0.012f, 3); }
            if (k % 2 != 0) { m.Split = Split; continue; } On(Mat.Paint, Rgb(56, 60, 66)); m.Tube([foot + Y * 6.7f, foot + new Vector3(-0.8f, 7.1f, 0f), foot + new Vector3(-1.9f, 7.05f, 0f)], 0.035f, 6); var lamp = foot + new Vector3(-2.0f, 7.0f, 0f); m.Lathe(lamp, -Y, [new(0f, -0.1f), new(0.1f, -0.08f), new(0.24f, 0.04f), new(0.23f, 0.05f), new(0.1f, 0f)], 10); m.Shining(Warm, 1.9f); m.Ball(lamp - Y * 0.05f, 0.09f, 8, 6); m.Halo(lamp - Y * 0.08f, 2.4f, Warm, 0.45f); lamps.Add(Lamp.Spot(zone, lamp - Y * 0.12f, -Y, 45f, 85f, L(Warm, 120f), 0.1f)); m.Split = Split;
        }
        // A fence between the two, half snowed in, and bushes and birches along it
        On(Mat.Wood, Rgb(150, 118, 84, 0.7f)); m.Split = 0f; float fx = (ParkTo + RoadFrom) / 2f + 0.2f; for (int k = 0; k < 50; k++) { float z = -61f + k * 2.5f; if (MathF.Abs(z - 12f) < 5f) continue; var p = At(fx, z, 0f); m.Box(p + new Vector3(-0.06f, -0.4f, -0.06f), p + new Vector3(0.06f, 0.78f, 0.06f), 0.01f); if (k == 49 || MathF.Abs(z + 2.5f - 12f) < 5f) continue; var q = At(fx, z + 2.5f, 0f); foreach (float y in new[] { 0.28f, 0.62f }) { m.Beam(p + Y * y, q + Y * y, 0.045f, 0.13f); } var mid = (p + q) / 2f; Lump(mid + Y * 0.69f, 0.045f, 1.2f, 0.07f); On(Mat.Wood, Rgb(150, 118, 84, 0.7f)); } m.Split = Split;
        for (int k = 0; k < 13; k++) { float z = -66f + k * 10.4f + 3f * R(k, 101), x = fx + 1.2f - 0.5f * R(k, 102); if (MathF.Abs(z - 12f) < 6f) continue; if (k % 3 == 1) Card("bush", At(x, z, -0.25f), 3.0f, 1.45f, 2, k); else Card("birch", At(x + 0.6f, z, -0.2f), 5.2f + 1.6f * R(k, 103), 10.4f + 3.2f * R(k, 103), 3, k); }
    }

    /// <summary>A car, its front along +z before it is turned. Somebody has only just got into the one with its lights on.</summary>
    void Car(Vector3 foot, float yaw, int kind, Vector4 paint, float snow, bool lights)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); Vector3 D(float x, float y, float z) => new(x * c + z * s, y, z * c - x * s); Vector3 P(float x, float y, float z) => foot + D(x, y, z); m.Split = 0f;
        // Lengthwise, front to back: how high the body is, how far the glass reaches at its foot and at the roof
        var (length, wide, line, glass, roof) = kind switch
        {
            0 => (4.45f, 0.89f, new Vector2[] { new(0f, 0.62f), new(0.05f, 0.74f), new(0.24f, 0.90f), new(0.34f, 0.96f), new(0.70f, 0.98f), new(0.84f, 0.99f), new(0.97f, 0.93f), new(1f, 0.78f) }, new Vector2(0.27f, 0.84f), new Vector3(0.41f, 0.68f, 1.42f)),      // a saloon
            1 => (4.05f, 0.88f, [new(0f, 0.64f), new(0.05f, 0.78f), new(0.22f, 0.94f), new(0.31f, 1.0f), new(0.75f, 1.02f), new(0.95f, 1.02f), new(0.99f, 0.96f), new(1f, 0.82f)], new Vector2(0.24f, 0.975f), new Vector3(0.40f, 0.88f, 1.50f)),       // a hatchback
            _ => (4.75f, 0.95f, [new(0f, 0.78f), new(0.04f, 0.94f), new(0.22f, 1.08f), new(0.28f, 1.14f), new(0.75f, 1.16f), new(0.96f, 1.16f), new(0.99f, 1.10f), new(1f, 0.92f)], new Vector2(0.245f, 0.985f), new Vector3(0.36f, 0.93f, 1.80f)),    // a tall one
        };
        float Line(float t) { for (int i = 0; i + 1 < line.Length; i++) if (t <= line[i + 1].X) return line[i].Y + (line[i + 1].Y - line[i].Y) * (t - line[i].X) / (line[i + 1].X - line[i].X); return line[^1].Y; }
        float Wide(float t) => wide * (1f - 0.13f * MathF.Pow(MathF.Abs(2f * t - 1f), 5f)); float Z(float t) => length * (0.5f - t); float bottom = kind == 2 ? 0.34f : 0.24f;
        On(Mat.Paint, paint with { W = 1.5f }); m.Sheet(18, 26, (u, v) =>
        {
            // Around: one sill, over the top, the other sill. Both ends close in the last bit
            float end = MathF.Min(v, 1f - v), k = MathF.Min(1f, end / 0.045f), round = MathF.Sqrt(1f - (1f - k) * (1f - k)), a = MathF.PI * u, cs = MathF.Cos(a), sn = MathF.Sin(a); float t = v < 0.045f ? 0.018f * (1f - round) + 0f : v > 0.955f ? 1f - 0.018f * (1f - round) : (v - 0.045f) / 0.91f; float top = Line(t), low = bottom + 0.16f * (1f - round), high = low + (top - low) * (0.35f + 0.65f * round);
            float x = Wide(t) * (0.35f + 0.65f * round) * MathF.Sign(cs) * MathF.Pow(MathF.Abs(cs), 0.16f), y = low + (high - low) * MathF.Pow(MathF.Max(0f, sn), 0.30f); x *= 1f - 0.05f * MathF.Pow((y - bottom) / 1.2f, 2f); return P(x, y, Z(t));
        }, new(3f, 4f), false);
        // Glass all around, and the roof on its posts
        float belt = Line(0.5f) - 0.02f; Vector3 Cabin(float u, float v, float grow) { float a = MathF.PI * u, cs = MathF.Cos(a), sn = MathF.Sin(a), up = MathF.Pow(MathF.Max(0f, sn), 0.34f), t = MathF.Min(1f, up * 1.0f); float from = glass.X + (roof.X - glass.X) * t, to = glass.Y + (roof.Y - glass.Y) * t; float x = (wide * 0.93f + (wide * 0.70f - wide * 0.93f) * t + grow) * MathF.Sign(cs) * MathF.Pow(MathF.Abs(cs), 0.16f); return P(x, belt + (roof.Z - belt + grow) * up, Z(from + (to - from) * v)); }
        On(Mat.Paint, Rgb(16, 20, 26, 1.9f)); m.Sheet(16, 1, (u, v) => Cabin(u, v, 0f), new(1f, 1f), false); foreach (float end in new[] { 0f, 1f }) m.Sheet(16, 1, (u, v) => { var p = Cabin(u, end, 0f); var q = P(0f, 0f, 0f); var flat = Cabin(1f - u, end, 0f); return Vector3.Lerp(p, (p + flat) / 2f, v); _ = q; }, new(1f, 1f), false, D(0f, 0f, end == 0f ? 1f : -1f));
        On(Mat.Paint, paint with { W = 1.5f }); foreach (float t in new[] { 0.04f, 0.47f, 0.93f }) m.Sheet(16, 1, (u, v) => Cabin(u, t - 0.018f + 0.036f * v, 0.008f), new(1f, 1f), false); m.Sheet(8, 1, (u, v) => Cabin(0.30f + 0.40f * u, 0.03f + 0.94f * v, 0.009f), new(1f, 1f), false);
        // Wheels in dark arches, bumpers, lamps, a number plate, mirrors
        foreach (int side in new[] { -1, 1 }) foreach (float t in new[] { 0.185f, 0.80f }) { float r = kind == 2 ? 0.37f : 0.32f; On(Mat.Paint, Rgb(12, 13, 15, 0.2f)); m.Lathe(P(side * (wide - 0.012f), r + 0.03f, Z(t)), D(side, 0f, 0f), [new(r + 0.075f, 0f), new(0f, 0.004f)], 18); m.Lathe(P(side * (wide - 0.20f), r, Z(t)), D(side, 0f, 0f), [new(r, 0f), new(r, 0.16f), new(r - 0.03f, 0.2f), new(r * 0.68f, 0.205f)], 18); On(Mat.Paint, Rgb(150, 154, 160, 1.4f)); m.Lathe(P(side * (wide - 0.012f), r, Z(t)), D(side, 0f, 0f), [new(r * 0.68f, 0.018f), new(r * 0.6f, -0.004f), new(r * 0.2f, 0.004f), new(r * 0.16f, 0.018f), new(0f, 0.02f)], 14); }
        On(Mat.Paint, Rgb(20, 21, 24, 0.5f)); m.Oriented(P(0f, bottom + 0.10f, length / 2f - 0.01f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(wide * 0.72f, 0.08f, 0.03f), 0.02f); m.Oriented(P(0f, bottom + 0.10f, -length / 2f + 0.01f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(wide * 0.72f, 0.08f, 0.03f), 0.02f); foreach (int side in new[] { -1, 1 }) m.Oriented(P(side * (wide + 0.07f), belt + 0.05f, Z(glass.X + 0.085f)), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.08f, 0.06f, 0.035f), 0.025f);
        On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) m.Oriented(P(0f, bottom + 0.27f, e * (length / 2f + 0.004f)), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.24f, 0.055f, 0.006f));
        foreach (int side in new[] { -1, 1 })
        {
            float y = Line(0.02f) - 0.05f; if (lights) { m.Shining(Bright, 2.2f); m.Oriented(P(side * wide * 0.66f, y, length / 2f - 0.05f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.15f, 0.055f, 0.045f), 0.02f); m.Halo(P(side * wide * 0.66f, y, length / 2f + 0.05f), 0.8f, Bright, 0.8f, Shine.Steady, 0f, D(0f, 0f, 1f)); lamps.Add(Lamp.Spot(zone, P(side * wide * 0.66f, y, length / 2f + 0.1f), D(0f, -0.12f, 1f), 12f, 34f, L(Bright, 60f), 0.06f)); m.Shining(Rgb(255, 26, 20), 1.3f); m.Halo(P(side * wide * 0.7f, Line(0.98f) - 0.1f, -length / 2f - 0.05f), 0.5f, Rgb(255, 30, 24), 0.5f, Shine.Steady, 0f, D(0f, 0f, -1f)); }
            else { On(Mat.Paint, Rgb(196, 204, 214, 1.7f)); m.Oriented(P(side * wide * 0.66f, y, length / 2f - 0.05f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.15f, 0.055f, 0.045f), 0.02f); On(Mat.Paint, Rgb(140, 14, 18, 1.6f)); }
            m.Oriented(P(side * wide * 0.72f, Line(0.98f) - 0.1f, -length / 2f + 0.03f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.12f, 0.06f, 0.04f), 0.02f);
        }
        // Snow: on the roof, the bonnet, the boot; the glass wiped or not
        if (lights) snow = 0.05f; float deep = 0.05f + 0.17f * snow; Lump(P(0f, roof.Z - 0.012f, Z((roof.X + roof.Y) / 2f)), wide * 0.66f, length * (roof.Y - roof.X) * 0.5f, deep, -yaw);
        if (snow > 0.12f) { Lump(P(0f, Line(0.14f) - 0.03f, Z(0.14f)), wide * 0.78f, length * 0.115f, deep * 0.75f, -yaw); if (kind == 0) Lump(P(0f, Line(0.91f) - 0.02f, Z(0.905f)), wide * 0.78f, length * 0.075f, deep * 0.8f, -yaw); }
        if (snow > 0.45f) { On(Mat.Snow, Snowy); m.Sheet(8, 4, (u, v) => { float x = (2f * u - 1f) * wide * (0.80f - 0.14f * v), t = glass.X + 0.008f + (roof.X - glass.X - 0.012f) * v; return P(x, belt + (roof.Z - belt) * v * 0.97f + 0.05f + 0.015f * MathF.Sin(u * 9f), Z(t) + 0.03f); }, new(1f, 1f), false, D(0f, 1f, 1f)); }
        m.Split = Split;
    }

    // ---- houses ----

    /// <summary>A house with a steep roof under snow, its gable to the street. Some windows are lit.</summary>
    void House(Vector3 foot, float yaw, float w, float d, float walls, Vector4 color, int seed, bool brick = false)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); Vector3 D(float x, float y, float z) => new(x * c + z * s, y, z * c - x * s); Vector3 P(float x, float y, float z) => foot + D(x, y, z); Vector3 R1 = D(1f, 0f, 0f), F = D(0f, 0f, 1f); float hw = w / 2f, hd = d / 2f, rise = hw * (0.95f + 0.25f * R(seed, 1)), top = walls + rise; m.Split = 3f;
        // Boards one above the other, or plaster
        On(Mat.Paint, color); foreach (int e in new[] { -1, 1 }) { m.Flat(P(e * hw, -1f, -hd), P(e * hw, -1f, hd), P(e * hw, walls, hd), P(e * hw, walls, -hd), R1 * e); var n = F * e; m.Flat(P(-hw, -1f, e * hd), P(hw, -1f, e * hd), P(hw, walls, e * hd), P(-hw, walls, e * hd), n); m.Three(new(P(-hw, walls, e * hd), n, default), new(P(hw, walls, e * hd), n, new(w, 0f)), new(P(0f, top, e * hd), n, new(hw, rise)), n); }
        m.Split = 0f; if (!brick) { On(Mat.Paint, Dim(color, 0.62f)); for (float y = 0.3f; y < walls; y += 0.32f) { m.Oriented(P(0f, y, hd + 0.006f), R1, Y, F, new(hw, 0.018f, 0.01f), 0f, Model.Side.Front | Model.Side.Bottom); foreach (int e in new[] { -1, 1 }) m.Oriented(P(e * (hw + 0.006f), y, 0f), R1, Y, F, new(0.01f, 0.018f, hd), 0f, Model.Side.Left | Model.Side.Right | Model.Side.Bottom); } }
        On(Mat.Paint, White); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Oriented(P(a * hw, walls / 2f - 0.4f, b * hd), R1, Y, F, new(0.09f, walls / 2f + 0.4f, 0.09f));
        // Snow on the roof, thick and round at its edges
        foreach (int e in new[] { -1, 1 })
        {
            var along = Vector3.Normalize(D(e * hw, -rise, 0f)); var up = Vector3.Normalize(D(e * rise, hw, 0f)); float slope = MathF.Sqrt(hw * hw + rise * rise) + 0.5f; Vector3 ridge = P(0f, top + 0.06f, 0f); On(Mat.Paint, Rgb(62, 50, 46)); m.Oriented(ridge + along * (slope / 2f) + up * 0.02f, along, up, F, new(slope / 2f, 0.07f, hd + 0.45f)); On(Mat.Snow, Snowy);
            Vector2[] line = [new(0f, 0.36f), new(slope * 0.3f, 0.34f), new(slope * 0.6f, 0.33f), new(slope * 0.88f, 0.33f), new(slope * 0.985f, 0.25f), new(slope + 0.06f, 0.10f), new(slope - 0.02f, 0.02f)];
            m.Sheet(14, line.Length - 1, (u, v) => { float k = v * (line.Length - 1); int i = Math.Min((int)k, line.Length - 2); var p = Vector2.Lerp(line[i], line[i + 1], k - i); float z = (2f * u - 1f) * (hd + 0.42f), edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 9f)), 0.5f); return ridge + along * p.X + up * (0.07f + p.Y * edge * (0.85f + 0.3f * Noise(z * 0.7f + seed, p.X, 87))) + F * z; }, new(d / 2.6f, slope / 2.6f), false, up);
        }
        void Window(Vector3 at, Vector3 right, Vector3 n, float ww, float hh, bool lit)
        {
            if (lit) { m.Shining(Lit, 0.62f + 0.5f * R((int)(at.X * 7f + at.Y * 13f + at.Z * 3f), 5)); m.Oriented(at, right, Y, n, new(ww / 2f, hh / 2f, 0.02f), 0f, Model.Side.Front); m.Halo(at + n * 0.1f, 1.5f, Lit, 0.16f, Shine.Steady, 0f, n); lamps.Add(Lamp.Panel(zone, at + n * 0.14f, right * (ww / 2f), Vector3.Cross(n, right) * (hh / 2f), L(Lit, 1.7f))); int look = (int)(at.X * 11f + at.Y * 5f + at.Z * 7f); m.Shining(R(look, 6) < 0.5f ? Rgb(226, 150, 92) : Rgb(236, 176, 112), 0.50f); foreach (int e in new[] { -1, 1 }) { float half = ww * (0.10f + 0.07f * R(look, 7)); m.Oriented(at + right * (e * (ww / 2f - half)) + n * 0.022f, right, Y, n, new(half, hh / 2f, 0.002f), 0f, Model.Side.Front); } if (R(look, 8) < 0.45f) m.Oriented(at + Y * (hh * 0.40f) + n * 0.024f, right, Y, n, new(ww / 2f, hh * 0.10f, 0.002f), 0f, Model.Side.Front); } else { On(Mat.Paint, Rgb(18, 24, 36, 1.8f)); m.Oriented(at, right, Y, n, new(ww / 2f, hh / 2f, 0.02f), 0f, Model.Side.Front); }
            On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) { m.Oriented(at + right * (e * (ww / 2f + 0.05f)), right, Y, n, new(0.06f, hh / 2f + 0.1f, 0.05f)); m.Oriented(at + Y * (e * (hh / 2f + 0.05f)), right, Y, n, new(ww / 2f + 0.1f, 0.06f, 0.05f)); } m.Oriented(at, right, Y, n, new(0.022f, hh / 2f, 0.035f)); m.Oriented(at + Y * hh * 0.12f, right, Y, n, new(ww / 2f, 0.022f, 0.035f)); Lump(at - Y * (hh / 2f - 0.01f) + n * 0.09f, ww / 2f, 0.05f, 0.05f, MathF.Atan2(right.Z, right.X));
        }
        int floors = walls > 4f ? 2 : 1; foreach (int e in new[] { -1, 1 }) { var n = F * e; var right = Right(n); for (int f = 0; f < floors; f++) foreach (float x in w > 7f ? new[] { -0.3f, 0.3f } : new[] { 0.24f }) Window(P(0f, 1.45f + f * 2.7f, 0f) + right * (x * w) + n * (hd + 0.02f), right, n, 1.15f, 1.3f, R(seed, 10 + f * 4 + (int)(x * 10f) + e) < 0.62f); Window(P(0f, walls + rise * 0.34f, 0f) + n * (hd + 0.02f), right, n, 0.8f, 0.95f, R(seed, 30 + e) < 0.5f); n = R1 * e; right = Right(n); for (int f = 0; f < floors; f++) foreach (float z in new[] { -0.27f, 0.27f }) Window(P(0f, 1.45f + f * 2.7f, 0f) + right * (z * d) + n * (hw + 0.02f), right, n, 1.15f, 1.3f, R(seed, 40 + f * 4 + (int)(z * 10f) + e) < 0.55f); }
        // The way in, with a lamp beside it; the chimney
        var door = P(w > 7f ? 0f : -0.22f * w, 1.0f, hd + 0.03f); On(Mat.Paint, seed % 2 == 0 ? Rgb(120, 26, 30) : Rgb(26, 70, 60)); m.Oriented(door, R1, Y, F, new(0.46f, 1.02f, 0.04f), 0.01f); On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) m.Oriented(door + R1 * (e * 0.52f), R1, Y, F, new(0.06f, 1.08f, 0.06f)); m.Oriented(door + Y * 1.42f + F * 0.55f, R1, Y, F, new(0.95f, 0.05f, 0.65f)); Lump(door + Y * 1.47f + F * 0.55f, 0.93f, 0.63f, 0.2f, -yaw); m.Shining(Lit, 1.6f); m.Ball(door + R1 * 0.85f + Y * 0.75f + F * 0.12f, 0.07f, 8, 6); m.Halo(door + R1 * 0.85f + Y * 0.75f + F * 0.2f, 0.9f, Lit, 0.45f); lamps.Add(Lamp.Bulb(zone, door + R1 * 0.85f + Y * 0.75f + F * 0.35f, 0.07f, L(Lit, 90f)));
        On(Mat.Concrete, Rgb(118, 62, 52)); var stack = P(-hw * 0.42f, top - 0.25f, -hd * 0.3f); m.Box(stack - new Vector3(0.36f, 1.1f, 0.3f), stack + new Vector3(0.36f, 0.95f, 0.3f), 0.02f); m.Box(stack + new Vector3(-0.42f, 0.8f, -0.36f), stack + new Vector3(0.42f, 0.93f, 0.36f), 0.02f); Lump(stack + Y * 0.95f, 0.36f, 0.3f, 0.16f); m.Split = Split;
    }
    static Vector4 Dim(Vector4 c, float k) => new(c.X * k, c.Y * k, c.Z * k, c.W);

    void Village()
    {
        Vector4[] colors = [Rgb(150, 44, 40, 0.5f), Rgb(222, 206, 170, 0.5f), Rgb(74, 98, 116, 0.5f), Rgb(228, 230, 232, 0.5f), Rgb(196, 150, 72, 0.5f), Rgb(96, 118, 88, 0.5f)];
        for (int k = 0; k < 9; k++) { float z = -112f + k * 27.5f + 7f * (R(k, 110) - 0.5f), x = RoadTo + 13f + 5f * R(k, 111); House(At(x, z, 0.1f), -MathF.PI / 2f + 0.14f * (R(k, 112) - 0.5f), 7.4f + 2.6f * R(k, 113), 9f + 2f * R(k, 114), R(k, 115) < 0.55f ? 5.6f : 3.1f, colors[k % 6], 200 + k); }
        for (int k = 0; k < 9; k++) { float z = -120f + k * 29f + 9f * (R(k, 120) - 0.5f), x = RoadTo + 40f + 14f * R(k, 121); if (MathF.Abs(z + 8f) < 14f) continue; House(At(x, z, 0.1f), MathF.PI * R(k, 122), 7.6f + 2f * R(k, 123), 9f + 2f * R(k, 124), R(k, 125) < 0.5f ? 5.6f : 3.1f, colors[(k * 2 + 1) % 6], 220 + k); }
        // The church, its tower lit from below
        var c = At(RoadTo + 52f, -8f, 0f); On(Mat.Paint, Rgb(216, 210, 196, 0.4f)); m.Split = 2.5f; m.Box(c + new Vector3(-2.4f, -1f, -2.4f), c + new Vector3(2.4f, 15f, 2.4f)); m.Box(c + new Vector3(2.4f, -1f, -4.2f), c + new Vector3(17f, 6.6f, 4.2f)); On(Mat.Paint, Rgb(176, 168, 152, 0.4f)); foreach (float y in new[] { 5f, 10f, 14.8f }) m.Box(c + new Vector3(-2.55f, y, -2.55f), c + new Vector3(2.55f, y + 0.28f, 2.55f)); m.Split = 0f;
        On(Mat.Snow, Snowy); for (int k = 0; k < 4; k++) { float a = k * MathF.PI / 2f; Vector3 P(float s, float y, float r) => c + new Vector3(MathF.Cos(a) * r - MathF.Sin(a) * s, y, MathF.Sin(a) * r + MathF.Cos(a) * s); var n = Vector3.Normalize(new Vector3(MathF.Cos(a), 0.24f, MathF.Sin(a))); m.Quad(new(P(-2.7f, 15.05f, 2.7f), n, default), new(P(2.7f, 15.05f, 2.7f), n, new(2f, 0f)), new(P(0.03f, 25f, 0.03f), n, new(1f, 4f)), new(P(-0.03f, 25f, 0.03f), n, new(1f, 4f)), n); }
        foreach (int e in new[] { -1, 1 }) { var n = Vector3.Normalize(new Vector3(0f, 4.4f, e * 4.2f)); m.Flat(c + new Vector3(2.4f, 11f, 0f), c + new Vector3(17.4f, 11f, 0f), c + new Vector3(17.4f, 6.4f, e * 4.6f), c + new Vector3(2.4f, 6.4f, e * 4.6f), n); } On(Mat.Paint, Rgb(216, 210, 196, 0.4f)); m.Three(new(c + new Vector3(17f, 6.6f, -4.2f), X, default), new(c + new Vector3(17f, 6.6f, 4.2f), X, default), new(c + new Vector3(17f, 10.9f, 0f), X, default), X);
        On(Mat.Paint, Rgb(214, 172, 70, 1.6f)); m.Rod(c + Y * 24.8f, c + Y * 27f, 0.05f, 6, true); m.Rod(c + new Vector3(0f, 26.2f, -0.5f), c + new Vector3(0f, 26.2f, 0.5f), 0.05f, 6, true); m.Ball(c + Y * 25f, 0.22f, 10, 6);
        foreach (var n in new[] { X, -X, Z, -Z })
        {
            var right = Right(n); var face = c + n * 2.42f + Y * 12.6f; m.Shining(Rgb(255, 236, 196), 0.95f); m.Lathe(face, n, [new(1.15f, 0f), new(0f, 0.01f)], 28); On(Mat.Paint, Rgb(20, 22, 26)); m.Lathe(face, n, [new(1.15f, 0f), new(1.28f, 0f), new(1.28f, 0.08f), new(1.15f, 0.08f)], 28); for (int k = 0; k < 12; k++) { float a = k * MathF.Tau / 12f; var d = right * MathF.Sin(a) + Y * MathF.Cos(a); m.Beam(face + d * 0.86f + n * 0.02f, face + d * 1.05f + n * 0.02f, 0.07f, 0.02f); } foreach (var (a, l, w) in new[] { (-1.05f, 0.95f, 0.07f), (2.35f, 0.62f, 0.10f) }) { var d = right * MathF.Sin(a) + Y * MathF.Cos(a); m.Beam(face + n * 0.04f - d * 0.12f, face + n * 0.04f + d * l, w, 0.02f); }
            m.Halo(face + n * 0.1f, 2.6f, Lit, 0.14f, Shine.Steady, 0f, n); On(Mat.Paint, Rgb(24, 26, 32)); foreach (float x in new[] { -0.55f, 0.55f }) m.Oriented(c + n * 2.41f + right * x + Y * 8.6f, right, Y, n, new(0.32f, 1.1f, 0.02f)); lamps.Add(Lamp.Spot(zone, c + n * 5.5f + Y * 0.8f, Vector3.Normalize(-n * 2.6f + Y * 8f), 20f, 46f, L(Warm, 420f), 0.2f));
        }
        for (int k = 0; k < 4; k++) foreach (int e in new[] { -1, 1 }) { m.Shining(Rgb(255, 188, 104), 0.7f); m.Oriented(c + new Vector3(4.4f + k * 3.4f, 3.4f, e * 4.21f), X, Y, Z, new(0.42f, 1.35f, 0.02f), 0f, e > 0 ? Model.Side.Front : Model.Side.Back); } m.Split = Split;
        for (int k = 0; k < 26; k++) { float x = RoadTo + 9f + 70f * R(k, 130), z = -130f + 260f * R(k, 131); if (MathF.Abs(z + 8f) < 9f && x > RoadTo + 44f) continue; Card(k % 3 == 0 ? "birch" : "spruce " + k % 3, At(x, z, -0.2f), (k % 3 == 0 ? 0.5f : 0.5f) * (8f + 6f * R(k, 132)), 8f + 6f * R(k, 132), 2, k); }
    }

    // ---- the side of the woods ----

    void Pond()
    {
        // Swept ice, with rings somebody has painted on it
        On(Mat.Paint, Rgb(104, 132, 160, 1.5f)); m.Split = 0f; const int around = 48; float y = Low - 0.03f; Vector3 Rim(int k, float t) { float a = MathF.Tau * k / around; float lo = 0.5f, hi = 1.5f; for (int i = 0; i < 18; i++) { float mid = (lo + hi) / 2f; if (OnPond(PondX + MathF.Cos(a) * PondRX * mid, PondZ + MathF.Sin(a) * PondRZ * mid) < 1.05f) lo = mid; else hi = mid; } return new(PondX + MathF.Cos(a) * PondRX * lo * t, y, PondZ + MathF.Sin(a) * PondRZ * lo * t); }
        for (int k = 0; k < around; k++) for (int r = 0; r < 6; r++) m.Flat(Rim(k, r / 6f), Rim(k + 1, r / 6f), Rim(k + 1, (r + 1f) / 6f), Rim(k, (r + 1f) / 6f), Y);
        On(Mat.Snow, Snowy); const int edge = 110; var shore = Enumerable.Range(0, edge + 1).Select(k => { var a = Rim(0, 1f); float t = MathF.Tau * k / edge, lo = 0.5f, hi = 1.5f; for (int i = 0; i < 18; i++) { float mid = (lo + hi) / 2f; if (OnPond(PondX + MathF.Cos(t) * PondRX * mid, PondZ + MathF.Sin(t) * PondRZ * mid) < 1f) lo = mid; else hi = mid; } _ = a; return (at: new Vector2(PondX + MathF.Cos(t) * PondRX * lo, PondZ + MathF.Sin(t) * PondRZ * lo), o: Vector2.Normalize(new(MathF.Cos(t) / PondRX, MathF.Sin(t) / PondRZ))); }).ToArray(); float[] offs = [-0.30f, -0.05f, 0.12f, 0.45f, 0.95f, 1.6f, 2.5f];
        Vector3 Bank(int k, int j) { var (at, o) = shore[k % edge]; float wave = 0.22f * (Noise(k * 0.31f, 0f, 35) - 0.5f) * (j < 6 ? 1f : 0f); var q = at + o * (offs[j] + wave); float heap = 0.55f + 0.9f * Noise(q.X * 0.5f, q.Y * 0.5f, 31), ground = Height(at.X + o.X * 3.2f, at.Y + o.Y * 3.2f); return new(q.X, j switch { 0 => y - 0.03f, 1 => y + 0.02f, 2 => y + 0.14f * heap, 3 => y + 0.34f * heap, 4 => y + 0.42f * heap, 5 => (y + 0.36f * heap + ground) / 2f + 0.08f, _ => Height(q.X, q.Y) - 0.03f }, q.Y); }
        for (int k = 0; k < edge; k++) for (int j = 0; j + 1 < offs.Length; j++) { Model.Corner C(int a, int b) { Vector3 p = Bank(a, b), across = Bank(a + 1, b) - Bank((a + edge - 1) % edge, b), over = Bank(a, Math.Min(offs.Length - 1, b + 1)) - Bank(a, Math.Max(0, b - 1)); var n = Vector3.Normalize(Vector3.Cross(over, across)); return new(p, n.Y < 0f ? -n : n, new Vector2(p.X, p.Z) / 2.6f); } m.Quad(C(k, j), C(k + 1, j), C(k + 1, j + 1), C(k, j + 1), Y); }
        On(Mat.Paint, Rgb(158, 180, 204, 0.5f)); for (int k = 0; k < 46; k++) { float a = MathF.Tau * R(k, 301), r = 0.86f * MathF.Sqrt(R(k, 302)), turn = MathF.Tau * R(k, 303), bend = 1.6f * (R(k, 304) - 0.5f), long_ = 1.5f + 5f * R(k, 305), wide = 0.012f + 0.016f * R(k, 306); var at = new Vector2(PondX + MathF.Cos(a) * PondRX * r, PondZ + MathF.Sin(a) * PondRZ * r); for (int i = 0; i < 9; i++) { var d = new Vector2(MathF.Cos(turn), MathF.Sin(turn)); turn += bend / 9f; var next = at + d * (long_ / 9f); var e = new Vector2(-d.Y, d.X); if (OnPond(next.X, next.Y) > 0.96f) break; float w0 = wide * MathF.Sin((i + 0.1f) / 9.2f * MathF.PI), w1 = wide * MathF.Sin((i + 1f) / 9.2f * MathF.PI); Vector3 V(Vector2 p) => new(p.X, y + 0.004f, p.Y); m.Flat(V(at - e * w0), V(at + e * w0), V(next + e * w1), V(next - e * w1), Y); at = next; } }
        foreach (int s in new[] { -1, 1 }) { var c = new Vector3(PondX, y + 0.006f, PondZ + s * 9.4f); foreach (var (r0, r1, tint) in new[] { (1.28f, 1.9f, Rgb(20, 84, 156, 1.4f)), (0.0f, 0.62f, Rgb(178, 30, 40, 1.4f)) }) { On(Mat.Paint, tint); m.Lathe(c, Y, [new(r1, 0f), new(MathF.Max(0f, r0), 0.0005f)], 40); } foreach (var (dx, dz, paint) in new[] { (0.4f, -0.3f, Yellow), (-1.1f, 0.5f, Crimson), (0.7f, -1.7f, Yellow), (-0.3f, -2.4f, Crimson) }) In(Turn(dx * 290f) * Move(c.X + dx, c.Y, c.Z - dz * s), () => Rock(paint, 20)); }
        // Strings of lamps from pole to pole around it
        var poles = Enumerable.Range(0, 10).Select(k => { float a = MathF.Tau * (k + 0.5f) / 10f; return At(PondX + MathF.Cos(a) * (PondRX + 2.6f), PondZ + MathF.Sin(a) * (PondRZ + 2.6f), -0.3f); }).ToArray(); m.Split = 0f;
        for (int k = 0; k < 10; k++)
        {
            On(Mat.Wood, Rgb(110, 88, 66, 0.6f)); m.Lathe(poles[k], Y, [new(0.075f, 0f), new(0.055f, 4.3f), new(0f, 4.32f)], 8); Lump(poles[k] + Y * 4.31f, 0.07f, 0.07f, 0.07f); Vector3 a = poles[k] + Y * 4.2f, b = poles[(k + 1) % 10] + Y * 4.2f; Vector3 At1(float t) => Vector3.Lerp(a, b, t) - Y * (4f * 0.75f * t * (1f - t)); On(Mat.Paint, Black); m.Tube(Enumerable.Range(0, 13).Select(i => At1(i / 12f)).ToArray(), 0.008f, 4);
            for (int i = 0; i < 9; i++) { var p = At1((i + 0.5f) / 9f) - Y * 0.06f; m.Shining(Lit, 1.9f); m.Ball(p - Y * 0.03f, 0.045f, 7, 5); m.Halo(p, 0.55f, Warm, 0.42f); } foreach (float t in new[] { 0.2f, 0.5f, 0.8f }) lamps.Add(Lamp.Bulb(zone, At1(t) - Y * 0.12f, 0.06f, L(Warm, 300f)));
        }
        // A hut to put skates on, a bench, a barrel, brooms and a shovel against the wall, somebody's snowman
        var hut = At(PondX - 4f, PondZ + PondRZ + 8.5f, 0f); House(hut, MathF.PI * 0.94f, 4.4f, 4.0f, 2.35f, Rgb(128, 42, 36, 0.5f), 301);
        foreach (float z in new[] { -6.5f, 3.5f }) { var b = At(PondX + PondRX + 2.4f, PondZ + z, 0.0f); On(Mat.Wood, Rgb(150, 112, 74, 0.7f)); m.Split = 0f; for (int k = 0; k < 3; k++) m.Box(b + new Vector3(-0.22f + k * 0.15f, 0.42f, -0.85f), b + new Vector3(-0.09f + k * 0.15f, 0.47f, 0.85f), 0.01f); foreach (float o in new[] { -0.65f, 0.65f }) m.Box(b + new Vector3(-0.2f, -0.3f, o - 0.05f), b + new Vector3(0.2f, 0.42f, o + 0.05f), 0.01f); Lump(b + new Vector3(0f, 0.47f, 0f), 0.24f, 0.86f, 0.12f); }
        var man = At(PondX + PondRX + 5.2f, PondZ - 11f, 0f); On(Mat.Snow, Snowy); m.Split = 0f; m.Ball(man + Y * 0.42f, 0.56f, 18, 12); m.Ball(man + Y * 1.16f, 0.4f, 18, 12); m.Ball(man + Y * 1.7f, 0.27f, 16, 10); On(Mat.Paint, Orange); m.Lathe(man + new Vector3(0.25f, 1.7f, 0f), new Vector3(1f, -0.05f, 0f), [new(0.035f, 0f), new(0f, 0.24f)], 8); On(Mat.Paint, Black); foreach (float z in new[] { -0.09f, 0.09f }) m.Ball(man + new Vector3(0.235f, 1.79f, z), 0.028f, 7, 5); for (int k = 0; k < 3; k++) m.Ball(man + new Vector3(0.36f + 0.02f * MathF.Sin(k * 1.6f), 1.36f - k * 0.17f, 0f), 0.03f, 7, 5); On(Mat.Paint, Crimson); m.Lathe(man + Y * 1.47f, Y, [new(0.27f, 0f), new(0.3f, 0.04f), new(0.26f, 0.09f), new(0.2f, 0.09f)], 14); m.Oriented(man + new Vector3(0.24f, 1.26f, 0.13f), Z, Y, X, new(0.06f, 0.24f, 0.02f), 0.01f); On(Mat.Paint, Royal); m.Lathe(man + Y * 1.9f, Y, [new(0.24f, 0f), new(0.25f, 0.05f), new(0.22f, 0.15f), new(0.1f, 0.25f), new(0f, 0.27f)], 12); On(Mat.Paint, White); m.Ball(man + Y * 2.2f, 0.065f, 8, 6); On(Mat.Wood, Bark); m.Rod(man + new Vector3(0f, 1.25f, 0.35f), man + new Vector3(0.1f, 1.62f, 1.0f), 0.018f, 5, true); m.Rod(man + new Vector3(0f, 1.25f, -0.35f), man + new Vector3(0.16f, 1.05f, -0.95f), 0.018f, 5, true); m.Split = Split;
    }

    void Woods()
    {
        // Real ones near the windows, simpler ones behind them, and the far edge of the wood as pictures
        var taken = new List<Vector2>(); int number = 0; bool Free(float x, float z, float room) { foreach (var t in taken) if ((t - new Vector2(x, z)).LengthSquared() < room * room) return false; taken.Add(new(x, z)); return true; }
        for (int k = 0; k < 900 && number < 58; k++)
        {
            float x = -WX - 4.5f - 44f * R(k, 140), z = -78f + 156f * R(k, 141), p = OnPond(x, z); if (p < 1.5f || MathF.Abs(x - PondX + 4f) < 6f && MathF.Abs(z - PondZ - PondRZ - 8.5f) < 6.5f) continue; float far = -WX - x; if (R(k, 142) > (far < 15f ? 0.22f : 0.75f) || !Free(x, z, far < 15f ? 6f : 3.6f)) continue;
            float tall = 6.5f + 9.5f * R(k, 143) + (far > 25f ? 3f : 0f); if (far < 9f) tall = MathF.Min(tall, 7.5f); Spruce(At(x, z, -0.25f), tall, far < 26f, k); number++;
        }
        for (int k = 0; k < 700; k++) { float x = -WX - 42f - 120f * R(k, 150), z = -230f + 460f * R(k, 151); if (!Free(x, z, 3.2f)) continue; float tall = 11f + 9f * R(k, 152); Card((R(k, 153) < 0.13f ? "birch" : "spruce " + k % 3), At(x, z, -0.4f), tall * 0.5f, tall, -WX - x < 75f ? 2 : 1, k); }
        // The hills are wooded, on this side and behind the town
        for (int k = 0; k < 900; k++) { float a = MathF.Tau * R(k, 160), r = 170f + 165f * MathF.Sqrt(R(k, 161)), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; if (Noise(x / 60f + 9f, z / 60f + 3f, 45) < 0.46f) continue; float tall = 13f + 9f * R(k, 162); Card("spruce " + k % 3, At(x, z, -0.5f), tall * 0.5f, tall, 1, k); }
        // A few at the ends of the hall, for whoever flies there
        for (int k = 0; k < 60; k++) { float x = -60f + 120f * R(k, 170), z = (R(k, 171) < 0.5f ? -1f : 1f) * (WZ + 9f + 60f * R(k, 172)); if (MathF.Abs(x) < 9f || x > ParkFrom - 4f && x < RoadTo + 4f || !Free(x, z, 4f)) continue; if (k < 14) Spruce(At(x, z, -0.25f), 7f + 7f * R(k, 173), false, 700 + k); else Card("spruce " + k % 3, At(x, z, -0.4f), 6f + 2f * R(k, 173), 12f + 4f * R(k, 173), 2, k); }
    }

    /// <summary>A whole tree as crossed pictures of one. "cards": 1 looks at the hall.</summary>
    void Card(string name, Vector3 foot, float wide, float tall, int cards, int seed)
    {
        var uv = art.Leaf(name); m.Split = 0f; float turn = cards == 1 ? MathF.Atan2(-foot.X, foot.Z) + 0.3f * (R(seed, 180) - 0.5f) : R(seed, 181) * MathF.PI, dark = 0.8f + 0.35f * R(seed, 182); if (R(seed, 183) < 0.5f) (uv.X, uv.Z) = (uv.Z, uv.X); On(Mat.Leaf, new(dark, dark, dark, 1f));
        for (int k = 0; k < cards; k++) { float a = turn + k * MathF.PI / cards; var right = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); Model.Corner C(float u, float v) => new(foot + right * ((u - 0.5f) * wide) + Y * (v * tall), Vector3.Normalize(right * ((u - 0.5f) * 1.1f) + Y * 0.75f - Vector3.Normalize(new Vector3(foot.X, 0f, foot.Z)) * 0.35f), new(uv.X + (uv.Z - uv.X) * u, uv.Y + (uv.W - uv.Y) * v)); m.Quad(C(0f, 0f), C(1f, 0f), C(1f, 0.5f), C(0f, 0.5f), -foot); m.Quad(C(0f, 0.5f), C(1f, 0.5f), C(1f, 1f), C(0f, 1f), -foot); }
        m.Split = Split;
    }

    /// <summary>A spruce: its trunk, and branch over branch around it, each bent down by its snow.</summary>
    void Spruce(Vector3 foot, float tall, bool near, int seed)
    {
        m.Split = 0f; On(Mat.Wood, Bark); m.Lathe(foot, Y, [new(tall * 0.0135f + 0.03f, 0f), new(tall * 0.009f + 0.01f, tall * 0.4f), new(0.012f, tall * 0.97f), new(0f, tall)], near ? 8 : 5); int whorls = (int)(tall * (near ? 3.3f : 3.0f)), each = near ? 7 : 6; float reach = tall * (0.195f + 0.05f * R(seed, 190)), bare = 0.6f + 0.5f * R(seed, 191);
        for (int k = 0; k < whorls; k++)
        {
            float t = 1f - MathF.Pow(1f - (k + 0.35f) / whorls, 1.32f), y = bare + (tall - bare) * t, l0 = reach * (0.045f + 0.955f * MathF.Pow(1f - t, 0.88f));
            for (int j = 0; j < each; j++)
            {
                int s = seed * 1000 + k * 10 + j; float a = MathF.Tau * (j + 0.75f * R(s, 1) + 0.37f * k) / each, l = l0 * (0.82f + 0.36f * R(s, 2)), sag = (0.16f + 0.20f * (1f - t)) * (0.7f + 0.6f * R(s, 3)), lift = 0.08f + 0.22f * t + 0.55f * MathF.Pow(t, 6f); int which = R(s, 4) < 0.25f ? 2 : R(s, 4) < 0.65f ? 1 : 0; var uv = art.Leaf("branch " + which); if (R(s, 5) < 0.5f) (uv.Y, uv.W) = (uv.W, uv.Y);
                var o = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); var side = new Vector3(-o.Z, 0f, o.X); float roll = 0.5f * (R(s, 6) - 0.5f), wide = l * 0.44f * (l < 0.8f ? 1.5f : 1.1f), k0 = 0.55f + 0.5f * R(s, 7); Vector3 P(float u) => foot + Y * (y + l * (lift * u - (sag + lift) * u * u)) + o * (l * u); var across = side + Y * roll; int bits = near ? 3 : 2;
                // Darker near the trunk, where little light gets
                Model.Corner C(float u, float v) { var p = P(u) + across * ((v - 0.5f) * wide) - Y * (MathF.Abs(v - 0.5f) * wide * 0.46f); return new(p, Vector3.Normalize(o * (0.35f + 0.5f * u) + Y * 0.9f + side * ((v - 0.5f) * 0.6f)), new(uv.X + (uv.Z - uv.X) * u, uv.Y + (uv.W - uv.Y) * v)); }
                On(Mat.Leaf); for (int b = 0; b < bits; b++) { float u0 = b / (float)bits, u1 = (b + 1f) / bits; Shaded(C(u0, 0f), C(u1, 0f), C(u1, 1f), C(u0, 1f), Y, c => { float r = new Vector2(c.P.X - foot.X, c.P.Z - foot.Z).Length() / MathF.Max(0.1f, l), d = k0 * (0.30f + 0.70f * MathF.Min(1f, r)); return new(d, d, d, 1f); }); }
            }
        }
        m.Split = Split;
    }

    // ---- snow in the air ----

    /// <summary>In front of both long sides. The tint says how bright each is: what falls past a window is lit from inside.</summary>
    void Falling()
    {
        var random = new Random(5); float D() => random.NextSingle();
        for (int k = 0; k < 15000; k++)
        {
            int s = k % 2 == 0 ? -1 : 1; float away = 0.5f + 34f * MathF.Pow(D(), 1.5f), z = -62f + 124f * D(), near = MathF.Exp(-away / 5f); bool window = Hall.Panes.Any(p => z > p.from - 1f && z < p.to + 1f); var c = Vector3.Lerp(new(0.40f, 0.47f, 0.62f), new(0.95f, 0.90f, 0.82f), near * (window ? 0.8f : 0.25f));
            m.Flake(new(s * (WX + away), D() * 15.4f, z), 0.010f + 0.018f * D() * D(), 0.75f + 0.55f * D(), D(), new(c, 1f));
        }
    }
}
