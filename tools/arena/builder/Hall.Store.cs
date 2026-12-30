using System.Numerics;
using Curling;

/// <summary>What a club keeps in the corners of its hall: stones, carpet, foam, chairs, cans, brooms, the machine that shaves the ice.</summary>
sealed partial class Hall
{
    /// <summary>Two corners across from each other hold the same things. Built as the one at the far right (x and z above 0) sees them.</summary>
    void Around()
    {
        foreach (int s in new[] { 1, -1 }) In(Stand(new(0f, Low, 0f), Z * s), () =>
        {
            corner = s > 0 ? " east" : " west"; int seed = s > 0 ? 0 : 50;
            Place("cases", 28.6f, 0.6f, 39.8f, () =>
            {
                Put(29.2f, 38.45f, X, -3f, () => FlightCase(1.3f, 0.85f, 0.75f, Rgb(28, 29, 33, 0.6f), seed + 1, s > 0 ? "ice" : "sound")); Put(29.32f, 40.1f, X, 2f, () => FlightCase(1.3f, 0.6f, 0.75f, Rgb(36, 60, 136, 0.65f), seed + 2, "brooms")); Put(29.3f, 40.16f, X, -5f, () => In(Move(0f, CaseWheels + 0.6f + 0.002f, 0f), () => FlightCase(0.9f, 0.42f, 0.6f, Rgb(28, 29, 33, 0.6f), seed + 3, "cables", false)));
                for (int k = 0; k < 4; k++) { int n = k; Put(26.98f + 0.4f * (k % 2), 40.55f + 0.42f * (k / 2), X, 40f * (R(seed + k, 61) - 0.5f), () => PebbleCan(n)); }
            });
            Place("gate cases", 27.3f, 0.6f, 50f, () =>
            {
                Put(26.55f, 51.0f, Z, 4f, () => FlightCase(1.2f, 0.9f, 0.7f, Rgb(28, 29, 33, 0.6f), seed + 4, "lights")); Put(28.1f, 50.95f, Z, -6f, () => FlightCase(1.2f, 0.7f, 0.7f, Rgb(36, 60, 136, 0.65f), seed + 5, "cables", true, true)); Put(26.2f, 47.9f, Z, 24f, Scraper);
            });
            Place("far cases", -22.7f, 0.6f, 51.2f, () => { Put(-23.5f, 51.35f, Z, 3f, () => FlightCase(1.4f, 0.8f, 0.7f, Rgb(28, 29, 33, 0.6f), seed + 6, "camera")); Put(-21.85f, 51.3f, Z, -4f, () => FlightCase(1.1f, 1.0f, 0.7f, Rgb(118, 26, 32, 0.65f), seed + 7, "puck cc")); });
            Place("chairs", 29.6f, 0.8f, 35.3f, () =>
            {
                for (int k = 0; k < 6; k++) { int n = k; Put(26.95f + 0.05f * R(seed + k, 62), 33.4f + k * 0.72f, X, 12f * (R(seed + k, 63) - 0.5f), () => { FoldingChair(n % 3 == 1 ? Rgb(66, 69, 74) : Rgb(34, 36, 40)); if (n == 1) In(Turn(14f) * Move(0.02f, 0.445f, -0.01f), () => Programmes(1, seed)); if (n == 3) In(Move(0.1f, 0.44f, -0.06f), () => PaperCup(true)); if (n == 4) ChairJacket(s > 0 ? Navy : Crimson); }); }
                Put(30.66f, 33.75f, Z, 1.5f, Foam); Put(32.62f, 35.6f, X, 0f, Ladder);
            });
            Place("rolls", 30.75f, 0.6f, 49f, Rolls); if (s > 0) Place("stones", 31.2f, 0.8f, 45.2f, () => Put(31.2f, 45.2f, X, 0f, StoneCart));
            Place("brooms", 24.8f, 0.8f, 25.55f, () => Put(WX + 0.14f, 25.55f, -X, 0f, () => BroomRack(seed))); int bin = 0; foreach (float z in new[] { -30f, -8f, 21f, 41f }) { int n = bin++; Place("bin " + n, WX + 0.62f, 0.4f, z, () => Put(WX + 0.62f, z, -X, 20f * (R(seed + n, 64) - 0.5f), () => Bin(n % 2 == 0, seed + n))); } corner = "";
        });
        Fixed();
    }

    // ---- stones on a cart ----

