using System.Numerics;
using Curling;

/// <summary>Hogline Coffee: the stand in a corner, open for the crowd.</summary>
sealed partial class Hall
{
    static readonly Vector4 Enamel = Rgb(14, 78, 48, 1.3f), Oak = Rgb(178, 128, 78, 1f), Dark_ = Rgb(74, 48, 32, 0.9f), Brass = Rgb(206, 164, 84, 1.2f);

    /// <summary>In the corner across from the stones. Its front looks at the ice: customers at -z, whoever makes the coffee behind the counter.</summary>
    void Coffee() => In(Stand(new(0f, Low, 0f), -Z), () => Put(31.3f, 44.6f, X, 0f, () =>
    {
        // Two lamps over the counter, and the sign
        foreach (int s in new[] { -1, 1 }) lamps.Add(Lamp.Bulb(zone, P(s * 0.78f, 1.99f, -0.78f), 0.045f, L(Rgb(255, 206, 140), 56f))); lamps.Add(Lamp.Tube(zone, P(-1.5f, 2.7f, 0.62f), P(1.5f, 2.7f, 0.62f), 0.02f, L(Rgb(255, 214, 160), 9f))); lamps.Add(Lamp.Panel(zone, P(0f, 3.02f, -1.12f), D(-X) * 1.4f, D(Y) * 0.25f, L(Rgb(255, 214, 160), 0.8f)));
        Group("coffee", P(0f, 1.3f, 0f), () => Twice(() => { Stall(); CafeBack(); })); Group("coffee counter", P(0f, 1.3f, -0.8f), () => Twice(CounterTop)); Group("coffee front", P(0f, 0.8f, -2.1f), () => Twice(() => { In(Turn(-16f) * Move(1.38f, 0f, -1.75f), () => MenuStand()); In(Move(-0.55f, 0f, -2.15f), StandingTable); In(Turn(6f) * Move(-1.98f, 0f, -0.84f), () => Bin(false, 7)); }));
    }));

