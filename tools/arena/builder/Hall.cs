using System.Numerics;
using Curling;

/// <summary>
/// The game's hangar as a curling club has dressed it: the same frames, windows, doors, lamps and stands at the same
/// places (the game's crowd goes on sitting there), and in it four sheets with carpet around them.
/// </summary>
sealed partial class Hall : Builder
{
    public Hall(Model model, List<Lamp> lamps, Art art) : base(model, lamps, art, Zone.Hall) { }

    const float HX = Plan.HangarX, HZ = Plan.HangarZ, Low = -0.012f, Eaves = Plan.Eaves, Ridge = Plan.Ridge, WX = Plan.WallX, WZ = Plan.WallZ, Bay = 10.425f;
    /// <summary>The big lamps hang in four rows, one in the middle of each bay. The shaders know them too (Curling.hlsl).</summary>
    static readonly Vector4 Blue = Rgb(42, 56, 212);
    const float LampOut = 22.575f, LampIn = 7.575f, LampOutY = 8.13f, LampInY = 10.79f, LampRadius = 1.18f;

    static float Roof(float x) => Ridge - MathF.Abs(x) * (Ridge - Eaves) / HX;
    static float FrameZ(int k) => (k - 5) * Bay;
    static float LampZ(int k) => (k - 4.5f) * Bay;

    public void Build()
    {
        Steps(("ground", Ground), ("sheets", Sheets), ("boards", Boards), ("walls", Shell), ("frames", Frames), ("windows", Windows), ("doors", Doors), ("lamps", Lights), ("rigging", Rigging), ("scoreboards", Scoreboards), ("stands", Stands), ("tables", Tables), ("cameras", Cameras), ("banners", Banners), ("around", Around), ("coffee", Coffee));
    }

    // ---- the floor ----

