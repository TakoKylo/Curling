using System.Numerics;
using Curling;

/// <summary>The four long tables behind the sheets: timers, commentators, technicians, and the one with the prizes.</summary>
sealed partial class Hall
{
    void Tables()
    {
        int number = 0;
        foreach (var t in Plan.Tables())
        {
            int s = MathF.Sign(t.Z), n = number++; float hx = t.SizeX / 2f, hz = t.SizeZ / 2f, h = t.Height; var frame = Stand(new(t.X, 0f, t.Z), Z * -s); desk = (frame, h, hz);
            Group("table " + n, new(t.X, h, t.Z), () => In(frame, () =>
            {
                Tops(hx, hz, h); Painted(new[] { "timers", "media", "umpires", "media" }[n], P(0f, 0.64f, hz + 0.05f), D(-X), D(Y), 0.26f, White); Print("header", P(0f, 0.32f, hz + 0.05f), D(-X), D(Y), 0.2f); Twice(() =>
                {
                Table(hx, hz, h);
                void Put(float x, float z, float turn, Action what) => In(Turn(turn) * Move(x, h, z), what);
                foreach (var (k, x) in new[] { -2.85f, -0.95f, 0.95f, 2.85f }.Select((x, k) => (k, x))) In(Turn(38f * (R(n * 4 + k, 8) - 0.5f)) * Move(x + 0.12f * (R(n * 4 + k, 6) - 0.5f), 0f, -hz - 0.4f - 0.16f * R(n * 4 + k, 7)), () => { Stool(k % 2 == 0 ? Rgb(30, 31, 34) : Royal); if (n * 4 + k is 1 or 6 or 15) Jacket(n % 2 == 0 ? Crimson : Navy, n % 2 == 0 ? "s club" : "s slide"); });
                switch (n) { case 0: Timers(Put); break; case 1: Commentators(Put); break; case 2: Prizes(Put); break; default: Technicians(Put); break; } Below(n);
                });
            })); desk = null;
        }
    }

    /// <summary>What one sees of the table from above, with its own piece of the light map for the shadows of what stands on it.</summary>
    void Tops(float hx, float hz, float h)
    {
        On(Mat.Paint, Rgb(236, 238, 240, 1.1f)); m.Chart = m.NewChart("desk", P(-hx, h, -hz), D(X) * (2f * hx), D(Z) * (2f * hz), D(Y), 62f); for (int k = 0; k < 4; k++) { float x = -hx + TableWide * (k + 0.5f); Lid(Rounded(TableWide - 0.013f, 2f * hz - 0.008f, 0.037f, 4), p => P(x + p.X, h - 0.0005f, p.Y), D(Y), true); } m.Chart = null;
    }
    const float TableWide = 1.9f;