    void StoneCart()
    {
        var frame = Rgb(38, 62, 128, 0.9f); On(Mat.Paint, frame); const float hx = 1.3f, hz = 0.56f; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Block(a * hx - 0.02f, 0.2f, b * hz - 0.02f, a * hx + 0.02f, 1.44f, b * hz + 0.02f, 0.004f); Castor(a * (hx - 0.12f), b * (hz - 0.1f), a < 0 ? 0f : 40f * b, a > 0, 1.42f, Rgb(40, 42, 46)); On(Mat.Paint, frame); }
        for (int shelf = 0; shelf < 2; shelf++)
        {
            float y = 0.205f + shelf * 0.64f; On(Mat.Paint, frame); foreach (int b in new[] { -1, 1 }) Block(-hx, y, b * hz - 0.02f, hx, y + 0.06f, b * hz + 0.02f, 0.004f); foreach (float x in new[] { -hx, -0.45f, 0.45f, hx }) Block(x - 0.02f, y, -hz, x + 0.02f, y + 0.05f, hz, 0.004f); On(Mat.Wood, Ply); Block(-hx + 0.02f, y + 0.032f, -hz + 0.02f, hx - 0.02f, y + 0.05f, hz - 0.02f, 0.001f); On(Mat.Rubber, Rgb(30, 31, 34)); Block(-hx + 0.03f, y + 0.05f, -hz + 0.03f, hx - 0.03f, y + 0.0545f, hz - 0.03f, 0.001f);
            for (int k = 0; k < 8; k++) { float x = -0.99f + k / 2 * 0.66f, z = k % 2 == 0 ? -0.278f : 0.278f; int n = k + shelf * 9; Fine(() => { On(Mat.Rubber, Coal); Turned(x, y + 0.054f, z, 30, V(0.135f, 0f), V(0.137f, 0.012f), V(0.146f, 0.017f), V(0.16f, 0.017f), V(0.172f, 0.01f), V(0.176f, 0f)); }); In(Turn(R(n, 3) * 360f) * Move(x, y + 0.0555f, z), () => Rock(shelf == 0 ? Yellow : Rgb(36, 150, 84))); }
            // A strap that keeps them where they are
            On(Mat.Cloth, Rgb(214, 90, 26)); Band(Y, 0.042f, 0.0025f, true, V(-hx - 0.0215f, y + 0.165f, -hz - 0.0215f), V(hx + 0.0215f, y + 0.165f, -hz - 0.0215f), V(hx + 0.0215f, y + 0.165f, hz + 0.0215f), V(-hx - 0.0215f, y + 0.165f, hz + 0.0215f)); Fine(() => Ratchet(0.56f, y + 0.165f, -hz - 0.023f));
        }
        On(Mat.Steel, Chrome); foreach (float y in new[] { 1.2f, 1.42f }) Bar(V(-hx, y, -hz), V(-hx, y, hz), 0.0125f, 10); Pipe(0.0165f, 12, false, Smooth(5, V(hx, 1.4f, -hz), V(hx + 0.14f, 1.38f, -hz), V(hx + 0.24f, 1.24f, -hz + 0.02f), V(hx + 0.25f, 1.2f, -hz + 0.1f), V(hx + 0.25f, 1.2f, hz - 0.1f), V(hx + 0.24f, 1.24f, hz - 0.02f), V(hx + 0.14f, 1.38f, hz), V(hx, 1.4f, hz))); On(Mat.Rubber, Coal); foreach (int b in new[] { -1, 1 }) Bar(V(hx + 0.25f, 1.2f, b * 0.1f), V(hx + 0.25f, 1.2f, b * 0.36f), 0.0205f, 14);
        Fine(() => { Front("s knees", -0.62f, 0.236f, -hz - 0.0207f, 0.2f, 0f, 0.054f); Front("cam 1", 0.9f, 0.236f, -hz - 0.0207f, 0.05f); Front("cam 2", 0.9f, 0.876f, -hz - 0.0207f, 0.05f); On(Mat.Rubber, Coal); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(a * hx - 0.021f, 1.438f, b * hz - 0.021f, a * hx + 0.021f, 1.45f, b * hz + 0.021f, 0.003f); On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) for (int k = 0; k < 2; k++) foreach (float o in new[] { -0.012f, 0.012f }) Screw(a * hx + o, 0.235f + k * 0.64f, -hz - 0.0202f, -Z, 0.0052f); });
    }

    /// <summary>What tightens a strap, on a face that looks at -z.</summary>
    void Ratchet(float x, float y, float z) { On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) Cut([V(-0.05f, 0f), V(0.05f, 0f), V(0.058f, 0.014f), V(0.03f, 0.03f), V(-0.045f, 0.024f)], P(x, y, z), D(X), -D(Z), D(Y), s * 0.024f - 0.0012f, s * 0.024f + 0.0012f, 0.0004f, true, true); Turned(V(x + 0.02f, y - 0.022f, z - 0.013f), Y, 12, V(0f, 0f), V(0.0085f, 0f), V(0.0085f, 0f), V(0.0085f, 0.044f), V(0f, 0.044f)); Ridged(V(x + 0.02f, y - 0.0215f, z - 0.013f), Y, 0.015f, 0.004f, 10, 0.003f); On(Mat.Rubber, Coal); Bar(V(x - 0.048f, y - 0.026f, z - 0.017f), V(x - 0.048f, y + 0.026f, z - 0.017f), 0.0065f, 10); }

    // ---- carpet, foam, a ladder ----

    void Rolls()
    {
        const float r = 0.236f, length = 4f; for (int k = 0; k < 5; k++)
        {
            float x = k < 3 ? 30.02f + k * 0.492f : 30.266f + (k - 3) * 0.492f, y = k < 3 ? r : r + 0.4265f, slip = 0.12f * (R(k, 65) - 0.5f); int n = k; In(Turn(R(k, 66) * 1.2f - 0.6f) * Move(x, y, 49f + slip), () =>
            {
                float start = (n < 3 ? 200f : 40f + 200f * R(n, 67)) * MathF.PI / 180f; On(Mat.Carpet, Blue); // Its outer end lies one thickness further out: a step along the whole roll
                m.Sheet(Few(30), 1, (u, v) => { float a = start + u * MathF.Tau, q = r - 0.011f * (1f - u) - 0.0005f; return P(MathF.Cos(a) * q, MathF.Sin(a) * q, (0.5f - v) * length); }, new(2f, 5.7f)); foreach (int e in new[] { -1, 1 }) In(Turn(e > 0 ? 180f : 0f) * Move(0f, 0f, e * length / 2f), () =>
                {
                    On(Mat.Cloth, Rgb(20, 24, 66)); Turned(V(0f, 0f, 0.004f), -Z, 28, V(r - 0.006f, 0f), V(0.05f, 0f)); On(Mat.Wood, Rgb(170, 134, 92)); Turned(V(0f, 0f, 0.3f), -Z, 22, V(0.058f, 0f), V(0.058f, 0.335f), V(0.058f, 0.335f), V(0.05f, 0.335f), V(0.05f, 0.335f), V(0.05f, 0f)); Fine(() =>
                    {
                        // The end of the roll: pile and backing, wound around the tube
                        const int around = 20, turns = 13; float pitch = (r - 0.012f - 0.06f) / turns; foreach (bool pile in new[] { true, false }) { On(pile ? Mat.Carpet : Mat.Cloth, pile ? Blue : Rgb(150, 144, 130)); for (int i = 0; i < turns * around; i++) { Vector3 At(int j, bool outside) { float t = j / (float)around, a = t * MathF.Tau * (e > 0 ? -1f : 1f), q = 0.06f + pitch * t + (outside ? pitch * (pile ? 0.66f : 0.92f) : pitch * (pile ? 0f : 0.68f)), z = -0.004f - 0.0055f * MathF.Sin(t * 2.1f + n) * MathF.Sin(t * 0.7f + n * 2f) - (pile ? 0f : 0.0012f); return P(MathF.Cos(a) * q, MathF.Sin(a) * q, z); } m.Flat(At(i, false), At(i + 1, false), At(i + 1, true), At(i, true), -D(Z)); } }
                    });
                    if (e > 0 || n is 1 or 2) return; Fine(() => { On(Mat.Cloth, Rgb(210, 200, 170)); Pipe(0.0012f, 4, false, V(0.055f, 0.02f, -0.03f), V(0.07f, -0.01f, -0.045f), V(0.075f, -0.05f, -0.03f)); In(Roll(-9f) * Move(0.09f, -0.09f, -0.022f), () => { On(Mat.Paint, Skin); Panel(0f, 0f, 0.125f, 0.08f, 0.006f, 0f, 0.0008f); Front("roll", 0f, 0f, -0.0004f, 0.123f); }); });
                });
                foreach (float z in new[] { -1.15f, 1.2f }) { On(Mat.Cloth, Snowy); int c = Few(30); Band(Z, 0.045f, 0.0022f, true, Enumerable.Range(0, c).Select(i => { float a = i * MathF.Tau / c; return V(MathF.Cos(a) * (r + 0.0012f), MathF.Sin(a) * (r + 0.0012f), z); }).ToArray()); if (n >= 3) Fine(() => In(Turn(90f) * Roll(35f) * Move(MathF.Cos(2.2f) * r, MathF.Sin(2.2f) * r, z), () => { On(Mat.Steel, Plated); Block(-0.032f, -0.002f, -0.03f, 0.032f, 0.007f, 0.03f, 0.002f); })); }
            });
        }
        // The loose end of one of them, and wedges, so that they stay
        On(Mat.Carpet, Blue); m.BothSides(() => m.Sheet(Few(12), 1, (u, v) => P(29.96f - 0.42f * u, 0.0075f + 0.05f * u * u * u + 0.006f * MathF.Sin(u * 9f) * u, 47.02f + v * 3.96f), new(0.6f, 5.6f))); On(Mat.Wood, Rgb(200, 160, 104)); foreach (float z in new[] { 47.5f, 50.4f }) Cut([V(0f, 0f), V(0.17f, 0f), V(0.17f, 0.1f)], P(31.18f, 0f, z), D(X), D(Y), D(Z), -0.045f, 0.045f, 0.002f, true, true);
    }

    /// <summary>The bumpers that go behind the houses when there is hockey no more: foam in vinyl covers.</summary>
    void Foam()
    {
        for (int k = 0; k < 7; k++)
        {
            float y = 0.163f * k + 0.082f, shift = 0.03f * (R(k, 68) - 0.5f), deep = 0.2f; bool dark = k % 3 == 1; int n = k; In(Turn(1.6f * (R(k, 69) - 0.5f)) * Move(shift, y, 0.012f * (R(k, 70) - 0.5f)), () =>
            {
                On(Mat.Paint, dark ? Royal with { W = 1.2f } : Rgb(222, 226, 231, 1.2f)); Loft(Rounded(2f * deep, 0.162f, 0.026f, 3), Rough ? 1 : 12, t => { float a = 2f * t - 1f, end = MathF.Pow(MathF.Abs(a), 24f); return (V(a * 1.04f, 0.0035f * MathF.Sin(t * 9f + n) * (1f - end), 0f), V(0f, 0f, 1f) * (1f - 0.05f * end), V(0f, 1f, 0f) * (1f - 0.12f * end + 0.02f * MathF.Sin(t * 23f + n))); });
                Fine(() => { On(Mat.Rubber, dark ? Navy : Rgb(170, 174, 180)); foreach (int e in new[] { -1, 1 }) Pipe(0.0035f, 6, true, Rounded(2f * deep - 0.012f, 0.146f, 0.024f, 3).Select(p => V(e * 1.031f, p.Y, p.X)).ToArray()); if (n % 2 == 0) { On(Mat.Rubber, Coal); Band(Y, 0.03f, 0.004f, false, V(0.6f, 0f, -deep - 0.001f), V(0.62f, 0f, -deep - 0.012f), V(0.7f, 0f, -deep - 0.02f), V(0.78f, 0f, -deep - 0.012f), V(0.8f, 0f, -deep - 0.001f)); } }); if (n is 1 or 4) Painted("case puck cc", P(-0.55f, 0f, -deep - 0.0025f), D(X), D(Y), 0.085f, White);
            });
        }
        const float top = 7f * 0.163f + 0.006f; foreach (float x in new[] { -0.72f, 0.3f }) { On(Mat.Cloth, Rgb(214, 90, 26)); Band(X, 0.045f, 0.0025f, true, V(x, 0.003f, -0.205f), V(x, 0.02f, -0.215f), V(x, top * 0.5f, -0.217f), V(x, top - 0.02f, -0.213f), V(x, top, -0.19f), V(x, top, 0.19f), V(x, top - 0.02f, 0.213f), V(x, top * 0.5f, 0.217f), V(x, 0.02f, 0.215f), V(x, 0.003f, 0.205f)); Fine(() => In(Roll(90f) * Move(x, 0.72f, -0.216f), () => Ratchet(0f, 0f, 0f))); }
    }

    /// <summary>Two ladders that slide in each other, leaning at the wall behind it.</summary>
    void Ladder() => In(Tip(13.2f) * Move(0f, 0f, 0f), () =>
    {
        void Rails(float half, float z, float y0, float y1, float first)
        {
            On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) m.Extrude(P(s * half, y0, z), P(s * half, y1, z), D(X * s), D(Z), Rough ? [new(-0.0125f, -0.034f), new(0.0125f, -0.034f), new(0.0125f, 0.034f), new(-0.0125f, 0.034f)] : [new(-0.0125f, -0.034f), new(0.0105f, -0.034f), new(0.0125f, -0.032f), new(0.0125f, -0.012f), new(0.0115f, -0.01f), new(0.0115f, 0.01f), new(0.0125f, 0.012f), new(0.0125f, 0.032f), new(0.0105f, 0.034f), new(-0.0125f, 0.034f), new(-0.0125f, 0.0312f), new(0.009f, 0.0312f), new(0.009f, -0.0312f), new(-0.0125f, -0.0312f)]);
            for (float y = first; y < y1 - 0.1f; y += 0.28f) { float at = y; On(Mat.Steel, Alu); if (Rough) Bar(V(-half, y, z), V(half, y, z), 0.015f, 6, false); else { Ridged(V(-half + 0.008f, y, z), X, 0.0158f, 2f * half - 0.016f, 14, 0.0016f); Fine(() => { foreach (int s in new[] { -1, 1 }) Turned(V(s * (half + 0.0113f), at, z), X * s, 12, V(0.0125f, 0f), V(0.0125f, 0.0022f), V(0.009f, 0.003f), V(0.007f, 0.0004f), V(0f, 0.0004f)); }); } }
            On(Mat.Paint, Crimson); foreach (int s in new[] { -1, 1 }) Block(s * half - 0.0145f, y1 - 0.004f, z - 0.036f, s * half + 0.0145f, y1 + 0.014f, z + 0.036f, 0.004f);
        }
        Rails(0.225f, 0f, 0.05f, 4.45f, 0.3f); Rails(0.188f, -0.074f, 0.24f, 4.2f, 0.47f); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) { In(Tip(-13.2f) * Move(s * 0.225f, 0f, 0f), () => { Block(-0.021f, 0f, -0.052f, 0.021f, 0.021f, 0.052f, 0.004f); Cut([V(-0.04f, 0.018f), V(0.04f, 0.018f), V(0.03f, 0.1f), V(-0.03f, 0.1f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), 0.013f, 0.0165f, 0.001f, true, true); }); }
        Fine(() =>
        {
            Small("ladder", V(0.2378f, 1.42f, 0f), Z, Y, 0.056f); Small("ladder", V(-0.2378f, 1.42f, 0f), -Z, Y, 0.056f); Small("tested", V(0.2378f, 1.0f, 0f), Z, Y, 0.046f); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { 0.62f, 3.9f }) { Block(s * 0.201f, y, -0.112f, s * 0.243f, y + 0.045f, -0.03f, 0.002f); Screw(s * 0.2432f, y + 0.0225f, -0.02f, X * s, 0.006f); } }
            // The rope that pulls the inner one up, with its wheel
            On(Mat.Cloth, Rgb(226, 214, 170)); Cable(0.005f, 7, V(0.05f, 4.08f, -0.09f), V(0.052f, 2.4f, -0.112f), V(0.04f, 1.35f, -0.115f), V(0.02f, 1.28f, -0.125f), V(-0.03f, 1.3f, -0.12f), V(-0.02f, 1.62f, -0.108f), V(-0.01f, 2.6f, -0.102f), V(0.0f, 4.08f, -0.1f)); On(Mat.Steel, Plated); Turned(V(0.025f, 4.09f, -0.103f), Z, 16, V(0f, 0f), V(0.03f, 0f), V(0.03f, 0.003f), V(0.025f, 0.007f), V(0.03f, 0.011f), V(0.03f, 0.014f), V(0f, 0.014f));
        });
    });

    // ---- where things are thrown ----

    void Bin(bool cans, int seed)
    {
        const float r0 = 0.172f, r1 = 0.208f, high = 0.62f; var color = cans ? Rgb(30, 92, 54) : Rgb(62, 66, 72); float Out(float y) => r0 + (r1 - r0) * y / high; On(Mat.Paint, color); Turned(0f, 0f, 0f, 30, V(r0 - 0.012f, 0f), V(r0 + 0.004f, 0f), V(r0 + 0.004f, 0.012f), V(Out(0.02f), 0.02f), V(Out(0.17f), 0.17f), V(Out(0.17f) + 0.0055f, 0.178f), V(Out(0.19f) + 0.0055f, 0.19f), V(Out(0.198f), 0.198f), V(Out(0.43f), 0.43f), V(Out(0.43f) + 0.0055f, 0.438f), V(Out(0.45f) + 0.0055f, 0.45f), V(Out(0.458f), 0.458f), V(Out(high), high)); Turned(0f, high - 0.004f, 0f, 30, V(r1, 0f), V(r1 + 0.0085f, 0.004f), V(r1 + 0.0085f, 0.012f), V(r1 + 0.002f, 0.017f), V(r1 - 0.006f, 0.012f));
        // The bag is folded over its rim
        On(Mat.Rubber, Rgb(20, 21, 24, 1.6f)); m.BothSides(() => m.Sheet(Few(48), Rough ? 2 : 6, (u, v) => { float a = u * MathF.Tau, fold = MathF.Sin(a * 11f + seed) + 0.6f * MathF.Sin(a * 23f + seed * 2f) + 0.4f * MathF.Sin(a * 41f), low = 0.1f + 0.026f * MathF.Sin(a * 3f + seed) + 0.012f * MathF.Sin(a * 13f), t = v * 1.25f; Vector2 q = t < 1f ? new(Out(high - low * (1f - t)) + 0.0135f + 0.0035f * fold * (1f - 0.6f * t), high - low * (1f - t)) : new(r1 + 0.0135f - 0.03f * (t - 1f) / 0.25f, high + 0.016f * MathF.Sin((t - 1f) / 0.25f * MathF.PI)); return P(MathF.Cos(a) * q.X, q.Y, MathF.Sin(a) * q.X); }, new(3f, 0.6f)));
        m.Sheet(Few(40), Rough ? 2 : 6, (u, v) => { float a = u * MathF.Tau, fold = MathF.Sin(a * 9f + seed) + 0.5f * MathF.Sin(a * 21f), q = v < 0.999f ? r1 - 0.016f - 0.05f * v * v - 0.004f * fold * (0.3f + v) : 0f, y = high + 0.004f - 0.16f * MathF.Pow(v, 0.7f); return P(MathF.Cos(a) * q, y, MathF.Sin(a) * q); }, new(3f, 0.6f));
        Fine(() =>
        {
            Wrap(cans ? "recycle" : "litter", 0f, 0f, 0.24f, 0.396f, Out(0.24f) + 0.0008f, Out(0.396f) + 0.0008f, -24f, 24f, 8); for (int k = 0; k < 7; k++)
            {
                float a = k * 2.39996f + seed, q = 0.02f + 0.062f * MathF.Sqrt(k / 7f), x = MathF.Cos(a) * q, z = MathF.Sin(a) * q, y = 0.49f + 0.05f * R(seed + k, 71); int n = k; if (cans) In(Roll(70f + 40f * R(seed + k, 72)) * Turn(a * 57f) * Move(x, y + 0.02f, z), () => { if (n % 3 == 0) PaperCup(n % 2 == 0); else Can(); });
                else if (k % 3 == 1) In(Roll(100f) * Turn(a * 57f) * Move(x, y + 0.02f, z), () => PaperCup(true)); else Crumpled(V(x, y + 0.03f, z), 0.034f + 0.018f * R(seed + k, 73), seed + k, k % 2 == 0 ? Skin : Rgb(210, 180, 130));
            }
        });
    }

    /// <summary>Paper somebody has done with.</summary>
    void Crumpled(Vector3 at, float r, int seed, Vector4 color) { On(Mat.Paint, color); m.Sheet(11, 8, (u, v) => { float a = -u * MathF.Tau, b = v * MathF.PI; int i = (int)MathF.Round(u * 11f) % 11, j = (int)MathF.Round(v * 8f); float q = r * (j is 0 or 8 ? 0.8f : 0.66f + 0.5f * R(seed * 131 + i * 9 + j, 74)); return P(at + V(MathF.Cos(a) * MathF.Sin(b), MathF.Cos(b) * 0.85f, MathF.Sin(a) * MathF.Sin(b)) * q); }, new(0.4f, 0.3f)); }

    // ---- chairs ----

    /// <summary>A folding chair, looked at from its front.</summary>
    void FoldingChair(Vector4 color)
    {
        var tube = Rgb(150, 155, 162, 1.1f); const float x1 = 0.212f, r = 0.0112f; On(Mat.Steel, tube); Vector3[] legs = [V(-x1, 0.012f, -0.215f), V(-x1, 0.46f, 0.008f), V(-x1, 0.8f, 0.198f), V(-x1 + 0.012f, 0.848f, 0.224f), V(-x1 + 0.045f, 0.866f, 0.234f), V(x1 - 0.045f, 0.866f, 0.234f), V(x1 - 0.012f, 0.848f, 0.224f), V(x1, 0.8f, 0.198f), V(x1, 0.46f, 0.008f), V(x1, 0.012f, -0.215f)]; Pipe(r, 9, false, legs);
        const float x2 = 0.186f; Pipe(r, 9, false, V(-x2, 0.012f, 0.255f), V(-x2, 0.4f, -0.13f), V(-x2 + 0.01f, 0.428f, -0.158f), V(-x2 + 0.03f, 0.436f, -0.166f), V(x2 - 0.03f, 0.436f, -0.166f), V(x2 - 0.01f, 0.428f, -0.158f), V(x2, 0.4f, -0.13f), V(x2, 0.012f, 0.255f)); Bar(V(-x1, 0.15f, -0.146f), V(x1, 0.15f, -0.146f), 0.0085f, 8, false); Bar(V(-x2, 0.17f, 0.098f), V(x2, 0.17f, 0.098f), 0.0085f, 8, false);
        On(Mat.Paint, color); m.BothSides(() => m.Sheet(Rough ? 3 : 10, Rough ? 3 : 10, (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, edge = MathF.Max(MathF.Pow(MathF.Abs(a), 9f), MathF.Pow(MathF.Abs(b), 9f)); return P(a * 0.197f, 0.447f - 0.013f * (1f - a * a) * (1f - b * b) - 0.013f * edge, 0.008f - b * 0.188f); }, new(0.4f, 0.4f)));
        m.BothSides(() => m.Sheet(Rough ? 4 : 12, Rough ? 1 : 6, (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, y = 0.735f + b * 0.09f, roll = MathF.Pow(MathF.Abs(b), 7f) * 0.01f; return P(a * 0.2f, y, 0.162f + (y - 0.735f) * 0.55f + 0.022f * (1f - a * a) - roll); }, new(0.4f, 0.2f)));
        On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) { Turned(V(s * x1, 0f, -0.221f), Y, 12, Soft(0.003f, V(0f, 0f), V(0.0165f, 0f), V(0.0145f, 0.03f), V(r, 0.034f))); Turned(V(s * x2, 0f, 0.267f), Y, 12, Soft(0.003f, V(0f, 0f), V(0.0165f, 0f), V(0.0145f, 0.03f), V(r, 0.034f))); }
        Fine(() =>
        {
            In(Tip(-29f) * Move(0f, 0.764f, 0.198f), () => { On(Mat.Rubber, Rgb(8, 8, 10)); Panel(0f, 0.012f, 0.1f, 0.026f, 0.0125f, -0.0016f, 0.0016f); }); In(Turn(180f) * Tip(29f) * Move(0f, 0.71f, 0.1745f), () => Front("s club", 0f, 0f, -0.0008f, 0.075f)); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 })
            {
                Block(s * 0.2f, 0.428f, -0.03f, s * 0.2035f, 0.448f, 0.03f); Screw(s * (x1 + r - 0.001f), 0.436f, 0f, X * s, 0.007f, 8); Screw(s * (x1 + r - 0.001f), 0.29f, -0.077f, X * s, 0.007f, 8); Strip(V(s * (x2 + 0.013f), 0.29f, -0.077f), V(s * (x2 + 0.013f), 0.26f, 0.02f), 0.003f, 0.018f); foreach (float y in new[] { 0.69f, 0.78f }) Screw(s * 0.186f, y, 0.139f + (y - 0.69f) * 0.55f, -Z, 0.0048f, 8);
            }
        });
    }

    /// <summary>A jacket somebody has put around the back of a chair.</summary>
    void ChairJacket(Vector4 color)
    {
        Vector3 At(float u, float v) { float a = 2f * u - 1f, over = 0.36f, t = MathF.Abs(v - over); Vector2 q = v < over ? new(0.135f - 0.025f * v / over + 0.09f * v / over, 0.55f + 0.335f * v / over) : new(0.255f + 0.022f * MathF.Sin((v - over) * 5f), 0.885f - (v - over) / (1f - over) * 0.62f); float round = MathF.Exp(-MathF.Pow((v - over) / 0.05f, 2f)); q.Y += 0.01f * round; return V(a * (0.222f + 0.03f * MathF.Max(0f, v - over)), q.Y - 0.045f * a * a * a * a * MathF.Exp(-MathF.Pow((v - over) / 0.3f, 2f)), q.X - 0.03f * a * a * (v < over ? -0.3f : 1f) + (0.011f * MathF.Sin(a * 8f + v * 4f) + 0.006f * MathF.Sin(a * 17f + v * 6f)) * t * 1.7f); }
        On(Mat.Cloth, color); m.BothSides(() => m.Sheet(Rough ? 6 : 18, Rough ? 7 : 20, (u, v) => P(At(1f - u, v)), new(1.3f, 2.4f))); foreach (int s in new[] { -1, 1 }) { Vector3 Way(float t) => V(s * (0.208f + 0.035f * t + 0.008f * MathF.Sin(t * 5f)), 0.86f - 0.57f * t, 0.262f + 0.016f * MathF.Sin(t * 4f)); On(Mat.Cloth, color); Loft(Rounded(0.1f, 0.058f, 0.028f, 4), 22, u => { float t = u < 0.3f ? 0.11f * u / 0.3f : 0.11f + 0.89f * (u - 0.3f) / 0.7f, round = t < 0.11f ? MathF.Sqrt(MathF.Max(0.004f, 1f - MathF.Pow(1f - t / 0.11f, 2f))) : 1f, k = (1f - 0.36f * t + 0.03f * MathF.Sin(t * 19f + s)) * round; return (Way(t * 0.95f) + V(-0.03f * s * (1f - round), 0.022f * MathF.Max(0f, 1f - t / 0.11f), 0f), V(0.96f, 0.05f, -0.2f * s) * k, V(0.2f * s, 0f, 0.96f) * k); }); On(Mat.Cloth, Snowy); Loft(Rounded(0.1f, 0.058f, 0.028f, 3), 2, t => (Way(0.95f + 0.05f * t), V(0.96f, 0.05f, -0.2f * s) * 0.665f, V(0.2f * s, 0f, 0.96f) * 0.665f)); }
        On(Mat.Cloth, Snowy); Loft(Rounded(0.012f, 0.045f, 0.005f, 2), 12, t => { float a = (t - 0.5f) * 3.7f; return (V(MathF.Sin(a) * 0.075f, 0.908f - 0.018f * MathF.Cos(a * 0.8f), 0.2f + MathF.Cos(a) * 0.036f), V(MathF.Sin(a), 0f, MathF.Cos(a)), V(0f, 1f, 0f)); }); Fine(() => Bent("s club", 8, 4, (u, v) => At(0.73f - 0.46f * u, 0.72f - 0.2f * (1f - v) + 0f), 0.0015f));
    }

    // ---- for the ice ----

    /// <summary>What the ice is pebbled with: a can worn on the back, with a hose and a sprinkler head.</summary>
    void PebbleCan(int n)
    {
        On(Mat.Steel, Alu); Turned(0f, 0f, 0f, 34, V(0f, 0.012f), V(0.12f, 0.012f), V(0.12f, 0f), V(0.134f, 0f), V(0.139f, 0.008f), V(0.139f, 0.03f), V(0.136f, 0.036f), V(0.136f, 0.13f), V(0.1405f, 0.136f), V(0.1405f, 0.15f), V(0.136f, 0.156f), V(0.136f, 0.39f), V(0.1405f, 0.396f), V(0.1405f, 0.41f), V(0.136f, 0.416f), V(0.136f, 0.47f), V(0.128f, 0.505f), V(0.104f, 0.535f), V(0.07f, 0.548f), V(0.052f, 0.55f)); On(Mat.Steel, Plated); Turned(0f, 0.546f, 0f, 26, V(0.056f, 0f), V(0.056f, 0.022f), V(0.05f, 0.026f), V(0.05f, 0.026f), V(0f, 0.029f)); Fine(() =>
        {
            // Its lid with a clamp, a valve, the gauge
            On(Mat.Steel, Chrome); Block(-0.075f, 0.566f, -0.009f, 0.075f, 0.574f, 0.009f, 0.002f); foreach (int s in new[] { -1, 1 }) Pipe(0.004f, 8, false, V(s * 0.066f, 0.538f, 0f), V(s * 0.078f, 0.555f, 0f), V(s * 0.074f, 0.582f, 0f)); Turned(0f, 0.572f, 0f, 14, V(0.007f, 0f), V(0.007f, 0.018f), V(0f, 0.018f)); On(Mat.Paint, Crimson with { W = 1.3f }); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f; m.Ball(P(MathF.Cos(a) * 0.018f, 0.59f, MathF.Sin(a) * 0.018f), 0.0085f, 9, 6); Bar(V(0f, 0.59f, 0f), V(MathF.Cos(a) * 0.018f, 0.59f, MathF.Sin(a) * 0.018f), 0.0045f, 6); }
            On(Mat.Steel, Rgb(206, 164, 84, 1.2f)); Bar(V(0.06f, 0.53f, -0.06f), V(0.074f, 0.575f, -0.074f), 0.0065f, 8); In(Tip(24f) * Turn(-38f) * Move(0.076f, 0.592f, -0.078f), () => { On(Mat.Steel, Chrome); Turned(V(0f, 0f, 0.008f), -Z, 24, Soft(0.002f, V(0f, 0f), V(0.026f, 0f), V(0.026f, 0.016f), V(0.0235f, 0.018f), V(0.0235f, 0.0155f), V(0f, 0.0155f))); Coin("gauge", V(0f, 0f, -0.0078f), X, Y, 0.0232f); }); Wrap("s club", 0f, 0f, 0.2f, 0.33f, 0.1366f, 0.1366f, -46f, 46f, 10);
        });
        // Straps to wear it by, the hose, and the head with its holes
        On(Mat.Cloth, Coal); foreach (int s in new[] { -1, 1 }) Band(V(1f, 0f, 0.1f * s), 0.045f, 0.004f, false, Smooth(5, V(s * 0.07f, 0.44f, 0.128f), V(s * 0.078f, 0.47f, 0.172f), V(s * 0.085f, 0.36f, 0.215f), V(s * 0.088f, 0.18f, 0.2f), V(s * 0.078f, 0.09f, 0.142f))); On(Mat.Rubber, Coal); Cable(0.0115f, 9, V(-0.05f, 0.075f, -0.128f), V(-0.06f, 0.07f, -0.165f), V(-0.12f, 0.06f, -0.2f), V(-0.2f, 0.11f, -0.14f), V(-0.215f, 0.3f, -0.05f), V(-0.19f, 0.52f, 0.0f), V(-0.13f, 0.62f, 0.0f)); On(Mat.Steel, Rgb(206, 164, 84, 1.2f)); Bar(V(-0.05f, 0.075f, -0.136f), V(-0.053f, 0.074f, -0.158f), 0.0145f, 6);
        In(Roll(-62f) * Turn(20f * n) * Move(-0.13f, 0.62f, 0f), () => { On(Mat.Steel, Chrome); Turned(0f, -0.02f, 0f, 14, V(0.0125f, 0f), V(0.0125f, 0.05f), V(0.0105f, 0.055f), V(0.0105f, 0.16f)); On(Mat.Rubber, Coal); Turned(0f, 0.03f, 0f, 14, V(0.0125f, 0f), V(0.0165f, 0.004f), V(0.0165f, 0.085f), V(0.0125f, 0.09f)); On(Mat.Steel, Rgb(206, 164, 84, 1.2f)); Turned(0f, 0.138f, 0f, 20, V(0.0105f, 0f), V(0.018f, 0.012f), V(0.036f, 0.042f), V(0.0375f, 0.05f), V(0.0375f, 0.05f), V(0f, 0.054f)); Fine(() => { On(Mat.Rubber, Rgb(8, 8, 9)); for (int k = 0; k < 37; k++) { float a = k * 2.39996f, q = 0.034f * MathF.Sqrt(k / 37f); Turned(0f + MathF.Cos(a) * q, 0.1925f - q * 0.1f, MathF.Sin(a) * q, 5, V(0.0011f, 0f), V(0f, 0.0003f)); } }); });
    }

    /// <summary>The machine that shaves the ice flat: a long blade, its motor, and somebody who walks behind.</summary>
    void Scraper()
    {
        var blue = Rgb(18, 120, 150, 1.1f); On(Mat.Paint, blue); Cut([V(-0.27f, 0.16f), V(-0.27f, 0.3f), V(-0.2f, 0.4f), V(0.22f, 0.4f), V(0.27f, 0.34f), V(0.27f, 0.14f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.29f, 0.29f, 0.016f, true, true); On(Mat.Paint, Coal); Block(-0.25f, 0.4f, -0.12f, 0.25f, 0.56f, 0.2f, 0.012f);
        // Blade and its holder, in front
        On(Mat.Steel, Plated); Block(-0.76f, 0.115f, -0.4f, 0.76f, 0.175f, -0.34f, 0.005f); foreach (int s in new[] { -1, 1 }) Strip(V(s * 0.2f, 0.15f, -0.36f), V(s * 0.2f, 0.24f, -0.22f), 0.05f, 0.016f, 0.002f); On(Mat.Steel, Chrome); Cut([V(-0.43f, 0.004f), V(-0.42f, 0.004f), V(-0.355f, 0.125f), V(-0.365f, 0.131f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.765f, 0.765f, 0.0006f, true, true);
        foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Rgb(30, 31, 34)); Turned(V(s * 0.31f, 0.115f, 0.13f), X * s, 32, V(0.07f, 0f), V(0.102f, 0f), V(0.113f, 0.008f), V(0.115f, 0.02f), V(0.115f, 0.045f), V(0.113f, 0.057f), V(0.102f, 0.065f), V(0.07f, 0.065f)); On(Mat.Paint, Rgb(214, 218, 222)); Turned(V(s * 0.31f, 0.115f, 0.13f), X * s, 26, V(0.071f, 0.065f), V(0.066f, 0.052f), V(0.03f, 0.05f), V(0.026f, 0.062f), V(0f, 0.064f)); }
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Pipe(0.0135f, 10, false, Smooth(5, V(s * 0.2f, 0.3f, 0.24f), V(s * 0.2f, 0.62f, 0.36f), V(s * 0.21f, 0.88f, 0.52f), V(s * 0.24f, 0.95f, 0.62f), V(s * 0.24f, 0.955f, 0.78f))); Bar(V(-0.205f, 0.7f, 0.408f), V(0.205f, 0.7f, 0.408f), 0.0105f, 8); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) Ridged(V(s * 0.24f, 0.955f, 0.665f), Z, 0.0185f, 0.12f, 14, 0.0016f); On(Mat.Paint, Coal); In(Tip(38f) * Move(0f, 0.86f, 0.5f), () => { Panel(0f, 0f, 0.3f, 0.11f, 0.012f, -0.02f, 0.03f, 0.005f); });
        Fine(() =>
        {
            In(Turn(180f), () => { Front("scraper", 0f, 0.27f, -0.2705f, 0.36f); }); Front("scraper", 0f, 0.232f, -0.2705f, 0.36f); Small("s knees", V(0.2902f, 0.27f, 0f), Z, Y, 0.2f); Small("s knees", V(-0.2902f, 0.27f, 0f), -Z, Y, 0.2f); On(Mat.Steel, Plated); for (int k = 0; k < 13; k++) { float x = -0.72f + k * 0.12f; Turned(V(x, 0.145f, -0.4f), -Z, 6, V(0.011f, 0f), V(0.011f, 0f), V(0.011f, 0.007f), V(0f, 0.0075f)); Turned(V(x, 0.145f, -0.4f), -Z, 14, V(0.0155f, 0f), V(0.0155f, 0.0016f), V(0.011f, 0.0016f)); }
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5f; Screw(s * 0.3605f, 0.115f + MathF.Cos(a) * 0.048f, 0.13f + MathF.Sin(a) * 0.048f, X * s, 0.007f); } In(Turn(180f), () => In(Tip(-38f) * Move(0f, 0.86f, -0.5f), () => { }));
            // What one steers it with: a switch, a dial, a key
            In(Turn(180f), () => In(Tip(-38f + 90f - 90f) * Move(0f, 0.86f, -0.5f), () => { Knob2(-0.09f, 0f, -0.031f, Crimson); Coin("gauge", V(0f, 0f, -0.0305f), X, Y, 0.032f); On(Mat.Steel, Chrome); Turned(V(0f, 0f, -0.028f), -Z, 24, V(0.037f, 0f), V(0.037f, 0.004f), V(0.0325f, 0.005f), V(0.0325f, 0.0026f)); On(Mat.Paint, Rgb(40, 160, 70, 1.4f)); Panel(0.09f, 0.018f, 0.026f, 0.026f, 0.004f, -0.04f, -0.03f, 0.002f); On(Mat.Paint, Rgb(190, 24, 30, 1.4f)); Panel(0.09f, -0.018f, 0.026f, 0.026f, 0.004f, -0.037f, -0.03f, 0.002f); }));
            On(Mat.Rubber, Coal); Cable(0.006f, 7, V(0.05f, 0.83f, 0.53f), V(0.06f, 0.72f, 0.46f), V(0.1f, 0.62f, 0.32f), V(0.12f, 0.55f, 0.2f)); Cable(0.0042f, 6, V(0.215f, 0.94f, 0.64f), V(0.16f, 0.88f, 0.6f), V(0.15f, 0.7f, 0.44f), V(0.16f, 0.5f, 0.3f), V(0.16f, 0.38f, 0.26f)); On(Mat.Steel, Plated); Slot(-0.16f, 0.16f, 0.415f, 0.545f, -0.1202f); On(Mat.Rubber, Coal); Pipe(0.0085f, 8, false, V(-0.08f, 0.56f, 0.04f), V(-0.075f, 0.585f, 0.04f), V(0.075f, 0.585f, 0.04f), V(0.08f, 0.56f, 0.04f));
        });
    }
    void Knob2(float x, float y, float z, Vector4 cap) => In(Move(0f, 0f, z), () => Knob(V(x, y), 0.017f, 0.022f, cap, 230f));
    void Slot(float x0, float x1, float y0, float y1, float z) => Slits(x0, y0, x1, y1, z, 9, true);

    /// <summary>Brooms in a rack behind the boards, their heads up.</summary>
    void BroomRack(int seed)
    {
        On(Mat.Paint, Rgb(52, 55, 61, 0.9f)); foreach (int s in new[] { -1, 1 }) { Block(s * 0.86f - 0.018f, 0f, -0.05f, s * 0.86f + 0.018f, 1.02f, -0.014f, 0.003f); Block(s * 0.86f - 0.018f, 0f, -0.42f, s * 0.86f + 0.018f, 0.036f, -0.05f, 0.003f); } On(Mat.Wood, Ply); Block(-0.88f, 0.9f, -0.075f, 0.88f, 0.985f, -0.05f, 0.003f); Block(-0.86f, 0.036f, -0.4f, 0.86f, 0.054f, -0.1f, 0.002f); On(Mat.Rubber, Rgb(30, 31, 34)); Block(-0.85f, 0.054f, -0.39f, 0.85f, 0.058f, -0.11f, 0.001f); On(Mat.Paint, Rgb(52, 55, 61, 0.9f)); Block(-0.86f, 0.054f, -0.408f, 0.86f, 0.09f, -0.396f, 0.002f);
        for (int k = 0; k < 7; k++)
        {
            float x = -0.72f + k * 0.24f; int n = k; Fine(() => { On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) Pipe(0.0052f, 8, false, V(x + s * 0.03f, 0.942f, -0.074f), V(x + s * 0.03f, 0.942f, -0.112f), V(x + s * 0.032f, 0.946f, -0.128f), V(x + s * 0.034f, 0.962f, -0.134f)); Block(x - 0.045f, 0.92f, -0.0772f, x + 0.045f, 0.964f, -0.0745f, 0.0006f); foreach (int s in new[] { -1, 1 }) { Screw(x + s * 0.038f, 0.93f, -0.0772f, -Z, 0.0042f); } }); if (k == 4) continue;
            In(Turn(66f + 48f * R(seed + k, 75)) * Roll(180f) * Move(0f, 1.4f, 0f) * Tip(5.2f + 0.8f * R(seed + k, 76)) * Move(x, 0.058f, -0.222f), () => Broom(n % 3 == 0 ? Royal : n % 3 == 1 ? Crimson : Rgb(36, 150, 84)));
        }
        Fine(() => { Front("s club", 0.32f, 0.9425f, -0.0755f, 0.07f); });
    }
}
