using System.Numerics;
using Curling;

/// <summary>What is fixed to the walls: power, heating, the way out, what to do when it burns, and what the club has to say.</summary>
sealed partial class Hall
{
    string corner = "";
    /// <summary>A group in a corner of the hall, around (x, y, z).</summary>
    void Place(string name, float x, float y, float z, Action build) => Group(name + corner, P(x, y, z), () => Twice(build));
    void Put(float x, float z, Vector3 away, float turn, Action what) => In(Turn(turn) * Stand(V(x, 0f, z), away), what);

    /// <summary>Everything twice, across from each other. Built as the walls at the far right see it.</summary>
    void Fixed()
    {
        foreach (int s in new[] { 1, -1 }) In(Stand(new(0f, Low, 0f), Z * s), () =>
        {
            corner = s > 0 ? " east" : " west"; Place("power", HX, 1.8f, 45.9f, () => { Put(HX, 47.05f, X, 0f, Power); Put(HX, 45.55f, X, 0f, Breakers); Conduits(); });
            foreach (int e in new[] { -1, 1 })
            {
                Place("heater" + (e > 0 ? " far" : ""), 30.9f, 6.4f, e * 36.5f, () => Put(30.9f, e * 36.5f, X, 0f, () => In(Move(0f, 6.36f, 0f), Heater)));
                Place("way out" + (e > 0 ? " right" : " left"), e * 19.4f, 1.3f, HZ, () => Put(e * 19.4f, HZ, Z, 0f, () => { ExitDoor(e < 0); In(Move(-e * 1.02f, 0f, 0f), Extinguisher); In(Move(-e * 1.02f, 1.62f, 0f), () => Plate3("fire", 0.2f)); In(Move(e * 0.86f, 0f, 0f), Switches); }));
                Put(e * 19.4f, HZ, Z, 0f, () => { m.Split = 0f; Print("exit", P(0f, 2.48f, -0.1012f), D(X), D(Y), 0.235f, 1.15f); m.Split = Split; m.Halo(P(0f, 2.48f, -0.2f), 0.8f, Rgb(60, 255, 130), 0.16f, Shine.Steady, 0f, -D(Z)); lamps.Add(Lamp.Panel(zone, P(0f, 2.48f, -0.13f), D(-X) * 0.22f, D(Y) * 0.1f, L(Rgb(60, 255, 130), 1.6f))); });
            }
            Place("notices", 22.1f, 1.6f, HZ, () => Put(22.1f, HZ, Z, 0f, () => { In(Move(0f, 1.62f, 0f), NoticeBoard); In(Move(-1.13f, 1.62f, 0f), AidBox); In(Move(1.42f, 1.62f, 0f), IceReport); In(Turn(4f) * Move(0.35f, 0f, -0.36f), LostBox); }));
            Put(22.1f, HZ, Z, 0f, () => In(Move(0f, 2.98f, 0f), () => Clock(corner))); Place("shutter", DoorX + 0.5f, 2.4f, HZ, () => Put(DoorX + 0.4f, HZ, Z, 0f, ShutterBox)); Place("posters", -15.8f, 1.6f, HZ, () => { for (int k = 0; k < 4; k++) { int n = k; Put(-13.6f - 0.92f * k - (k > 1 ? 0.55f : 0f), HZ, Z, 0f, () => In(Move(0f, 1.62f, 0f), () => Poster(n % 2 == 0 ? "rules" : "draw"))); } });
            corner = "";
        });
    }

    // ---- power ----