    /// <summary>Four folding tables in a row. Black cloth hangs on the side of the ice and around both ends.</summary>
    void Table(float hx, float hz, float h)
    {
        const float wide = TableWide, deep = 0.042f;
        for (int k = 0; k < 4; k++)
        {
            float x = -hx + wide * (k + 0.5f); On(Mat.Rubber, Rgb(44, 46, 50)); Cut(Rounded(wide - 0.005f, 2f * hz, 0.04f, 4), P(x, 0f, 0f), D(X), D(Z), D(Y), h - deep, h - 0.0005f, 0.004f, false, false); On(Mat.Paint, Rgb(190, 192, 194, 0.6f)); Lid(Rounded(wide - 0.013f, 2f * hz - 0.008f, 0.037f, 4), p => P(x + p.X, h - deep, p.Y), -D(Y), true);
            // Rails, and legs that fold up under it
            On(Mat.Steel, Iron); foreach (int e in new[] { -1, 1 }) { Block(x - 0.88f, h - deep - 0.035f, e * 0.46f - 0.012f, x + 0.88f, h - deep, e * 0.46f + 0.012f, 0.002f); float a = x + e * 0.74f; foreach (int d in new[] { -1, 1 }) { Bar(V(a, 0.02f, d * 0.43f), V(a, h - deep - 0.02f, d * 0.43f), 0.0155f, 10); On(Mat.Rubber, Coal); Turned(a, 0f, d * 0.43f, 12, Soft(0.004f, V(0f, 0f), V(0.021f, 0f), V(0.019f, 0.04f), V(0.0155f, 0.043f))); On(Mat.Steel, Iron); } Bar(V(a, 0.13f, -0.43f), V(a, 0.13f, 0.43f), 0.0125f, 8); Bar(V(a, h - deep - 0.05f, -0.43f), V(a, h - deep - 0.05f, 0.43f), 0.0125f, 8); foreach (int d in new[] { -1, 1 }) Bar(V(a, 0.66f, d * 0.2f), V(x + e * 0.3f, h - deep - 0.01f, d * 0.2f), 0.008f, 6); Bar(V(a, 0.66f, -0.43f), V(a, 0.66f, 0.43f), 0.0125f, 8); }
            Fine(() => { On(Mat.Steel, Plated); foreach (int e in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) { float a = x + e * 0.74f; Block(a - 0.045f, h - deep - 0.003f, d * 0.43f - 0.03f, a + 0.045f, h - deep, d * 0.43f + 0.03f); foreach (float q in new[] { -0.03f, 0.03f }) Screw(a + q, h - deep - 0.003f, d * 0.43f + 0.018f, -Y, 0.004f); Bar(V(a, 0.66f, d * 0.2f - 0.016f), V(a, 0.66f, d * 0.2f + 0.016f), 0.0165f, 10); } });
        }
        On(Mat.Cloth, Rgb(24, 25, 29)); void Skirt(Vector3 from, Vector3 to, Vector3 n)
        {
            float length = (to - from).Length(); int folds = (int)MathF.Round(length / 0.19f); m.BothSides(() => m.Sheet(folds * (Rough ? 3 : 6), Rough ? 2 : 5, (u, v) =>
            {
                float q = u * folds * MathF.Tau, wave = (MathF.Sin(q) + 0.24f * MathF.Sin(2f * q + 0.7f)) * (0.027f - 0.018f * v) + (0.012f * MathF.Sin(u * 17f + v * 2f) + 0.006f * MathF.Sin(u * 41f)) * (1f - v); return P(Vector3.Lerp(from, to, u) + V(0f, 0.004f + (h - 0.03f) * v, 0f) + n * (wave - 0.002f - 0.03f * v));
            }, new(length / 0.35f, h / 0.35f)));
            Fine(() => { var along = Vector3.Normalize(to - from); for (int k = 0; k * 0.38f < length; k++) { var at = from + along * MathF.Min(length - 0.03f, 0.03f + k * 0.38f) + V(0f, h, 0f); On(Mat.Rubber, Coal); m.Oriented(P(at + V(0f, -0.018f, 0f) + n * 0.024f), D(along), D(Y), D(n), new(0.014f, 0.021f, 0.003f), 0.0015f); m.Oriented(P(at + V(0f, 0.0018f, 0f) + n * 0.006f), D(along), D(Y), D(n), new(0.014f, 0.0018f, 0.02f), 0.001f); } }); On(Mat.Cloth, Rgb(24, 25, 29));
        }
        Vector3 a0 = V(hx - 0.02f, 0f, hz - 0.012f), b0 = V(-hx + 0.02f, 0f, hz - 0.012f); Skirt(a0, b0, Z); Skirt(b0, V(-hx + 0.02f, 0f, -hz + 0.02f), -X); Skirt(V(hx - 0.02f, 0f, -hz + 0.02f), a0, X);
    }

