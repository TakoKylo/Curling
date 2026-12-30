using System.Numerics;
using Curling;

/// <summary>What hangs from the roof: the big lamps, the truss with its stage lamps and hoists, air ducts, loudspeakers.</summary>
sealed partial class Hall
{
    const float RigX = 12.4f, RigZ = 23.4f, RigY = 8.62f, RigSize = 0.42f;

    // ---- the big lamps ----

    void Lights()
    {
        foreach (float x in new[] { -LampOut, -LampIn, LampIn, LampOut }) for (int k = 0; k < 10; k++)
        {
            float y = MathF.Abs(x) > 15f ? LampOutY : LampInY; var at = new Vector3(x, y, LampZ(k)); m.Split = 0f; const int round = 36;
            // The game's lamps: a wide shade, round here, a housing with fins on it, a hook
            On(Mat.Paint, Rgb(58, 61, 66)); m.Lathe(at, Y, [new(1.19f, 0.004f), new(1.19f, -0.022f), new(1.31f, -0.022f), new(1.32f, 0.0f), new(1.315f, 0.04f), new(1.18f, 0.13f), new(0.94f, 0.23f), new(0.66f, 0.31f), new(0.42f, 0.40f), new(0.34f, 0.46f)], round);
            On(Mat.Paint, Rgb(36, 38, 42)); m.Lathe(at, Y, [new(0.34f, 0.46f), new(0.34f, 0.54f), new(0.3f, 0.56f), new(0.3f, 0.76f), new(0.16f, 0.84f), new(0f, 0.86f)], 20); for (int f = 0; f < 14; f++) { float a = f * MathF.Tau / 14f; var d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); m.Beam(at + d * 0.33f + Y * 0.57f, at + d * 0.33f + Y * 0.77f, 0.014f, 0.09f, 0f, false); }
            On(Mat.Steel, Plated); m.Rod(at + Y * 0.84f, new(x, Roof(x) - 0.12f, at.Z), 0.016f, 8); m.Lathe(at + Y * 0.85f, Y, [new(0.05f, 0f), new(0.05f, 0.02f), new(0.022f, 0.03f), new(0.022f, 0.09f), new(0.016f, 0.09f)], 10); m.Tube([at + new Vector3(0.1f, 0.8f, 0f), at + new Vector3(0.17f, 0.88f, 0.03f), at + new Vector3(0.21f, 0.98f, 0.05f), at + new Vector3(0.17f, 1.14f, 0.05f), new(x + 0.06f, Roof(x) - 0.2f, at.Z + 0.04f)], 0.011f, 6);
            // Its glass is ground in rings, eight clips hold it, and a cap in the middle knows how light it is
            foreach (var (outer, inner, low, high, bright) in new[] { (1.19f, 1.105f, 0.002f, 0.006f, 0.86f), (1.105f, 1.085f, 0.006f, 0.003f, 0.5f), (1.085f, 0.80f, 0.006f, 0.011f, 1.35f), (0.80f, 0.782f, 0.011f, 0.007f, 0.55f), (0.782f, 0.48f, 0.011f, 0.014f, 1.35f), (0.48f, 0.465f, 0.014f, 0.01f, 0.55f), (0.465f, 0.12f, 0.014f, 0.016f, 1.35f) }) { m.Shining(Rgb(255, 252, 244), bright, Shine.Steady, 1f); m.Lathe(at, -Y, [new(outer, low), new(inner, high)], round); }
            On(Mat.Paint, Rgb(120, 124, 130)); m.Lathe(at, -Y, [new(0.14f, 0.012f), new(0.135f, 0.03f), new(0.05f, 0.042f), new(0f, 0.043f)], 16); for (int c = 0; c < 8; c++) { float a = (c + 0.5f) * MathF.Tau / 8f; var d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); var t = Vector3.Cross(Y, d); On(Mat.Steel, Rgb(120, 124, 130)); m.Oriented(at - Y * 0.025f + d * 1.205f, t, Y, d, new(0.045f, 0.004f, 0.05f), 0.002f, Model.Side.All & ~Model.Side.Top); On(Mat.Paint, Rgb(90, 93, 98)); m.Flat(at - Y * 0.0175f + d * 0.13f - t * 0.006f, at - Y * 0.0175f + d * 0.13f + t * 0.006f, at - Y * 0.0125f + d * 1.17f + t * 0.006f, at - Y * 0.0125f + d * 1.17f - t * 0.006f, -Y); }
            m.Halo(at - Y * 0.06f, 2.7f, Rgb(255, 250, 238), 0.3f, Shine.Steady, 0f, -Y); m.Split = Split;
            // Through the windows they reach the snow outside
            var disc = Lamp.Disc(zone, at - Y * 0.04f, -Y, LampRadius, L(Rgb(255, 250, 240), 30f)); disc.Zones |= Lamp.Bit(Zone.Outside); lamps.Add(disc);
        }
    }

    // ---- the rig ----

    void Rigging()
    {
        On(Mat.Steel, Rgb(96, 100, 106, 0.8f)); const float size = RigSize, s2 = size / 2f;
        foreach (int s in new[] { -1, 1 }) { Truss(new(s * RigX, RigY, -RigZ + s2), new(s * RigX, RigY, RigZ - s2), Y, size, 0.66f, joints: 2.86f); Truss(new(-RigX + s2, RigY, s * RigZ), new(RigX - s2, RigY, s * RigZ), Y, size, 0.66f, joints: 2.67f); }
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
        {
            // The corners: two plates, four pipes, bolts all around
            On(Mat.Steel, Rgb(120, 124, 130, 0.8f)); foreach (int e in new[] { -1, 1 }) m.Box(new(a * RigX - s2 - 0.03f, RigY + e * s2 - (e > 0 ? 0.03f : 0.02f), b * RigZ - s2 - 0.03f), new(a * RigX + s2 + 0.03f, RigY + e * s2 + (e > 0 ? 0.02f : 0.03f), b * RigZ + s2 + 0.03f), 0.006f);
            foreach (int c in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) { m.Rod(new(a * RigX + c * s2, RigY - s2, b * RigZ + d * s2), new(a * RigX + c * s2, RigY + s2, b * RigZ + d * s2), 0.026f, 10); m.Split = 0f; foreach (int e in new[] { -1, 1 }) m.Lathe(new(a * RigX + c * (s2 - 0.05f), RigY + e * (s2 + 0.02f), b * RigZ + d * (s2 - 0.05f)), Y * e, [new(0.02f, 0f), new(0.02f, 0f), new(0.02f, 0.014f), new(0f, 0.015f)], 6); m.Split = Split; }
        }
        // Hoists on the frames nearest to them, and wires that keep it from swinging
        int hoist = 0; foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { 3, 5, 7 }) { float z = FrameZ(k), x = s * RigX, top = Roof(x) - 0.85f; Group($"hoist {++hoist}", new(x, top - 0.4f, z), () => Twice(() => In(Stand(new(x, top, z), Z * s), () => Hoist(top - RigY - s2)))); }
        foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { float x = e * 6f; var foot = new Vector3(x, RigY + s2, s * RigZ); var top = new Vector3(x, Roof(x) - 0.9f, s * FrameZ(7)); m.Split = 0f; On(Mat.Steel, Plated); m.Rod(foot, top, 0.011f, 6); foreach (var (p, u) in new[] { (foot, 0.35f), (top, -0.35f) }) { var d = Vector3.Normalize(top - foot); m.Rod(p + d * u, p + d * (u * 1.6f), 0.02f, 8, true); m.Lathe(p + d * (u * 0.9f), d * MathF.Sign(u), [new(0.011f, 0f), new(0.017f, 0.006f), new(0.017f, 0.03f), new(0.011f, 0.036f)], 6); } m.Split = Split; }

        // Lamps: along the sides for the ice between the houses, across the ends for the houses
        var warm = Rgb(255, 244, 226); var cool = Rgb(232, 242, 255); int number = 0;
        foreach (int s in new[] { -1, 1 })
        {
            var side = Enumerable.Range(0, 9).Select(k => { float z = -18.6f + k * 4.65f; int to = k % 2 == 0 ? (s < 0 ? 0 : 3) : (s < 0 ? 1 : 2); return (At: new Vector3(s * (RigX - s2), RigY - s2, z), To: new Vector3(Plan.Centre(to), 0f, z * 1.02f), Tone: k % 3 == 1 ? cool : warm); }).ToArray();
            var end = Enumerable.Range(0, 8).Select(k => { int sheet = k / 2; float x = -9.6f + k * 2.743f; return (At: new Vector3(x, RigY - s2, s * (RigZ + s2)), To: new Vector3(Plan.Centre(sheet) + (k % 2 == 0 ? -0.6f : 0.6f), 0f, s * (Plan.Tee + (k % 2 == 0 ? 0.6f : -1.6f))), Tone: k % 2 == 0 ? warm : cool); }).ToArray();
            foreach (var (lights, along, name, power, inner, outer) in new[] { (side[..5], Z, "a", 46f, 15f, 33f), (side[5..], Z, "b", 46f, 15f, 33f), (end[..4], X, "c", 78f, 13f, 27f), (end[4..], X, "d", 78f, 13f, 27f) })
            {
                int first = number; number += lights.Length; var middle = lights.Aggregate(Vector3.Zero, (a, l) => a + l.At) / lights.Length;
                Group($"spots {name}{(s > 0 ? 2 : 1)}", middle - Y * 0.3f, () => Twice(() => { for (int k = 0; k < lights.Length; k++) Spot(lights[k].At, along, lights[k].To, lights[k].Tone, first + k + 1); }));
                foreach (var l in lights) { var body = l.At - Y * Hangs; var d = Vector3.Normalize(l.To - body); lamps.Add(Lamp.Spot(zone, body + d * 0.24f, d, inner, outer, L(l.Tone, power), 0.12f)); }
            }
            // Cable that sags from tie to tie, and the boxes it comes from
            On(Mat.Rubber, Black); m.Split = Split; for (int k = 0; k < 14; k++) { float a = -21.6f + k * 3.1f, b = a + 3.1f; for (int q = 0; q < 2; q++) m.Tube(Enumerable.Range(0, 9).Select(i => { float t = i / 8f; return new Vector3(s * RigX + 0.1f - 0.045f * q, RigY + s2 - 0.02f - (0.13f - 0.03f * q) * 4f * t * (1f - t), a + (b - a) * t); }).ToArray(), 0.016f - 0.003f * q, 6); }
            foreach (var (z, name) in new[] { (-12f, "a"), (4f, "b"), (15.5f, "c") }) Group($"dimmer {name}{(s > 0 ? 2 : 1)}", new(s * RigX, RigY + s2 + 0.15f, z), () => Twice(() => In(Stand(new(s * RigX, RigY + s2 + 0.026f, z), X * -s), Dimmer)));
        }

        // Air ducts beside them, spiral tube with a mouth in every bay
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * 17.7f, y = Roof(17.7f) - 1.16f; On(Mat.Steel, Rgb(176, 181, 188, 0.7f)); m.Split = 3f; m.Rod(new(x, y, -46f), new(x, y, 46f), 0.31f, 22, true); m.Split = 0f;
            for (int k = 0; k <= 30; k++) { float z = -46f + k * 92f / 30f; m.Lathe(new(x, y, z - 0.02f), Z, [new(0.31f, 0f), new(0.328f, 0.006f), new(0.328f, 0.034f), new(0.31f, 0.04f)], 22); }
            for (int k = 0; k < 10; k++)
            {
                float z = LampZ(k) * 0.94f; On(Mat.Steel, Rgb(150, 155, 162, 0.7f)); m.Lathe(new(x, y - 0.27f, z), -Y, [new(0.2f, 0f), new(0.2f, 0.14f), new(0.26f, 0.2f), new(0.24f, 0.2f), new(0.17f, 0.12f)], 20); On(Mat.Paint, Rgb(12, 12, 14)); m.Lathe(new(x, y - 0.37f, z), -Y, [new(0.19f, 0f), new(0f, 0f)], 20);
                On(Mat.Steel, Rgb(150, 155, 162, 0.7f)); foreach (float r in new[] { 0.15f, 0.1f, 0.05f }) m.BothSides(() => m.Lathe(new(x, y - 0.4f, z), -Y, [new(r * 0.86f, 0f), new(r * 1.2f, 0.05f)], 16)); foreach (int e in new[] { -1, 1 }) m.Rod(new(x - (e > 0 ? 0.19f : 0f), y - 0.415f, z - (e > 0 ? 0f : 0.19f)), new(x + (e > 0 ? 0.19f : 0f), y - 0.415f, z + (e > 0 ? 0f : 0.19f)), 0.006f, 5);
            }
            On(Mat.Steel, Plated); for (int k = 0; k <= 10; k++) { float z = FrameZ(k) * 0.88f; m.Lathe(new(x, y, z - 0.03f), Z, [new(0.314f, 0f), new(0.322f, 0f), new(0.322f, 0.06f), new(0.314f, 0.06f)], 22); foreach (int e in new[] { -1, 1 }) { m.Rod(new(x + e * 0.33f, y + 0.02f, z), new(x + e * 0.33f, Roof(x + e * 0.33f) - 0.03f, z), 0.008f, 5); m.Oriented(new(x + e * 0.335f, y, z), X, Y, Z, new(0.02f, 0.03f, 0.03f), 0.004f); m.Lathe(new(x + e * 0.33f, y + 0.03f, z), Y, [new(0.015f, 0f), new(0.015f, 0.012f), new(0f, 0.013f)], 6); } } m.Split = Split;
        }
        // Loudspeakers under the ridge
        int pair = 0; foreach (float z in new[] { -FrameZ(8), -FrameZ(7) + 5f, FrameZ(7) - 5f, FrameZ(8) })
        {
            float y = Ridge - 1.75f; Group($"speakers {++pair}", new(0f, y - 0.3f, z), () => Twice(() => Within(Matrix4x4.Identity, () =>
            {
                m.Split = 0f; On(Mat.Steel, Dark); Bar(new(0f, Ridge - 0.05f, z), new(0f, y + 0.1f, z), 0.035f, 14); Bar(new(-1.0f, y + 0.1f, z), new(1.0f, y + 0.1f, z), 0.03f, 14); Turned(new Vector3(0f, y + 0.055f, z), Y, 16, V(0f, 0f), V(0.05f, 0f), V(0.05f, 0.09f), V(0.035f, 0.1f)); On(Mat.Rubber, Black); Cable(0.009f, 7, new(0.04f, Ridge - 0.1f, z + 0.03f), new(0.05f, y + 0.5f, z + 0.035f), new(0.09f, y + 0.16f, z + 0.04f), new(0.4f, y + 0.142f, z), new(0.72f, y + 0.142f, z)); Cable(0.009f, 7, new(-0.04f, Ridge - 0.1f, z + 0.03f), new(-0.05f, y + 0.5f, z + 0.035f), new(-0.09f, y + 0.16f, z + 0.04f), new(-0.4f, y + 0.142f, z), new(-0.72f, y + 0.142f, z)); Fine(() => { On(Mat.Cloth, Black); foreach (float q in new[] { -0.62f, -0.3f, 0.3f, 0.62f }) Turned(new Vector3(q - 0.012f, y + 0.1f, z), X, 12, V(0.031f, 0f), V(0.05f, 0.002f), V(0.05f, 0.022f), V(0.031f, 0.024f)); });
                foreach (int s in new[] { -1, 1 }) Speaker(new(s * 0.86f, y - 0.44f, z), new Vector3(s * 0.75f, -0.62f, MathF.Sign(z) * 0.12f), y + 0.1f);
            })));
        }
    }

    /// <summary>How far under its pipe the middle of a stage lamp hangs.</summary>
    const float Hangs = 0.42f;

    /// <summary>A stage lamp: its clamp holds on to a pipe that goes "along", and it looks at a place.</summary>
    void Spot(Vector3 pipe, Vector3 along, Vector3 target, Vector4 tone, int number)
    {
        var body = pipe - Y * Hangs; var d = Vector3.Normalize(target - body); var level = Vector3.Normalize(new Vector3(d.X, 0f, d.Z)); m.Split = 0f;
        In(Stand(pipe, along), () =>
        {
            On(Mat.Steel, Alu); Band(Z, 0.05f, 0.009f, false, Enumerable.Range(0, Rough ? 5 : 11).Select(i => { float a = (-40f + i * (Rough ? 65f : 26f)) * MathF.PI / 180f; return V(MathF.Cos(a) * 0.032f, MathF.Sin(a) * 0.032f, 0f); }).ToArray()); Block(-0.024f, -0.078f, -0.025f, 0.024f, -0.028f, 0.025f, 0.004f); On(Mat.Steel, Plated); Bar(V(0f, -0.075f, 0f), V(0f, -0.13f, 0f), 0.0085f, 8);
            Fine(() => { Bar(V(0.024f, -0.05f, 0f), V(0.08f, -0.05f, 0f), 0.006f, 8); On(Mat.Paint, Coal); foreach (int s in new[] { -1, 1 }) Strip(V(0.076f, -0.05f, 0f), V(0.088f, -0.05f + s * 0.034f, 0f), 0.016f, 0.005f, 0.002f); On(Mat.Steel, Plated); Turned(0f, -0.122f, 0f, 6, V(0.0145f, 0f), V(0.0145f, 0f), V(0.0145f, 0.012f), V(0f, 0.0125f)); });
        });
        In(Stand(pipe - Y * 0.13f, level), () =>
        {
            On(Mat.Paint, Soot); Band(Z, 0.042f, 0.007f, false, V(-0.18f, -0.315f, 0f), V(-0.18f, -0.04f, 0f), V(-0.165f, -0.012f, 0f), V(-0.14f, 0f, 0f), V(0.14f, 0f, 0f), V(0.165f, -0.012f, 0f), V(0.18f, -0.04f, 0f), V(0.18f, -0.315f, 0f)); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) Ridged(V(s * 0.184f, -(Hangs - 0.13f), 0f), X * s, 0.028f, 0.024f, 12, 0.0025f); On(Mat.Steel, Plated); Bar(V(-0.183f, -(Hangs - 0.13f), 0f), V(0.183f, -(Hangs - 0.13f), 0f), 0.009f, 8);
            Fine(() => { On(Mat.Paint, White); In(Turn(90f) * Move(-0.1838f, -0.13f, 0f), () => { Panel(0f, 0f, 0.036f, 0.052f, 0.004f, -0.0012f, 0f, 0f, false); Number(number > 24 ? number - 24 : number, V(0f, 0f, -0.0015f), X, Y, 0.034f); }); });
        });
        In(Stand(body, d), () =>
        {
            On(Mat.Paint, Dark); Turned(V(0f, 0f, -0.25f), Z, 22, Soft(0.005f, V(0f, 0f), V(0.082f, 0f), V(0.108f, 0.03f), V(0.118f, 0.07f), V(0.118f, 0.25f), V(0.148f, 0.29f), V(0.152f, 0.42f), V(0.152f, 0.436f), V(0.14f, 0.436f), V(0.134f, 0.37f)));
            Fine(() => { for (int k = 0; k < 6; k++) Turned(V(0f, 0f, -0.185f + 0.027f * k), Z, 22, V(0.118f, 0f), V(0.131f, 0.002f), V(0.131f, 0.008f), V(0.118f, 0.011f)); On(Mat.Rubber, Coal); Turned(V(0f, 0.03f, -0.249f), -Z, 12, V(0.02f, 0f), V(0.02f, 0.012f), V(0.011f, 0.018f), V(0.011f, 0.04f)); On(Mat.Steel, Plated); for (int k = 0; k < 4; k++) { float a = (k + 0.5f) * MathF.PI / 2f; Screw(MathF.Cos(a) * 0.066f, MathF.Sin(a) * 0.066f, -0.25f, -Z, 0.0055f); } On(Mat.Paint, Soot); foreach (int s in new[] { -1, 1 }) { Block(-0.165f, s * 0.16f - 0.006f, 0.17f, 0.165f, s * 0.16f + 0.006f, 0.186f, 0.002f); Block(s * 0.16f - 0.006f, -0.165f, 0.17f, s * 0.16f + 0.006f, 0.165f, 0.186f, 0.002f); } });
            // Four flaps keep its light where it belongs
            On(Mat.Paint, Soot); for (int k = 0; k < 4; k++) In(Roll(90f * k), () => { Vector3 a = V(-0.115f, 0.158f, 0.188f), b = V(0.115f, 0.158f, 0.188f), c = V(0.155f, 0.235f, 0.335f), e = V(-0.155f, 0.235f, 0.335f); m.BothSides(() => m.Flat(P(a), P(b), P(c), P(e), D(V(0f, 0.88f, -0.46f)))); Fine(() => { Bar(a, b, 0.0055f, 6); foreach (var (p, q) in new[] { (b, c), (c, e), (e, a) }) Bar(p, q, 0.0028f, 4); }); });
            m.Shining(tone, 1.7f); if (Rough) Turned(V(0f, 0f, 0.115f), Z, 20, V(0.136f, 0f), V(0.08f, 0.012f), V(0f, 0.018f)); else foreach (var (o, i, bright) in new[] { (0.136f, 0.112f, 1.7f), (0.112f, 0.108f, 0.6f), (0.108f, 0.082f, 1.7f), (0.082f, 0.078f, 0.6f), (0.078f, 0.05f, 1.7f), (0.05f, 0.046f, 0.6f), (0.046f, 0f, 1.7f) }) { m.Shining(tone, bright); Turned(V(0f, 0f, 0.115f), Z, 22, V(o, 0.018f - o * 0.13f), V(i, 0.018f - i * 0.13f)); }
            m.Halo(P(0f, 0f, 0.15f), 0.75f, tone, 0.55f, Shine.Steady, 0f, d);
        });
        // Its cable goes back up to the pipe, and a wire holds it should the clamp ever let go
        Within(Matrix4x4.Identity, () => { var tail = body - d * 0.285f + Vector3.Normalize(Vector3.Cross(d, Vector3.Cross(Y, d))) * 0.03f; var beside = Vector3.Cross(Y, level); On(Mat.Rubber, Coal); Cable(0.0068f, 6, tail, tail - d * 0.06f + Y * 0.01f, pipe - Y * 0.24f - level * 0.24f + beside * 0.03f, pipe - Y * 0.05f - level * 0.12f + along * 0.1f, pipe + Y * 0.034f + along * 0.17f, pipe - Y * 0.03f + level * 0.03f + along * 0.24f, pipe + Y * 0.032f + along * 0.33f); Fine(() => { On(Mat.Steel, Silver); Cable(0.0024f, 5, body - Y * 0.0f - beside * 0.15f - d * 0.05f, pipe - Y * 0.3f - beside * 0.19f + level * 0.05f, pipe - Y * 0.1f - along * 0.1f + level * 0.04f, pipe - along * 0.12f + level * 0.034f, pipe + Y * 0.034f - along * 0.12f, pipe - along * 0.12f - level * 0.036f, pipe - Y * 0.14f - along * 0.09f - level * 0.03f, body - beside * 0.13f - d * 0.12f); }); }); m.Split = Split;
    }

    /// <summary>A loudspeaker that hangs from a bar at "bar" and looks where d points.</summary>
    void Speaker(Vector3 at, Vector3 d, float bar)
    {
        d = Vector3.Normalize(d); var level = Vector3.Normalize(new Vector3(d.X, 0f, d.Z)); const float w = 0.52f, h = 0.8f, z0 = -0.23f, z1 = 0.23f;
        In(Stand(at, -d), () =>
        {
            On(Mat.Paint, Rgb(30, 31, 34, 0.55f)); Cut([V(-w / 2f, z0), V(w / 2f, z0), V(0.18f, z1), V(-0.18f, z1)], P(0f, 0f, 0f), D(X), D(Z), D(Y), -h / 2f, h / 2f, 0.012f, true, true); On(Mat.Cloth, Rgb(38, 40, 44)); Panel(0f, 0f, w - 0.05f, h - 0.05f, 0.012f, z0 - 0.012f, z0, 0.004f, false); Fine(() => Slits(-w / 2f + 0.045f, -h / 2f + 0.05f, w / 2f - 0.045f, h / 2f - 0.05f, z0 - 0.0126f, 34, true));
            On(Mat.Steel, Alu); Panel(0f, -h / 2f + 0.075f, 0.11f, 0.032f, 0.004f, z0 - 0.017f, z0 - 0.012f, 0.001f, false);
            Fine(() =>
            {
                Front("s hurry", 0f, -h / 2f + 0.075f, z0 - 0.0174f, 0.05f, 0f, 0.028f); On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { -0.34f, -0.12f, 0.12f, 0.34f }) Screw(a * (w / 2f - 0.034f), y, z0 - 0.0125f, -Z, 0.006f);
                // At the back: where its cable goes in, what it is allowed to take, a grip at the top
                On(Mat.Steel, Rgb(90, 94, 100, 0.8f)); Panel(0f, -0.12f, 0.2f, 0.13f, 0.006f, z1, z1 + 0.003f, 0.0008f); In(Turn(180f) * Move(0f, -0.12f, z1 + 0.003f), () => { foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Coal); Turned(V(s * 0.05f, 0.016f, 0f), -Z, 18, V(0.019f, 0f), V(0.019f, 0.009f), V(0.014f, 0.01f), V(0.014f, 0.003f), V(0f, 0.003f)); } On(Mat.Steel, Plated); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Screw(a * 0.09f, b * 0.055f, 0f, -Z, 0.004f); Front("load", 0f, -0.038f, -0.0006f, 0.07f); });
                On(Mat.Rubber, Coal); Pipe(0.011f, 9, false, V(-0.07f, 0.25f, z1), V(-0.07f, 0.25f, z1 + 0.04f), V(0.07f, 0.25f, z1 + 0.04f), V(0.07f, 0.25f, z1)); Cable(0.0085f, 7, V(-0.05f, -0.104f, z1 + 0.01f), V(-0.05f, -0.104f, z1 + 0.06f), V(-0.06f, 0.05f, z1 + 0.09f), V(-0.03f, 0.35f, z1 + 0.08f), V(0f, 0.5f, 0.1f));
            });
        });
        In(Stand(at, -level), () => { float up = bar - at.Y - 0.03f; On(Mat.Paint, Rgb(30, 31, 34, 0.7f)); Band(Z, 0.055f, 0.007f, false, V(-w / 2f - 0.012f, -0.04f, 0f), V(-w / 2f - 0.012f, up - 0.03f, 0f), V(-w / 2f + 0.02f, up, 0f), V(w / 2f - 0.02f, up, 0f), V(w / 2f + 0.012f, up - 0.03f, 0f), V(w / 2f + 0.012f, -0.04f, 0f)); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) Ridged(V(s * (w / 2f + 0.016f), 0f, 0f), X * s, 0.027f, 0.022f, 12, 0.0025f); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) Bar(V(s * 0.05f, up - 0.02f, 0f), V(s * 0.05f, up + 0.075f, 0f), 0.006f, 8); Block(-0.075f, up + 0.055f, -0.02f, 0.075f, up + 0.063f, 0.02f, 0.002f); });
    }

    /// <summary>A chain hoist, its hook at the top at 0, and what it lifts "drop" below: the truss, held at both upper pipes.</summary>
    void Hoist(float drop)
    {
        const float s2 = RigSize / 2f; float knot = -drop + 0.45f; var yellow = Rgb(214, 176, 32, 1f);
        On(Mat.Paint, yellow); Block(-0.13f, -0.34f, -0.085f, 0.13f, -0.075f, 0.085f, 0.02f); On(Mat.Paint, Coal); foreach (int s in new[] { -1, 1 }) Turned(V(s * 0.128f, -0.207f, 0f), X * s, 22, Soft(0.008f, V(0.098f, 0f), V(0.094f, 0.03f), V(0.07f, 0.042f), V(0f, 0.044f))); On(Mat.Steel, Plated); Bar(V(0f, -0.08f, 0f), V(0f, 0.04f, 0f), 0.014f, 10); Pipe(0.011f, 9, true, Enumerable.Range(0, 14).Select(i => { float a = i * MathF.Tau / 14f; return V(MathF.Cos(a) * 0.036f, 0.07f + MathF.Sin(a) * 0.045f, 0f); }).ToArray());
        Fine(() =>
        {
            On(Mat.Paint, yellow); for (int k = 0; k < 7; k++) foreach (int s in new[] { -1, 1 }) Block(-0.1f + 0.0333f * k - 0.004f, -0.31f, s * 0.093f - 0.009f, -0.1f + 0.0333f * k + 0.004f, -0.105f, s * 0.093f + 0.009f, 0.001f); Front("load", 0f, -0.2f, -0.1034f, 0.11f); In(Turn(180f), () => Front("s code", 0f, -0.2f, -0.1034f, 0.1f)); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 6; k++) { float a = k * MathF.Tau / 6f; Turned(V(s * 0.156f, -0.207f + MathF.Sin(a) * 0.08f, MathF.Cos(a) * 0.08f), X * s, 6, V(0.0065f, 0f), V(0.0065f, 0f), V(0.0065f, 0.006f), V(0f, 0.0065f)); }
            On(Mat.Rubber, Coal); Turned(V(-0.07f, -0.34f, 0.03f), -Y, 12, V(0.017f, 0f), V(0.017f, 0.02f), V(0.01f, 0.03f), V(0.01f, 0.05f)); Cable(0.0075f, 7, V(-0.07f, -0.38f, 0.03f), V(-0.075f, -0.47f, 0.035f), V(-0.12f, -0.62f, 0.05f), V(-0.17f, -drop + 0.2f, 0.04f), V(-0.2f, -drop + 0.035f, 0.02f), V(-0.2f, -drop + 0.03f, -0.4f)); Led(-0.09f, -0.13f, -0.0855f, -Z, 0.006f, Rgb(80, 255, 120), Shine.Steady, 0f, 0.05f);
        });
        // The chain down to its hook, and the slack in a bag
        On(Mat.Steel, Plated); if (Rough) Bar(V(0.03f, -0.33f, 0f), V(0f, knot, 0f), 0.011f, 5); else { Vector3 a = V(0.03f, -0.345f, 0f), b = V(0f, knot + 0.09f, 0f); int n = Math.Max(2, (int)((a - b).Length() / 0.0385f)); Fine(() => { for (int k = 0; k <= n; k++) Chained(Vector3.Lerp(a, b, k / (float)n), a - b, k % 2 == 0, 1.12f); for (int k = 0; k < 7; k++) Chained(V(-0.03f - 0.004f * k, -0.35f - 0.036f * k, -0.045f - 0.004f * k), V(0.1f, 1f, 0.1f), k % 2 == 0, 1.12f); }); }
        On(Mat.Cloth, Rgb(32, 34, 38)); Loft(Rounded(1f, 1f, 0.42f, 4), 7, t => { float k = 0.6f + 0.4f * MathF.Sin(MathF.Min(1f, t * 1.5f + 0.08f) * MathF.PI / 2f); return (V(-0.055f, -0.72f + 0.24f * t, -0.075f), X * (0.17f * k), Z * (0.13f * k)); }); Fine(() => { On(Mat.Cloth, yellow); Band(Z, 0.02f, 0.003f, false, V(-0.14f, -0.6f, -0.075f), V(-0.142f, -0.48f, -0.075f), V(-0.12f, -0.35f, -0.06f)); Band(Z, 0.02f, 0.003f, false, V(0.032f, -0.6f, -0.075f), V(0.033f, -0.48f, -0.075f), V(0.02f, -0.35f, -0.06f)); });
        On(Mat.Paint, Crimson); Turned(V(0f, knot + 0.05f, 0f), Y, 14, V(0f, 0f), V(0.026f, 0.002f), V(0.028f, 0.03f), V(0.014f, 0.05f), V(0f, 0.052f)); On(Mat.Steel, Chrome); Pipe(0.0095f, 9, false, V(0f, knot + 0.055f, 0f), V(0f, knot + 0.03f, 0f), V(0.026f, knot + 0.012f, 0f), V(0.033f, knot - 0.014f, 0f), V(0.018f, knot - 0.038f, 0f), V(-0.01f, knot - 0.04f, 0f), V(-0.028f, knot - 0.02f, 0f), V(-0.03f, knot - 0.002f, 0f));
        // Two slings of wire rope with a shackle each
        foreach (int e in new[] { -1, 1 }) { var hold = V(e * s2, -drop + 0.026f, 0f); var ring = V(e * 0.012f, knot - 0.03f, 0f); var way = Vector3.Normalize(ring - hold); On(Mat.Steel, Silver); Bar(hold + way * 0.06f, ring, 0.0065f, 7); On(Mat.Steel, Plated); Pipe(0.0065f, 7, true, Enumerable.Range(0, 12).Select(i => { float a = i * MathF.Tau / 12f; return V(e * s2, -drop, 0f) + way * (0.02f + MathF.Cos(a) * 0.055f) + Z * (MathF.Sin(a) * 0.036f); }).ToArray()); Fine(() => { foreach (float t in new[] { 0.1f, 0.16f }) Turned(hold + way * t, way, 8, V(0.0065f, 0f), V(0.012f, 0.002f), V(0.012f, 0.03f), V(0.0065f, 0.032f)); foreach (float t in new[] { 0.1f, 0.16f }) Turned(ring - way * (t - 0.03f), way, 8, V(0.0065f, 0f), V(0.012f, 0.002f), V(0.012f, 0.03f), V(0.0065f, 0.032f)); }); }
    }

    /// <summary>A link of a chain, k: how much bigger than the one on the shutter.</summary>
    void Chained(Vector3 at, Vector3 along, bool flat, float k) { along = Vector3.Normalize(along); var side = flat ? Vector3.Normalize(Vector3.Cross(along, Z)) : Vector3.Normalize(Vector3.Cross(along, Vector3.Cross(along, Z))); Pipe(0.0036f * k, 6, true, Enumerable.Range(0, 10).Select(i => { float a = (i + 0.5f) * MathF.Tau / 10f; return at + along * ((MathF.Sin(a) * 0.0125f + MathF.Sign(MathF.Sin(a)) * 0.0085f) * k) + side * (MathF.Cos(a) * 0.0105f * k); }).ToArray()); }

    /// <summary>The box the stage lamps get their current from, lying on the truss: sockets and lights at the front.</summary>
    void Dimmer()
    {
        On(Mat.Paint, Rgb(40, 42, 47, 0.7f)); Block(-0.3f, 0f, -0.17f, 0.3f, 0.25f, 0.17f, 0.008f); On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { Block(s * 0.29f - 0.012f, -0.004f, -0.176f, s * 0.29f + 0.012f, 0.254f, -0.166f, 0.002f); Pipe(0.007f, 8, false, V(s * 0.302f, 0.1f, -0.05f), V(s * 0.335f, 0.1f, -0.05f), V(s * 0.335f, 0.1f, 0.05f), V(s * 0.302f, 0.1f, 0.05f)); }
        Fine(() =>
        {
            for (int k = 0; k < 6; k++) { float x = -0.225f + 0.09f * k; On(Mat.Rubber, k % 2 == 0 ? Coal : Rgb(28, 60, 150)); Turned(V(x, 0.075f, -0.17f), -Z, 18, V(0.03f, 0f), V(0.03f, 0.012f), V(0.024f, 0.014f), V(0.024f, 0.004f), V(0f, 0.004f)); if (k != 4) { On(Mat.Rubber, Coal); Turned(V(x, 0.075f, -0.175f), -Z, 14, V(0.021f, 0f), V(0.021f, 0.035f), V(0.012f, 0.045f), V(0.012f, 0.06f), V(0f, 0.06f)); Cable(0.0068f, 6, V(x, 0.075f, -0.23f), V(x, 0.05f, -0.27f), V(x + 0.03f, -0.03f, -0.25f), V(x + 0.09f, -0.06f, -0.12f), V(x + 0.12f, -0.05f, 0.05f)); } Led(x, 0.13f, -0.1702f, -Z, 0.004f, k == 4 ? Rgb(255, 170, 60) : Rgb(80, 255, 120), k == 2 ? Shine.Blink : Shine.Steady, k * 0.2f, 0.03f); On(Mat.Paint, Snowy); Block(x - 0.025f, 0.15f, -0.171f, x + 0.025f, 0.166f, -0.17f, 0f, Model.Side.Back); On(Mat.Paint, Coal); Block(x - 0.013f, 0.18f, -0.18f, x + 0.013f, 0.215f, -0.17f, 0.003f); }
            In(Turn(90f) * Move(-0.3f, 0.19f, 0.03f), () => Front("volt", 0f, 0f, -0.0006f, 0.06f)); In(Turn(180f), () => Slits(-0.24f, 0.06f, 0.24f, 0.19f, -0.1705f, 26));
        });
    }
}