    /// <summary>The main switchboard: two doors 1.7 wide in all, 0.37 deep.</summary>
    void Power()
    {
        var grey = Rgb(180, 184, 189, 0.9f); const float f = -0.37f, y0 = 0.4f, y1 = 2.3f; On(Mat.Paint, grey); Block(-0.85f, y0, f, 0.85f, y1, -0.004f, 0.006f); Block(-0.89f, y1, f - 0.04f, 0.89f, y1 + 0.022f, -0.004f, 0.004f); On(Mat.Steel, Plated); foreach (float x in new[] { -0.6f, 0.6f }) Block(x - 0.03f, y0 - 0.05f, -0.03f, x + 0.03f, y1 + 0.09f, -0.002f, 0.002f);
        foreach (int s in new[] { -1, 1 })
        {
            float c = s * 0.4235f; On(Mat.Rubber, Rgb(14, 14, 16)); Panel(c, 1.35f, 0.834f, 1.872f, 0.004f, f - 0.005f, f, 0f, false); On(Mat.Paint, grey); Panel(c, 1.35f, 0.828f, 1.864f, 0.008f, f - 0.025f, f - 0.005f, 0.0035f, false);
            Fine(() =>
            {
                foreach (float low in new[] { 0.5f, 2.03f }) for (int k = 0; k < 7; k++) { float y = low + k * 0.024f; On(Mat.Paint, grey); Cut([V(f - 0.024f, y + 0.013f), V(f - 0.034f, y + 0.002f), V(f - 0.034f, y), V(f - 0.024f, y)], P(0f, 0f, 0f), D(Z), D(Y), D(X), c - 0.22f, c + 0.22f, 0f, true, true); On(Mat.Rubber, Rgb(8, 8, 9)); Block(c - 0.215f, y - 0.006f, f - 0.0253f, c + 0.215f, y, f - 0.025f, 0f, Model.Side.Back); }
                foreach (float y in new[] { 0.62f, 1.35f, 2.08f }) { On(Mat.Steel, Chrome); float x = s * 0.8435f; for (int k = 0; k < 3; k++) Turned(V(x, y - 0.051f + k * 0.034f, f - 0.018f), Y, 12, Soft(0.001f, V(0f, 0f), V(0.0095f, 0f), V(0.0095f, 0.0335f), V(0f, 0.0335f))); On(Mat.Steel, Plated); Block(x - s * 0.034f - 0.022f, y - 0.03f, f - 0.0268f, x - s * 0.034f + 0.022f, y + 0.03f, f - 0.025f, 0.0006f); foreach (float o in new[] { -0.017f, 0.017f }) Screw(x - s * 0.034f, y + o, f - 0.0268f, -Z, 0.0048f, 8); }
                // Its lever, folded in, and the lock over it
                On(Mat.Steel, Chrome); Panel(s * 0.058f, 1.35f, 0.038f, 0.19f, 0.017f, f - 0.032f, f - 0.025f, 0.002f, false); On(Mat.Paint, Coal); Panel(s * 0.058f, 1.325f, 0.024f, 0.118f, 0.011f, f - 0.052f, f - 0.033f, 0.004f); On(Mat.Steel, Chrome); Turned(V(s * 0.058f, 1.42f, f - 0.032f), -Z, 18, V(0.0125f, 0f), V(0.0125f, 0.004f), V(0.0108f, 0.0055f), V(0.0098f, 0.0055f), V(0.0098f, 0.0035f), V(0f, 0.0035f)); On(Mat.Rubber, Rgb(6, 6, 7)); Block(s * 0.058f - 0.0012f, 1.414f, f - 0.0357f, s * 0.058f + 0.0012f, 1.426f, f - 0.0354f, 0f, Model.Side.Back);
            });
        }
        // How much there is, and what is running
        foreach (var (name, x) in new[] { ("volt", -0.56f), ("amp", -0.41f) }) { On(Mat.Rubber, Coal); Panel(x, 1.82f, 0.11f, 0.11f, 0.006f, f - 0.043f, f - 0.025f, 0.003f, false); Front(name, x, 1.82f, f - 0.0432f, 0.094f); Fine(() => { foreach (float o in new[] { -0.047f, 0.047f }) Screw(x + o, 1.82f - 0.047f, f - 0.043f, -Z, 0.003f); }); }
        Fine(() => { Vector4[] lit = [Rgb(60, 255, 120), Rgb(60, 255, 120), Rgb(255, 190, 40)]; for (int k = 0; k < 3; k++) { float x = -0.58f + k * 0.075f; On(Mat.Steel, Chrome); Turned(V(x, 1.67f, f - 0.025f), -Z, 18, V(0.0165f, 0f), V(0.0165f, 0.004f), V(0.0145f, 0.006f), V(0.0122f, 0.006f)); Led(x, 1.67f, f - 0.029f, -Z, 0.0122f, lit[k], k == 1 ? Shine.Blink : Shine.Steady, 0.3f, k == 2 ? 0.05f : 0.06f); } Front("compressor", -0.535f, 1.625f, f - 0.0258f, 0.16f); Front("rating", -0.505f, 1.45f, f - 0.0258f, 0.19f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { On(Mat.Steel, Plated); Screw(-0.505f + a * 0.088f, 1.45f + b * 0.051f, f - 0.0259f, -Z, 0.003f); } Front("tested", -0.24f, 1.95f, f - 0.0258f, 0.055f); Front("s knees", 0.62f, 0.86f, f - 0.0258f, 0.2f); });
        // The big red switch on its yellow plate
        On(Mat.Paint, Yellow); Panel(0.42f, 1.62f, 0.13f, 0.13f, 0.008f, f - 0.031f, f - 0.025f, 0.0015f, false); On(Mat.Paint, Crimson with { W = 1.3f }); Turned(V(0.42f, 1.62f, f - 0.031f), -Z, 26, Soft(0.003f, V(0f, 0f), V(0.047f, 0f), V(0.043f, 0.02f), V(0f, 0.02f))); In(Roll(0f) * Move(0.42f, 1.62f, 0f), () => { Panel(0f, 0f, 0.028f, 0.088f, 0.01f, f - 0.079f, f - 0.05f, 0.004f); Fine(() => { On(Mat.Paint, White); Block(-0.0022f, 0.012f, f - 0.0796f, 0.0022f, 0.04f, f - 0.079f, 0f, Model.Side.Back); }); }); Fine(() => Front("main", 0.42f, 1.51f, f - 0.0258f, 0.16f)); m.Split = 0f; Print("danger", P(0.42f, 1.86f, f - 0.0262f), D(X), D(Y), 0.21f);
    }

    /// <summary>A small box beside it, its rows of switches behind a clear lid.</summary>
    void Breakers()
    {
        var pale = Rgb(214, 217, 221, 1.1f); const float f = -0.13f; On(Mat.Paint, pale); Block(-0.3f, 1.05f, f, 0.3f, 1.85f, -0.002f, 0.012f); if (Rough) { On(Mat.Rubber, Rgb(40, 42, 46)); Block(-0.24f, 1.12f, f - 0.001f, 0.24f, 1.78f, f, 0f, Model.Side.Back); return; }
        On(Mat.Paint, Rgb(196, 200, 205, 1.1f)); for (int r = 0; r < 3; r++)
        {
            float y = 1.64f - r * 0.2f; On(Mat.Rubber, Rgb(16, 17, 19)); Block(-0.245f, y - 0.052f, f - 0.0008f, 0.245f, y + 0.052f, f, 0f, Model.Side.Back); for (int k = 0; k < 13; k++) { float x = -0.222f + k * 0.037f; bool off = r == 2 && k == 9, spare = r == 2 && k > 10; if (spare) { On(Mat.Paint, pale); Panel(x, y, 0.034f, 0.088f, 0.001f, f - 0.006f, f, 0.001f, false); continue; } On(Mat.Paint, k == 0 ? Rgb(60, 64, 70, 1.1f) : Rgb(236, 238, 240, 1.2f)); Panel(x, y, 0.0345f, 0.088f, 0.0015f, f - 0.022f, f, 0.0015f, false); On(Mat.Rubber, k == 0 ? Crimson : Coal); In(Tip(off ? 30f : -30f) * Move(x, y + (off ? -0.004f : 0.004f), f - 0.024f), () => Block(-0.009f, -0.011f, -0.011f, 0.009f, 0.011f, 0.006f, 0.002f)); }
            if (r < 2) Front("breakers", -0.05f + r * 0.02f, y - 0.075f, f - 0.0006f, 0.36f, 0f, 0.034f);
        }
        On(Mat.Paint, pale); foreach (int a in new[] { -1, 1 }) { Block(a * 0.262f - 0.014f, 1.1f, f - 0.034f, a * 0.262f + 0.014f, 1.8f, f, 0.003f); Block(-0.262f, 1.45f + a * 0.336f - 0.014f, f - 0.034f, 0.262f, 1.45f + a * 0.336f + 0.014f, f, 0.003f); } m.Split = 0f; On(Mat.Glass, Vector4.One); m.Picture(P(-0.248f, 1.128f, f - 0.031f), D(X) * 0.496f, D(Y) * 0.644f, Vector4.Zero); On(Mat.Rubber, Coal); Panel(0.262f, 1.45f, 0.016f, 0.07f, 0.007f, f - 0.041f, f - 0.034f, 0.002f); On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Screw(a * 0.285f, 1.45f + b * 0.383f, f, -Z, 0.006f, 10); Front("tested", 0.19f, 1.815f, f - 0.0345f, 0.024f); Small("s code", V(0.3006f, 1.3f, -0.06f), Z, Y, 0.09f);
    }

    /// <summary>Pipes with the cables in them: up out of the boxes, and along the wall. In the corner's own measure.</summary>
    void Conduits()
    {
        for (int k = 0; k < 4; k++)
        {
            float z = 46.42f + 0.18f * k, y = 3.42f + 0.075f * k, x = HX - 0.045f; On(Mat.Steel, Plated); Pipe(0.019f, 10, false, Smooth(6, V(x - 0.12f, 2.33f, z), V(x - 0.12f, 2.6f, z), V(x - 0.03f, 2.8f, z), V(x, 2.95f, z), V(x, y - 0.16f, z), V(x, y - 0.03f, z - 0.04f), V(x, y, z - 0.18f), V(x, y, z - 0.6f)).Append(V(x, y, k < 2 ? 38.6f : 33f)).ToArray()); Fine(() =>
            {
                On(Mat.Rubber, Coal); Turned(V(x - 0.12f, 2.322f, z), Y, 6, V(0.031f, 0f), V(0.031f, 0f), V(0.031f, 0.016f), V(0.031f, 0.016f), V(0.022f, 0.02f)); Turned(V(x - 0.12f, 2.34f, z), Y, 14, V(0.0265f, 0f), V(0.0265f, 0.024f), V(0.02f, 0.03f)); On(Mat.Steel, Alu); for (float at = 45.1f; at > (k < 2 ? 38.7f : 33.1f); at -= 1.1f) { Band(Z, 0.02f, 0.0018f, false, V(x + 0.043f, y - 0.052f, at), V(x + 0.043f, y - 0.021f, at), V(x + 0.012f, y - 0.0215f, at), V(x - 0.012f, y - 0.0175f, at), V(x - 0.021f, y, at), V(x - 0.012f, y + 0.0175f, at), V(x + 0.012f, y + 0.0215f, at), V(x + 0.043f, y + 0.021f, at)); Screw(x + 0.0415f, y - 0.038f, at, -X, 0.005f); }
                foreach (float at in new[] { 42.0f }) Turned(V(x, y, at), Z, 14, V(0.0225f, 0f), V(0.0225f, 0.07f));
            });
        }
        foreach (float z in new[] { 45.42f, 45.55f, 45.68f }) { On(Mat.Paint, Rgb(206, 210, 214)); Pipe(0.0115f, 8, false, V(HX - 0.06f, 1.86f, z), V(HX - 0.06f, 3.05f, z), V(HX - 0.05f, 3.33f, z)); Fine(() => { for (int k = 0; k < 3; k++) { On(Mat.Rubber, Coal); Block(HX - 0.075f, 2.1f + k * 0.4f, z - 0.02f, HX - 0.002f, 2.118f + k * 0.4f, z + 0.02f, 0.003f); } On(Mat.Rubber, Coal); Turned(V(HX - 0.06f, 1.85f, z), Y, 12, V(0.0185f, 0f), V(0.0185f, 0.02f), V(0.0125f, 0.026f)); }); }
    }

    // ---- warm air ----

    /// <summary>A fan heater, hung under the roof; its middle here. It blows towards -z.</summary>
    void Heater()
    {
        var grey = Rgb(172, 176, 181, 0.9f); const float h = 0.42f, d = 0.4f; On(Mat.Paint, grey); Block(-h, -h, -d, h, h, d, 0f, Model.Side.All & ~Model.Side.Back); Board(-h, -h, h, h, -d, new Vector4(-0.365f, -0.365f, 0.365f, 0.365f)); On(Mat.Paint, Rgb(96, 100, 106)); Hollow(-0.365f, -0.365f, 0.365f, 0.365f, -d, -0.17f); On(Mat.Steel, Alu); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Block(a * h - 0.012f, b * h - 0.012f, -d - 0.004f, a * h + 0.012f, b * h + 0.012f, d + 0.004f, 0.004f);
        // What gets hot, and the flaps that send the air down
        On(Mat.Steel, Rgb(150, 142, 134, 0.8f)); if (Rough) Block(-0.36f, -0.36f, -0.19f, 0.36f, 0.36f, -0.17f, 0f, Model.Side.Back); else { for (int k = 0; k < 44; k++) { float x = -0.355f + k * 0.0165f; Block(x - 0.0007f, -0.36f, -0.24f, x + 0.0007f, 0.36f, -0.172f); } for (int k = 0; k < 6; k++) Bar(V(-0.365f, -0.3f + k * 0.12f, -0.205f), V(0.365f, -0.3f + k * 0.12f, -0.205f), 0.0105f, 8, false); }
        for (int k = 0; k < 7; k++) { float y = -0.3f + k * 0.102f; On(Mat.Paint, Rgb(150, 154, 160, 0.9f)); In(Tip(-34f) * Move(0f, y, -d + 0.035f), () => { Block(-0.362f, -0.0015f, -0.052f, 0.362f, 0.0015f, 0.052f); Fine(() => { Bar(V(-0.362f, 0f, -0.052f), V(0.362f, 0f, -0.052f), 0.0035f, 6, false); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) Bar(V(s * 0.355f, 0f, 0f), V(s * 0.368f, 0f, 0f), 0.006f, 8); }); }); }
        // The fan at its back, behind a guard
        In(Turn(180f), () =>
        {
            On(Mat.Paint, grey); Turned(V(0f, 0f, -d), -Z, 32, V(0.385f, 0f), V(0.36f, 0.004f), V(0.348f, 0.028f), V(0.338f, 0.03f), V(0.332f, 0.022f), V(0.33f, 0.002f)); On(Mat.Rubber, Rgb(12, 12, 14)); Turned(V(0f, 0f, -d - 0.001f), -Z, 26, V(0.331f, 0f), V(0f, 0f)); Fine(() =>
            {
                On(Mat.Paint, Rgb(56, 60, 66, 0.9f)); for (int k = 0; k < 5; k++) { float a0 = k * MathF.Tau / 5f + 0.2f; m.BothSides(() => m.Sheet(6, 4, (u, v) => { float r = 0.06f + 0.262f * u, wide = 0.55f - 0.12f * u, a = a0 + (v - 0.5f) * wide + 0.35f * u; return P(MathF.Cos(a) * r, MathF.Sin(a) * r, -d - 0.024f + (v - 0.5f) * 0.045f * (1f - 0.4f * u)); }, new(0.3f, 0.12f))); } Turned(V(0f, 0f, -d - 0.004f), -Z, 18, V(0.066f, 0f), V(0.066f, 0.03f), V(0.055f, 0.04f), V(0f, 0.041f));
                On(Mat.Steel, Alu); for (int k = 0; k < 9; k++) { float r = 0.1f + k * 0.032f; Pipe(0.0022f, 5, true, Enumerable.Range(0, 30).Select(i => { float a = i * MathF.Tau / 30f; return V(MathF.Cos(a) * r, MathF.Sin(a) * r, -d - 0.082f - 0.012f * (1f - r / 0.36f)); }).ToArray()); } for (int k = 0; k < 8; k++) { float a = k * MathF.PI / 4f + 0.39f; var o = V(MathF.Cos(a), MathF.Sin(a), 0f); Pipe(0.0032f, 5, false, o * 0.06f + V(0f, 0f, -d - 0.089f), o * 0.345f + V(0f, 0f, -d - 0.079f), o * 0.372f + V(0f, 0f, -d - 0.066f), o * 0.376f + V(0f, 0f, -d - 0.002f)); }
                On(Mat.Paint, Rgb(44, 78, 140, 0.9f)); Turned(V(0f, 0f, -d - 0.09f), -Z, 24, Soft(0.006f, V(0f, 0f), V(0.074f, 0f), V(0.074f, 0.13f), V(0.06f, 0.15f), V(0f, 0.15f))); for (int k = 0; k < 18; k++) { float a = k * MathF.Tau / 18f; Block2(V(MathF.Cos(a), MathF.Sin(a), 0f), 0.073f, 0.083f, 0.0016f, -d - 0.205f, -d - 0.1f); } Panel(0f, 0.095f, 0.075f, 0.045f, 0.004f, -d - 0.19f, -d - 0.11f, 0.004f); On(Mat.Rubber, Coal); Cable(0.0065f, 7, V(0.037f, 0.095f, -d - 0.15f), V(0.13f, 0.13f, -d - 0.16f), V(0.32f, 0.2f, -d - 0.13f), V(0.4f, 0.22f, -d - 0.03f), V(0.43f, 0.22f, -d + 0.04f), V(0.43f, 0.22f, -d + 0.1f));
            });
        });
        Fine(() =>
        {
            Small("rating", V(h + 0.0006f, -0.2f, 0.05f), Z, Y, 0.16f); Small("tested", V(h + 0.0006f, -0.2f, 0.2f), Z, Y, 0.06f); Small("rating", V(-h - 0.0006f, -0.2f, 0.05f), -Z, Y, 0.16f); Small("caution", V(-h - 0.0006f, 0.12f, -0.1f), -Z, Y, 0.13f); On(Mat.Paint, Rgb(206, 210, 214)); Block(-h - 0.07f, 0.05f, 0.14f, -h, 0.25f, 0.34f, 0.006f); Led(-h - 0.0702f, 0.2f, 0.29f, -X, 0.007f, Rgb(60, 255, 120), Shine.Steady, 0f, 0.07f); Led(-h - 0.0702f, 0.2f, 0.25f, -X, 0.007f, Rgb(255, 170, 40)); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) foreach (float y in new[] { -0.392f, 0.392f }) Screw(s * h, y, -0.3f + 0.2f * k, X * s, 0.006f, 8);
        });
        // Gas comes in, what is burnt goes out through the roof, and four rods hold it
        float Up(float z) => Roof(30.9f + z) - 6.36f - 0.02f; On(Mat.Steel, Alu); Turned(V(0f, h, 0.18f), Y, 20, V(0.095f, 0f), V(0.095f, 0.03f), V(0.075f, 0.034f), V(0.075f, Up(0.18f) - h)); On(Mat.Paint, Rgb(226, 190, 30)); Pipe(0.0135f, 8, false, V(h + 0.05f, 0.1f, 0.28f), V(h + 0.05f, 0.34f, 0.28f), V(h + 0.05f, 0.42f, 0.285f), V(h + 0.05f, Up(0.3f), 0.3f)); On(Mat.Steel, Rgb(206, 164, 84, 1.1f)); Fine(() => { Bar(V(h, 0.1f, 0.28f), V(h + 0.062f, 0.1f, 0.28f), 0.0165f, 6); Turned(V(h + 0.05f, 0.24f, 0.28f), Y, 6, V(0.021f, 0f), V(0.021f, 0f), V(0.021f, 0.05f), V(0.021f, 0.05f), V(0.014f, 0.05f)); On(Mat.Paint, Rgb(226, 190, 30)); Strip(V(h + 0.074f, 0.265f, 0.28f), V(h + 0.08f, 0.34f, 0.28f), 0.016f, 0.004f, 0.001f); });
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { On(Mat.Steel, Plated); float z = b * 0.3f; Bar(V(a * 0.33f, h - 0.004f, z), V(a * 0.33f, Up(z), z), 0.0062f, 6, false); Fine(() => { Turned(V(a * 0.33f, h, z), Y, 6, V(0.0125f, 0f), V(0.0125f, 0f), V(0.0125f, 0.011f), V(0f, 0.011f)); Turned(V(a * 0.33f, h, z), Y, 14, V(0.02f, 0f), V(0.02f, 0.002f), V(0f, 0.002f)); }); }
    }
    /// <summary>A cooling rib of a motor that lies along z.</summary>
    void Block2(Vector3 o, float r0, float r1, float thick, float z0, float z1) { var side = V(-o.Y, o.X, 0f) * thick; m.Oriented(P(o * ((r0 + r1) / 2f) + V(0f, 0f, (z0 + z1) / 2f)), D(o), D(side), D(Z), new((r1 - r0) / 2f, thick, (z1 - z0) / 2f)); }

    // ---- the way out ----

    /// <summary>A steel door one opens by leaning on it, with its lit sign. The wall is behind it.</summary>
    void ExitDoor(bool staff)
    {
        var frame = Rgb(66, 70, 76, 0.9f); var leaf = Rgb(140, 30, 36, 1f); const float f = -0.056f; On(Mat.Paint, frame); foreach (int s in new[] { -1, 1 }) { Block(s * 0.5f, 0f, -0.1f, s * 0.61f, 2.21f, -0.001f, 0.004f); Block(s * 0.488f, 0f, f + 0.012f, s * 0.5f, 2.112f, -0.001f); } Block(-0.5f, 2.112f, -0.1f, 0.5f, 2.21f, -0.001f, 0.004f); On(Mat.Rubber, Rgb(10, 10, 12)); Block(-0.5f, 0f, -0.012f, 0.5f, 2.112f, -0.001f, 0f, Model.Side.Back);
        // Its leaf, with two pressed fields
        Vector4 lower = new(-0.37f, 0.38f, 0.37f, 0.84f), upper = new(-0.37f, 1.24f, 0.37f, 1.9f); On(Mat.Paint, leaf); Board(-0.4965f, 0.016f, 0.4965f, 2.108f, f, Rough ? [] : [lower, upper]); Block(-0.4965f, 0.016f, f, 0.4965f, 2.108f, -0.02f, 0f, Model.Side.Left | Model.Side.Right | Model.Side.Top | Model.Side.Bottom); if (!Rough) foreach (var o in new[] { lower, upper }) { Hollow(o.X, o.Y, o.Z, o.W, f, f + 0.007f); foreach (int s in new[] { -1, 1 }) { Bar(V(s * 0.37f, o.Y, f - 0.0005f), V(s * 0.37f, o.W, f - 0.0005f), 0.0045f, 6); Bar(V(-0.37f, s < 0 ? o.Y : o.W, f - 0.0005f), V(0.37f, s < 0 ? o.Y : o.W, f - 0.0005f), 0.0045f, 6); } }
        On(Mat.Steel, Alu); Panel(0f, 0.17f, 0.92f, 0.24f, 0.004f, f - 0.0016f, f, 0.0004f, false); Block(-0.5f, 0f, -0.13f, 0.5f, 0.011f, -0.001f, 0.004f); Fine(() => { for (int k = 0; k < 4; k++) Block(-0.5f, 0.011f, -0.118f + k * 0.018f, 0.5f, 0.0135f, -0.111f + k * 0.018f); On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { 0.068f, 0.272f }) Screw(a * 0.44f, y, f - 0.0016f, -Z, 0.0045f, 8); });
        // The bar, its bolts up and down
        On(Mat.Steel, Rgb(196, 200, 205, 0.9f)); foreach (int s in new[] { -1, 1 }) { Panel(s * 0.43f, 1.02f, 0.066f, 0.2f, 0.01f, f - 0.05f, f, 0.006f, false); } On(Mat.Paint, Rgb(22, 128, 64, 1.1f)); Cut(Rounded(0.052f, 0.036f, 0.012f, 4), P(0f, 1.02f, f - 0.062f), D(Z), D(Y), D(X), -0.43f, 0.43f, 0f, true, true); Fine(() =>
        {
            foreach (int s in new[] { -1, 1 }) { On(Mat.Steel, Chrome); Strip(V(s * 0.415f, 1.05f, f - 0.052f), V(s * 0.415f, 1.02f, f - 0.076f), 0.03f, 0.012f, 0.003f); foreach (float y in new[] { 0.94f, 1.1f }) Screw(s * 0.43f, y, f - 0.05f, -Z, 0.0052f, 8); } Front("push", 0f, 1.021f, f - 0.0882f, 0.076f); Front("push", 0f, 1.13f, f - 0.0006f, 0.2f); On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) { Bar(V(0.44f, 1.02f + s * 0.1f, f - 0.022f), V(0.44f, s > 0 ? 2.09f : 0.03f, f - 0.022f), 0.0065f, 8); foreach (float t in new[] { 0.42f, 0.95f }) Block(0.42f, 1.02f + s * (0.1f + t * 0.93f) - 0.013f, f - 0.031f, 0.46f, 1.02f + s * (0.1f + t * 0.93f) + 0.013f, f, 0.003f); }
            foreach (float y in new[] { 0.3f, 1.06f, 1.84f }) { On(Mat.Steel, Plated); for (int k = 0; k < 3; k++) Turned(V(-0.4985f, y - 0.06f + k * 0.04f, f - 0.009f), Y, 12, Soft(0.001f, V(0f, 0f), V(0.0095f, 0f), V(0.0095f, 0.0392f), V(0f, 0.0392f))); Turned(V(-0.4985f, y + 0.0595f, f - 0.009f), Y, 12, V(0.0065f, 0f), V(0.0075f, 0.006f), V(0f, 0.01f)); }
            // What pulls it shut again
            On(Mat.Steel, Rgb(184, 188, 194, 0.9f)); Block(-0.44f, 1.985f, f - 0.052f, -0.19f, 2.05f, f, 0.009f); Turned(V(-0.3f, 2.05f, f - 0.028f), Y, 14, V(0.0145f, 0f), V(0.0145f, 0.012f), V(0f, 0.013f)); Strip(V(-0.3f, 2.067f, f - 0.028f), V(-0.09f, 2.07f, f - 0.15f), 0.022f, 0.006f, 0.0015f); Bar(V(-0.09f, 2.062f, f - 0.15f), V(-0.09f, 2.092f, f - 0.15f), 0.0085f, 10); Strip(V(-0.09f, 2.084f, f - 0.15f), V(-0.2f, 2.13f, -0.104f), 0.02f, 0.006f, 0.0015f); Block(-0.235f, 2.12f, -0.108f, -0.165f, 2.16f, -0.1f, 0.002f); foreach (float x in new[] { -0.42f, -0.21f }) foreach (float y in new[] { 1.995f, 2.04f }) Screw(x, y, f - 0.052f, -Z, 0.0036f); if (staff) { Front("staff", 0f, 1.62f, f + 0.0064f, 0.34f); foreach (int a in new[] { -1, 1 }) Screw(a * 0.158f, 1.62f, f + 0.0064f, -Z, 0.004f); } else { Front("s club", 0f, 1.62f, f + 0.0064f, 0.26f); }
        });
        // The box of the sign over it, and a mat in front
        On(Mat.Paint, White); Panel(0f, 2.48f, 0.56f, 0.29f, 0.012f, -0.1f, -0.001f, 0.005f, false); Fine(() => { On(Mat.Paint, Rgb(150, 154, 160)); foreach (int s in new[] { -1, 1 }) Block(s * 0.28f, 2.33f, -0.104f, s * 0.288f, 2.63f, -0.001f, 0.002f); Led(0.22f, 2.334f, -0.05f, -Y, 0.0045f, Rgb(60, 255, 120)); On(Mat.Steel, Plated); Pipe(0.0095f, 8, false, V(0f, 2.62f, -0.03f), V(0f, 2.9f, -0.03f), V(0f, 3.6f, -0.028f), V(0f, 6.9f, -0.028f)); for (int k = 0; k < 5; k++) Block(-0.024f, 2.95f + k * 0.8f, -0.041f, 0.024f, 2.966f + k * 0.8f, -0.002f, 0.002f); });
        On(Mat.Rubber, Rgb(34, 36, 40)); Plate(0f, -0.62f, 1.15f, 0.72f, 0.02f, 0f, 0.011f, 0.004f, false); Fine(() => { On(Mat.Rubber, Rgb(48, 51, 56)); for (int k = 0; k < 21; k++) { float z = -0.62f + (k - 10) * 0.0315f; Block(-0.545f, 0.011f, z - 0.0075f, 0.545f, 0.0145f, z + 0.0075f, 0.0015f, Model.Side.All & ~Model.Side.Bottom); } });
    }

    /// <summary>An extinguisher on its hook, foot at half a metre.</summary>
    void Extinguisher()
    {
        const float z = -0.112f; On(Mat.Steel, Plated); Block(-0.032f, 0.86f, -0.004f, 0.032f, 1.08f, -0.0005f, 0.001f); Block(-0.032f, 0.56f, -0.004f, 0.032f, 0.66f, -0.0005f, 0.001f); In(Move(0f, 0.5f, z), () =>
        {
            On(Mat.Paint, Rgb(196, 14, 24, 1.5f)); Turned(0f, 0f, 0f, 30, V(0f, 0.012f), V(0.06f, 0.006f), V(0.076f, 0.008f), V(0.084f, 0.02f), V(0.085f, 0.03f), V(0.085f, 0.425f), V(0.0835f, 0.445f), V(0.077f, 0.468f), V(0.063f, 0.488f), V(0.044f, 0.501f), V(0.031f, 0.507f), V(0.028f, 0.512f), V(0.028f, 0.522f)); On(Mat.Rubber, Coal); Turned(0f, -0.004f, 0f, 30, V(0.07f, 0f), V(0.0875f, 0f), V(0.0885f, 0.004f), V(0.0885f, 0.034f), V(0.086f, 0.038f)); if (!Rough) Wrap("ext", 0f, 0f, 0.13f, 0.327f, 0.0855f, 0.0855f, -52f, 52f, 12);
            On(Mat.Steel, Rgb(206, 164, 84, 1.2f)); Turned(0f, 0.52f, 0f, 14, V(0.02f, 0f), V(0.02f, 0.03f), V(0f, 0.03f)); On(Mat.Steel, Chrome); Block(-0.021f, 0.534f, -0.017f, 0.021f, 0.584f, 0.017f, 0.004f); On(Mat.Paint, Coal with { W = 1.2f }); Band(Z, 0.024f, 0.004f, false, V(0.016f, 0.572f, 0f), V(-0.03f, 0.571f, 0f), V(-0.09f, 0.577f, 0f), V(-0.112f, 0.57f, 0f), V(-0.118f, 0.56f, 0f)); Band(Z, 0.024f, 0.004f, false, V(0.02f, 0.584f, 0f), V(0.01f, 0.594f, 0f), V(-0.04f, 0.606f, 0f), V(-0.1f, 0.628f, 0f), V(-0.122f, 0.63f, 0f), V(-0.13f, 0.622f, 0f));
            On(Mat.Rubber, Coal); Cable(0.0088f, 9, V(0.02f, 0.555f, 0f), V(0.055f, 0.553f, -0.004f), V(0.104f, 0.5f, -0.02f), V(0.114f, 0.4f, -0.03f), V(0.107f, 0.27f, -0.03f), V(0.103f, 0.2f, -0.028f)); Turned(V(0.103f, 0.215f, -0.028f), -Y, 16, V(0.0112f, 0f), V(0.0118f, 0.03f), V(0.0128f, 0.045f), V(0.0195f, 0.13f), V(0.0205f, 0.132f), V(0.0205f, 0.138f), V(0.0165f, 0.138f), V(0.009f, 0.09f)); Fine(() =>
            {
                On(Mat.Steel, Chrome); Turned(V(0.021f, 0.555f, 0f), X, 6, V(0.0125f, 0f), V(0.0125f, 0f), V(0.0125f, 0.012f), V(0f, 0.0125f)); Turned(V(0f, 0.557f, -0.017f), -Z, 20, V(0.0165f, 0f), V(0.0165f, 0.011f), V(0.015f, 0.0125f), V(0.0142f, 0.0125f), V(0.0142f, 0.0105f), V(0f, 0.0105f)); Coin("gauge", V(0f, 0.557f, -0.0277f), X, Y, 0.0141f); Bar(V(-0.012f, 0.588f, -0.026f), V(-0.012f, 0.588f, 0.015f), 0.0022f, 6); Pipe(0.0014f, 5, true, Enumerable.Range(0, 14).Select(i => { float a = i * MathF.Tau / 14f; return V(-0.012f + MathF.Cos(a) * 0.004f, 0.576f + MathF.Sin(a) * 0.0125f, -0.027f + MathF.Cos(a) * 0.012f); }).ToArray()); On(Mat.Paint, Yellow); Pipe(0.0009f, 4, true, V(-0.02f, 0.606f, -0.0145f), V(-0.012f, 0.57f, -0.0215f), V(-0.004f, 0.566f, 0f), V(-0.012f, 0.57f, 0.0155f), V(-0.02f, 0.606f, 0.0145f)); Block(-0.017f, 0.545f, -0.0235f, -0.007f, 0.566f, -0.022f, 0.0004f);
                On(Mat.Rubber, Coal); int n = 26; Band(Y, 0.02f, 0.002f, true, Enumerable.Range(0, n).Select(i => { float a = i * MathF.Tau / n; return V(MathF.Cos(a) * 0.0862f, 0.385f, MathF.Sin(a) * 0.0862f); }).ToArray()); Block(0.082f, 0.375f, -0.044f, 0.121f, 0.395f, -0.034f, 0.002f); Block(0.082f, 0.375f, -0.022f, 0.121f, 0.395f, -0.012f, 0.002f); On(Mat.Steel, Plated); Band(X, 0.022f, 0.003f, false, V(0f, 0.41f, 0.108f), V(0f, 0.545f, 0.106f), V(0f, 0.55f, 0.09f), V(0f, 0.551f, 0.02f)); foreach (float y in new[] { 0.38f, 0.56f }) foreach (float x in new[] { -0.018f, 0.018f }) Screw(x, y, 0.108f, -Z, 0.0045f, 8);
            });
        });
    }

    /// <summary>A sign on a thin plate, w wide.</summary>
    void Plate3(string name, float w) { float h = w / art.SmallAspect(name); On(Mat.Paint, White); Panel(0f, 0f, w, h, 0.004f, -0.004f, -0.0005f, 0.0008f, false); Front(name, 0f, 0f, -0.0044f, w - 0.004f, 0f, h - 0.004f); Fine(() => { On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Screw(a * (w / 2f - 0.01f), b * (h / 2f - 0.01f), -0.0044f, -Z, 0.0032f); }); }

    /// <summary>Beside a door: the alarm, switches for the light, when there is ice.</summary>
    void Switches()
    {
        In(Move(0f, 1.62f, 0f), () => Plate3("hours", 0.26f)); In(Move(0f, 1.32f, 0f), () => { On(Mat.Paint, Rgb(196, 14, 24, 1.3f)); Panel(0f, 0f, 0.098f, 0.098f, 0.01f, -0.046f, -0.001f, 0.006f, false); Fine(() => { Front("alarm", 0f, 0f, -0.0464f, 0.076f); On(Mat.Glass, Vector4.One); Board(-0.034f, -0.03f, 0.034f, 0.022f, -0.0472f); On(Mat.Rubber, Coal); Turned(V(0f, -0.049f, -0.02f), -Y, 10, V(0.004f, 0f), V(0.004f, 0.003f), V(0f, 0.003f)); }); });
        In(Move(0f, 1.1f, 0f), () => { On(Mat.Paint, White); Panel(0f, 0f, 0.158f, 0.086f, 0.008f, -0.012f, -0.001f, 0.004f, false); Fine(() => { for (int k = 0; k < 3; k++) { float x = (k - 1) * 0.046f; On(Mat.Rubber, Rgb(30, 31, 34)); Panel(x, 0f, 0.0375f, 0.0615f, 0.003f, -0.0123f, -0.012f, 0f, false); On(Mat.Paint, Snowy); In(Tip(k == 1 ? 5f : -5f) * Move(x, 0f, -0.0125f), () => Panel(0f, 0f, 0.036f, 0.06f, 0.003f, -0.0045f, 0.004f, 0.0015f, false)); } Led(0.046f, 0.018f, -0.0168f, -Z, 0.0016f, Rgb(255, 120, 40)); }); On(Mat.Steel, Plated); Bar(V(0f, 0.043f, -0.012f), V(0f, 0.17f, -0.012f), 0.0095f, 8, false); });
    }

    // ---- what the club has to say ----

    void NoticeBoard()
    {
        const float w = 1.5f, h = 1.02f; On(Mat.Cloth, Rgb(40, 84, 62)); Block(-w / 2f, -h / 2f, -0.014f, w / 2f, h / 2f, -0.001f, 0f, Model.Side.Back); On(Mat.Wood, Rgb(150, 104, 62)); foreach (int s in new[] { -1, 1 }) { Block(s * (w / 2f + 0.015f) - 0.02f, -h / 2f - 0.035f, -0.028f, s * (w / 2f + 0.015f) + 0.02f, h / 2f + 0.035f, -0.001f, 0.004f); Block(-w / 2f, s * (h / 2f + 0.015f) - 0.02f, -0.027f, w / 2f, s * (h / 2f + 0.015f) + 0.02f, -0.001f, 0.004f); }
        // Paper that has hung for a while: its lower edge comes off the wall
        void Sheet(string name, float x, float y, float wide, float turn, int pin, bool two = false) { float high = wide / art.SmallAspect(name), a = turn * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a); Vector3 At(float u, float v) { float p = (u - 0.5f) * wide, q = (v - 0.5f) * high, off = 0.0022f + 0.022f * MathF.Pow(MathF.Max(0f, 1f - v), 2.2f) * (0.45f + 0.55f * MathF.Abs(2f * u - 1f + 0.4f * s * 9f)); return V(x + p * c - q * s, y + p * s + q * c, -0.014f - off); } if (Rough) { Small(name, V(x, y, -0.0165f), V(c, s, 0f), V(-s, c, 0f), wide); return; } Bent(name, 5, 6, At, 0f); On(Mat.Paint, Snowy); m.Sheet(5, 6, (u, v) => P(At(1f - u, v)), new(0.3f, 0.3f)); foreach (float u in two ? new[] { 0.09f, 0.91f } : [0.5f]) Pin(At(u, 0.965f), pin + (u > 0.6f ? 1 : 0)); }
        Sheet("notice league", -0.57f, 0.12f, 0.25f, -1.5f, 0, true); Sheet("notice wanted", -0.27f, 0.2f, 0.24f, 2.4f, 1); Sheet("notice lost", 0.05f, 0.15f, 0.25f, -3f, 2, true); Sheet("notice soup", 0.36f, 0.19f, 0.24f, 1.2f, 3); Sheet("card score", 0.62f, 0.26f, 0.17f, -2.2f, 4); Sheet("press card", 0.62f, -0.06f, 0.086f, 4f, 5); Sheet("notes", -0.52f, -0.3f, 0.27f, 3f, 2); Sheet("news", -0.17f, -0.26f, 0.22f, -2f, 0, true); Sheet("programme", 0.12f, -0.27f, 0.21f, 1f, 3); Sheet("sticky a", 0.36f, -0.12f, 0.075f, -5f, 1); Sheet("sticky b", 0.46f, -0.19f, 0.075f, 7f, 4); Sheet("card stats", 0.62f, -0.31f, 0.19f, -1f, 5, true); Sheet("s tour", 0.4f, -0.37f, 0.17f, -4f, 2);
        Fine(() => { for (int k = 0; k < 6; k++) Pin(V(-0.05f + 0.035f * k + 0.01f * R(k, 80), -0.475f + 0.02f * R(k, 81), -0.014f), k); });
    }
    void Pin(Vector3 at, int k) { Vector4[] c = [Crimson, Royal, Yellow, Rgb(36, 150, 84), Snowy, Orange]; On(Mat.Paint, c[k % 6] with { W = 1.4f }); Turned(at, V(0.1f * (R(k, 82) - 0.5f), 0.25f, -1f), 10, V(0.0052f, 0f), V(0.0052f, 0.0015f), V(0.0032f, 0.003f), V(0.0032f, 0.0085f), V(0.0052f, 0.0105f), V(0.0048f, 0.0125f), V(0f, 0.0128f)); }

    void AidBox()
    {
        On(Mat.Paint, White); Panel(0f, 0f, 0.36f, 0.42f, 0.014f, -0.1f, -0.001f, 0f, false); On(Mat.Rubber, Rgb(20, 21, 24)); Panel(0f, 0f, 0.354f, 0.414f, 0.012f, -0.103f, -0.1f, 0f, false); On(Mat.Paint, White); Panel(0f, 0f, 0.36f, 0.42f, 0.014f, -0.132f, -0.103f, 0.007f); Front("aid", 0f, 0.03f, -0.1323f, 0.2f); Fine(() => { On(Mat.Steel, Chrome); foreach (float y in new[] { -0.13f, 0.13f }) Bar(V(-0.182f, y - 0.025f, -0.1f), V(-0.182f, y + 0.025f, -0.1f), 0.0055f, 10); Panel(0.155f, -0.02f, 0.022f, 0.075f, 0.01f, -0.1375f, -0.132f, 0.002f, false); Turned(V(0.155f, -0.005f, -0.1375f), -Z, 14, V(0.0075f, 0f), V(0.0075f, 0.003f), V(0.006f, 0.004f), V(0f, 0.004f)); Front("tested", -0.135f, -0.17f, -0.1324f, 0.04f); });
    }

    /// <summary>The ice maker's white board.</summary>
    void IceReport()
    {
        On(Mat.Paint, Snowy); Block(-0.46f, -0.26f, -0.012f, 0.46f, 0.26f, -0.001f, 0f, Model.Side.Back); Front("ice report", 0f, 0f, -0.0124f, 0.9f, 0f, 0.5f); On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) { Block(s * 0.468f - 0.013f, -0.273f, -0.022f, s * 0.468f + 0.013f, 0.273f, -0.001f, 0.003f); Block(-0.455f, s * 0.262f - 0.012f, -0.021f, 0.455f, s * 0.262f + 0.012f, -0.001f, 0.003f); } Block(-0.3f, -0.292f, -0.075f, 0.3f, -0.286f, -0.012f, 0.001f); Block(-0.3f, -0.286f, -0.075f, 0.3f, -0.278f, -0.072f, 0.001f);
        Fine(() => { Vector4[] c = [Royal, Rgb(24, 130, 60), Crimson]; for (int k = 0; k < 3; k++) In(Roll(90f) * Turn(4f * k - 3f) * Move(-0.02f + 0.13f * k, -0.2775f, -0.035f - 0.011f * (k % 2)), () => { On(Mat.Paint, Snowy); Turned(0f, -0.055f, 0f, 12, V(0f, 0f), V(0.0075f, 0f), V(0.0075f, 0.075f)); On(Mat.Paint, c[k]); Turned(0f, 0.02f, 0f, 12, V(0.0082f, 0f), V(0.0082f, 0.043f), V(0.0065f, 0.048f), V(0f, 0.048f)); }); On(Mat.Cloth, Rgb(60, 64, 72)); Block(-0.23f, -0.2858f, -0.066f, -0.11f, -0.274f, -0.02f, 0.002f); On(Mat.Paint, Royal); Block(-0.23f, -0.274f, -0.066f, -0.11f, -0.252f, -0.02f, 0.005f); });
    }

    /// <summary>A cardboard box with what people left behind.</summary>
    void LostBox()
    {
        var card = Rgb(186, 146, 98); const float w = 0.52f, d = 0.38f, h = 0.32f, t = 0.004f; On(Mat.Paint, card); foreach (int s in new[] { -1, 1 }) { Block(s * w / 2f - t, 0f, -d / 2f, s * w / 2f + t, h, d / 2f, 0f); Block(-w / 2f, 0f, s * d / 2f - t, w / 2f, h, s * d / 2f + t, 0f); } Block(-w / 2f, 0.03f, -d / 2f, w / 2f, 0.036f, d / 2f, 0f, Model.Side.Top); if (!Rough) Front("lost box", 0f, 0.16f, -d / 2f - t - 0.0006f, 0.3f);
        // Its flaps hang open
        In(Tip(-138f) * Move(0f, h, -d / 2f), () => Block(-w / 2f + 0.003f, 0f, -0.0035f, w / 2f - 0.003f, 0.17f, 0.0035f)); In(Tip(126f) * Move(0f, h, d / 2f), () => Block(-w / 2f + 0.003f, 0f, -0.0035f, w / 2f - 0.003f, 0.17f, 0.0035f)); In(Roll(118f) * Move(-w / 2f, h, 0f), () => Block(-0.0035f, 0f, -d / 2f + 0.003f, 0.0035f, 0.17f, d / 2f - 0.003f)); In(Roll(-131f) * Move(w / 2f, h, 0f), () => Block(-0.0035f, 0f, -d / 2f + 0.003f, 0.0035f, 0.17f, d / 2f - 0.003f)); if (Rough) { On(Mat.Cloth, Rgb(96, 40, 48)); Block(-w / 2f, 0.2f, -d / 2f, w / 2f, 0.26f, d / 2f, 0f, Model.Side.Top); return; }
        Fine(() => { On(Mat.Paint, Rgb(200, 176, 120, 1.4f)); Block(-0.03f, 0.05f, -d / 2f - t - 0.0004f, 0.03f, 0.1f, -d / 2f - t, 0f, Model.Side.Back); });
        // A scarf that hangs out, a hat with a bobble, gloves
        On(Mat.Cloth, Rgb(150, 30, 40)); Vector3[] way = Smooth(5, V(-0.02f, 0.16f, 0.05f), V(0.08f, 0.27f, 0.02f), V(0.13f, 0.315f, -0.1f), V(0.14f, 0.33f, -0.19f), V(0.145f, 0.24f, -0.222f), V(0.15f, 0.12f, -0.226f), V(0.147f, 0.035f, -0.235f)); Band(X, 0.15f, 0.012f, false, way); for (int k = 0; k < 5; k++) { On(Mat.Cloth, Snowy); int i = way.Length - 4 - k * 3; if (i > 2) Band(X, 0.151f, 0.0135f, false, way[i], way[i + 1]); } On(Mat.Cloth, Rgb(150, 30, 40)); for (int k = 0; k < 9; k++) { float x = 0.082f + k * 0.0165f; Pipe(0.0024f, 4, false, V(x, 0.036f, -0.235f), V(x + 0.004f, 0.012f, -0.238f), V(x + 0.012f * (R(k, 83) - 0.5f), 0.003f, -0.25f)); }
        In(Tip(38f) * Roll(18f) * Move(-0.13f, 0.21f, -0.02f), () => { On(Mat.Cloth, Royal); m.Sheet(26, 9, (u, v) => { float a = u * MathF.Tau, b = v * MathF.PI / 2f, q = 0.098f * MathF.Pow(MathF.Max(0f, MathF.Cos(b)), 0.55f) * (1f + 0.03f * MathF.Sin(a * 13f)) + 0.0005f; return P(MathF.Cos(a) * q, 0.03f + 0.13f * MathF.Sin(b), MathF.Sin(a) * q); }, new(0.6f, 0.2f)); On(Mat.Cloth, Snowy); Turned(0f, -0.01f, 0f, 26, V(0.094f, 0f), V(0.105f, 0.006f), V(0.107f, 0.028f), V(0.104f, 0.05f), V(0.095f, 0.054f)); for (int k = 0; k < 40; k++) { float y = 1f - 2f * (k + 0.5f) / 40f, r = MathF.Sqrt(1f - y * y), a = k * 2.39996f; var o = V(0f, 0.178f, 0f); Bar(o, o + V(MathF.Cos(a) * r, y, MathF.Sin(a) * r) * 0.034f, 0.0052f, 4); } });
        foreach (var (x, z, turn, c) in new[] { (0.02f, 0.09f, 30f, Coal), (0.17f, 0.08f, -50f, Rgb(84, 58, 36)) }) In(Tip(62f) * Turn(turn) * Move(x, 0.24f, z), () => Glove(c));
    }
    /// <summary>A glove standing on its cuff, its palm to the front.</summary>
    void Glove(Vector4 color)
    {
        On(Mat.Cloth, color); Loft(Rounded(0.092f, 0.036f, 0.017f, 3), 5, t => (V(0f, -0.06f + 0.13f * t, 0f), V(1f - 0.1f * MathF.Sin(t * 5f), 0f, 0f), V(0f, 0f, 1f))); for (int k = 0; k < 4; k++) { float x = -0.033f + k * 0.022f, l = k is 1 or 2 ? 0.078f : 0.062f, lean = (k - 1.5f) * 0.09f; Loft(Rounded(0.0215f, 0.024f, 0.0105f, 3), 5, t => { float round = t > 0.75f ? MathF.Sqrt(MathF.Max(0.03f, 1f - MathF.Pow((t - 0.75f) / 0.25f, 2f))) : 1f; return (V(x + lean * l * t, 0.066f + l * t, -0.012f * t * t), V(round, 0f, 0f), V(0f, 0f, round)); }); } Loft(Rounded(0.025f, 0.026f, 0.0115f, 3), 5, t => { float round = t > 0.75f ? MathF.Sqrt(MathF.Max(0.03f, 1f - MathF.Pow((t - 0.75f) / 0.25f, 2f))) : 1f; return (V(0.036f + 0.042f * t, -0.005f + 0.062f * t, -0.006f), V(0.8f * round, -0.5f * round, 0f), V(0f, 0f, round)); }); On(Mat.Cloth, Snowy); Loft(Rounded(0.096f, 0.04f, 0.018f, 3), 1, t => (V(0f, -0.062f + 0.014f * t, 0f), X, Z));
    }

    /// <summary>A clock that goes: the mod turns its hands, which point up here.</summary>
    void Clock(string name)
    {
        const float r = 0.24f; Group("clock" + name, P(0f, 0f, 0f), () => Twice(() => { On(Mat.Paint, Rgb(26, 28, 32, 1.1f)); Turned(V(0f, 0f, -0.002f), -Z, 44, V(r + 0.004f, 0f), V(r + 0.012f, 0.012f), V(r + 0.012f, 0.045f), V(r + 0.006f, 0.052f), V(r - 0.004f, 0.052f), V(r - 0.007f, 0.046f), V(r - 0.007f, 0.034f)); Coin("clock", V(0f, 0f, -0.0345f), X, Y, r - 0.006f, null, 44); Fine(() => { On(Mat.Rubber, Coal); Cable(0.003f, 6, V(0.03f, r + 0.01f, -0.012f), V(0.03f, r + 0.2f, -0.006f), V(0.028f, r + 0.6f, -0.006f)); }); }));
        void Hand(string which, float z, Vector4 color, params Vector2[] line) { var was = m.Own; string own = "Hand " + which + name; m.Pivots[own] = P(0f, 0f, z); m.Own = own; m.Split = 0f; On(Mat.Paint, color); Cut(line, P(0f, 0f, z), D(X), D(Y), -D(Z), 0f, 0.0016f, 0f, false, true); m.Own = was; }
        Hand("hour", -0.0385f, Coal, V(-0.0095f, -0.032f), V(0.0095f, -0.032f), V(0.0075f, 0.128f), V(-0.0075f, 0.128f)); Hand("minute", -0.0415f, Coal, V(-0.007f, -0.038f), V(0.007f, -0.038f), V(0.005f, 0.19f), V(-0.005f, 0.19f)); Hand("second", -0.0445f, Crimson, V(-0.0032f, -0.055f), V(0.0032f, -0.055f), V(0.0014f, 0.2f), V(-0.0014f, 0.2f)); On(Mat.Paint, Crimson); m.Split = 0f; Turned(V(0f, 0f, -0.046f), -Z, 14, V(0.0085f, 0f), V(0.0075f, 0.002f), V(0f, 0.0022f)); On(Mat.Glass, Vector4.One); Disc2(r - 0.0075f, -0.0505f); m.Split = Split;
    }
    /// <summary>A round pane that faces the front.</summary>
    void Disc2(float r, float z) { const int n = 32; Model.Corner C(int k) { float a = k * MathF.Tau / n; return new(P(MathF.Cos(a) * r, MathF.Sin(a) * r, z), -D(Z), Vector2.Zero); } for (int a = 0, b = n - 1; a + 1 < b; a++, b--) if (a + 1 == b - 1) m.Three(C(a), C(a + 1), C(b), -D(Z)); else m.Quad(C(a), C(a + 1), C(b - 1), C(b), -D(Z)); }

    /// <summary>A poster in a frame that snaps shut.</summary>
    void Poster(string name)
    {
        const float h = 0.84f, w = h * 420f / 594f; m.Split = 0f; Print(name, P(0f, 0f, -0.006f), D(X), D(Y), h); On(Mat.Steel, Alu); foreach (int s in new[] { -1, 1 }) { Cut([V(0f, 0f), V(0.026f, 0f), V(0.022f, 0.012f), V(0.004f, 0.012f)], P(s * (w / 2f - 0.012f), 0f, -0.001f), D(X * s), -D(Z), D(Y), -h / 2f - 0.014f, h / 2f + 0.014f, 0f, true, true); Cut([V(0f, 0f), V(0.026f, 0f), V(0.022f, 0.0122f), V(0.004f, 0.0122f)], P(0f, s * (h / 2f - 0.012f), -0.001f), D(Y * s), -D(Z), D(X), -w / 2f + 0.012f, w / 2f - 0.012f, 0f, true, true); } Fine(() => { On(Mat.Glass, Vector4.One); m.Picture(P(-w / 2f + 0.01f, -h / 2f + 0.01f, -0.0085f), D(X) * (w - 0.02f), D(Y) * (h - 0.02f), Vector4.Zero); });
    }

    /// <summary>What opens the big door: three buttons, and a chain for when the power is gone.</summary>
    void ShutterBox()
    {
        On(Mat.Paint, Yellow); Panel(0.02f, 1.46f, 0.12f, 0.28f, 0.014f, -0.13f, -0.05f, 0.008f); On(Mat.Steel, Plated); Block(-0.05f, 1.3f, -0.05f, 0.09f, 1.62f, -0.001f, 0.002f); Fine(() =>
        {
            foreach (var (y, kind) in new[] { (1.545f, 0), (1.46f, 1), (1.375f, 2) }) { On(Mat.Steel, Chrome); Turned(V(0.02f, y, -0.13f), -Z, 20, V(0.026f, 0f), V(0.026f, 0.004f), V(0.0235f, 0.006f), V(0.021f, 0.006f)); On(Mat.Paint, kind == 1 ? Crimson with { W = 1.4f } : Rgb(30, 32, 36, 1.2f)); if (kind == 1) Turned(V(0.02f, y, -0.134f), -Z, 22, V(0.014f, 0f), V(0.014f, 0.012f), V(0.026f, 0.014f), V(0.027f, 0.018f), V(0.022f, 0.026f), V(0f, 0.029f)); else { Turned(V(0.02f, y, -0.134f), -Z, 20, V(0.0208f, 0f), V(0.0208f, 0.006f), V(0.019f, 0.008f), V(0f, 0.008f)); On(Mat.Paint, White); float k = kind == 0 ? 1f : -1f; Cut([V(-0.009f, -0.006f * k), V(0.009f, -0.006f * k), V(0f, 0.01f * k)], P(0.02f, y, -0.142f), D(X), D(Y), -D(Z), 0f, 0.0004f, 0f, false, true); } }
            On(Mat.Rubber, Coal); Turned(V(0.02f, 1.6f, -0.09f), Y, 12, V(0.014f, 0f), V(0.014f, 0.016f), V(0.009f, 0.024f)); Pipe(0.007f, 8, false, V(0.02f, 1.6f, -0.09f), V(0.022f, 1.9f, -0.075f), V(0.02f, 2.6f, -0.03f), V(0.02f, 4f, -0.028f), V(0.02f, 6.08f, -0.05f)); On(Mat.Steel, Plated); for (int k = 0; k < 5; k++) Block(0f, 2.65f + k * 0.8f, -0.038f, 0.04f, 2.665f + k * 0.8f, -0.001f, 0.002f);
            // The chain: links by turns, long lines above
            On(Mat.Steel, Plated); foreach (float x in new[] { 0.2f, 0.262f }) { Pipe(0.0028f, 5, false, V(x, 6.06f, -0.17f), V(x, 2.5f, -0.17f)); for (int k = 0; k < 42; k++) Link(V(x, 1.02f + k * 0.0355f, -0.17f), Y, k % 2 == 0); } for (int k = 0; k < 4; k++) { float a = (k + 0.5f) / 4f * MathF.PI; Link(V(0.231f - MathF.Cos(a) * 0.031f, 1.0f - MathF.Sin(a) * 0.036f, -0.17f), V(MathF.Sin(a), -MathF.Cos(a), 0f), k % 2 == 0); } Block(0.2f, 1.36f, -0.165f, 0.262f, 1.366f, -0.001f, 0.001f); Pipe(0.004f, 6, false, V(0.215f, 1.363f, -0.16f), V(0.215f, 1.363f, -0.19f), V(0.215f, 1.385f, -0.2f));
        });
        if (Rough) { On(Mat.Steel, Plated); foreach (float x in new[] { 0.2f, 0.262f }) Pipe(0.005f, 4, false, V(x, 6.06f, -0.17f), V(x, 0.98f, -0.17f)); }
    }
    void Link(Vector3 at, Vector3 along, bool flat) { along = Vector3.Normalize(along); var side = flat ? Vector3.Normalize(Vector3.Cross(along, Z)) : Z; Pipe(0.0031f, 5, true, Enumerable.Range(0, 8).Select(i => { float a = (i + 0.5f) * MathF.Tau / 8f; return at + along * (MathF.Sin(a) * 0.0155f + MathF.Sign(MathF.Sin(a)) * 0.0055f) + side * (MathF.Cos(a) * 0.0095f); }).ToArray()); }
}