    void Stool(Vector4 seat)
    {
        On(Mat.Rubber, Coal); Turned(0f, 0f, 0f, 32, V(0.19f, 0f), V(0.2135f, 0f), V(0.2145f, 0.006f), V(0.21f, 0.008f)); On(Mat.Steel, Chrome); Turned(0f, 0f, 0f, 32, V(0.211f, 0.006f), V(0.209f, 0.0105f), V(0.19f, 0.0145f), V(0.11f, 0.026f), V(0.05f, 0.037f), V(0.036f, 0.05f), V(0.034f, 0.066f)); Bar(V(0f, 0.06f, 0f), V(0f, 0.44f, 0f), 0.028f, 16, false); Bar(V(0f, 0.45f, 0f), V(0f, 0.765f, 0f), 0.0145f, 12, false); On(Mat.Rubber, Coal); Turned(0f, 0.428f, 0f, 16, Soft(0.004f, V(0.028f, 0f), V(0.033f, 0.001f), V(0.033f, 0.026f), V(0.0145f, 0.032f)));
        On(Mat.Steel, Chrome); Pipe(0.0105f, 9, true, Enumerable.Range(0, 24).Select(k => V(MathF.Cos(k * MathF.Tau / 24f) * 0.168f, 0.33f, MathF.Sin(k * MathF.Tau / 24f) * 0.168f)).ToArray()); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.5f; Bar(V(0.02f * MathF.Cos(a), 0.345f, 0.02f * MathF.Sin(a)), V(0.166f * MathF.Cos(a), 0.33f, 0.166f * MathF.Sin(a)), 0.0075f, 8, false); }
        Turned(0f, 0.32f, 0f, 16, Soft(0.003f, V(0.028f, 0f), V(0.034f, 0f), V(0.034f, 0.036f), V(0.028f, 0.036f))); On(Mat.Paint, Coal); Turned(0f, 0.752f, 0f, 24, V(0f, 0f), V(0.09f, 0f), V(0.165f, 0.014f), V(0.181f, 0.022f)); On(Mat.Rubber, seat with { W = 1.15f }); Turned(0f, 0.772f, 0f, 30, V(0.18f, 0f), V(0.188f, 0.011f), V(0.1885f, 0.026f), V(0.18f, 0.041f), V(0.15f, 0.052f), V(0.08f, 0.053f), V(0.0f, 0.049f));
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Pipe(0.0082f, 8, false, Smooth(5, V(s * 0.062f, 0.763f, -0.09f), V(s * 0.066f, 0.758f, -0.18f), V(s * 0.068f, 0.8f, -0.226f), V(s * 0.07f, 0.9f, -0.243f), V(s * 0.07f, 1.01f, -0.25f))); On(Mat.Rubber, seat with { W = 1.15f }); Loft(Rounded(0.036f, 0.15f, 0.017f, 3), 14, t => { float a = (t - 0.5f) * 1.7f, end = MathF.Abs(2f * t - 1f), k = 1f - 0.35f * MathF.Pow(end, 8f); return (V(MathF.Sin(a) * 0.215f, 0.985f + 0.004f * end * end, -0.012f - MathF.Cos(a) * 0.215f), V(MathF.Sin(a), 0f, -MathF.Cos(a)) * k, V(0f, 1f, 0f) * (1f - 0.22f * MathF.Pow(end, 5f))); });
        Fine(() => { On(Mat.Rubber, Coal); Pipe(0.0028f, 5, true, Enumerable.Range(0, 30).Select(k => V(MathF.Cos(k * MathF.Tau / 30f) * 0.187f, 0.809f, MathF.Sin(k * MathF.Tau / 30f) * 0.187f)).ToArray()); On(Mat.Steel, Plated); Bar(V(0.04f, 0.748f, 0.02f), V(0.165f, 0.738f, 0.075f), 0.0042f, 7); On(Mat.Rubber, Coal); Bar(V(0.15f, 0.739f, 0.068f), V(0.198f, 0.735f, 0.09f), 0.0085f, 9); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.955f, 1.0f }) Screw(s * 0.07f, y, -0.2585f, -Z, 0.0055f, 8); });
    }

    /// <summary>A team jacket hung over the back of a stool.</summary>
    void Jacket(Vector4 color, string print)
    {
        // Along v: from its hem in front of the back, over the top, down behind
        Vector3 At(float u, float v)
        {
            float a = 2f * u - 1f, over = 0.34f; Vector2 q = v < over ? new(-0.205f - 0.02f * v / over, 0.84f + (1.075f - 0.84f) * v / over) : new(-0.275f - 0.02f * MathF.Sin((v - over) / (1f - over) * 2.6f), 1.075f - (v - over) / (1f - over) * 0.56f); float round = MathF.Exp(-MathF.Pow((v - over) / 0.05f, 2f)); q.X += 0.02f * round; q.Y += 0.012f * round; float wide = 0.23f + 0.02f * MathF.Max(0f, v - over), down = 0.05f * a * a * a * a * MathF.Exp(-MathF.Pow((v - over) / 0.3f, 2f)), free = MathF.Abs(v - over);
            return V(a * wide, q.Y - down, q.X + 0.05f * a * a + (0.012f * MathF.Sin(a * 9f + v * 3f) + 0.007f * MathF.Sin(a * 19f + v * 5f)) * free * 1.6f);
        }
        On(Mat.Cloth, color); m.BothSides(() => m.Sheet(18, 20, (u, v) => P(At(1f - u, v)), new(1.3f, 2.4f))); foreach (int s in new[] { -1, 1 })
        {
            On(Mat.Cloth, color); Vector3 Way(float t) => V(s * (0.215f + 0.03f * t + 0.008f * MathF.Sin(t * 5f)), 1.045f - 0.56f * t, -0.245f - 0.012f * MathF.Sin(t * 4f)); Loft(Rounded(0.1f, 0.058f, 0.028f, 4), 22, u => { float t = u < 0.3f ? 0.11f * u / 0.3f : 0.11f + 0.89f * (u - 0.3f) / 0.7f, round = t < 0.11f ? MathF.Sqrt(MathF.Max(0.004f, 1f - MathF.Pow(1f - t / 0.11f, 2f))) : 1f, k = (1f - 0.36f * t + 0.03f * MathF.Sin(t * 21f) + 0.02f * MathF.Sin(t * 47f)) * round; return (Way(t * 0.95f) + V(-0.03f * s * (1f - round), 0.022f * MathF.Max(0f, 1f - t / 0.11f), 0f), V(0.96f, 0.05f, 0.2f * s) * k, V(-0.2f * s, 0f, 0.96f) * k); }); On(Mat.Cloth, Snowy); Loft(Rounded(0.095f, 0.052f, 0.025f, 3), 2, t => (Way(0.95f + 0.05f * t), V(0.96f, 0.05f, 0.2f * s) * 0.69f, V(-0.2f * s, 0f, 0.96f) * 0.69f));
            Band(V(0.1f, 0.6f, -0.8f), 0.012f, 0.0016f, false, Enumerable.Range(0, 11).Select(k => Way(k * 0.093f) + V(s * (0.047f - 0.0145f * k * 0.1f), 0f, 0f)).ToArray());
        }
        On(Mat.Cloth, Snowy); Loft(Rounded(0.012f, 0.045f, 0.005f, 2), 12, t => { float a = (t - 0.5f) * 3.7f; return (V(MathF.Sin(a) * 0.075f, 1.098f - 0.018f * MathF.Cos(a * 0.8f), -0.235f - MathF.Cos(a) * 0.036f), V(MathF.Sin(a), 0f, -MathF.Cos(a)), V(0f, 1f, 0f)); }); Fine(() => Bent(print, 8, 4, (u, v) => At(0.27f + 0.46f * u, 0.66f - 0.17f * v), 0.0015f));
    }

    // ---- who sits where ----

    void Timers(Action<float, float, float, Action> put)
    {
        put(-2.85f, 0.2f, 3f, () => Monitor("screen clock", 0.5f, "sticky a")); put(-2.92f, -0.22f, 2f, () => KeyboardAndMouse(Coal, true)); put(-3.42f, -0.12f, 40f, () => Mug("mug skip", Navy)); put(-2.25f, 0.02f, -28f, () => Stopwatch(0f, Yellow)); put(-2.85f, 0.47f, 1f, () => NamePlate("timer")); put(-2.2f, 0.3f, 8f, () => WaterBottle(0.09f));
        put(-0.98f, -0.12f, -2f, TimeDesk); put(-1.62f, -0.2f, -14f, () => Clipboard("card stats", Rgb(150, 100, 62))); put(-1.6f, -0.17f, 62f, () => Pen(Royal)); put(-0.98f, 0.46f, -2f, () => NamePlate("timer")); put(-0.38f, 0.22f, 24f, () => HeadsetLying(Royal)); put(-0.42f, -0.3f, 15f, () => Stopwatch(10f, Coal));
        put(0.92f, -0.1f, 5f, () => Laptop("screen shots", Silver, "s hurry")); put(1.42f, -0.14f, -9f, () => Papers("page", 6, 3)); put(1.5f, -0.05f, -40f, () => Pen(Crimson)); put(0.42f, 0.3f, 20f, () => Radio(true)); put(0.45f, -0.16f, 0f, () => PaperCup(true)); put(1.05f, 0.4f, 6f, () => Programmes(14, 7)); put(1.32f, 0.38f, -3f, () => Programmes(9, 30)); put(1.75f, 0.32f, 24f, () => Stapler(Crimson));
        put(2.78f, -0.22f, -4f, () => Clipboard("card score", Rgb(150, 100, 62))); put(2.98f, -0.12f, 78f, () => Pen(Yellow, true)); put(2.5f, -0.1f, 35f, () => Stopwatch(0f, Crimson)); put(3.25f, 0.18f, 0f, () => PenPot(Royal)); put(3.42f, -0.12f, -12f, () => SportsBottle(Crimson, "s hurry")); put(2.4f, 0.25f, -6f, Tissues); put(2.85f, 0.47f, -2f, () => NamePlate("umpire")); put(2.12f, -0.25f, 12f, () => Papers("card score", 9, 12)); put(3.55f, 0.36f, 10f, () => Tape(Coal));
    }

    void Commentators(Action<float, float, float, Action> put)
    {
        put(-2.9f, 0.22f, 8f, () => Monitor("monitor score", 0.54f)); put(-0.92f, 0.22f, -8f, () => Monitor("monitor replay", 0.54f, "sticky b")); put(-1.92f, -0.12f, 0f, Commentary); put(-2.85f, -0.16f, -14f, () => HeadsetLying(Crimson)); put(-1.42f, 0.16f, 28f, () => HeadsetStand(Royal)); put(-2.38f, 0.12f, 14f, () => DeskMic(true)); put(-0.48f, 0.06f, -16f, () => DeskMic(false));
        put(-3.25f, -0.25f, 10f, () => Papers("card stats", 4, 5)); put(-3.45f, 0.1f, 200f, () => Mug("mug rock", Snowy)); put(-3.62f, 0.3f, 0f, () => WaterBottle(0.15f)); put(-0.98f, -0.24f, 4f, Notebook); put(-0.68f, -0.3f, 64f, () => Pen(Royal)); put(-0.4f, -0.24f, -20f, () => Mug("mug badge", Snowy)); put(-1.95f, 0.38f, 0f, () => WaterBottle(0.05f)); put(-2.85f, 0.48f, 4f, () => NamePlate("play")); put(-0.95f, 0.48f, -3f, () => NamePlate("analyst")); put(-2.42f, -0.33f, -50f, () => Pen(Crimson)); put(-1.5f, -0.3f, 18f, () => Stopwatch(0f, Yellow));
        put(0.95f, -0.08f, -4f, () => Laptop("screen story", Graphite, "s tour", 24f)); put(1.4f, -0.2f, 16f, () => Phone("phone chat")); put(0.45f, -0.2f, 0f, () => PaperCup(false)); put(0.4f, 0.12f, 0f, () => PaperCup(true)); put(1.55f, 0.16f, -24f, () => PressCard()); put(0.95f, 0.45f, 2f, () => NamePlate("press")); put(1.72f, -0.24f, -11f, Notebook); put(1.75f, -0.27f, 48f, () => Pen(Coal));
        put(2.95f, -0.06f, 7f, () => Laptop("screen edit", Silver, "s slide")); put(2.35f, 0.14f, -34f, PhotoCamera); put(3.45f, -0.18f, 24f, () => Can()); put(3.36f, 0.22f, 0f, () => In(Roll(90f) * Move(0f, 0.027f, 0f), () => Can())); put(3.55f, 0.18f, -16f, () => Papers("news", 3, 9, 0.24f)); put(2.42f, -0.28f, -8f, () => Phone(null)); put(2.95f, 0.45f, -6f, () => NamePlate("press"));
    }

    void Technicians(Action<float, float, float, Action> put)
    {
        put(-2.95f, 0.24f, 6f, () => Monitor("monitor multi", 0.68f, null, 5f, 0.12f)); put(-3.0f, -0.24f, 3f, () => KeyboardAndMouse(Graphite, false)); put(-1.72f, -0.14f, 0f, Mixer); put(-2.25f, -0.2f, 25f, () => HeadsetLying(Yellow)); put(-3.55f, -0.1f, 0f, () => Can()); put(-3.48f, 0.02f, 50f, () => Can()); put(-3.62f, 0.05f, 110f, () => Can()); put(-1.7f, 0.42f, 0f, () => Tape(Coal)); put(-1.7f, 0.42f, 40f, () => In(Move(0f, 0.05f, 0f), () => Tape(Crimson))); put(-1.55f, 0.44f, 10f, () => Tape(Snowy, 0.055f, 0.025f));
        put(-0.62f, -0.16f, -3f, CranePanel); put(-0.72f, 0.24f, -6f, () => Monitor("viewfinder", 0.33f, null, 8f, 0.08f)); put(-0.25f, 0.2f, 12f, () => Radio(true)); put(-1.18f, 0.2f, -10f, () => Mug("mug skip", Navy)); put(-0.2f, -0.26f, 30f, () => Phone("phone photo")); put(-0.02f, 0.38f, 0f, () => WaterBottle(0.12f));
        put(0.95f, -0.06f, 3f, () => Laptop("screen edit", Coal, "s hurry")); put(1.55f, 0.2f, 18f, MicTripod); put(1.42f, -0.16f, -30f, () => HandMic(false)); put(0.42f, -0.12f, -14f, () => Clipboard("card stats", Rgb(60, 66, 74))); put(0.5f, -0.1f, 40f, () => Pen(Royal)); put(0.5f, 0.36f, 4f, () => DeskMic(false));
        put(2.85f, 0.22f, -6f, () => Monitor("monitor score", 0.5f, "sticky b")); put(2.8f, -0.22f, -2f, () => KeyboardAndMouse(Coal, true)); put(2.2f, 0.2f, 0f, Sweets); put(2.3f, -0.24f, 14f, () => Papers("page", 5, 17)); put(3.5f, 0.18f, 60f, () => Mug("mug rock", Snowy)); put(3.6f, -0.12f, 0f, () => PenPot(Coal)); put(2.85f, 0.48f, 0f, () => NamePlate("press"));
    }

    void Prizes(Action<float, float, float, Action> put)
    {
        put(0f, 0.1f, 180f, Trophy); put(0.7f, 0.14f, 172f, Medals); put(-0.62f, 0.16f, 186f, () => Programmes(26, 3)); put(-0.86f, 0.14f, 176f, () => Programmes(18, 40)); put(-0.72f, 0.38f, 181f, () => Programmes(7, 60)); put(-2.35f, 0.4f, 1.5f, MeasuringBar);
        put(-2.82f, -0.2f, 5f, () => Clipboard("card score", Rgb(150, 100, 62))); put(-2.6f, -0.1f, 80f, () => Pen(Royal)); put(-3.2f, -0.12f, -20f, () => Stopwatch(0f, Yellow)); put(-3.45f, 0.08f, 30f, () => Mug("mug badge", Snowy)); put(-2.4f, -0.22f, -12f, () => Papers("card stats", 7, 21)); put(-1.75f, 0.0f, 10f, () => Radio(false)); put(-1.95f, 0.18f, 0f, () => WaterBottle(0.15f)); put(-1.82f, 0.2f, 0f, () => WaterBottle(0.15f)); put(-1.2f, -0.2f, -6f, () => Tablet("tablet")); put(-0.72f, -0.26f, 10f, () => Papers("news", 2, 14, 0.24f));
        put(1.0f, -0.18f, -3f, () => Laptop("screen shots", Graphite, "s slide")); put(1.55f, -0.24f, 9f, () => Clipboard("card stats", Rgb(60, 66, 74))); put(1.6f, 0.2f, -8f, () => HeadsetStand(Crimson)); put(2.02f, 0.18f, 0f, Sweets); put(2.75f, 0.47f, 0f, () => NamePlate("ice")); put(2.72f, -0.22f, 7f, Notebook); put(2.95f, -0.27f, 55f, () => Pen(Yellow, true)); put(3.3f, 0.2f, -9f, FirstAid); put(2.3f, -0.16f, 0f, () => PaperCup(true)); put(3.3f, -0.18f, 16f, () => SportsBottle(Royal, "s slide")); put(2.6f, 0.2f, 0f, Tissues); put(0.42f, -0.24f, 0f, () => PaperCup(false)); put(3.6f, -0.2f, 40f, () => Tape(Rgb(230, 200, 60)));
    }

    void CranePanel()
    {
        On(Mat.Paint, Soot); Cut([V(-0.09f, 0f), V(-0.09f, 0.028f), V(0.08f, 0.068f), V(0.09f, 0.062f), V(0.09f, 0f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.17f, 0.17f, 0.004f, true, true); Fine(() => { In(Tip(90f - 13.2f) * Move(0f, 0.028f, -0.09f), () =>
        {
            Front("crane panel", 0f, 0.0865f, -0.0006f, 0.326f); Vector2 At(float px, float py) => new((px / 256f - 0.5f) * 0.326f, 0.005f + (1f - py / 128f) * 0.163f); for (int k = 0; k < 3; k++) Knob(At(40f + 60f * k, 56f), 0.0145f, 0.018f, k == 1 ? Crimson : Silver, 230f + 70f * k); for (int k = 0; k < 4; k++) { var q = At(30f + 44f * k, 100f); if (k == 1) m.Shining(Rgb(90, 255, 140), 1.3f); else On(Mat.Paint, k == 3 ? Rgb(180, 24, 30, 1.4f) : Rgb(120, 126, 134)); Panel(q.X, q.Y, 0.026f, 0.017f, 0.003f, -0.006f, 0f, 0.0013f, false); }
            var c = At(221f, 66f); On(Mat.Rubber, Coal); for (int k = 0; k < 4; k++) Turned(V(c.X, c.Y, -0.004f * k), -Z, 20, V(0.028f - 0.005f * k, 0f), V(0.03f - 0.005f * k, 0.002f), V(0.0235f - 0.005f * k, 0.0045f)); var stick = Vector3.Normalize(V(0.12f, 0.2f, -1f)); Bar(V(c.X, c.Y, -0.01f), V(c.X, c.Y, -0.012f) + stick * 0.055f, 0.0052f, 10); Turned(V(c.X, c.Y, -0.012f) + stick * 0.04f, stick, 16, Soft(0.003f, V(0f, 0f), V(0.009f, 0.002f), V(0.0125f, 0.02f), V(0.0125f, 0.034f), V(0.006f, 0.041f), V(0f, 0.041f)));
        }); On(Mat.Rubber, Coal); Lead(0.0042f, V(0.1f, 0.03f, 0.09f), V(0.1f, 0.01f, 0.13f), V(0.06f, 0.0042f, 0.2f)); });
    }

    /// <summary>Under the tables: cases, power, what people brought.</summary>
    void Below(int n)
    {
        In(Turn(-3f) * Move(2.35f, 0f, 0.0f), () => FlightCase(0.9f, 0.5f, 0.55f, Rgb(28, 29, 33, 0.6f), 20 + n, n == 2 ? "cables" : "sound")); In(Turn(-6f) * Move(-0.95f, 0f, 0.02f), () => FlightCase(0.7f, 0.42f, 0.5f, Rgb(36, 60, 136, 0.65f), 30 + n, null, false)); foreach (float x in new[] { -2.4f, 0.4f }) In(Turn(4f * x) * Move(x, 0f, 0.22f), () => PowerStrip(3 + n % 3));
        // Cables that come down behind the tables and run on along the floor
        Fine(() => { On(Mat.Rubber, Coal); for (int k = 0; k < 7; k++) { float x = -3.1f + k * 1.0f + 0.3f * R(n * 9 + k, 41), y = 1.1f, end = x + 0.7f * (R(n * 9 + k, 42) - 0.5f); Cable(k % 3 == 0 ? 0.0055f : 0.0038f, 6, V(x, y, 0.5f), V(x + 0.02f, 0.7f, 0.47f + 0.03f * R(k, 43)), V(x - 0.03f, 0.2f, 0.45f), V(x + 0.05f, 0.005f, 0.36f), V(end, 0.005f, 0.28f), V(end + 0.5f, 0.005f, 0.33f)); } });
    }

}