    void Stall()
    {
        // The counter: framed fields, a skirting board, a top of oak
        On(Mat.Paint, Enamel with { W = 0.9f }); const float f = -1f; Block(-1.7f, 0f, f + 0.02f, 1.7f, 1.02f, -0.86f, 0f, Model.Side.All & ~Model.Side.Back); var fields = Enumerable.Range(0, 5).Select(k => new Vector4(-1.62f + k * 0.654f, 0.2f, -1.62f + k * 0.654f + 0.624f, 0.92f)).ToArray(); Board(-1.7f, 0f, 1.7f, 1.02f, f, fields); foreach (var o in fields)
        {
            On(Mat.Paint, Enamel with { W = 0.9f }); Hollow(o.X, o.Y, o.Z, o.W, f, f + 0.018f); Fine(() => { On(Mat.Paint, Rgb(214, 190, 130, 1.1f)); foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? o.X + 0.012f : o.Z - 0.012f, y = s < 0 ? o.Y + 0.012f : o.W - 0.012f; Bar(V(x, o.Y + 0.012f, f + 0.016f), V(x, o.W - 0.012f, f + 0.016f), 0.0075f, 8, false); Bar(V(o.X + 0.012f, y, f + 0.016f), V(o.Z - 0.012f, y, f + 0.016f), 0.0075f, 8, false); } });
        }
        On(Mat.Paint, Rgb(214, 190, 130, 1.1f)); Block(-1.71f, 0.94f, f - 0.018f, 1.71f, 0.985f, f, 0.006f); On(Mat.Steel, Plated); Block(-1.7f, 0f, f - 0.004f, 1.7f, 0.13f, f, 0.001f); foreach (int s in new[] { -1, 1 }) { On(Mat.Paint, Enamel with { W = 0.9f }); Block(s * 1.7f - 0.025f, 0f, f, s * 1.7f + 0.025f, 1.02f, 0.98f, 0.004f); }
        On(Mat.Wood, Oak); for (int k = 0; k < 5; k++) Block(-1.8f, 1.02f, -1.16f + k * 0.124f, 1.8f, 1.064f, -1.16f + k * 0.124f + 0.1232f, 0.0035f); On(Mat.Wood, Rgb(150, 112, 74)); Block(-1.66f, 0.5f, -0.86f, 1.66f, 0.52f, -0.5f, 0.002f); On(Mat.Wood, Rgb(196, 160, 116)); if (Rough) Block(-1.66f, 0f, -0.84f, 1.66f, 0.03f, 0.46f); else for (int k = 0; k < 15; k++) Block(-1.66f, 0.014f, -0.84f + k * 0.087f, 1.66f, 0.03f, -0.84f + k * 0.087f + 0.075f, 0.002f); On(Mat.Paint, Cream); foreach (int s in new[] { -1, 1 }) Block(s * 1.672f - 0.003f, 0.03f, -0.86f, s * 1.672f + 0.003f, 1.02f, 0.44f); Block(-1.669f, 0.03f, -0.866f, 1.669f, 1.02f, -0.86f, 0f, Model.Side.Front);
        Fine(() => { Front("wifi", 1.3f, 0.6f, f + 0.0172f, 0.2f); Front("s club", -1.3f, 0.6f, f + 0.0172f, 0.3f); for (int k = 0; k < 6; k++) In(Move(-1.4f + k * 0.13f, 0.52f, -0.66f), () => CupStack(5 + k % 3, k % 2 == 0)); for (int k = 0; k < 3; k++) { On(Mat.Paint, Rgb(186, 146, 98)); Block(0.2f + k * 0.42f, 0.52f, -0.82f, 0.56f + k * 0.42f, 0.74f + 0.03f * k, -0.56f, 0.002f); } On(Mat.Steel, Plated); for (int k = 0; k < 8; k++) Screw(-1.6f + k * 0.457f, 0.065f, f - 0.004f, -Z, 0.0055f, 8); });
        // Four posts, beams, struts
        On(Mat.Wood, Dark_); foreach (int s in new[] { -1, 1 })
        {
            Block(s * 1.72f - 0.035f, 1.064f, -1.03f, s * 1.72f + 0.035f, 2.64f, -0.96f, 0.005f); Block(s * 1.72f - 0.035f, 0f, 0.95f, s * 1.72f + 0.035f, 2.92f, 1.02f, 0.005f); Strip(V(s * 1.72f, 2.6f, -1.0f), V(s * 1.72f, 2.88f, 0.985f), 0.07f, 0.09f, 0.005f); foreach (float z in new[] { -0.995f, 0.985f }) Strip(V(s * 1.68f, 2.2f + (z > 0f ? 0.26f : 0f), z), V(s * 1.32f, 2.58f + (z > 0f ? 0.27f : 0f), z), 0.05f, 0.05f, 0.004f);
        }
        Block(-1.755f, 2.57f, -1.04f, 1.755f, 2.66f, -0.95f, 0.005f); Block(-1.755f, 2.84f, 0.945f, 1.755f, 2.93f, 1.03f, 0.005f);
        // Its awning: striped cloth that hangs through a little, with a scalloped edge
        const int stripes = 13; for (int k = 0; k < stripes; k++)
        {
            float x0 = -1.86f + k * 3.72f / stripes, x1 = x0 + 3.72f / stripes, mid = (x0 + x1) / 2f, half = (x1 - x0) / 2f; Vector3 At(float u, float v) => V(x0 + (x1 - x0) * u, 2.99f - 0.58f * v - 0.028f * MathF.Sin(v * MathF.PI) * (0.6f + 0.4f * MathF.Cos((x0 + (x1 - x0) * u) * 5.2f)), 1.0f - 2.52f * v); On(Mat.Cloth, k % 2 == 0 ? Rgb(14, 78, 48) : Cream); m.BothSides(() => m.Sheet(Rough ? 1 : 2, Rough ? 3 : 9, (u, v) => P(At(u, v)), new(half * 2f, 2.6f)));
            int n = Rough ? 4 : 9; m.BothSides(() => m.Sheet(n, 1, (u, v) => { float a = 2f * u - 1f; return P(V(mid + a * half, v < 0.5f ? At(u, 1f).Y : 2.41f - 0.12f - 0.07f * MathF.Sqrt(MathF.Max(0f, 1f - a * a)), -1.52f - 0.012f * v)); }, new(half * 2f, 0.2f)));
        }
        On(Mat.Steel, Dark); Bar(V(-1.87f, 2.405f, -1.51f), V(1.87f, 2.405f, -1.51f), 0.014f, 10); foreach (float x in new[] { -1.72f, 0f, 1.72f }) { Bar(V(x, 2.62f, -1.0f), V(x, 2.405f, -1.51f), 0.011f, 8); }
        // The sign, its frame, two lamps on swan necks
        On(Mat.Paint, Rgb(26, 24, 24)); Panel(0f, 3.02f, 3.16f, 0.64f, 0.01f, -1.09f, -1.0f, 0.004f); m.Split = 0f; Print("ad hogline", P(0f, 3.02f, -1.0915f), D(X), D(Y), 0.55f, 0.85f); On(Mat.Wood, Oak); foreach (int s in new[] { -1, 1 }) { Block(-1.6f, 3.02f + s * 0.318f - 0.025f, -1.115f, 1.6f, 3.02f + s * 0.318f + 0.025f, -1.0f, 0.005f); Block(s * 1.58f - 0.025f, 2.73f, -1.115f, s * 1.58f + 0.025f, 3.31f, -1.0f, 0.005f); Strip(V(s * 1.2f, 2.66f, -1.0f), V(s * 1.2f, 2.72f, -1.02f), 0.07f, 0.05f); Strip(V(s * 1.2f, 3.3f, -1.0f), V(s * 1.2f, 2.8f, -0.2f), 0.04f, 0.04f, 0.003f); }
        foreach (float x in new[] { -0.8f, 0.8f }) { On(Mat.Steel, Brass); Pipe(0.009f, 8, false, Smooth(5, V(x, 3.34f, -1.05f), V(x, 3.5f, -1.07f), V(x, 3.58f, -1.2f), V(x, 3.54f, -1.32f), V(x, 3.47f, -1.36f))); In(Tip(-22f) * Move(x, 3.47f, -1.36f), () => { On(Mat.Paint, Enamel); Turned(0f, 0f, 0f, 20, V(0.075f, -0.09f), V(0.07f, -0.07f), V(0.036f, -0.03f), V(0.02f, 0f), V(0.016f, 0.02f), V(0f, 0.022f)); On(Mat.Paint, White); Turned(0f, 0f, 0f, 20, V(0.02f, -0.012f), V(0.034f, -0.034f), V(0.068f, -0.072f), V(0.0745f, -0.09f)); m.Shining(Rgb(255, 226, 180), 1.5f); m.Ball(P(0f, -0.055f, 0f), 0.024f, Few(12), Few(8)); }); }
        // Bulbs along the edge of the awning, and two real lamps over the counter
        var line = Enumerable.Range(0, 11).Select(k => { float x = -1.84f + k * 0.368f; return V(x, 2.385f - (k % 2 == 1 ? 0.06f : 0f), -1.548f); }).ToArray(); On(Mat.Rubber, Coal); Cable(0.0032f, 5, line); foreach (var p in line) { On(Mat.Rubber, Coal); Turned(p, -Y, 10, V(0f, -0.004f), V(0.0095f, 0f), V(0.0095f, 0.022f)); m.Shining(Rgb(255, 214, 150), 1.55f); m.Ball(P(p - V(0f, 0.037f, 0f)), 0.0185f, Few(12), Few(8)); m.Halo(P(p - V(0f, 0.037f, 0f)), 0.13f, Rgb(255, 196, 120), 0.3f); }
        foreach (int s in new[] { -1, 1 }) { float x = s * 0.78f; On(Mat.Rubber, Coal); Cable(0.0036f, 6, V(x, 2.62f, -0.96f), V(x, 2.5f, -0.8f), V(x, 2.2f, -0.78f)); On(Mat.Steel, Brass); Turned(V(x, 2.13f, -0.78f), Y, 16, V(0.024f, 0f), V(0.024f, 0.04f), V(0.014f, 0.06f), V(0.006f, 0.075f)); On(Mat.Paint, Enamel); Turned(V(x, 2.0f, -0.78f), Y, 32, V(0.178f, 0f), V(0.18f, 0.004f), V(0.172f, 0.03f), V(0.14f, 0.075f), V(0.085f, 0.112f), V(0.04f, 0.13f), V(0.024f, 0.134f)); On(Mat.Paint, White); Turned(V(x, 2.0f, -0.78f), Y, 32, V(0.03f, 0.128f), V(0.083f, 0.108f), V(0.137f, 0.072f), V(0.169f, 0.028f), V(0.1775f, 0f)); m.Shining(Rgb(255, 220, 168), 1.75f); m.Ball(P(x, 2.05f, -0.78f), 0.034f, Few(14), Few(10)); m.Halo(P(x, 2.03f, -0.78f), 0.55f, Rgb(255, 206, 140), 0.34f); }
        // Open, says a sign on two chains
        In(Move(-1.25f, 2.13f, -1.44f), () => { On(Mat.Paint, Enamel); Panel(0f, 0f, 0.4f, 0.176f, 0.008f, -0.008f, 0.008f, 0.002f); Front("open", 0f, 0f, -0.0086f, 0.39f); Rear("open", 0f, 0f, 0.0086f, 0.39f); On(Mat.Steel, Brass); foreach (int s in new[] { -1, 1 }) Pipe(0.002f, 5, false, V(s * 0.17f, 0.085f, 0f), V(s * 0.17f, 0.3f, -0.03f)); });
    }

    /// <summary>What stands behind: a cupboard, a cold one with a glass door, shelves, the menu.</summary>
    void CafeBack()
    {
        On(Mat.Wood, Rgb(150, 104, 66)); for (int k = 0; k < 9; k++) Block(-1.68f, 0.96f + k * 0.2f, 0.93f, 1.68f, 0.96f + k * 0.2f + 0.192f, 0.955f, 0.003f, Model.Side.All & ~Model.Side.Front); On(Mat.Rubber, Rgb(18, 14, 12)); Block(-1.68f, 0.9f, 0.955f, 1.68f, 2.8f, 0.96f, 0f, Model.Side.Back | Model.Side.Front); const float f = 0.46f;
        On(Mat.Paint, Rgb(228, 222, 206, 1f)); Block(-0.72f, 0.08f, f, 1.66f, 0.9f, 0.95f, 0f, Model.Side.Back | Model.Side.Left | Model.Side.Right); On(Mat.Paint, Coal); Block(-1.66f, 0f, f + 0.06f, 1.66f, 0.08f, 0.95f, 0f, Model.Side.Back); for (int k = 0; k < 4; k++) { float x = -0.425f + k * 0.59f; On(Mat.Paint, Rgb(228, 222, 206, 1f)); Panel(x, 0.49f, 0.575f, 0.79f, 0.004f, f - 0.02f, f - 0.001f, 0.003f, false); Fine(() => { On(Mat.Paint, Rgb(214, 206, 188, 1f)); Panel(x, 0.49f, 0.44f, 0.65f, 0.004f, f - 0.0225f, f - 0.02f, 0.002f, false); On(Mat.Steel, Brass); float side = k % 2 == 0 ? 1f : -1f; Turned(V(x + side * 0.25f, 0.62f, f - 0.02f), -Z, 14, V(0.006f, 0f), V(0.006f, 0.012f), V(0.014f, 0.018f), V(0.0145f, 0.024f), V(0.008f, 0.029f), V(0f, 0.03f)); foreach (float y in new[] { 0.2f, 0.78f }) Bar(V(x - side * 0.288f, y - 0.025f, f - 0.018f), V(x - side * 0.288f, y + 0.025f, f - 0.018f), 0.005f, 8); }); }
        On(Mat.Wood, Oak); Block(-1.68f, 0.9f, f - 0.05f, 1.68f, 0.94f, 0.955f, 0.005f);
        // The cold one, lit from inside
        const float a0 = -1.62f, a1 = -0.78f; On(Mat.Paint, Rgb(36, 38, 42, 1.1f)); Board(-1.66f, 0.04f, -0.74f, 0.9f, f, new Vector4(a0, 0.12f, a1, 0.86f)); On(Mat.Paint, Rgb(236, 238, 240)); Hollow(a0, 0.12f, a1, 0.86f, f, 0.9f); m.Shining(Rgb(226, 238, 255), 1.15f); Block(a0 + 0.02f, 0.845f, f + 0.03f, a1 - 0.02f, 0.858f, f + 0.05f); Fine(() =>
        {
            for (int r = 0; r < 3; r++) { float y = 0.13f + r * 0.245f; if (r > 0) { On(Mat.Steel, Chrome); for (int k = 0; k < 14; k++) Bar(V(a0 + 0.02f + k * 0.0615f, y - 0.004f, f + 0.05f), V(a0 + 0.02f + k * 0.0615f, y - 0.004f, 0.88f), 0.0022f, 4, false); foreach (float z in new[] { f + 0.05f, 0.66f, 0.88f }) Bar(V(a0, y - 0.008f, z), V(a1, y - 0.008f, z), 0.004f, 6, false); } for (int k = 0; k < 9; k++) for (int j = 0; j < 2; j++) { if (R(r * 40 + k * 3 + j, 85) < 0.14f) continue; float x = a0 + 0.06f + k * 0.0895f; int q = r; In(Turn(60f * (R(k + r * 9, 86) - 0.5f)) * Move(x, y, f + 0.1f + j * 0.095f), () => { if (q == 1) Can(); else WaterBottle(0.165f); }); } }
        }); On(Mat.Glass, Vector4.One); m.Picture(P(a0 - 0.02f, 0.1f, f - 0.012f), D(X) * (a1 - a0 + 0.04f), D(Y) * 0.78f, Vector4.Zero); On(Mat.Steel, Alu); foreach (float x in new[] { a0 - 0.012f, a1 + 0.012f }) Block(x - 0.014f, 0.09f, f - 0.022f, x + 0.014f, 0.89f, f, 0.003f); foreach (float y in new[] { 0.1f, 0.88f }) Block(a0, y - 0.014f, f - 0.022f, a1, y + 0.014f, f, 0.003f); On(Mat.Paint, Coal); Block(a1 - 0.006f, 0.38f, f - 0.05f, a1 + 0.016f, 0.62f, f - 0.022f, 0.005f);
        // A strip of light over it all, the menu on the left, shelves on the right
        On(Mat.Steel, Dark); Block(-1.55f, 2.71f, 0.59f, 1.55f, 2.735f, 0.65f, 0.002f); m.Shining(Rgb(255, 222, 176), 1.6f); Block(-1.52f, 2.702f, 0.602f, 1.52f, 2.711f, 0.638f); On(Mat.Steel, Dark); foreach (float x in new[] { -1.4f, 0f, 1.4f }) Bar(V(x, 2.73f, 0.62f), V(x, 2.87f, 0.62f), 0.005f, 6, false);
        In(Move(-0.88f, 1.86f, 0.925f), () => { Front("menu", 0f, 0f, -0.012f, 1.34f); On(Mat.Wood, Oak); foreach (int s in new[] { -1, 1 }) { Block(s * 0.69f - 0.022f, -0.49f, -0.028f, s * 0.69f + 0.022f, 0.49f, 0f, 0.004f); Block(-0.668f, s * 0.47f - 0.022f, -0.027f, 0.668f, s * 0.47f + 0.022f, 0f, 0.004f); } Block(-0.5f, -0.505f, -0.07f, 0.5f, -0.492f, 0f, 0.002f); Fine(() => { foreach (var (x, c) in new[] { (-0.2f, Snowy), (-0.13f, Rgb(170, 220, 90)), (0.05f, Rgb(240, 170, 160)) }) { On(Mat.Paint, c); Bar(V(x, -0.4865f, -0.045f), V(x + 0.055f, -0.4865f, -0.04f), 0.0052f, 8); } }); });
        for (int r = 0; r < 3; r++)
        {
            float y = 1.32f + r * 0.36f; On(Mat.Wood, Oak); Block(0.04f, y, 0.72f, 1.62f, y + 0.026f, 0.93f, 0.003f); On(Mat.Steel, Dark); foreach (float x in new[] { 0.16f, 0.83f, 1.5f }) { Block(x - 0.012f, y - 0.14f, 0.921f, x + 0.012f, y, 0.93f); Block(x - 0.012f, y - 0.006f, 0.74f, x + 0.012f, y, 0.93f); Strip(V(x, y - 0.13f, 0.922f), V(x, y - 0.006f, 0.77f), 0.012f, 0.006f); }
            int row = r; for (int k = 0; k < 11; k++) { float x = 0.115f + k * 0.143f; int n = k; Put_(x, y + 0.026f, 0.83f + 0.02f * (R(row * 11 + k, 87) - 0.5f), 24f * (R(row * 11 + k, 88) - 0.5f), () => { switch (row) { case 0: if (n < 5) Syrup("syrup " + "abc"[n % 3], n); else if (n < 9) CoffeeBag(n % 2 == 0 ? "bag a" : "bag b", n); else Jar(n == 9 ? Rgb(58, 34, 20) : Rgb(216, 186, 130)); break; case 1: if (n % 4 == 3) CupStack(6, n > 5); else Mug(n % 3 == 0 ? "mug rock" : n % 3 == 1 ? "mug badge" : "mug skip", n % 3 == 1 ? Snowy : n % 3 == 0 ? Rgb(40, 70, 150) : Rgb(150, 34, 40)); break; default: if (n < 6) CoffeeBag(n % 3 == 1 ? "bag b" : "bag a", n + 20); else if (n == 7) Plant(); else if (n > 8) Jar(Rgb(120, 70, 36)); break; } }); }
        }
        // On top of the cupboard: soup, a kettle, jugs, plates
        Put_(-1.3f, 0.94f, 0.7f, 8f, SoupKettle); Put_(-0.82f, 0.94f, 0.72f, -30f, WaterKettle); foreach (var (x, k) in new[] { (-0.42f, 1f), (-0.28f, 0.82f), (-0.17f, 0.66f) }) Put_(x, 0.94f, 0.74f, 40f, () => Jug(k)); Put_(0.3f, 0.94f, 0.72f, 0f, () => { for (int k = 0; k < 7; k++) { On(Mat.Paint, Snowy); Turned(0f, k * 0.011f, 0f, 26, V(0.05f, 0f), V(0.056f, 0.004f), V(0.088f, 0.012f), V(0.09f, 0.0145f), V(0.086f, 0.0145f), V(0.054f, 0.007f), V(0f, 0.006f)); } }); Put_(0.72f, 0.94f, 0.7f, 12f, () => { for (int k = 0; k < 6; k++) { int n = k; In(Turn(3f * (R(k, 89) - 0.5f)) * Move(0f, 0.0052f * k, 0f), () => { On(Mat.Paint, Rgb(196, 156, 108)); Block(-0.12f, 0f, -0.09f, 0.12f, 0.005f, 0.09f); if (n == 5) Lying("bag a", 0f, 0.0056f, 0f, 0.09f); }); } }); Put_(1.25f, 0.94f, 0.7f, -14f, () => { On(Mat.Paint, Snowy); Block(-0.2f, 0f, -0.14f, 0.2f, 0.012f, 0.14f, 0.004f); Fine(() => { for (int k = 0; k < 5; k++) In(Turn(70f * k) * Move(-0.12f + 0.06f * k, 0.012f, 0.03f * (k % 2 == 0 ? 1f : -1.4f)), () => Bun(k % 2)); }); });
    }
    void Put_(float x, float y, float z, float turn, Action what) => In(Turn(turn) * Move(x, y, z), what);

    /// <summary>On the counter: cakes, the till, tips, the machine and its grinders.</summary>
    void CounterTop()
    {
        const float y = 1.064f; Put_(-1.36f, y, -0.86f, 0f, PastryCase); Put_(-0.8f, y, -0.74f, 172f, Till); Put_(-0.82f, y, -1.03f, -8f, CardReader); Put_(-0.56f, y, -0.98f, 6f, TipJar); Put_(-0.36f, y, -0.92f, 4f, () => CupStack(9, true)); Put_(-0.24f, y, -0.92f, 0f, () => CupStack(7, false)); Put_(-0.12f, y, -0.9f, 0f, () => Lids(8)); Put_(-0.42f, y, -0.68f, -12f, () => Fine(() => Mug("mug rock", Rgb(40, 70, 150))));
        Put_(0.42f, y, -0.78f, 180f, EspressoMachine); Put_(1.04f, y, -0.76f, 176f, () => Grinder(0.8f)); Put_(1.24f, y, -0.76f, 186f, () => Grinder(0.55f)); Put_(1.52f, y, -1.0f, 10f, () => Tissues()); Put_(1.5f, y, -0.74f, 0f, Sugar); Put_(1.36f, y, -1.03f, -20f, () => PaperCup(true)); Put_(0.02f, y, -1.05f, 14f, () => Fine(() => { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 26, V(0.05f, 0f), V(0.056f, 0.004f), V(0.088f, 0.012f), V(0.09f, 0.0145f), V(0.086f, 0.0145f), V(0.054f, 0.007f), V(0f, 0.006f)); In(Move(0f, 0.006f, 0f), () => Bun(2)); }));
    }

    // ---- what one can eat ----

    void Bun(int kind)
    {
        if (kind == 0) { On(Mat.Paint, Rgb(190, 116, 46, 1.25f)); Turned(0f, 0f, 0f, 18, V(0.03f, 0f), V(0.041f, 0.007f), V(0.044f, 0.018f), V(0.039f, 0.032f), V(0.024f, 0.043f), V(0f, 0.047f)); Fine(() => { On(Mat.Paint, Rgb(240, 226, 190)); for (int k = 0; k < 14; k++) { float a = k * 2.39996f, r = 0.026f * MathF.Sqrt((k + 0.5f) / 14f); m.Ball(P(MathF.Cos(a) * r, 0.0465f - r * r * 9f, MathF.Sin(a) * r), 0.0019f, 5, 3); } }); }
        else if (kind == 1) { On(Mat.Paint, Rgb(206, 146, 76, 1f)); Turned(0f, 0f, 0f, 22, V(0.04f, 0f), V(0.046f, 0.006f), V(0.046f, 0.024f), V(0.04f, 0.031f), V(0f, 0.031f)); Fine(() => { On(Mat.Paint, Rgb(96, 50, 22, 1.2f)); Pipe(0.0026f, 5, false, Enumerable.Range(0, 34).Select(i => { float a = i * 0.52f, r = 0.004f + i * 0.0011f; return V(MathF.Cos(a) * r, 0.0312f, MathF.Sin(a) * r); }).ToArray()); On(Mat.Paint, Rgb(244, 240, 230, 1.3f)); Pipe(0.0024f, 5, false, V(-0.036f, 0.0325f, -0.012f), V(-0.01f, 0.034f, 0.016f), V(0.008f, 0.034f, -0.018f), V(0.034f, 0.0325f, 0.012f)); }); }
        else { On(Mat.Paint, Rgb(178, 112, 52, 0.9f)); Turned(0f, 0f, 0f, 24, V(0.036f, 0f), V(0.041f, 0.003f), V(0.0405f, 0.0085f), V(0.034f, 0.0105f)); Fine(() => Coin("cocoa", V(0f, 0.0106f, 0f), X, Z, 0.041f)); }
    }

    /// <summary>A case of glass, open to the back.</summary>
    void PastryCase()
    {
        const float w = 0.33f, d = 0.22f, h = 0.44f; On(Mat.Wood, Dark_); Block(-w - 0.01f, 0f, -d - 0.01f, w + 0.01f, 0.035f, d + 0.01f, 0.004f); On(Mat.Steel, Rgb(70, 72, 78, 1.1f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(a * w - 0.006f, 0.035f, b * d - 0.006f, a * w + 0.006f, h, b * d + 0.006f, 0.001f); Block(-w - 0.008f, h, -d - 0.008f, w + 0.008f, h + 0.014f, d + 0.008f, 0.003f); m.Shining(Rgb(255, 224, 176), 1.35f); Block(-w + 0.02f, h - 0.012f, -d + 0.02f, w - 0.02f, h - 0.002f, -d + 0.045f);
        On(Mat.Paint, Rgb(236, 238, 238, 1.2f)); Block(-w + 0.008f, 0.225f, -d + 0.03f, w - 0.008f, 0.232f, d - 0.01f); for (int r = 0; r < 2; r++) for (int c = 0; c < 3; c++)
        {
            float x = (c - 1) * 0.205f, y = r == 0 ? 0.037f : 0.234f; int kind = (c + r) % 3; On(Mat.Paint, Rgb(40, 42, 46)); Block(x - 0.095f, y, -0.15f, x + 0.095f, y + 0.007f, 0.17f, 0.002f); if (Rough) { On(Mat.Paint, Rgb(190, 122, 58)); Block(x - 0.08f, y + 0.007f, -0.12f, x + 0.08f, y + 0.04f, 0.15f); continue; }
            for (int i = 0; i < 2; i++) for (int j = 0; j < 3; j++) { int seed = r * 60 + c * 10 + i * 3 + j; if (R(seed, 90) < 0.17f) continue; float at = y + 0.0075f; if (kind == 2) for (int q = 0; q < 1 + (int)(R(seed, 91) * 3f); q++) { int lay = q; Put_(x - 0.046f + i * 0.092f + 0.004f * R(seed + q, 92), at + lay * 0.0108f, -0.1f + j * 0.096f, 80f * R(seed + q, 93), () => Bun(2)); } else Put_(x - 0.046f + i * 0.092f, at, -0.1f + j * 0.096f, 90f * R(seed, 93), () => Bun(kind)); }
            string tag = kind == 0 ? "price a" : kind == 2 ? "price b" : "price c"; Fine(() => In(Tip(18f) * Move(x, y + 0.03f, -0.178f), () => { On(Mat.Paint, Coal); Panel(0f, 0f, 0.082f, 0.049f, 0.003f, 0f, 0.0025f); Front(tag, 0f, 0f, -0.0005f, 0.079f); }));
        }
        On(Mat.Glass, Vector4.One); m.Split = 0f; m.Picture(P(-w, 0.035f, -d), D(X) * (2f * w), D(Y) * (h - 0.035f), Vector4.Zero); foreach (int s in new[] { -1, 1 }) m.Picture(P(s * w, 0.035f, s * d), D(Z * -s) * (2f * d), D(Y) * (h - 0.035f), Vector4.Zero); Front("s club", 0.2f, 0.4f, -d - 0.0008f, 0.09f);
    }

    // ---- what one pays with ----

    void Till() { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 26, Soft(0.004f, V(0f, 0f), V(0.075f, 0f), V(0.07f, 0.014f), V(0f, 0.014f))); Strip(V(0f, 0.01f, 0.01f), V(0f, 0.12f, 0.03f), 0.05f, 0.014f, 0.004f); In(Tip(32f) * Move(0f, 0.17f, 0.01f), () => { On(Mat.Paint, Snowy); Panel(0f, 0f, 0.29f, 0.215f, 0.012f, -0.006f, 0.012f, 0.004f); Front("till", 0f, 0f, -0.0064f, 0.265f, 1.05f); }); Fine(() => { On(Mat.Rubber, Coal); Cable(0.0028f, 6, V(0.02f, 0.1f, 0.04f), V(0.05f, 0.02f, 0.08f), V(0.12f, 0.003f, 0.11f), V(0.2f, 0.003f, 0.06f), V(0.24f, 0.003f, -0.05f)); }); }

    void CardReader() { In(Tip(14f) * Move(0f, 0.02f, 0f), () => { On(Mat.Paint, Coal); Panel(0f, 0.045f, 0.074f, 0.15f, 0.01f, -0.012f, 0.012f, 0.005f); m.Shining(Rgb(120, 190, 255), 0.75f); Panel(0f, 0.09f, 0.058f, 0.032f, 0.002f, -0.0125f, -0.012f, 0f, false); Front("keys pad", 0f, 0.03f, -0.0124f, 0.054f); }); On(Mat.Paint, Coal); Block(-0.03f, 0f, -0.02f, 0.03f, 0.02f, 0.05f, 0.004f); }

    void TipJar()
    {
        Fine(() =>
        {
            for (int k = 0; k < 26; k++) { float a = k * 2.39996f, r = 0.031f * MathF.Sqrt(R(k, 94)); On(Mat.Steel, k % 3 == 0 ? Rgb(196, 122, 74, 1.1f) : k % 3 == 1 ? Brass : Silver); Turned(V(MathF.Cos(a) * r, 0.007f + 0.0011f * k, MathF.Sin(a) * r), V(0.5f * (R(k, 95) - 0.5f), 1f, 0.5f * (R(k, 96) - 0.5f)), 12, V(0.0105f, 0f), V(0.0105f, 0.0018f), V(0f, 0.0018f)); }
            On(Mat.Paint, Rgb(120, 166, 120)); m.BothSides(() => m.Sheet(3, 6, (u, v) => P(-0.016f + 0.034f * u + 0.008f * v, 0.045f + 0.1f * v, 0.01f * MathF.Sin(v * 5f + u * 2f)), new(0.05f, 0.1f))); On(Mat.Glass, Vector4.One); Turned(0f, 0f, 0f, 24, V(0f, 0.002f), V(0.038f, 0f), V(0.043f, 0.006f), V(0.043f, 0.1f), V(0.036f, 0.114f), V(0.036f, 0.128f), V(0.039f, 0.13f)); In(Turn(0f) * Move(0f, 0f, 0f), () => Wrap("tips", 0f, 0f, 0.03f, 0.074f, 0.0434f, 0.0434f, -45f, 45f, 10)); On(Mat.Cloth, Rgb(190, 160, 110)); Pipe(0.0016f, 5, true, Enumerable.Range(0, 18).Select(i => { float a = i * MathF.Tau / 18f; return V(MathF.Cos(a) * 0.0375f, 0.116f, MathF.Sin(a) * 0.0375f); }).ToArray());
        });
    }

    // ---- what the coffee comes out of ----

    /// <summary>A machine for two at a time. Its front looks at whoever makes the coffee.</summary>
    void EspressoMachine()
    {
        const float w = 0.39f; On(Mat.Steel, Chrome); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Turned(a * 0.33f, 0f, b * 0.17f, 14, V(0.022f, 0f), V(0.022f, 0.01f), V(0.013f, 0.014f), V(0.013f, 0.045f)); On(Mat.Steel, Silver); Block(-w, 0.04f, -0.26f, w, 0.115f, 0.23f, 0.008f); On(Mat.Paint, Rgb(150, 24, 30, 1.5f)); Cut([V(0.235f, 0.115f), V(0.235f, 0.4f), V(0.2f, 0.44f), V(-0.2f, 0.44f), V(-0.25f, 0.405f), V(-0.256f, 0.3f), V(-0.09f, 0.275f), V(-0.075f, 0.255f), V(-0.075f, 0.115f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -w + 0.012f, w - 0.012f, 0f, true, true);
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Cut([V(0.243f, 0.05f), V(0.243f, 0.402f), V(0.206f, 0.448f), V(-0.204f, 0.448f), V(-0.258f, 0.41f), V(-0.265f, 0.295f), V(-0.09f, 0.268f), V(-0.082f, 0.25f), V(-0.082f, 0.05f)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * (w - 0.003f) - 0.009f, s * (w - 0.003f) + 0.009f, 0.003f, true, true); Panel(0f, 0.27f, 2f * w - 0.04f, 0.1f, 0.012f, 0.2352f, 0.2372f, 0f); Rear("s club", 0f, 0.27f, 0.2378f, 0.15f);
        Fine(() =>
        {
            OnTop(0.1153f, () => { Slits(-0.34f, -0.25f, 0.34f, -0.09f, -0.0004f, 30); }); On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.155f; Turned(V(x, 0.29f, -0.17f), -Y, 26, V(0.034f, -0.02f), V(0.034f, 0.012f), V(0.041f, 0.016f), V(0.041f, 0.036f), V(0.036f, 0.04f)); Turned(V(x, 0.251f, -0.17f), -Y, 24, V(0.035f, 0f), V(0.035f, 0.02f), V(0.029f, 0.026f), V(0.012f, 0.03f), V(0f, 0.03f)); foreach (int e in new[] { -1, 1 }) Pipe(0.0045f, 7, false, V(x, 0.222f, -0.17f), V(x + e * 0.012f, 0.217f, -0.17f), V(x + e * 0.014f, 0.205f, -0.17f)); Bar(V(x, 0.24f, -0.2f), V(x, 0.237f, -0.236f), 0.0085f, 10); On(Mat.Rubber, Coal); Turned(V(x, 0.237f, -0.236f), V(0f, -0.06f, -1f), 14, V(0.01f, 0f), V(0.0125f, 0.012f), V(0.0115f, 0.05f), V(0.0145f, 0.098f), V(0.0095f, 0.112f), V(0f, 0.114f)); On(Mat.Steel, Chrome);
                Pipe(0.0048f, 8, false, V(s * 0.33f, 0.31f, -0.235f), V(s * 0.332f, 0.29f, -0.262f), V(s * 0.336f, 0.2f, -0.275f), V(s * 0.34f, 0.135f, -0.282f)); Turned(V(s * 0.34f, 0.137f, -0.2818f), -Y, 10, V(0.0048f, 0f), V(0.0066f, 0.004f), V(0.005f, 0.012f), V(0f, 0.013f)); On(Mat.Rubber, Coal); Bar(V(s * 0.3345f, 0.235f, -0.2705f), V(s * 0.3375f, 0.185f, -0.2765f), 0.0082f, 10); In(Move(s * 0.33f, 0.35f, -0.256f), () => { On(Mat.Rubber, Coal); Ridged(V(0f, 0f, 0f), -Z, 0.0245f, 0.026f, 16, 0.002f); On(Mat.Steel, Chrome); Turned(V(0f, 0f, -0.0265f), -Z, 16, V(0.014f, 0f), V(0.013f, 0.0015f), V(0f, 0.002f)); });
                for (int k = 0; k < 4; k++) Led(x - 0.045f + k * 0.03f, 0.365f, -0.2542f, -Z, 0.0068f, k == 0 ? Rgb(120, 255, 170) : Rgb(190, 214, 255)); Put_(x + 0.004f * s, 0.1165f, -0.17f, 60f * s, () => Espresso(false));
            }
            On(Mat.Steel, Chrome); Turned(V(0f, 0.352f, -0.2535f), -Z, 24, V(0.031f, 0f), V(0.031f, 0.006f), V(0.028f, 0.008f), V(0.0265f, 0.006f)); Coin("gauge", V(0f, 0.352f, -0.2597f), X, Y, 0.0265f);
            // Cups are kept warm on top, behind a rail
            On(Mat.Steel, Chrome); Pipe(0.0048f, 8, true, V(-0.36f, 0.482f, -0.18f), V(0.36f, 0.482f, -0.18f), V(0.36f, 0.482f, 0.2f), V(-0.36f, 0.482f, 0.2f)); foreach (float x in new[] { -0.36f, 0f, 0.36f }) foreach (float z in new[] { -0.18f, 0.2f }) Bar(V(x, 0.43f, z), V(x, 0.482f, z), 0.004f, 6); for (int k = 0; k < 8; k++) for (int j = 0; j < 4; j++) if (R(k * 4 + j, 97) > 0.16f) Put_(-0.31f + k * 0.0885f, 0.44f, -0.13f + j * 0.092f, 360f * R(k * 4 + j, 98), () => In(Tip(180f) * Move(0f, 0.056f, 0f), () => Espresso(k % 3 == 1)));
        });
    }
    void Espresso(bool green) { On(Mat.Paint, green ? Enamel : Rgb(240, 238, 232, 1.3f)); Turned(0f, 0f, 0f, 16, V(0f, 0.003f), V(0.017f, 0.002f), V(0.018f, 0f), V(0.02f, 0.002f), V(0.03f, 0.022f), V(0.0325f, 0.055f), V(0.031f, 0.056f), V(0.028f, 0.024f), V(0.018f, 0.006f), V(0f, 0.005f)); Pipe(0.0032f, 5, false, V(0.031f, 0.046f, 0f), V(0.042f, 0.046f, 0f), V(0.047f, 0.036f, 0f), V(0.041f, 0.024f, 0f), V(0.03f, 0.02f, 0f)); }

    /// <summary>A grinder, its hopper so full (0 to 1).</summary>
    void Grinder(float full)
    {
        On(Mat.Paint, Rgb(36, 38, 42, 1.2f)); Block(-0.075f, 0f, -0.13f, 0.075f, 0.028f, 0.1f, 0.006f); Turned(0f, 0.028f, 0.03f, 28, V(0.06f, 0f), V(0.062f, 0.01f), V(0.062f, 0.2f), V(0.055f, 0.225f), V(0.044f, 0.232f)); On(Mat.Steel, Chrome); Turned(0f, 0.22f, 0.03f, 28, V(0.0635f, -0.02f), V(0.0635f, -0.008f), V(0.05f, 0.016f), V(0.046f, 0.05f)); On(Mat.Paint, Rgb(58, 34, 20, 1.1f)); float top = 0.29f + 0.11f * full, r = 0.041f + 0.036f * full; Turned(0f, 0.268f, 0.03f, 20, V(0.04f, 0f), V(r, top - 0.268f), V(0f, top - 0.262f)); Fine(() =>
        {
            for (int k = 0; k < 46; k++) { float a = k * 2.39996f, q = (r - 0.006f) * MathF.Sqrt((k + 0.5f) / 46f); var at = V(MathF.Cos(a) * q, top + 0.001f + 0.005f * (1f - q / r), 0.03f + MathF.Sin(a) * q); In(Turn(a * 90f) * Roll(30f * (R(k, 99) - 0.5f)) * Move(at.X, at.Y, at.Z), () => m.Sheet(6, 4, (u, v) => { float b = u * MathF.Tau, c = v * MathF.PI; return P(MathF.Cos(b) * MathF.Sin(c) * 0.0072f, MathF.Cos(c) * 0.0036f, MathF.Sin(b) * MathF.Sin(c) * 0.005f); }, new(0.02f, 0.02f))); }
            On(Mat.Glass, Vector4.One); Turned(0f, 0.262f, 0.03f, 26, V(0.044f, 0f), V(0.0805f, 0.135f), V(0.0805f, 0.152f)); On(Mat.Paint, Coal); Turned(0f, 0.414f, 0.03f, 26, V(0.082f, 0f), V(0.083f, 0.006f), V(0.076f, 0.012f), V(0.014f, 0.014f), V(0.012f, 0.026f), V(0f, 0.027f)); On(Mat.Steel, Chrome); Cut([V(-0.022f, 0f), V(0.022f, 0f), V(0.012f, -0.05f), V(-0.012f, -0.05f)], P(0f, 0.2f, -0.032f), D(X), D(Y), -D(Z), 0f, 0.034f, 0.004f, true, true); foreach (int s in new[] { -1, 1 }) Bar(V(s * 0.03f, 0.11f, -0.03f), V(s * 0.03f, 0.108f, -0.105f), 0.0045f, 8); Front("lcd watch", 0f, 0.06f, -0.0325f, 0.042f, 1f); On(Mat.Rubber, Coal); Cable(0.0042f, 6, V(0.03f, 0.02f, 0.1f), V(0.04f, 0.005f, 0.14f), V(0.1f, 0.004f, 0.16f), V(0.16f, 0.004f, 0.12f)); On(Mat.Paint, Rgb(70, 42, 24)); Turned(0f, 0.028f, -0.085f, 12, V(0.022f, 0f), V(0.008f, 0.005f), V(0f, 0.006f));
        });
    }

    void CupStack(int n, bool green) { const float step = 0.0125f; Fine(() => { On(Mat.Paint, green ? Rgb(16, 84, 52, 1f) : Rgb(244, 242, 236, 1f)); Turned(0f, 0f, 0f, 22, Enumerable.Range(0, n).SelectMany(k => { float y = 0.092f + k * step; return k == 0 ? new[] { V(0.0275f, 0f), V(0.0275f, 0f), V(0.0395f, y) , V(0.0425f, y), V(0.0425f, y + 0.004f), V(0.0395f, y + 0.0045f) } : [V(0.0385f, y - 0.0075f), V(0.0397f, y), V(0.0425f, y), V(0.0425f, y + 0.004f), V(0.0395f, y + 0.0045f)]; }).ToArray()); }); if (Rough) { On(Mat.Paint, green ? Rgb(16, 84, 52, 1f) : Rgb(244, 242, 236, 1f)); Turned(0f, 0f, 0f, 14, V(0.029f, 0f), V(0.041f, 0.09f), V(0.0425f, 0.092f + n * step), V(0f, 0.092f + n * step)); } }
    void Lids(int n) => Fine(() => { On(Mat.Paint, Rgb(236, 236, 234, 1.1f)); for (int k = 0; k < n; k++) Turned(0f, k * 0.0095f, 0f, 22, V(0.0445f, 0f), V(0.0455f, 0.002f), V(0.0445f, 0.0055f), V(0.0385f, 0.0075f), V(0.037f, 0.0135f), V(0.034f, 0.0142f), V(0.031f, 0.0115f), V(0f, 0.0115f)); });

    void Syrup(string label, int k)
    {
        Vector4[] c = [Rgb(150, 84, 26, 1.6f), Rgb(110, 52, 18, 1.6f), Rgb(196, 150, 60, 1.6f)]; On(Mat.Paint, c[k % 3]); Turned(0f, 0f, 0f, 22, V(0.03f, 0f), V(0.035f, 0.005f), V(0.035f, 0.165f), V(0.031f, 0.185f), V(0.016f, 0.208f), V(0.0135f, 0.215f), V(0.0135f, 0.238f)); if (Rough) return; Wrap(label, 0f, 0f, 0.045f, 0.135f, 0.0354f, 0.0354f, -170f, 170f, 20); On(Mat.Paint, Snowy); Turned(0f, 0.234f, 0f, 14, V(0.0165f, 0f), V(0.0165f, 0.014f), V(0.0065f, 0.018f), V(0.0045f, 0.02f), V(0.0045f, 0.05f), V(0.011f, 0.052f), V(0.011f, 0.062f), V(0f, 0.065f)); Pipe(0.0036f, 7, false, V(0f, 0.292f, 0f), V(0f, 0.293f, -0.03f), V(0f, 0.286f, -0.046f));
    }

    void CoffeeBag(string print, int seed)
    {
        float lean = 3f * (R(seed, 100) - 0.5f); On(Mat.Paint, Rgb(30, 20, 18, 1.1f)); In(Roll(lean), () => { Loft(Rounded(0.108f, 0.068f, 0.012f, 2), 8, t => { float flat = MathF.Pow(t, 2.6f); return (V(0f, 0.215f * t, 0.004f * MathF.Sin(t * 7f + seed)), X * (1f - 0.02f * flat + 0.02f * MathF.Sin(t * 11f + seed)), Z * MathF.Max(0.07f, 1f - 0.93f * flat)); }); Block(-0.052f, 0.205f, -0.007f, 0.052f, 0.228f, 0.003f, 0.001f); if (Rough) return; Bent(print, 4, 6, (u, v) => { float t = 0.06f + 0.66f * v; return V((u - 0.5f) * 0.098f, 0.215f * t, -0.034f * MathF.Max(0.07f, 1f - 0.93f * MathF.Pow(t, 2.6f)) + 0.004f * MathF.Sin(t * 7f + seed)); }, 0.0012f); On(Mat.Steel, Brass); Block(-0.058f, 0.212f, -0.0085f, 0.058f, 0.217f, 0.0045f, 0.0008f); });
    }

    void Jar(Vector4 inside) { On(Mat.Paint, inside); Turned(0f, 0f, 0f, 20, V(0f, 0.003f), V(0.046f, 0.003f), V(0.047f, 0.012f), V(0.047f, 0.105f), V(0.03f, 0.112f), V(0f, 0.115f)); Fine(() => { for (int k = 0; k < 20; k++) { float a = k * 2.39996f, q = 0.04f * MathF.Sqrt((k + 0.5f) / 20f); m.Ball(P(MathF.Cos(a) * q, 0.112f - q * 0.1f, MathF.Sin(a) * q), 0.0085f, 7, 5); } On(Mat.Glass, Vector4.One); Turned(0f, 0f, 0f, 24, V(0.048f, 0f), V(0.052f, 0.006f), V(0.052f, 0.15f), V(0.044f, 0.165f), V(0.044f, 0.172f)); }); On(Mat.Wood, Oak); Turned(0f, 0.17f, 0f, 22, V(0.047f, 0f), V(0.047f, 0.016f), V(0.012f, 0.018f), V(0.013f, 0.032f), V(0f, 0.034f)); }

    void Plant()
    {
        On(Mat.Paint, Rgb(214, 206, 190, 1f)); Turned(0f, 0f, 0f, 22, V(0.034f, 0f), V(0.046f, 0.075f), V(0.049f, 0.077f), V(0.049f, 0.085f), V(0.042f, 0.085f), V(0.041f, 0.07f)); On(Mat.Cloth, Rgb(48, 34, 24)); Turned(0f, 0.07f, 0f, 14, V(0.0415f, 0f), V(0f, 0.004f)); int leaves = Rough ? 7 : 22; for (int k = 0; k < leaves; k++)
        {
            float a = k * 2.39996f, out_ = 0.05f + 0.085f * R(k, 101), up = 0.13f * (1f - k / (float)leaves) + 0.03f, wide = 0.018f + 0.008f * R(k, 102); var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); On(Mat.Cloth, k % 3 == 0 ? Rgb(60, 130, 58) : Rgb(38, 102, 48)); m.BothSides(() => m.Sheet(2, Rough ? 2 : 6, (u, v) => { float w = wide * MathF.Sin(MathF.Min(1f, v * 1.02f + 0.02f) * MathF.PI) * (u - 0.5f) * 2f; return P(V(0f, 0.075f, 0f) + o * (out_ * v) + V(0f, up * MathF.Sin(v * 2.1f) * 1.1f - MathF.Abs(u - 0.5f) * 0.006f, 0f) + side * w); }, new(0.1f, 0.2f)));
        }
    }

    void SoupKettle()
    {
        On(Mat.Paint, Rgb(24, 25, 28, 1.3f)); Turned(0f, 0f, 0f, 32, V(0.12f, 0f), V(0.128f, 0.01f), V(0.15f, 0.06f), V(0.158f, 0.13f), V(0.152f, 0.2f), V(0.146f, 0.215f)); On(Mat.Steel, Chrome); Turned(0f, 0.212f, 0f, 32, V(0.147f, 0f), V(0.154f, 0.003f), V(0.154f, 0.012f), V(0.146f, 0.016f), V(0.14f, 0.018f), V(0.09f, 0.036f), V(0.02f, 0.045f), V(0f, 0.045f)); Fine(() => { On(Mat.Rubber, Coal); Turned(0f, 0.256f, 0f, 16, V(0.008f, 0f), V(0.008f, 0.012f), V(0.019f, 0.018f), V(0.02f, 0.026f), V(0f, 0.032f)); Ridged(V(0f, 0.035f, -0.136f), -Z, 0.019f, 0.02f, 16, 0.0015f); Led(0.045f, 0.035f, -0.136f, -Z, 0.004f, Rgb(255, 90, 40)); On(Mat.Steel, Chrome); Pipe(0.0042f, 7, false, V(0.06f, 0.235f, -0.06f), V(0.11f, 0.29f, -0.1f), V(0.16f, 0.36f, -0.14f), V(0.175f, 0.372f, -0.152f), V(0.18f, 0.36f, -0.158f)); Wrap("s club", 0f, 0f, 0.09f, 0.165f, 0.157f, 0.1575f, -23f, 23f, 10); On(Mat.Rubber, Coal); Cable(0.004f, 6, V(0.03f, 0.03f, 0.13f), V(0.05f, 0.005f, 0.17f), V(0.12f, 0.004f, 0.2f)); });
    }
    void WaterKettle() { On(Mat.Steel, Chrome); Turned(0f, 0.02f, 0f, 28, V(0.075f, 0f), V(0.077f, 0.01f), V(0.066f, 0.12f), V(0.05f, 0.165f), V(0.044f, 0.172f), V(0f, 0.178f)); On(Mat.Rubber, Coal); Turned(0f, 0f, 0f, 28, V(0.08f, 0f), V(0.082f, 0.004f), V(0.079f, 0.02f)); Turned(0f, 0.196f, 0f, 14, V(0.01f, 0f), V(0.014f, 0.014f), V(0f, 0.018f)); Pipe(0.0095f, 9, false, V(0.05f, 0.17f, 0f), V(0.085f, 0.185f, 0f), V(0.115f, 0.16f, 0f), V(0.118f, 0.1f, 0f), V(0.1f, 0.06f, 0f)); On(Mat.Steel, Chrome); Pipe(0.0062f, 8, false, V(-0.066f, 0.06f, 0f), V(-0.1f, 0.075f, 0f), V(-0.112f, 0.13f, 0f), V(-0.125f, 0.165f, 0f), V(-0.15f, 0.17f, 0f)); }
    void Jug(float k) { On(Mat.Steel, Chrome); Turned(0f, 0f, 0f, 24, V(0.036f * k, 0f), V(0.04f * k, 0.004f * k), V(0.041f * k, 0.035f * k), V(0.033f * k, 0.075f * k), V(0.0345f * k, 0.095f * k), V(0.0325f * k, 0.095f * k), V(0.031f * k, 0.074f * k), V(0.03f * k, 0.06f * k)); On(Mat.Paint, Snowy); Turned(0f, 0.058f * k, 0f, 18, V(0.034f * k, 0f), V(0f, 0.0004f)); On(Mat.Steel, Chrome); Band(V(0f, 0f, 1f), 0.011f * k, 0.0022f * k, false, V(0.034f * k, 0.088f * k, 0f), V(0.052f * k, 0.09f * k, 0f), V(0.066f * k, 0.078f * k, 0f), V(0.067f * k, 0.05f * k, 0f), V(0.058f * k, 0.026f * k, 0f), V(0.041f * k, 0.02f * k, 0f)); }
    void Sugar() => Fine(() => { On(Mat.Glass, Vector4.One); Turned(0f, 0f, 0f, 20, V(0.026f, 0f), V(0.028f, 0.004f), V(0.028f, 0.1f), V(0.025f, 0.108f)); On(Mat.Paint, Snowy); Turned(0f, 0.004f, 0f, 16, V(0.0268f, 0f), V(0.0268f, 0.07f), V(0f, 0.074f)); On(Mat.Steel, Chrome); Turned(0f, 0.106f, 0f, 20, V(0.027f, 0f), V(0.028f, 0.004f), V(0.026f, 0.018f), V(0.008f, 0.022f), V(0.005f, 0.05f), V(0f, 0.05f)); In(Move(0.085f, 0f, 0.02f), () => { On(Mat.Paint, Enamel); Turned(0f, 0f, 0f, 18, V(0.024f, 0f), V(0.027f, 0.075f), V(0.0255f, 0.075f), V(0.0225f, 0.01f)); On(Mat.Wood, Rgb(214, 176, 122)); for (int k = 0; k < 11; k++) { float a = k * 2.39996f, q = 0.016f * MathF.Sqrt(k / 11f); Strip(V(MathF.Cos(a) * q * 0.7f, 0.01f, MathF.Sin(a) * q * 0.7f), V(MathF.Cos(a) * (q + 0.008f), 0.135f + 0.012f * R(k, 103), MathF.Sin(a) * (q + 0.008f)), 0.005f, 0.0014f); } }); });

    // ---- in front of it ----

    /// <summary>Two boards that lean on each other, the menu on both.</summary>
    void MenuStand()
    {
        foreach (int s in new[] { 0, 180 }) In(Turn(s), () => In(Tip(11.5f) * Move(0f, 0f, -0.235f), () => { On(Mat.Paint, Rgb(24, 26, 28)); Panel(0f, 0.63f, 0.6f, 0.94f, 0.004f, 0f, 0.012f); Front("menu", 0f, 0.8f, -0.0006f, 0.585f); if (!Rough) { Front("open", 0f, 0.42f, -0.0006f, 0.42f); Front("s tour", 0f, 0.255f, -0.0006f, 0.2f); } On(Mat.Wood, Oak); foreach (int a in new[] { -1, 1 }) Block(a * 0.318f - 0.021f, 0f, -0.012f, a * 0.318f + 0.021f, 1.16f, 0.018f, 0.003f); Block(-0.297f, 1.1f, -0.011f, 0.297f, 1.145f, 0.017f, 0.003f); Block(-0.297f, 0.12f, -0.011f, 0.297f, 0.162f, 0.017f, 0.003f); }));
        Fine(() => { On(Mat.Steel, Brass); foreach (int a in new[] { -1, 1 }) { Bar(V(a * 0.25f - 0.03f, 1.147f, 0f), V(a * 0.25f + 0.03f, 1.147f, 0f), 0.006f, 10); } On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) Cable(0.0018f, 4, V(a * 0.3f, 0.4f, -0.155f), V(a * 0.3f, 0.37f, 0f), V(a * 0.3f, 0.4f, 0.155f)); });
    }

    /// <summary>A high table somebody has just left.</summary>
    void StandingTable()
    {
        On(Mat.Steel, Dark); Turned(0f, 0f, 0f, 32, V(0.24f, 0f), V(0.245f, 0.006f), V(0.23f, 0.014f), V(0.05f, 0.026f), V(0.032f, 0.04f), V(0.032f, 1.02f), V(0.1f, 1.045f), V(0.1f, 1.052f)); On(Mat.Wood, Oak); int around = Few(40); Cut(Enumerable.Range(0, around).Select(i => V(MathF.Cos(i * MathF.Tau / around) * 0.35f, MathF.Sin(i * MathF.Tau / around) * 0.35f)).ToArray(), P(0f, 0f, 0f), D(X), D(Z), D(Y), 1.052f, 1.082f, 0.006f, true, true); const float y = 1.082f; Put_(-0.13f, y, 0.06f, 30f, () => PaperCup(true)); Put_(0.12f, y, -0.1f, -50f, () => Fine(() => Mug("mug skip", Rgb(150, 34, 40)))); Fine(() =>
        {
            Put_(0.02f, y, 0.16f, 0f, () => { On(Mat.Paint, Snowy); Turned(0f, 0f, 0f, 26, V(0.05f, 0f), V(0.056f, 0.004f), V(0.088f, 0.012f), V(0.09f, 0.0145f), V(0.086f, 0.0145f), V(0.054f, 0.007f), V(0f, 0.006f)); Put_(0.012f, 0.0065f, 0f, 20f, () => Bun(2)); On(Mat.Paint, Rgb(178, 112, 52, 0.9f)); for (int k = 0; k < 14; k++) { float a = k * 2.39996f, q = 0.03f + 0.045f * R(k, 104); m.Ball(P(MathF.Cos(a) * q, 0.0075f + q * q * 0.6f, MathF.Sin(a) * q), 0.0012f + 0.0014f * R(k, 105), 5, 3); } });
            Put_(0.2f, y, 0.08f, 0f, () => Crumpled(V(0f, 0.018f, 0f), 0.022f, 11, Snowy)); Put_(-0.06f, y, -0.17f, 24f, () => Programmes(1, 5));
        });
    }
}
