using System.Numerics;
using Curling;

/// <summary>Television: two cameras on their platforms beside the boards, and one on a crane that reaches over them.</summary>
sealed partial class Hall
{
    void Cameras()
    {
        foreach (int s in new[] { 1, -1 }) In(Stand(new(0f, Low, 0f), Z * s), () =>
        {
            corner = s > 0 ? " east" : " west"; int number = s > 0 ? 1 : 2; Place("camera", WX + 1.5f, 1.2f, 13.4f, () => Put(WX + 1.5f, 13.4f, -X, 0f, () => { Deck(number); In(Turn(-19.3f) * Move(0f, DeckHigh, 0.25f), () => { Tripod(1.18f); In(Move(0f, 1.38f, 0f), () => { FluidHead(); In(Tip(8.6f), () => Tilted(number)); }); }); })); corner = "";
        });
        Crane();
    }

    // ---- the platform ----

    const float DeckHigh = 0.36f;

    /// <summary>A stage of two metres, open to the back. Whoever films looks to +z.</summary>
    void Deck(int number)
    {
        const float hx = 1f, hz = 0.95f, t = DeckHigh; On(Mat.Wood, Rgb(52, 46, 42, 0.8f)); Block(-hx + 0.03f, t - 0.022f, -hz + 0.03f, hx - 0.03f, t, hz - 0.03f, 0f); On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) { Block(s * hx - (s > 0 ? 0.035f : 0f), t - 0.095f, -hz, s * hx + (s > 0 ? 0f : 0.035f), t + 0.003f, hz, 0.003f); Block(-hx + 0.035f, t - 0.095f, s * hz - (s > 0 ? 0.035f : 0f), hx - 0.035f, t + 0.003f, s * hz + (s > 0 ? 0f : 0.035f), 0.003f); }
        foreach (int a in new[] { -1, 0, 1 }) foreach (int b in new[] { -1, 1 }) { float x = a * (hx - 0.08f), z = b * (hz - 0.08f); On(Mat.Steel, Alu); Bar(V(x, 0.02f, z), V(x, t - 0.03f, z), 0.024f, 14, false); On(Mat.Rubber, Coal); Disc(V(x, 0f, z), Y, 0.034f, 0.026f, 0.004f, 14); }
        Fine(() =>
        {
            // Grooves in the frame, its corners, screws, and grit on the wood
            On(Mat.Rubber, Rgb(12, 12, 14)); foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { t - 0.032f, t - 0.066f }) { Block(-hx + 0.04f, y - 0.004f, s * (hz + 0.0004f) - 0.0004f, hx - 0.04f, y + 0.004f, s * (hz + 0.0004f) + 0.0004f); Block(s * (hx + 0.0004f) - 0.0004f, y - 0.004f, -hz + 0.04f, s * (hx + 0.0004f) + 0.0004f, y + 0.004f, hz - 0.04f); } } On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Block(a * hx - 0.05f * (a > 0 ? 1f : 0f), t + 0.003f, b * hz - 0.05f * (b > 0 ? 1f : 0f), a * hx + 0.05f * (a > 0 ? 0f : 1f), t + 0.006f, b * hz + 0.05f * (b > 0 ? 0f : 1f), 0.0005f); Screw(a * (hx - 0.025f), t + 0.006f, b * (hz - 0.025f), Y, 0.006f, 8); } for (int k = 0; k < 5; k++) foreach (int b in new[] { -1, 1 }) Screw(-0.8f + 0.4f * k, t, b * (hz - 0.06f), Y, 0.006f, 8);
            Small("s fragile", V(0.55f, t - 0.049f, -hz - 0.0009f), X, Y, 0.075f); Small("s code", V(0.66f, t - 0.049f, -hz - 0.0009f), X, Y, 0.075f);
        });
        // Yellow and black along the edges one could step off
        for (int k = 0; k < 20; k++) { On(Mat.Cloth, k % 2 == 0 ? Yellow : Coal); float x = -hx + 0.05f + k * 0.095f; Block(x, t, -hz + 0.05f, x + 0.095f, t + 0.0012f, -hz + 0.1f, 0f, Model.Side.Top); }
        // A rail at the sides, and a step
        On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) { float x = s * (hx + 0.028f); Pipe(0.0215f, 12, false, Smooth(5, V(x, 0.12f, -0.82f), V(x, 1.22f, -0.82f), V(x, 1.36f, -0.7f), V(x, 1.38f, -0.5f), V(x, 1.38f, 0.5f), V(x, 1.36f, 0.7f), V(x, 1.22f, 0.82f), V(x, 0.12f, 0.82f))); Bar(V(x, 0.88f, -0.82f), V(x, 0.88f, 0.82f), 0.017f, 10, false); Fine(() => { On(Mat.Steel, Plated); foreach (float z in new[] { -0.82f, 0.82f }) { Block(x - 0.034f, t - 0.085f, z - 0.034f, x + 0.034f, t - 0.02f, z + 0.034f, 0.006f); Turned(V(x + s * 0.034f, t - 0.052f, z), X * s, 6, V(0.011f, 0f), V(0.011f, 0f), V(0.011f, 0.009f), V(0f, 0.01f)); foreach (float y in new[] { 0.88f }) Turned(V(x, y - 0.024f, z), Y, 14, V(0.0265f, 0f), V(0.0275f, 0.004f), V(0.0275f, 0.044f), V(0.0265f, 0.048f)); } On(Mat.Steel, Alu); }); }
        On(Mat.Paint, Rgb(38, 40, 45, 0.8f)); Block(-0.32f, 0f, -hz - 0.3f, 0.32f, 0.18f, -hz - 0.02f, 0.006f); On(Mat.Rubber, Rgb(30, 31, 34)); Block(-0.31f, 0.18f, -hz - 0.292f, 0.31f, 0.1835f, -hz - 0.03f, 0.001f); On(Mat.Cloth, Yellow); Block(-0.31f, 0.1835f, -hz - 0.292f, 0.31f, 0.1845f, -hz - 0.262f, 0f, Model.Side.Top);
        // Where one sits, and what one brings: a stool, a bottle, a bag, the running order
        In(Move(0.56f, t, -0.46f), () => Stool(Coal)); Fine(() => { In(Move(-0.78f, t, 0.62f), () => WaterBottle(0.12f)); In(Turn(20f) * Move(-0.74f, t, 0.4f), () => PaperCup(true)); In(Turn(-14f) * Move(-0.62f, t + 0.0005f, -0.12f), () => Clipboard("card stats", Dark_)); In(Turn(-8f) * Move(0.72f, t, 0.55f), () => PowerStrip(3)); }); In(Turn(76f) * Move(-0.7f, t, -0.6f), () => Satchel());
        On(Mat.Rubber, Coal); Cable(0.0105f, 8, V(0.12f, 1.2f, -0.02f), V(0.2f, 0.8f, -0.16f), V(0.26f, t + 0.06f, -0.2f), V(0.34f, t + 0.011f, -0.1f), V(0.6f, t + 0.011f, 0.2f), V(0.86f, t + 0.011f, 0.34f), V(0.99f, t + 0.02f, 0.36f), V(1.06f, t - 0.06f, 0.36f), V(1.09f, 0.1f, 0.38f), V(1.16f, 0.011f, 0.46f), V(1.3f, 0.0105f, 0.62f), V(1.75f, 0.0105f, 0.72f), V(3.4f, 0.0105f, 0.7f), V(7f, 0.0105f, 0.74f)); Fine(() => { Loops(1.42f, 0f, 0.22f, 0.15f, 0.0105f, 5, 3); On(Mat.Cloth, Rgb(196, 200, 204)); foreach (float x in new[] { 2.1f, 4.2f, 6f }) Block(x, 0f, 0.6f, x + 0.05f, 0.022f, 0.82f, 0.003f); });
    }

    /// <summary>A soft bag with a flap and a strap.</summary>
    void Satchel()
    {
        var c = Rgb(44, 48, 56); On(Mat.Cloth, c); Loft(Rounded(0.36f, 0.17f, 0.05f, 4), 7, t => { float soft = 1f - 0.12f * MathF.Pow(2f * t - 1f, 4f); return (V(0f, 0.27f * t, 0f), X * (soft * (1f - 0.05f * t)), Z * (soft * (1f - 0.16f * t))); }); On(Mat.Cloth, Rgb(56, 60, 70)); m.BothSides(() => m.Sheet(Rough ? 2 : 10, Rough ? 3 : 10, (u, v) => { float a = 2f * u - 1f, x = a * 0.172f; Vector2 q = v < 0.35f ? new(0.07f - 0.155f * v / 0.35f, 0.274f + 0.012f * MathF.Sin(v / 0.35f * MathF.PI)) : new(-0.086f - 0.006f * MathF.Sin((v - 0.35f) * 5f), 0.274f - (v - 0.35f) / 0.65f * 0.17f); return P(x, q.Y - 0.012f * a * a * a * a, q.X - 0.003f); }, new(0.36f, 0.33f))); Fine(() => { On(Mat.Cloth, Coal); foreach (int s in new[] { -1, 1 }) Block(s * 0.09f - 0.013f, 0.07f, -0.0985f, s * 0.09f + 0.013f, 0.26f, -0.0955f, 0.001f); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) Block(s * 0.09f - 0.018f, 0.11f, -0.106f, s * 0.09f + 0.018f, 0.145f, -0.097f, 0.004f); Front("press card", 0f, 0.19f, -0.0975f, 0.05f); });
        On(Mat.Cloth, Coal); Band(V(0.2f, 0f, 1f), 0.038f, 0.004f, false, Smooth(6, V(-0.175f, 0.22f, 0f), V(-0.23f, 0.24f, -0.03f), V(-0.27f, 0.08f, -0.12f), V(-0.2f, 0.006f, -0.2f), V(0f, 0.004f, -0.25f), V(0.2f, 0.006f, -0.2f), V(0.27f, 0.08f, -0.12f), V(0.23f, 0.24f, -0.03f), V(0.175f, 0.22f, 0f)));
    }

    // ---- what a camera stands on ----

    /// <summary>Three double legs and what keeps them apart.</summary>
    void Tripod(float high)
    {
        for (int k = 0; k < 3; k++)
        {
            float a = k * MathF.Tau / 3f + MathF.PI / 2f; var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); Vector3 top = o * 0.075f + V(0f, high - 0.02f, 0f), foot = o * 0.56f + V(0f, 0.035f, 0f); Vector3 At(float t) => Vector3.Lerp(top, foot, t); On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); foreach (int e in new[] { -1, 1 }) Bar(top + side * (e * 0.034f), At(0.56f) + side * (e * 0.03f), 0.0135f, 10); On(Mat.Steel, Alu); foreach (int e in new[] { -1, 1 }) Bar(At(0.3f) + side * (e * 0.012f), At(0.93f) + side * (e * 0.009f), 0.0088f, 9); On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Strip(At(0.535f) - side * 0.052f, At(0.535f) + side * 0.052f, 0.05f, 0.05f, 0.008f); Strip(top - side * 0.056f, top + side * 0.056f, 0.042f, 0.05f, 0.008f); Strip(At(0.92f) - side * 0.032f, At(0.92f) + side * 0.032f, 0.036f, 0.044f, 0.007f); Bar(At(0.92f), At(1f), 0.011f, 9);
            On(Mat.Rubber, Coal); Turned(V(foot.X, 0f, foot.Z), Y, 18, Soft(0.006f, V(0f, 0f), V(0.043f, 0f), V(0.036f, 0.024f), V(0.018f, 0.04f), V(0f, 0.044f))); On(Mat.Steel, Rgb(120, 124, 130, 0.9f)); Strip(V(0f, 0.2f, 0f) + o * 0.03f, At(0.84f), 0.03f, 0.016f, 0.003f); Fine(() => { On(Mat.Paint, Crimson); Turned(At(0.535f) + side * 0.052f, side, 14, Soft(0.002f, V(0f, 0f), V(0.017f, 0f), V(0.015f, 0.02f), V(0f, 0.02f))); On(Mat.Rubber, Coal); Strip(V(0f, 0.2f, 0f) + o * 0.21f, V(0f, 0.2f, 0f) + o * 0.27f, 0.038f, 0.028f, 0.005f); });
        }
        On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Turned(0f, high - 0.055f, 0f, 28, V(0.05f, 0f), V(0.088f, 0.012f), V(0.094f, 0.03f), V(0.094f, 0.06f), V(0.086f, 0.068f), V(0.07f, 0.07f)); Turned(0f, 0.185f, 0f, 18, Soft(0.004f, V(0f, 0f), V(0.042f, 0f), V(0.042f, 0.034f), V(0f, 0.034f)));
    }

    /// <summary>The part of the head that stays level, from the axis it tilts around down to the tripod.</summary>
    void FluidHead()
    {
        On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); Turned(V(-0.08f, 0f, 0f), X, 30, Soft(0.005f, V(0f, 0f), V(0.056f, 0f), V(0.056f, 0.16f), V(0f, 0.16f))); Cut(Rounded(0.115f, 0.13f, 0.02f, 4), P(0f, -0.075f, 0f), D(X), D(Z), D(Y), -0.055f, 0.06f, 0.006f, true, true); Turned(0f, -0.165f, 0f, 30, V(0.045f, 0f), V(0.066f, 0.006f), V(0.07f, 0.012f), V(0.07f, 0.034f), V(0.062f, 0.04f)); On(Mat.Steel, Silver); Turned(0f, -0.2f, 0f, 26, V(0.044f, 0f), V(0.058f, 0.02f), V(0.0665f, 0.036f)); Fine(() =>
        {
            foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Coal); Ridged(V(s * 0.08f, 0f, 0f), X * s, 0.047f, 0.018f, 26, 0.0022f); On(Mat.Paint, Snowy); for (int k = 0; k < 8; k++) { float a = k * MathF.Tau / 8f; Turned(V(s * 0.0982f, MathF.Cos(a) * 0.036f, MathF.Sin(a) * 0.036f), X * s, 6, V(0.0022f, 0f), V(0f, 0.0004f)); } On(Mat.Paint, Crimson with { W = 1.2f }); Turned(V(s * 0.098f, 0f, 0f), X * s, 16, V(0.015f, 0f), V(0.014f, 0.005f), V(0f, 0.006f)); }
            // A level, levers, the clamp below
            On(Mat.Steel, Silver); Turned(V(0f, -0.022f, -0.076f), Y, 16, V(0.0145f, 0f), V(0.0145f, 0.008f), V(0.0115f, 0.009f), V(0.0115f, 0.007f)); On(Mat.Paint, Rgb(150, 230, 60, 1.6f)); Turned(V(0f, -0.0155f, -0.076f), Y, 14, V(0.0115f, 0f), V(0f, 0.0006f)); On(Mat.Paint, Coal); Pipe(0.0045f, 7, false, V(-0.058f, -0.1f, -0.04f), V(-0.085f, -0.105f, -0.055f), V(-0.1f, -0.125f, -0.06f)); m.Ball(P(-0.103f, -0.13f, -0.061f), 0.0085f, 10, 7); On(Mat.Rubber, Coal); Ridged(V(0f, -0.3f, 0f), Y, 0.026f, 0.07f, 12, 0.003f); On(Mat.Steel, Silver); Bar(V(0f, -0.235f, 0f), V(0f, -0.2f, 0f), 0.009f, 10); Small("s club", V(-0.0578f, -0.075f, 0f), -Z, Y, 0.06f); Small("s club", V(0.0578f, -0.075f, 0f), Z, Y, 0.06f);
        });
    }

    /// <summary>The part that tilts: the plate, the camera, and the two bars one holds.</summary>
    void Tilted(int number)
    {
        On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Block(-0.052f, 0.052f, -0.2f, 0.052f, 0.07f, 0.17f, 0.004f); On(Mat.Steel, Silver); Block(-0.034f, 0.07f, -0.21f, 0.034f, 0.08f, 0.15f, 0.002f); In(Move(0f, 0.08f, 0f), () => TvCamera(number, true)); foreach (int s in new[] { -1, 1 })
        {
            On(Mat.Steel, Rgb(50, 52, 57, 1f)); Vector3 a = V(s * 0.085f, -0.01f, -0.045f), b = V(s * 0.25f, -0.14f, -0.6f), dir = Vector3.Normalize(b - a); Bar(a, b, 0.0095f, 10); On(Mat.Rubber, Coal); Turned(b - dir * 0.13f, dir, 14, V(0.0095f, 0f), V(0.0155f, 0.004f), V(0.0165f, 0.03f), V(0.0148f, 0.07f), V(0.0165f, 0.115f), V(0.0135f, 0.13f), V(0f, 0.132f)); On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Turned(a - dir * 0.012f, dir, 12, Soft(0.003f, V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.036f), V(0f, 0.036f))); Fine(() =>
            {
                // Zoom under one thumb, focus under the other hand
                var at = b - dir * 0.18f; On(Mat.Paint, Coal); if (s > 0) { Strip(at - dir * 0.045f + V(0f, 0.018f, 0f), at + dir * 0.045f + V(0f, 0.018f, 0f), 0.045f, 0.04f, 0.008f); On(Mat.Paint, Rgb(120, 124, 130)); Strip(at + dir * 0.03f + V(-0.016f, 0.043f, 0f), at + dir * 0.03f + V(0.016f, 0.043f, 0f), 0.012f, 0.012f, 0.003f); Turned(at - dir * 0.02f + V(0f, 0.037f, 0f), V(0f, 1f, 0.2f), 10, V(0.006f, 0f), V(0.006f, 0.004f), V(0f, 0.005f)); } else { Turned(at + V(0f, 0.012f, 0f), V(-1f, 0f, 0f), 20, Soft(0.003f, V(0f, -0.02f), V(0.026f, -0.02f), V(0.026f, 0.02f), V(0f, 0.02f))); On(Mat.Rubber, Coal); Ridged(at + V(-0.02f, 0.012f, 0f), V(-1f, 0f, 0f), 0.03f, 0.02f, 20, 0.002f); }
                On(Mat.Rubber, Coal); var side = Vector3.Normalize(Vector3.Cross(dir, Y)); Cable(0.0032f, 5, at - dir * 0.045f, a + dir * 0.36f + side * 0.018f, a + dir * 0.24f - side * 0.017f + V(0f, 0.01f, 0f), a + dir * 0.1f + side * 0.016f, V(s * 0.07f, 0.03f, -0.1f), V(s * 0.06f, 0.12f, -0.17f));
            });
        }
        // What one hears with, over the left bar
        In(Turn(70f) * Roll(12f) * Move(-0.205f, -0.23f, -0.44f), () => Headset(Coal, true));
    }

    // ---- the camera ----

    /// <summary>A camera on its plate; it looks to +z. big: with a screen on top for whoever stands behind it.</summary>
    void TvCamera(int number, bool big)
    {
        var body = Rgb(46, 48, 53, 0.95f); const float mid = 0.122f; bool air = number == 1; On(Mat.Steel, Plated); Block(-0.046f, 0f, -0.15f, 0.046f, 0.016f, 0.14f, 0.003f); On(Mat.Paint, body); Cut(Rounded(0.15f, 0.208f, 0.022f, 4), P(0f, mid, 0f), D(X), D(Y), D(Z), -0.165f, 0.175f, 0.006f, true, true); On(Mat.Paint, Soot); Block(-0.079f, 0.034f, -0.14f, -0.074f, 0.206f, 0.128f, 0.002f); Small("cam side", V(-0.0793f, 0.12f, -0.006f), -Z, Y, 0.25f); Block(0.074f, 0.04f, -0.14f, 0.079f, 0.2f, 0.128f, 0.002f); Panel(0f, mid, 0.13f, 0.19f, 0.01f, -0.185f, -0.165f, 0.004f, false); On(Mat.Paint, Coal); Panel(0f, mid + 0.006f, 0.108f, 0.16f, 0.012f, -0.245f, -0.185f, 0.007f, false);
        Fine(() =>
        {
            In(Stand(V(0.079f, 0f, 0f), -X), () => { Slits(-0.12f, 0.07f, -0.05f, 0.17f, -0.0006f, 9, true); Small("cam " + number, V(0.05f, 0.125f, -0.0006f), X, Y, 0.082f); foreach (float x in new[] { -0.13f, 0.118f }) foreach (float y in new[] { 0.05f, 0.19f }) { On(Mat.Steel, Plated); Screw(x, y, 0f, -Z, 0.0035f); } }); for (int k = 0; k < 4; k++) Led(-0.024f + 0.016f * k, 0.188f, -0.245f, -Z, 0.0032f, k < 3 ? Rgb(60, 255, 120) : Rgb(60, 70, 64)); Front("s code", 0f, 0.1f, -0.2454f, 0.082f); foreach (float y in new[] { 0.05f, 0.07f }) { On(Mat.Steel, Chrome); Turned(V(0.052f, y, -0.185f), -Z, 12, V(0.008f, 0f), V(0.008f, 0.014f), V(0f, 0.014f)); }
            On(Mat.Rubber, Coal); Cable(0.0068f, 8, V(0.052f, 0.05f, -0.19f), V(0.054f, 0.045f, -0.235f), V(0.06f, -0.01f, -0.26f), V(0.075f, -0.1f, -0.2f), V(0.09f, -0.2f, -0.1f), V(0.12f, -0.3f, -0.02f)); Cable(0.0038f, 6, V(0.052f, 0.07f, -0.19f), V(0.056f, 0.085f, -0.24f), V(0.07f, 0.15f, -0.25f), V(0.05f, 0.25f, -0.2f), V(0.03f, 0.3f, -0.1f)); Front("sticky b", -0.03f, 0.055f, -0.2458f, 0.036f);
            // A microphone in its clip, wrapped in foam
            On(Mat.Paint, Coal); Block(0.055f, 0.24f, 0.045f, 0.09f, 0.29f, 0.075f, 0.005f); Block(0.02f, 0.245f, 0.05f, 0.056f, 0.26f, 0.07f, 0.002f); On(Mat.Steel, Rgb(70, 72, 78)); Bar(V(0.072f, 0.293f, -0.07f), V(0.072f, 0.293f, 0.1f), 0.0095f, 12); On(Mat.Cloth, Soot); Turned(V(0.072f, 0.293f, 0.08f), Z, 16, Soft(0.012f, V(0f, 0f), V(0.018f, 0f), V(0.0205f, 0.19f), V(0f, 0.195f))); On(Mat.Rubber, Coal); Cable(0.0026f, 5, V(0.072f, 0.293f, -0.07f), V(0.07f, 0.28f, -0.12f), V(0.045f, 0.24f, -0.15f), V(0.03f, 0.225f, -0.14f));
        });
        // The handle on top
        On(Mat.Paint, Soot); Pipe(0.0125f, 10, false, Smooth(4, V(0f, 0.22f, 0.13f), V(0f, 0.262f, 0.128f), V(0f, 0.28f, 0.105f), V(0f, 0.282f, 0f), V(0f, 0.28f, -0.075f), V(0f, 0.262f, -0.1f), V(0f, 0.22f, -0.102f))); On(Mat.Rubber, Coal); Bar(V(0f, 0.282f, 0.075f), V(0f, 0.282f, -0.05f), 0.0172f, 14);
        if (big)
        {
            const float y = 0.42f; On(Mat.Paint, Soot); foreach (int s in new[] { -1, 1 }) { Strip(V(s * 0.03f, 0.285f, 0.02f), V(s * 0.122f, 0.33f, 0.0f), 0.022f, 0.014f, 0.003f); Strip(V(s * 0.122f, 0.325f, 0f), V(s * 0.122f, y, -0.015f), 0.024f, 0.01f, 0.003f); } On(Mat.Paint, body); Panel(0f, y, 0.228f, 0.152f, 0.012f, -0.05f, 0.012f, 0.005f); Front("viewfinder", 0f, y + 0.004f, -0.0506f, 0.198f, 1.1f);
            // Its hood
            On(Mat.Cloth, Coal); m.BothSides(() => { m.Flat(P(-0.114f, y + 0.076f, -0.05f), P(0.114f, y + 0.076f, -0.05f), P(0.122f, y + 0.092f, -0.17f), P(-0.122f, y + 0.092f, -0.17f), D(Y)); foreach (int s in new[] { -1, 1 }) m.Flat(P(s * 0.114f, y - 0.076f, -0.05f), P(s * 0.114f, y + 0.076f, -0.05f), P(s * 0.122f, y + 0.092f, -0.17f), P(s * 0.122f, y - 0.02f, -0.12f), D(X * s)); }); Fine(() => { for (int k = 0; k < 5; k++) { On(Mat.Rubber, Rgb(90, 94, 100)); Turned(V(-0.08f + 0.022f * k, y - 0.0645f, -0.05f), -Z, 10, V(0.0045f, 0f), V(0.0045f, 0.003f), V(0f, 0.0035f)); } foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Coal); Ridged(V(s * 0.127f, y, -0.015f), X * s, 0.017f, 0.014f, 14, 0.0014f); } });
            On(Mat.Paint, Coal); Block(-0.045f, y + 0.076f, -0.035f, 0.045f, y + 0.112f, 0.008f, 0.004f); m.Shining(air ? Rgb(255, 32, 24) : Rgb(70, 12, 12), air ? 1.8f : 0.8f); Block(-0.038f, y + 0.082f, 0.008f, 0.038f, y + 0.106f, 0.0115f, 0.001f); Block(-0.012f, y + 0.09f, -0.0365f, 0.012f, y + 0.1f, -0.035f, 0f); if (air) m.Halo(P(0f, y + 0.094f, 0.03f), 0.24f, Rgb(255, 40, 30), 0.4f, Shine.Steady, 0f, D(Z)); Fine(() => Rear("cam " + number, 0f, y, 0.0126f, 0.09f));
        }
        else { m.Shining(Rgb(255, 32, 24), 1.8f, Shine.Blink); m.Ball(P(0.045f, 0.236f, 0.15f), 0.009f, Few(10), Few(7)); m.Halo(P(0.045f, 0.236f, 0.165f), 0.16f, Rgb(255, 40, 30), 0.4f, Shine.Blink); }
        BigLens(mid);
    }

    /// <summary>A long lens with its rings, from the front of the camera on.</summary>
    void BigLens(float y)
    {
        void Ring(float z, params Vector2[] line) => Turned(V(0f, y, z), Z, 34, line); On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); Ring(0.175f, V(0.058f, 0f), V(0.058f, 0.013f), V(0.051f, 0.016f), V(0.051f, 0.034f)); Ring(0.283f, V(0.054f, -0.002f), V(0.0555f, 0.002f), V(0.0555f, 0.05f), V(0.062f, 0.057f), V(0.062f, 0.1f), V(0.0585f, 0.103f), V(0.0585f, 0.108f), V(0.0695f, 0.114f), V(0.0695f, 0.136f)); On(Mat.Rubber, Rgb(26, 27, 30)); Ridged(V(0f, y, 0.206f), Z, 0.0545f, 0.03f, 44, 0.0014f); Ridged(V(0f, y, 0.243f), Z, 0.0575f, 0.036f, 48, 0.0014f); Ridged(V(0f, y, 0.348f), Z, 0.0655f, 0.032f, 52, 0.0014f);
        On(Mat.Paint, Rgb(24, 25, 28, 0.9f)); Ring(0.418f, V(0.07f, 0f), V(0.0835f, 0.018f), V(0.091f, 0.098f), V(0.0875f, 0.098f), V(0.08f, 0.02f), V(0.0655f, 0.01f)); On(Mat.Paint, new Vector4(0.012f, 0.010f, 0.030f, 2f)); Ring(0.424f, V(0.0655f, 0f), V(0.052f, 0.011f), V(0.032f, 0.0185f), V(0f, 0.0215f)); Fine(() =>
        {
            In(Tip(90f) * Move(0f, y, 0f), () => { Wrap("lens zoom", 0f, 0f, 0.288f, 0.312f, 0.0558f, 0.0558f, -150f, 150f, 24); Wrap("lens", 0f, 0f, 0.236f, 0.2425f, 0.0555f, 0.0555f, -120f, 120f, 20); }); On(Mat.Paint, Crimson); Ring(0.4f, V(0.0697f, 0f), V(0.0702f, 0.001f), V(0.0702f, 0.004f), V(0.0697f, 0.005f)); On(Mat.Paint, Snowy); Block(-0.0012f, y + 0.0505f, 0.196f, 0.0012f, y + 0.0518f, 0.204f);
            // The motor that zooms, beside it, with its rocker
            On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Block(0.05f, y - 0.062f, 0.2f, 0.098f, y + 0.05f, 0.34f, 0.013f); On(Mat.Rubber, Rgb(18, 18, 20)); Block(0.062f, y + 0.05f, 0.235f, 0.09f, y + 0.058f, 0.3f, 0.004f); On(Mat.Paint, Crimson); Turned(V(0.076f, y + 0.05f, 0.32f), Y, 12, V(0.007f, 0f), V(0.0065f, 0.004f), V(0f, 0.005f)); On(Mat.Rubber, Coal); Cable(0.0036f, 6, V(0.074f, y - 0.06f, 0.21f), V(0.08f, y - 0.085f, 0.18f), V(0.07f, y - 0.06f, 0.14f), V(0.074f, y - 0.03f, 0.1f)); Band(Z, 0.06f, 0.003f, false, V(0.092f, y + 0.045f, 0.27f), V(0.118f, y + 0.02f, 0.27f), V(0.124f, y - 0.02f, 0.27f), V(0.094f, y - 0.058f, 0.27f));
        });
    }

    // ---- the crane ----

    static readonly Vector3 CraneFoot = new(17.35f, 0f, 50.15f), CraneTip = new(14.3f, 4.62f, 42.4f);

    void Crane()
    {
        Vector3 pivot = CraneFoot + Y * 1.86f, way = CraneTip - pivot; float reach = way.Length(), rise = MathF.Asin(way.Y / reach) * 180f / MathF.PI; var ahead = Vector3.Normalize(new Vector3(way.X, 0f, way.Z)); var level = Stand(pivot, ahead);
        Group("crane foot", CraneFoot + Y, () => Twice(() => In(Stand(new(CraneFoot.X, Low, CraneFoot.Z), ahead), () => Dolly(1.86f - Low)))); Group("crane arm", pivot + way * 0.4f, () => Twice(() => In(level, () => In(Tip(-rise), () => Arm(reach))))); Group("crane head", CraneTip - Y * 0.4f, () => Twice(() => In(Stand(CraneTip, ahead), () => CraneHead())));
    }

    /// <summary>What it stands on: wheels, jacks, a column, and the fork that holds the arm.</summary>
    void Dolly(float high)
    {
        for (int k = 0; k < 4; k++)
        {
            float a = (k + 0.5f) * MathF.PI / 2f; var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); On(Mat.Paint, Rgb(34, 36, 41, 0.9f)); Strip(o * 0.06f + V(0f, 0.27f, 0f), o * 0.76f + V(0f, 0.27f, 0f), 0.07f, 0.07f, 0.006f); Strip(o * 0.07f + V(0f, 1.0f, 0f), o * 0.56f + V(0f, 0.3f, 0f), 0.04f, 0.04f, 0.004f); var hub = o * 0.7f + side * 0.095f + V(0f, 0.145f, 0f); On(Mat.Rubber, Rgb(28, 29, 32)); Turned(hub, side, 30, V(0.082f, 0f), V(0.12f, 0.002f), V(0.138f, 0.012f), V(0.145f, 0.028f), V(0.145f, 0.05f), V(0.138f, 0.066f), V(0.12f, 0.076f), V(0.082f, 0.078f)); On(Mat.Paint, Rgb(206, 210, 214, 1.1f)); foreach (int e in new[] { -1, 1 }) Turned(hub + side * (e > 0 ? 0.076f : 0.002f), side * e, 24, V(0.084f, 0f), V(0.078f, -0.008f), V(0.03f, -0.006f), V(0.026f, 0.008f), V(0f, 0.01f)); On(Mat.Steel, Plated); Strip(o * 0.7f + V(0f, 0.27f, 0f), hub - side * 0.008f, 0.05f, 0.014f, 0.002f);
            // A jack that takes the weight off the wheel
            On(Mat.Steel, Chrome); Bar(o * 0.82f + V(0f, 0.03f, 0f), o * 0.82f + V(0f, 0.42f, 0f), 0.0125f, 10); On(Mat.Paint, Rgb(34, 36, 41, 0.9f)); Turned(o * 0.82f + V(0f, 0.225f, 0f), Y, 16, V(0.03f, 0f), V(0.03f, 0.09f), V(0f, 0.09f)); On(Mat.Paint, Yellow); Turned(o * 0.82f, Y, 22, Soft(0.004f, V(0f, 0f), V(0.075f, 0f), V(0.07f, 0.014f), V(0.024f, 0.032f), V(0f, 0.034f))); Fine(() => { On(Mat.Steel, Chrome); for (int i = 0; i < 9; i++) Turned(o * 0.82f + V(0f, 0.05f + 0.018f * i, 0f), Y, 10, V(0.0125f, 0f), V(0.0145f, 0.004f), V(0.0125f, 0.008f)); Bar(o * 0.82f + V(0f, 0.41f, 0f) - side * 0.07f, o * 0.82f + V(0f, 0.41f, 0f) + side * 0.07f, 0.006f, 8); On(Mat.Rubber, Coal); m.Ball(P(o * 0.82f + V(0f, 0.41f, 0f) + side * 0.075f), 0.0125f, 12, 8); On(Mat.Steel, Plated); for (int i = 0; i < 5; i++) { float b = i * MathF.Tau / 5f; var q = side * 0.0805f + (o * MathF.Cos(b) + Y * MathF.Sin(b)) * 0.05f; Turned(hub + q - side * 0.01f, side, 6, V(0.006f, 0f), V(0.006f, 0f), V(0.006f, 0.006f), V(0f, 0.0065f)); } });
        }
        On(Mat.Paint, Rgb(34, 36, 41, 0.9f)); Turned(0f, 0.2f, 0f, 24, Soft(0.006f, V(0f, 0f), V(0.11f, 0f), V(0.11f, 0.13f), V(0.062f, 0.15f), V(0.062f, high - 0.52f), V(0.09f, high - 0.5f), V(0.09f, high - 0.46f), V(0f, high - 0.46f))); On(Mat.Steel, Silver); Turned(0f, high - 0.262f, 0f, 30, V(0.115f, 0f), V(0.12f, 0.004f), V(0.12f, 0.03f), V(0.115f, 0.034f), V(0f, 0.034f)); On(Mat.Paint, Rgb(120, 26, 32, 1.1f)); foreach (int s in new[] { -1, 1 }) Cut([V(-0.085f, high - 0.23f), V(0.085f, high - 0.23f), V(0.045f, high + 0.035f), V(0.02f, high + 0.055f), V(-0.02f, high + 0.055f), V(-0.045f, high + 0.035f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * 0.115f - 0.007f, s * 0.115f + 0.007f, 0.002f, true, true); Block(-0.122f, high - 0.23f, -0.085f, 0.122f, high - 0.212f, 0.085f, 0.003f); On(Mat.Steel, Chrome); Bar(V(-0.15f, high, 0f), V(0.15f, high, 0f), 0.0165f, 14);
        Fine(() => { On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { Turned(V(s * 0.1225f, high, 0f), X * s, 6, V(0.028f, 0f), V(0.028f, 0f), V(0.028f, 0.014f), V(0f, 0.015f)); for (int k = 0; k < 3; k++) Turned(V(s * 0.1225f, high - 0.19f, -0.055f + 0.055f * k), X * s, 6, V(0.0095f, 0f), V(0.0095f, 0f), V(0.0095f, 0.006f), V(0f, 0.0065f)); } On(Mat.Paint, Coal); Pipe(0.007f, 8, false, V(0.1f, high - 0.25f, -0.06f), V(0.17f, high - 0.25f, -0.1f), V(0.22f, high - 0.27f, -0.12f)); m.Ball(P(0.222f, high - 0.272f, -0.121f), 0.014f, 12, 8); In(Turn(180f), () => { Wrap("load", 0f, 0f, 0.62f, 0.68f, 0.0628f, 0.0628f, -50f, 50f, 8); Wrap("s club", 0f, 0f, 0.8f, 0.87f, 0.0628f, 0.0628f, -52f, 52f, 8); }); On(Mat.Rubber, Coal); Loops(-0.75f, 0f, -0.1f, 0.18f, 0.009f, 6, 8); });
    }

    /// <summary>The arm along z, its axle at 0: five pieces that get thinner, ropes that keep it straight, weights at the back.</summary>
    void Arm(float reach)
    {
        const float back = 1.32f; float[] cuts = [-back, 0.55f, 2.6f, 4.7f, 6.7f, reach]; float W(float z) => 0.105f - 0.045f * Math.Clamp(z / reach, 0f, 1f); float H(float z) => 0.17f - 0.08f * Math.Clamp(z / reach, 0f, 1f); var black = Rgb(30, 32, 36, 1.1f); for (int k = 0; k + 1 < cuts.Length; k++)
        {
            float z0 = cuts[k], z1 = cuts[k + 1]; On(Mat.Paint, black); var shape = Rounded(1f, 1f, 0.16f, 3); Loft(shape, 1, t => { float z = z0 + (z1 - z0) * t; return (V(0f, 0f, z), X * W(z), Y * H(z)); }); if (k == 0) continue; On(Mat.Steel, Silver); foreach (float z in new[] { z0 - 0.012f, z0 + 0.001f }) Cut(Rounded(W(z0) + 0.05f, H(z0) + 0.05f, 0.02f, 3), P(0f, 0f, 0f), D(X), D(Y), D(Z), z, z + 0.011f, 0.0015f, true, true); int n = k; Fine(() => { On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Turned(V(a * (W(z0) / 2f + 0.012f), b * (H(z0) / 2f + 0.012f), z0 + (e > 0 ? 0.012f : -0.012f)), Z * e, 6, V(0.0075f, 0f), V(0.0075f, 0f), V(0.0075f, 0.0065f), V(0f, 0.007f)); float at = z0 + 0.4f; Small("load", V(-W(at) / 2f - 0.0015f, 0f, at), -Z, Y, 0.13f); Small("load", V(W(at) / 2f + 0.0015f, 0f, at), Z, Y, 0.13f); Small("s club", V(-W(at) / 2f - 0.0015f, 0f, at + 0.9f), -Z, Y, 0.12f); Small(n % 2 == 0 ? "s hurry" : "s slide", V(W(at) / 2f + 0.0015f, 0f, at + 0.9f), Z, Y, 0.14f); });
        }
        // King post and ropes above, a rod below that keeps the head level
        On(Mat.Steel, Silver); foreach (int s in new[] { -1, 1 }) Bar(V(s * 0.075f, 0.05f, 0.12f), V(0f, 0.62f, 0.12f), 0.0125f, 10); Bar(V(-0.09f, 0.05f, 0.12f), V(0.09f, 0.05f, 0.12f), 0.0125f, 10); On(Mat.Steel, Plated); foreach (var (z, y) in new[] { (reach - 0.25f, 0.075f), (4.7f, 0.09f), (-back + 0.1f, 0.11f) }) Bar(V(0f, 0.6f, 0.12f), V(0f, y, z), 0.0032f, 5); Bar(V(0f, -0.155f, -0.06f), V(0f, -0.12f, reach - 0.02f), 0.0105f, 8); Fine(() => { foreach (float z in new[] { 0.55f, 2.6f, 4.7f, 6.7f }) { On(Mat.Paint, Coal); float t = Math.Clamp((z + 0.06f) / (reach + 0.04f), 0f, 1f), y = -0.155f + 0.035f * t; Strip(V(0f, -H(z) / 2f, z + 0.05f), V(0f, y - 0.018f, z + 0.05f), 0.022f, 0.03f, 0.003f); } On(Mat.Steel, Chrome); Turned(V(-0.018f, 0.61f, 0.12f), X, 20, V(0.02f, 0f), V(0.036f, 0f), V(0.03f, 0.018f), V(0.036f, 0.036f), V(0.02f, 0.036f)); foreach (float z in new[] { reach - 0.25f, 4.7f }) Turned(V(0f, z > 6f ? 0.08f : 0.1f, z - 0.06f), V(0f, 0.6f, 0.12f) - V(0f, 0.08f, z), 8, V(0f, 0f), V(0.008f, 0.004f), V(0.008f, 0.07f), V(0f, 0.075f)); });
        // Cables run along its side, held by ties
        On(Mat.Rubber, Coal); for (int k = 0; k < 2; k++) { float r = k == 0 ? 0.0072f : 0.0048f, lift = k == 0 ? -0.02f : 0.012f; Pipe(r, 7, false, Enumerable.Range(0, 15).Select(i => { float z = -0.7f + (reach + 0.62f) * i / 14f; return V(W(z) / 2f + r + 0.001f, lift + 0.006f * MathF.Sin(i * 2.4f + k), z); }).ToArray()); } Fine(() => { On(Mat.Cloth, Royal); for (float z = 0.2f; z < reach; z += 0.62f) { float w = W(z) / 2f + 0.001f, h = H(z) / 2f + 0.001f; Band(Z, 0.022f, 0.0016f, true, V(-w, -h, z), V(w, -h, z), V(w + 0.016f, -0.03f, z), V(w + 0.013f, 0.022f, z), V(w, h, z), V(-w, h, z)); } });
        // Weights on a bar, a screen, and the grips one steers it with
        On(Mat.Steel, Chrome); Bar(V(-0.34f, 0f, -back + 0.1f), V(0.34f, 0f, -back + 0.1f), 0.0145f, 12); foreach (int s in new[] { -1, 1 }) { for (int k = 0; k < 4; k++) { On(Mat.Paint, k == 3 ? Rgb(150, 30, 34, 0.8f) : Rgb(48, 50, 55, 0.8f)); float x = s * (0.085f + k * 0.047f), r = k == 3 ? 0.11f : 0.15f; Turned(V(x, 0f, -back + 0.1f), X * s, 32, V(0.02f, 0.002f), V(0.05f, 0.002f), V(0.055f, 0.006f), V(r - 0.022f, 0.006f), V(r - 0.016f, 0f), V(r - 0.004f, 0f), V(r, 0.005f), V(r, 0.038f), V(r - 0.004f, 0.043f), V(r - 0.016f, 0.043f), V(r - 0.022f, 0.037f), V(0.055f, 0.037f), V(0.05f, 0.041f), V(0.02f, 0.041f)); } On(Mat.Steel, Silver); Turned(V(s * 0.276f, 0f, -back + 0.1f), X * s, 16, V(0.032f, 0f), V(0.032f, 0.018f), V(0.02f, 0.02f), V(0.02f, 0.03f), V(0f, 0.031f)); }
        On(Mat.Paint, black); Cut(Rounded(0.62f, 0.026f, 0.0129f, 4), P(0f, 0.1f, -back - 0.09f), D(X), D(Y), D(Z), -0.013f, 0.013f, 0f, true, true); foreach (int s in new[] { -1, 1 }) { Strip(V(s * 0.05f, 0.06f, -back + 0.02f), V(s * 0.05f, 0.1f, -back - 0.09f), 0.03f, 0.012f, 0.002f); On(Mat.Rubber, Coal); Bar(V(s * 0.2f, 0.1f, -back - 0.09f), V(s * 0.32f, 0.1f, -back - 0.09f), 0.0185f, 14); On(Mat.Paint, black); } Strip(V(0f, 0.08f, -back + 0.25f), V(0f, 0.3f, -back + 0.17f), 0.03f, 0.016f, 0.003f); In(Tip(24f) * Move(0f, 0.36f, -back + 0.14f), () => { On(Mat.Paint, Coal); Panel(0f, 0f, 0.3f, 0.19f, 0.012f, -0.014f, 0.018f, 0.005f); Front("viewfinder", 0f, 0.004f, -0.0146f, 0.276f, 1.1f); }); Fine(() => { In(Tip(24f) * Move(0f, 0.36f, -back + 0.14f), () => { for (int k = 0; k < 5; k++) Led(0.09f + 0.012f * k, -0.086f, -0.014f, -Z, 0.0028f, k == 0 ? Rgb(60, 255, 120) : Rgb(80, 90, 100)); }); On(Mat.Rubber, Coal); Cable(0.0042f, 6, V(0.05f, 0.33f, -back + 0.17f), V(0.09f, 0.22f, -back + 0.22f), V(0.07f, 0.06f, -back + 0.4f), V(0.056f, 0f, -0.7f)); Rear("s tour", 0f, 0.352f, -back + 0.171f, 0.14f); });
        On(Mat.Rubber, Coal); Cable(0.0078f, 7, V(0.06f, -0.02f, -0.7f), V(0.12f, -0.3f, -0.72f), V(0.16f, -0.9f, -0.5f), V(0.22f, -1.5f, -0.42f));
    }

    /// <summary>What hangs at its end: a motor to turn, one to tilt, and a camera between two plates. The tip of the arm is at 0.</summary>
    void CraneHead()
    {
        var grey = Rgb(38, 40, 45, 1f); On(Mat.Steel, Silver); Block(-0.045f, -0.12f, -0.05f, 0.045f, 0.055f, 0.06f, 0.006f); On(Mat.Paint, grey); Turned(0f, -0.3f, 0f, 28, Soft(0.005f, V(0f, 0f), V(0.056f, 0f), V(0.056f, 0.13f), V(0.034f, 0.15f), V(0.034f, 0.19f), V(0f, 0.19f))); On(Mat.Steel, Silver); Turned(0f, -0.318f, 0f, 28, V(0.05f, 0f), V(0.062f, 0.004f), V(0.062f, 0.014f), V(0.05f, 0.018f)); On(Mat.Paint, grey); Block(-0.155f, -0.342f, -0.045f, 0.155f, -0.318f, 0.045f, 0.006f); foreach (int s in new[] { -1, 1 }) Block(s * 0.146f - 0.009f, -0.72f, -0.045f, s * 0.146f + 0.009f, -0.33f, 0.045f, 0.004f); Turned(V(0.155f, -0.66f, 0f), X, 26, Soft(0.005f, V(0f, 0f), V(0.05f, 0f), V(0.05f, 0.075f), V(0f, 0.075f))); On(Mat.Steel, Silver); Turned(V(-0.155f, -0.66f, 0f), -X, 20, Soft(0.003f, V(0f, 0f), V(0.03f, 0f), V(0.03f, 0.014f), V(0f, 0.014f)));
        In(Tip(24f) * Move(0f, -0.66f, 0f), () => { On(Mat.Steel, Silver); Block(-0.137f, -0.135f, -0.05f, 0.137f, -0.12f, 0.05f, 0.003f); foreach (int s in new[] { -1, 1 }) Block(s * 0.13f - 0.006f, -0.135f, -0.03f, s * 0.13f + 0.006f, 0.03f, 0.03f, 0.002f); In(Move(0f, -0.12f, -0.02f), () => TvCamera(3, false)); });
        Fine(() => { On(Mat.Rubber, Coal); Cable(0.0062f, 7, V(0.052f, 0f, -0.1f), V(0.085f, -0.1f, -0.1f), V(0.1f, -0.25f, -0.09f), V(0.175f, -0.36f, -0.08f), V(0.19f, -0.55f, -0.09f), V(0.16f, -0.72f, -0.16f), V(0.07f, -0.72f, -0.22f)); Cable(0.0042f, 6, V(0.045f, 0f, -0.1f), V(0.07f, -0.12f, -0.07f), V(0.06f, -0.2f, -0.03f)); Small("s club", V(-0.1556f, -0.5f, 0f), -Z, Y, 0.07f); Small("s fragile", V(0.1556f, -0.5f, 0f), Z, Y, 0.07f); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -0.03f, 0.03f }) Turned(V(s * 0.1f, -0.318f, z), Y, 6, V(0.007f, 0f), V(0.007f, 0f), V(0.007f, 0.006f), V(0f, 0.0065f)); });
    }
}