    void Ground()
    {
        On(Mat.Concrete, Rgb(158, 160, 162));
        foreach (int s in new[] { -1, 1 })
        {
            Floor("floor side", s < 0 ? -HX : WX, -HZ, s < 0 ? -WX : HX, HZ, Low, 5f, 18f, Busy());
            Floor("floor end", -WX, s < 0 ? -HZ : WZ, WX, s < 0 ? -WZ : HZ, Low, 5f, 18f, Busy());
        }
        On(Mat.Carpet, Blue);
        Floor("carpet", -WX, -WZ, WX, WZ, -0.005f, 6f, 20f, from x in new[] { -10.5f, 10.5f } from z in new[] { -1f, 1f } select new Vector4(x - 4.1f, MathF.Min(z * 44.5f, z * 47.6f), x + 4.1f, MathF.Max(z * 44.5f, z * 47.6f)), Enumerable.Range(0, Plan.Sheets).Select(i => new Vector4(Plan.Centre(i) - Plan.HalfSheet, -Plan.End, Plan.Centre(i) + Plan.HalfSheet, Plan.End)).ToArray());
        // Tape over the seams of the carpet, and what is painted on the concrete
        On(Mat.Paint, Rgb(34, 42, 176, 0.5f)); m.Split = 0f;
        foreach (float z in new[] { -42.6f, 42.6f }) m.Flat(new(-WX, -0.0035f, z - 0.03f), new(WX, -0.0035f, z - 0.03f), new(WX, -0.0035f, z + 0.03f), new(-WX, -0.0035f, z + 0.03f), Y);
        m.Split = Split; On(Mat.Paint, Rgb(228, 186, 40, 0.6f)); foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { WX + 0.9f, WX + 2.9f }) m.Flat(new(s * x - 0.05f, Low + 0.002f, -HZ + 0.9f), new(s * x + 0.05f, Low + 0.002f, -HZ + 0.9f), new(s * x + 0.05f, Low + 0.002f, HZ - 0.9f), new(s * x - 0.05f, Low + 0.002f, HZ - 0.9f), Y);
        foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -36f, 0f, 36f }) Painted("mind", new(s * (WX + 1.9f), Low + 0.003f, z), -Z * s, X * -s, 0.42f, Rgb(228, 186, 40, 1f), 0.52f);
    }

    /// <summary>Where things stand on the concrete: x0, z0, x1, z1. Two corners across from each other are alike.</summary>
    static IEnumerable<Vector4> Busy()
    {
        Vector4[] both = [new(26.4f, 37.6f, 30.2f, 41.5f), new(26.4f, 32.9f, 27.7f, 37.6f), new(29.3f, 33f, 32.1f, 34.6f), new(32f, 35.1f, 33.3f, 36.1f), new(29f, 46.6f, 31.6f, 51.4f), new(25.2f, 46.7f, 28.98f, 51.95f), new(24.3f, 24.4f, 25.2f, 26.7f), new(-24.3f, 50.6f, -20.9f, 52f), new(21f, 51.6f, 24.2f, 52.5f), new(24.6f, 12.2f, 27.4f, 14.6f), new(-20.4f, 51.4f, -18.2f, 52.5f), new(18.2f, 51.4f, 20.4f, 52.5f), .. new[] { -30f, -8f, 21f, 41f }.Select(z => new Vector4(24.5f, z - 0.5f, 25.4f, z + 0.5f))];
        Vector4[] here = [new(30.3f, 43.4f, 32.1f, 46.59f), new(16.2f, 49f, 18.6f, 51.39f)], there = [new(28.4f, 41.9f, 33.7f, 46.59f)]; static Vector4 Around(Vector4 o) => new(-o.Z, -o.W, -o.X, -o.Y); return both.Concat(here).Concat(both.Concat(there).Select(Around));
    }

    static readonly string[] Logos = ["hogline", "sweep", "lastrock", "pebble", "extra", "hurry"];
    static readonly float[] LogoWidth = [5.0f, 5.0f, 5.0f, 4.0f, 4.4f, 4.2f];

    void Sheets()
    {
        for (int i = 0; i < Plan.Sheets; i++)
        {
            float c = Plan.Centre(i), h = Plan.HalfSheet, e = Plan.End;
            On(Mat.Ice); Clad("ice", new(c - h, 0f, -e), X * (2f * h), Z * (2f * e), 6f); var ice = m.Charts[^1];
            // Prints lie in the ice's own light. Whoever throws from an end reads those of that half
            void Frozen(string name, float x, float z, float w, Vector3 right, Vector3 up) { On(Mat.Frozen); m.Chart = ice; float high = w / art.FrozenAspect(name); var at = new Vector3(c + x, 0.0012f, z); m.Picture(at - right * (w / 2f) - up * (high / 2f), right * w, up * high, art.Frozen(name)); m.Chart = null; }
            Frozen("badge", 0f, 0f, 4.4f, X, Z);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 up = Z * -s, right = X * -s; int at = i * 2 + (s > 0 ? 3 : 0);
                foreach (var (z, k, size) in new[] { (6.9f, 1, 1f), (11.4f, 0, 1f), (16.0f, 2, 1f), (23.2f, 3, 0.8f) }) { int logo = k == 0 ? 0 : 1 + (at + k) % 5; Frozen(Logos[logo], 0f, s * z, LogoWidth[logo] * size, right, up); }
                Frozen(Plan.Letter(i).ToString(), -2.7f * -s, s * 35.2f, 0.95f, right, up);
                Hack(new(c, 0f, s * Plan.Hack), s); Bumper(i, s);
            }
            On(Mat.Rubber, Rgb(30, 32, 36)); foreach (int s in new[] { -1, 1 }) m.Box(new(c + s * h, -0.01f, -e), new(c + s * (h + 0.045f), 0.008f, e), 0.004f, Model.Side.Top | Model.Side.Left | Model.Side.Right);
        }
    }

    /// <summary>The two rubber feet a thrower pushes off from. s: which end.</summary>
    void Hack(Vector3 at, int s)
    {
        m.Split = 0f; On(Mat.Rubber, Rgb(24, 25, 27));
        foreach (int side in new[] { -1, 1 })
        {
            float x0 = at.X + side * 0.16f - 0.085f, x1 = x0 + 0.17f; Vector2[] outline = [new(-0.2f, 0f), new(-0.2f, 0.01f), new(-0.02f, 0.022f), new(0.10f, 0.075f), new(0.15f, 0.085f), new(0.17f, 0.07f), new(0.18f, 0f)];
            m.Extrude(new(x0, 0f, at.Z), new(x1, 0f, at.Z), Z * s, Y, outline); foreach (float x in new[] { x0, x1 }) m.Fill(Outline.Of(outline), p => new(x, p.Y, at.Z + s * p.X), X * (x == x0 ? -1f : 1f));
            for (int k = 0; k < 5; k++) { float t = -0.005f + k * 0.022f, y = 0.022f + (0.053f) * (t + 0.02f) / 0.12f; m.Box(new(x0 + 0.012f, y - 0.004f, at.Z + s * t - 0.004f), new(x1 - 0.012f, y + 0.005f, at.Z + s * t + 0.004f)); }
        }
        On(Mat.Steel, Plated); m.Box(new(at.X - 0.075f, 0f, at.Z - 0.06f), new(at.X + 0.075f, 0.012f, at.Z + 0.06f), 0.004f); m.Split = Split;
    }

    /// <summary>The foam at the end of a sheet, with the sheet's letter.</summary>
    void Bumper(int sheet, int s)
    {
        float c = Plan.Centre(sheet), z = s * Plan.End; On(Mat.Paint, Rgb(240, 242, 245, 0.7f)); int parts = 4; float w = 2f * Plan.HalfSheet / parts;
        for (int k = 0; k < parts; k++) m.Box(new(c - Plan.HalfSheet + k * w + 0.006f, 0f, z), new(c - Plan.HalfSheet + (k + 1) * w - 0.006f, 0.21f, z + s * 0.15f), 0.022f);
        On(Mat.Paint, Royal); m.Box(new(c - Plan.HalfSheet, 0.0f, z + s * 0.15f), new(c + Plan.HalfSheet, 0.17f, z + s * 0.165f)); On(Mat.Rubber, Black); m.Box(new(c - Plan.HalfSheet, 0f, z - s * 0.004f), new(c + Plan.HalfSheet, 0.02f, z));
        foreach (int f in new[] { -1, 1 }) { var right = f * s > 0 ? -X : X; var at = new Vector3(c, 0.105f, f > 0 ? z + s * 0.167f : z - s * 0.0015f); if (f > 0) { Painted("sheet", at - right * 0.17f, right, Y, 0.075f, White); Painted(Plan.Letter(sheet).ToString(), at + right * 0.21f, right, Y, 0.085f, White); } else { Painted("sheet", at - right * 0.2f, right, Y, 0.08f, Navy); Painted(Plan.Letter(sheet).ToString(), at + right * 0.22f, right, Y, 0.1f, Crimson); } }
    }

    // ---- the boards around it all ----

    static readonly string[] Ads = ["ad bonspiel", "ad sweep", "ad hogline", "ad lastrock", "ad northern", "ad pebble", "ad extra", "ad hurry"];

    void Boards()
    {
        // From inside: along the wall to the right
        void Wall(Vector3 from, Vector3 right, float length, int ads, int first, float gate)
        {
            var n = Vector3.Normalize(Vector3.Cross(Y, right)); const float thick = 0.09f, high = Plan.WallHeight; Vector3 At(float a, float y, float d) => from + right * a + Y * y + n * d;
            void Bar(float a0, float a1, float y0, float y1, float d0, float d1, float bevel = 0f) => m.Oriented(At((a0 + a1) / 2f, (y0 + y1) / 2f, (d0 + d1) / 2f), right, Y, n, new((a1 - a0) / 2f, (y1 - y0) / 2f, (d1 - d0) / 2f), bevel);
            On(Mat.Paint, Rgb(236, 239, 243, 0.95f)); Bar(0f, length, 0.12f, high - 0.05f, -thick, 0f); On(Mat.Paint, Rgb(24, 54, 176, 1.1f)); Bar(0f, length, 0f, 0.13f, -thick - 0.004f, 0.008f, 0.004f); Bar(0f, length, high - 0.055f, high, -thick - 0.02f, 0.02f, 0.012f);
            float pitch = length / ads, h = 0.80f, w = h * art.PrintAspect("ad sweep"); m.Split = 0.9f;
            for (int k = 0; k < ads; k++)
            {
                float a = (k + 0.5f) * pitch; bool door = gate > 0f && MathF.Abs(a - length / 2f) < gate / 2f + 0.5f;
                if (!door) Print(Ads[(first + k) % Ads.Length], At(a, 0.565f, 0.003f), right, Y, h, 0f, MathF.Min(w, pitch - 0.08f));
                On(Mat.Steel, Plated); if (k > 0) Bar(k * pitch - 0.012f, k * pitch + 0.012f, 0.13f, high - 0.055f, 0f, 0.006f);
            }
            m.Split = Split;
            // Behind: posts and struts
            for (int k = 0; k <= ads * 2; k++) { float a = Math.Clamp(k * pitch / 2f, 0.03f, length - 0.03f); On(Mat.Steel, Plated); Bar(a - 0.025f, a + 0.025f, 0f, high - 0.06f, -thick - 0.05f, -thick); m.Beam(At(a, 0.75f, -thick - 0.04f), At(a, 0.02f, -thick - 0.52f), 0.035f, 0.035f); Bar(a - 0.04f, a + 0.04f, Low, 0.014f, -thick - 0.6f, -thick); }
            On(Mat.Steel, Plated); Bar(0f, length, 0.48f, 0.53f, -thick - 0.04f, -thick);
            if (gate <= 0f) return;
            // A gate in the middle: its leaf, hinges, a latch
            float g0 = length / 2f - gate / 2f, g1 = g0 + gate; On(Mat.Steel, Alu); foreach (float a in new[] { g0, g1 }) Bar(a - 0.03f, a + 0.03f, 0f, high + 0.03f, -thick - 0.03f, 0.014f, 0.008f); foreach (float y in new[] { 0.25f, 0.8f }) Bar(g0, g0 + 0.3f, y - 0.03f, y + 0.03f, 0f, 0.016f, 0.004f); Bar(g1 - 0.24f, g1 - 0.06f, 0.6f, 0.65f, 0f, 0.03f, 0.008f);
            Painted("gate", At(length / 2f, 0.58f, 0.004f), right, Y, 0.3f, Rgb(24, 54, 176, 1f));
        }
        Wall(new(-WX, 0f, -WZ), Z, 2f * WZ, 22, 0, 0f); Wall(new(WX, 0f, WZ), -Z, 2f * WZ, 22, 3, 0f);
        Wall(new(-WX, 0f, WZ), X, 2f * WX, 11, 5, 3f); Wall(new(WX, 0f, -WZ), -X, 2f * WX, 11, 1, 3f);
    }

    // ---- the building ----

    /// <summary>The windows, from where to where along both side walls, and how high.</summary>
    public static readonly (float from, float to)[] Panes = [(-42f, -21f), (-10.5f, 10.5f), (21f, 42f)];
    public const float PaneLow = 4.31f, PaneHigh = 6.11f; const float DoorX = 4.575f, DoorY = 6.11f, Split1 = 2.45f;

    void Shell()
    {
        var upper = Rgb(158, 163, 169); var lower = Rgb(98, 104, 112);
        foreach (int s in new[] { -1, 1 })
        {
            var right = Z * -s; Vector3 corner = new(s * HX, Low, s * HZ);
            On(Mat.Corrugated, lower); Clad("wall low", corner, right * (2f * HZ), Y * (Split1 - Low), 3f);
            On(Mat.Corrugated, upper); Clad("wall", new(s * HX, Split1, s * HZ), right * (2f * HZ), Y * (Eaves - Split1), 3f, Panes.Select(p => new Vector4(HZ + p.from, PaneLow - Split1, HZ + p.to, PaneHigh - Split1)).ToArray());
            On(Mat.Corrugated, Rgb(150, 154, 160)); var slope = new Vector3(-s * HX, Ridge - Eaves, 0f); Clad("roof", new(s * HX, Eaves, s * HZ), right * (2f * HZ), slope, 2.5f);
            // The end walls, and the gables above them
            right = X * s; corner = new(-s * HX, Low, s * HZ); Vector4 door = new(HX - DoorX, 0f, HX + DoorX, DoorY - Low);
            On(Mat.Corrugated, lower); Clad("end low", corner, right * (2f * HX), Y * (Split1 - Low), 3f, door);
            On(Mat.Corrugated, upper); Clad("end", new(-s * HX, Split1, s * HZ), right * (2f * HX), Y * (Eaves - Split1), 3f, door with { Y = 0f, W = DoorY - Split1 });
            var a = new Vector3(-s * HX, Eaves, s * HZ); m.Chart = m.NewChart("gable", a, right * (2f * HX), Y * (Ridge - Eaves), Z * -s, 3f); float tile = 1f / Model.Tile[Mat.Corrugated];
            m.Three(new(a, Z * -s, default), new(a + right * (2f * HX), Z * -s, new(2f * HX * tile, 0f)), new(a + right * HX + Y * (Ridge - Eaves), Z * -s, new(HX * tile, (Ridge - Eaves) * tile)), Z * -s); m.Chart = null;
            // Folded steel over the seam, along the eaves, and at the foot
            On(Mat.Paint, Rgb(120, 126, 134)); m.Box(new(s * HX, Split1 - 0.05f, -HZ), new(s * (HX - 0.045f), Split1 + 0.05f, HZ), 0.01f); m.Box(new(s * HX, Eaves - 0.24f, -HZ), new(s * (HX - 0.05f), Eaves - 0.02f, HZ), 0.01f);
            foreach (int k in new[] { -1, 1 }) m.Box(new(k * DoorX, Split1 - 0.05f, s * HZ), new(k * HX, Split1 + 0.05f, s * (HZ - 0.045f)), 0.01f);
            On(Mat.Concrete, Rgb(128, 130, 132)); m.Box(new(s * HX, Low, -HZ), new(s * (HX - 0.12f), 0.32f, HZ), 0.015f); foreach (int k in new[] { -1, 1 }) m.Box(new(k * DoorX, Low, s * HZ), new(k * HX, 0.32f, s * (HZ - 0.12f)), 0.015f);
        }
        // What the roof is screwed to under its ridge
        On(Mat.Paint, Rgb(120, 126, 134)); m.Extrude(new(0f, Ridge - 0.005f, -HZ), new(0f, Ridge - 0.005f, HZ), X, Y, [new(-0.32f, -0.06f), new(0f, -0.004f), new(0.32f, -0.06f), new(0.32f, -0.075f), new(0f, -0.02f), new(-0.32f, -0.075f)]);
    }

    void Frames()
    {
        const float depth = 0.70f, wide = 0.46f, flange = 0.04f, web = 0.03f;
        for (int k = 0; k <= 10; k++)
        {
            float z = Math.Clamp(FrameZ(k), -HZ + 0.27f, HZ - 0.27f);
            foreach (int s in new[] { -1, 1 })
            {
                float cx = s * (HX - 0.03f - depth / 2f); On(Mat.Paint, Iron); Section(new(cx, 0.36f, z), new(cx, Roof(HX - 0.4f) - 0.12f, z), X * s, depth, wide, flange, web);
                Vector3 knee = new(s * (HX - 0.06f), Roof(HX - 0.06f) - 0.05f - depth / 2f, z), top = new(0f, Ridge - 0.09f - depth / 2f, z); Section(knee, top, Vector3.Normalize(new(s * (Ridge - Eaves), HX, 0f)), depth, wide, flange, web);
                // The knee: a web in the corner with a flange along it, and stiffeners where the forces turn
                float x1 = HX - 0.03f - depth, y1 = 4.75f, x2 = HX - 3.3f, y2 = Roof(x2) - 0.09f - depth, yk = Roof(x1) - 0.09f - depth + 0.03f; Vector2[] corner = [new(x1, y1), new(x1, yk), new(x2, y2)];
                foreach (int f in new[] { -1, 1 }) m.Three(new(new(s * corner[0].X, corner[0].Y, z + f * web / 2f), Z * f, new(0f, 0f)), new(new(s * corner[1].X, corner[1].Y, z + f * web / 2f), Z * f, new(0f, 1f)), new(new(s * corner[2].X, corner[2].Y, z + f * web / 2f), Z * f, new(1f, 1f)), Z * f);
                var a = new Vector3(s * x1, y1, z); var b = new Vector3(s * x2, y2, z); m.Beam(a, b, wide, flange); var away = Vector3.Normalize(new(-s, 0.25f, 0f));
                foreach (float y in new[] { 4.72f, 6.1f }) foreach (int f in new[] { -1, 1 }) m.Box(new(cx - depth / 2f + flange, y - 0.012f, z + f * web / 2f), new(cx + depth / 2f - flange, y + 0.012f, z + f * wide / 2f));
                Plate(new(s * (HX - 0.03f - depth - 0.012f), 4.45f, z), Z * s, Y, wide * 0.86f, 0.42f, 0.024f, 2, 3); _ = away;
                // The foot stands on a block, held by four bolts
                On(Mat.Concrete, Rgb(150, 152, 154)); m.Box(new(s * HX, Low, z - 0.42f), new(s * (HX - 0.98f), 0.33f, z + 0.42f), 0.02f); On(Mat.Paint, Iron); m.Box(new(s * (HX - 0.02f), 0.33f, z - 0.32f), new(s * (HX - 0.86f), 0.365f, z + 0.32f), 0.006f);
                On(Mat.Steel, Plated); m.Split = 0f; foreach (int f in new[] { -1, 1 }) foreach (float x in new[] { HX - 0.16f, HX - 0.72f }) { m.Rod(new(s * x, 0.36f, z + f * 0.26f), new(s * x, 0.45f, z + f * 0.26f), 0.018f, 6, true); m.Rod(new(s * x, 0.365f, z + f * 0.26f), new(s * x, 0.395f, z + f * 0.26f), 0.034f, 6, true); } m.Split = Split;
            }
            // Where the two halves meet under the ridge
            On(Mat.Paint, Iron); foreach (int s in new[] { -1, 1 }) { m.Box(new(s * 0.002f, Ridge - 0.1f - depth * 1.02f, z - wide / 2f), new(s * 0.03f, Ridge - 0.12f, z + wide / 2f)); for (int j = 0; j < 4; j++) foreach (int f in new[] { -1, 1 }) m.Lathe(new(s * 0.03f, Ridge - 0.25f - j * 0.16f, z + f * 0.13f), X * s, [new(0.026f, 0f), new(0.026f, 0.02f), new(0f, 0.022f)], 6); }
        }
        // Purlins, from end to end, and rods between them that keep them from sagging
        On(Mat.Paint, Rgb(84, 88, 94, 0.9f)); foreach (float x in new[] { -30f, -22.5f, -15f, -7.5f, 7.5f, 15f, 22.5f, 30f }) { float y = Roof(x) - 0.02f; var up = Vector3.Normalize(new(MathF.Sign(x) * (Ridge - Eaves), HX, 0f)); var side = Vector3.Cross(up, Z); m.Extrude(new(x, y, -HZ), new(x, y, HZ), side, up, [new(-0.06f, 0f), new(-0.06f, -0.16f), new(0.03f, -0.16f), new(0.03f, -0.148f), new(-0.048f, -0.148f), new(-0.048f, 0f)]); }
        // Girts and posts of the end walls, and the ties that cross in every other bay
        foreach (int s in new[] { -1, 1 })
        {
            float z0 = s * (HZ - 0.02f), z1 = s * (HZ - 0.16f); On(Mat.Paint, Iron); m.Box(new(-HX, DoorY + 0.0f, z0), new(HX, DoorY + 0.13f, z1), 0.008f);
            foreach (float x in new[] { -15.24f, -DoorX - 0.1f, DoorX + 0.1f, 15.24f }) m.Box(new(x - 0.075f, Low, z0), new(x + 0.075f, Roof(x) - 0.75f, z1), 0.008f); m.Box(new(-0.075f, DoorY + 0.13f, z0), new(0.075f, Ridge - 0.8f, z1), 0.008f);
            foreach (int k in new[] { 0, 3, 6, 9 })
            {
                float a = FrameZ(k) + 0.24f, b = FrameZ(k + 1) - 0.24f, x = s * (HX - 0.13f); if (k == 0) a = -HZ + 0.6f; if (k == 9) b = HZ - 0.6f; On(Mat.Steel, Plated);
                foreach (var (y0, y1) in new[] { (0.5f, 6.75f), (6.75f, 0.5f) }) { var p = new Vector3(x + (y0 > y1 ? s * 0.03f : 0f), y0, a); var q = new Vector3(p.X, y1, b); m.Rod(p, q, 0.02f, 6); var mid = Vector3.Lerp(p, q, 0.36f); var d = Vector3.Normalize(q - p); m.Rod(mid - d * 0.14f, mid + d * 0.14f, 0.036f, 6, true); }
            }
        }
    }

    /// <summary>Openings through the wall. Steel frames with eight fields each: a pane that doesn't open, and a vent above it that tilts in.</summary>
    void Windows()
    {
        int number = 0;
        foreach (int s in new[] { -1, 1 }) foreach (var (from, to) in Panes)
        {
            float x = s * HX, mid = (from + to) / 2f, length = to - from, hl = length / 2f; const float deep = Outside.Wall; var n = X * -s; var right = Z * -s; Vector3 At(float a, float y, float d) => new(x - s * d, y, mid + right.Z * a);
            On(Mat.Paint, Rgb(200, 204, 208)); m.Flat(At(-hl, PaneLow, 0f), At(hl, PaneLow, 0f), At(hl, PaneLow, -deep), At(-hl, PaneLow, -deep), Y); m.Flat(At(-hl, PaneHigh, 0f), At(hl, PaneHigh, 0f), At(hl, PaneHigh, -deep), At(-hl, PaneHigh, -deep), -Y); foreach (int e in new[] { -1, 1 }) m.Flat(At(e * hl, PaneLow, 0f), At(e * hl, PaneHigh, 0f), At(e * hl, PaneHigh, -deep), At(e * hl, PaneLow, -deep), right * -e);
            void Bar(float a0, float a1, float y0, float y1, float d0, float d1, float bevel = 0.006f) => m.Oriented(At((a0 + a1) / 2f, (y0 + y1) / 2f, (d0 + d1) / 2f), right, Y, n, new((a1 - a0) / 2f, (y1 - y0) / 2f, (d1 - d0) / 2f), bevel);
            void Pane(Vector3 centre, Vector3 up, Vector3 face, float hw, float hh)
            {
                On(Mat.Glass, new Vector4(hw / 2f, hh / 2f, R(number++, 300), 2f)); m.Split = 0f; Model.Corner C(float a, float b) => new(centre + right * (a * hw) + up * (b * hh), face, new(a * hw, b * hh)); m.Quad(C(-1f, -1f), C(1f, -1f), C(1f, 1f), C(-1f, 1f), face); m.Split = Split;
            }
            var steel = Rgb(52, 55, 60); On(Mat.Paint, steel); const float back = -0.155f, front = -0.045f, glass = -0.10f, cross = PaneLow + 1.205f;
            // Around the hole a frame with a lip on the wall; a sill inside, and one outside that lets the water off
            Bar(-hl - 0.07f, hl + 0.07f, PaneHigh, PaneHigh + 0.07f, 0f, 0.022f); foreach (int e in new[] { -1, 1 }) Bar(MathF.Min(e * hl, e * (hl + 0.07f)), MathF.Max(e * hl, e * (hl + 0.07f)), PaneLow, PaneHigh, 0f, 0.022f); Bar(-hl - 0.09f, hl + 0.09f, PaneLow - 0.012f, PaneLow + 0.012f, -0.05f, 0.13f); Bar(-hl - 0.09f, hl + 0.09f, PaneLow - 0.055f, PaneLow - 0.01f, 0.112f, 0.13f);
            m.Flat(At(-hl, PaneLow + 0.035f, back), At(hl, PaneLow + 0.035f, back), At(hl, PaneLow - 0.01f, -deep - 0.07f), At(-hl, PaneLow - 0.01f, -deep - 0.07f), Y); Bar(-hl, hl, PaneLow - 0.05f, PaneLow - 0.01f, -deep - 0.075f, -deep - 0.065f, 0f);
            Bar(-hl, hl, PaneHigh - 0.055f, PaneHigh, back, front); Bar(-hl, hl, PaneLow, PaneLow + 0.055f, back, front); foreach (int e in new[] { -1, 1 }) Bar(MathF.Min(e * hl, e * (hl - 0.055f)), MathF.Max(e * hl, e * (hl - 0.055f)), PaneLow + 0.055f, PaneHigh - 0.055f, back, front);
            for (int k = 1; k < 8; k++) { float a = -hl + length * k / 8f; Bar(a - 0.036f, a + 0.036f, PaneLow + 0.055f, PaneHigh - 0.055f, back, front); Bar(a - 0.012f, a + 0.012f, PaneLow + 0.055f, PaneHigh - 0.055f, front, front + 0.028f, 0.004f); }
            for (int k = 0; k < 8; k++)
            {
                float a0 = -hl + length * k / 8f + (k == 0 ? 0.055f : 0.036f), a1 = -hl + length * (k + 1) / 8f - (k == 7 ? 0.055f : 0.036f), a = (a0 + a1) / 2f, w = (a1 - a0) / 2f; On(Mat.Paint, steel); Bar(a0, a1, cross - 0.03f, cross + 0.03f, back, front);
                // Below: rubber around the pane, and the strips that hold it
                float y0 = PaneLow + 0.055f, y1 = cross - 0.03f; void Around(Vector3 centre, Vector3 up, Vector3 face, float hw, float hh, float thick, float d0, float d1) { float dm = (d0 + d1) / 2f, dh = (d1 - d0) / 2f; foreach (int e in new[] { -1, 1 }) { m.Oriented(centre + up * (e * (hh - thick / 2f)) + face * dm, right, up, face, new(hw, thick / 2f, dh)); m.Oriented(centre + right * (e * (hw - thick / 2f)) + face * dm, right, up, face, new(thick / 2f, hh - thick, dh)); } }
                m.Split = 0f; var centre = At(a, (y0 + y1) / 2f, glass); Around(centre, Y, n, w, (y1 - y0) / 2f, 0.022f, 0.012f, 0.032f); On(Mat.Rubber, Black); Around(centre, Y, n, w, (y1 - y0) / 2f, 0.030f, -0.012f, 0.012f); m.Split = Split; Pane(centre, Y, n, w - 0.006f, (y1 - y0) / 2f - 0.006f);
                // Above: the vent on its hinges, a handle at its top, arms that keep it from falling in. Two or three stand open
                float open = R(number, 301) < 0.07f ? 0.24f : 0f, yh = cross + 0.032f, high = PaneHigh - 0.058f - yh; var hinge = At(a, yh, -0.095f); var upward = Y * MathF.Cos(open) + n * MathF.Sin(open); var inward = n * MathF.Cos(open) - Y * MathF.Sin(open); var middle = hinge + upward * (high / 2f) + inward * 0.012f; m.Split = 0f;
                On(Mat.Paint, Rgb(62, 65, 71)); Around(middle, upward, inward, w - 0.004f, high / 2f, 0.042f, -0.03f, 0.052f); On(Mat.Rubber, Black); Around(middle, upward, inward, w - 0.046f, high / 2f - 0.042f, 0.008f, -0.010f, 0.014f); On(Mat.Steel, Alu); foreach (float h in new[] { -0.72f, 0.72f }) m.Rod(hinge + right * (h * w - 0.045f) + n * 0.062f, hinge + right * (h * w + 0.045f) + n * 0.062f, 0.009f, 7, true);
                var grip = middle + upward * (high / 2f - 0.021f) + inward * 0.052f; m.Oriented(grip + inward * 0.004f, right, upward, inward, new(0.045f, 0.014f, 0.004f), 0.002f); m.Rod(grip + inward * 0.004f, grip + inward * 0.030f, 0.008f, 7); m.Oriented(grip + inward * 0.034f + right * (open > 0f ? 0.0f : 0.045f) - upward * (open > 0f ? 0.045f : 0f), open > 0f ? upward : right, open > 0f ? right : upward, inward, new(0.055f, 0.009f, 0.006f), 0.004f);
                foreach (int e in new[] { -1, 1 }) { var arm = hinge + right * (e * (w - 0.012f)) + n * 0.02f; m.Beam(arm + Y * (high - 0.10f), middle + right * (e * (w - 0.012f)) + upward * (high * 0.12f) + inward * 0.03f, 0.012f, 0.003f, 0f, false); }
                m.Split = Split; Pane(middle, upward, inward, w - 0.048f, high / 2f - 0.044f);
            }
        }
        // The hangar was a rink once
        On(Mat.Rubber, Black); m.Split = 0f; m.Lathe(new(HX - 0.045f, PaneLow + 0.012f, 7.15f), Y, [new(0.073f, 0f), new(0.076f, 0.004f), new(0.076f, 0.021f), new(0.073f, 0.0254f), new(0f, 0.0254f)], 22); m.Split = Split;
    }

    void Doors()
    {
        foreach (int s in new[] { -1, 1 })
        {
            // A roller shutter: slats, its rails, the box it rolls up into
            var n = Z * -s; var right = X * s; float z = s * (HZ + 0.1f); Vector3 At(float a, float y, float d) => new Vector3(0f, y, z) + right * a + n * d;
            On(Mat.Corrugated, Rgb(168, 160, 142)); m.Chart = m.NewChart("shutter", At(-DoorX, Low, 0f), right * (2f * DoorX), Y * (DoorY - Low), n, 4f); float t = 1f / Model.Tile[Mat.Corrugated];
            Model.Corner C(float a, float y) => new(At(a, y, 0f), n, new Vector2(y * 1.9f, a * 0.35f) * t); m.Quad(C(-DoorX, Low), C(DoorX, Low), C(DoorX, DoorY), C(-DoorX, DoorY), n); m.Chart = null;
            void Bar(float a0, float a1, float y0, float y1, float d0, float d1, float bevel = 0.008f) => m.Oriented(At((a0 + a1) / 2f, (y0 + y1) / 2f, (d0 + d1) / 2f), right, Y, n, new((a1 - a0) / 2f, (y1 - y0) / 2f, (d1 - d0) / 2f), bevel);
            On(Mat.Steel, Plated); foreach (int e in new[] { -1, 1 }) Bar(MathF.Min(e * (DoorX - 0.1f), e * (DoorX + 0.02f)), MathF.Max(e * (DoorX - 0.1f), e * (DoorX + 0.02f)), Low, DoorY, 0f, 0.24f); Bar(-DoorX + 0.1f, DoorX - 0.1f, Low + 0.02f, 0.16f, 0f, 0.07f); Bar(-DoorX, DoorX, DoorY - 0.01f, DoorY + 0.06f, -0.03f, 0.14f); Bar(-DoorX - 0.05f, DoorX + 0.05f, Low - 0.03f, Low + 0.006f, -0.03f, 0.13f, 0f); On(Mat.Rubber, Black); Bar(-DoorX + 0.1f, DoorX - 0.1f, Low, 0.03f, 0f, 0.06f);
            On(Mat.Paint, Rgb(150, 154, 160)); Bar(-DoorX - 0.15f, DoorX + 0.15f, DoorY - 0.12f, DoorY + 0.5f, 0.1f, 0.72f, 0.03f); On(Mat.Paint, Rgb(40, 74, 150)); Bar(DoorX + 0.15f, DoorX + 0.62f, DoorY - 0.02f, DoorY + 0.36f, 0.16f, 0.6f, 0.03f);
            for (int k = 0; k < 9; k++) foreach (int e in new[] { -1, 1 }) { On(Mat.Paint, k % 2 == 0 ? Yellow : Black); float a = e * (DoorX + 0.1f); Bar(a - 0.082f, a + 0.082f, Low + k * 0.19f, Low + (k + 1) * 0.19f, 0.27f, 0.285f, 0f); }
        }
    }

    // ---- what counts ----

    void Scoreboards()
    {
        // In the middle: four faces under a white head, on cables from the ridge
        const float low = 7.05f, high = 9.35f, hx = 2.72f, hz = 1.75f; On(Mat.Paint, Rgb(20, 21, 24, 0.8f)); m.Box(new(-hx, low, -hz), new(hx, high, hz), 0.03f); On(Mat.Paint, Rgb(38, 40, 45)); m.Box(new(-hx - 0.09f, high, -hz - 0.09f), new(hx + 0.09f, high + 0.82f, hz + 0.09f), 0.03f); m.Box(new(-hx - 0.12f, low - 0.5f, -hz - 0.12f), new(hx + 0.12f, low, hz + 0.12f), 0.03f);
        On(Mat.Steel, Alu); foreach (float y in new[] { high, low }) { foreach (int s in new[] { -1, 1 }) { m.Box(new(-hx - 0.13f, y - 0.02f, s * (hz + 0.10f)), new(hx + 0.13f, y + 0.02f, s * (hz + 0.135f)), 0.006f); m.Box(new(s * (hx + 0.10f), y - 0.02f, -hz - 0.13f), new(s * (hx + 0.135f), y + 0.02f, hz + 0.13f), 0.006f); } }
        int number = 0;
        foreach (var (n, half, off) in new[] { (Z, hx, hz), (-Z, hx, hz), (X, hz, hx), (-X, hz, hx) })
        {
            var right = Right(n); Vector3 At(float a, float y, float d) => right * a + Y * y + n * (off + d); float hw = MathF.Min(2f * half * 0.98f, 0.72f * art.PrintAspect("header")); Print("header", At(0f, high + 0.41f, 0.093f), right, Y, hw / art.PrintAspect("header"), 0.98f); float bw = 2f * half + 0.1f; Print("band", At(0f, low - 0.25f, 0.123f), right, Y, bw / art.PrintAspect("band"), 0.9f);
            On(Mat.Steel, Dark); foreach (int e in new[] { -1, 1 }) m.Oriented(At(e * (half - 0.03f), (low + high) / 2f, 0.012f), right, Y, n, new(0.03f, (high - low) / 2f, 0.012f)); foreach (float y in new[] { low + 0.03f, high - 0.05f }) m.Oriented(At(0f, y, 0.012f), right, Y, n, new(half, 0.03f, 0.012f)); m.Places.Add(($"board {number++}", At(0f, (low + high) / 2f, 0.006f), n, new(2f * half - 0.16f, high - low - 0.18f, 0f, 0f))); lamps.Add(Lamp.Panel(zone, At(0f, high + 0.41f, 0.14f), right * (half * 0.9f), Vector3.Cross(n, right) * 0.33f, L(Bright, 0.9f)));
        }
        On(Mat.Steel, Rgb(70, 73, 78, 0.8f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { m.Rod(new(a * (hx - 0.25f), high + 0.8f, b * (hz - 0.25f)), new(a * 1.0f, Roof(1f) - 0.85f, b * (hz - 0.25f)), 0.014f, 5); m.Lathe(new(a * (hx - 0.25f), high + 0.82f, b * (hz - 0.25f)), Y, [new(0.06f, 0f), new(0.06f, 0.05f), new(0f, 0.07f)], 8); }
        foreach (int b in new[] { -1, 1 }) Truss(new(-1.4f, Roof(1f) - 0.95f, b * (hz - 0.25f)), new(1.4f, Roof(1f) - 0.95f, b * (hz - 0.25f)), Y, 0.22f, 0.4f, 0.016f); On(Mat.Paint, Iron); foreach (int a in new[] { -1, 1 }) m.Rod(new(a * 1.2f, Roof(1f) - 0.9f, -hz), new(a * 1.2f, Roof(1f) - 0.9f, hz), 0.03f, 8, true); On(Mat.Rubber, Black); m.Tube([new(0.4f, high + 0.8f, 0.3f), new(0.7f, 11.2f, 0.7f), new(0.2f, 12.2f, 0.3f)], 0.03f, 6);
        // And one over the door at each end, where throwers look
        foreach (int s in new[] { -1, 1 })
        {
            var n = Z * -s; var right = Right(n); const float w = 9.2f, y0 = 7.05f, y1 = 8.95f; Vector3 At(float a, float y, float d) => new Vector3(0f, y, s * (HZ - 0.2f)) + right * a + n * d; void Bar(float a0, float a1, float b0, float b1, float d0, float d1, float bevel = 0.01f) => m.Oriented(At((a0 + a1) / 2f, (b0 + b1) / 2f, (d0 + d1) / 2f), right, Y, n, new((a1 - a0) / 2f, (b1 - b0) / 2f, (d1 - d0) / 2f), bevel);
            On(Mat.Paint, Rgb(18, 19, 22, 0.8f)); Bar(-w / 2f, w / 2f, y0, y1, 0f, 0.16f); On(Mat.Steel, Alu); Bar(-w / 2f - 0.05f, w / 2f + 0.05f, y1, y1 + 0.06f, -0.02f, 0.2f); Bar(-w / 2f - 0.05f, w / 2f + 0.05f, y0 - 0.06f, y0, -0.02f, 0.2f); foreach (int e in new[] { -1, 1 }) Bar(e * (w / 2f + 0.025f) - 0.03f, e * (w / 2f + 0.025f) + 0.03f, y0, y1, -0.02f, 0.2f); On(Mat.Paint, Iron); foreach (float a in new[] { -3f, 3f }) Bar(a - 0.05f, a + 0.05f, y0 - 0.5f, y1 + 0.4f, -0.08f, 0f);
            m.Places.Add(($"wall board {(s < 0 ? 0 : 1)}", At(0f, (y0 + y1) / 2f, 0.164f), n, new(w - 0.16f, y1 - y0 - 0.14f, 0f, 0f)));
        }
    }

    void Banners()
    {
        foreach (int s in new[] { -1, 1 })
        {
            var right = Right(Z * -s); float z = s * (HZ - 0.36f); Hanging("banner event", new(-7.3f, 5.75f, z), right, 4.9f, 3 + s, 0.04f); Hanging("banner event", new(7.3f, 5.75f, z), right, 4.9f, 6 + s, 0.04f); Hanging("banner house", new(-11.6f, 5.75f, z), right, 4.9f, 9 + s, 0.04f); Hanging("banner house", new(11.6f, 5.75f, z), right, 4.9f, 12 + s, 0.04f);
            for (int k = 0; k < 6; k++) { float x = (k - 2.5f) * 1.75f; Hanging("pennant " + (s > 0 ? k : 5 - k), new(x + (k < 3 ? -0.25f : 0.25f), 11.35f - 0.0f * MathF.Abs(x), z), right, 1.55f, 20 + k * 3 + s, 0.02f); }
            On(Mat.Steel, Plated); m.Rod(new(-5.4f, 11.37f, z), new(5.4f, 11.37f, z), 0.02f, 6, true); foreach (float x in new[] { -4.7f, 0.4f, 4.7f }) m.Rod(new(x, 11.37f, z), new(x, 11.37f, s * (HZ - 0.02f)), 0.014f, 5);
        }
    }
}
