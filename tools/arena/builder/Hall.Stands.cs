using System.Numerics;
using Curling;

/// <summary>The stands along both sides: steps, rails, rows of moulded seats, and what people leave between them.</summary>
sealed partial class Hall
{
    const float Booth = 12.72f, SeatsHalf = 5.36f, Pace = 0.7295f;

    void Stands()
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 P(float x, float y, float z) => new(s * x, y, z); var step = Rgb(120, 122, 126); var riser = Rgb(92, 95, 100);
            void Tread(float x0, float x1, float y, float z0, float z1) { On(Mat.Concrete, step); Clad("tread", new(MathF.Min(s * x0, s * x1), y, z0), X * (x1 - x0), Z * (z1 - z0), 9f); On(Mat.Steel, Rgb(170, 174, 180, 0.7f)); m.Box(P(x0 - 0.008f, y - 0.05f, z0), P(x0 + 0.045f, y + 0.004f, z1), 0.004f); }
            void Riser(float x, float y0, float y1, float z0, float z1) { On(Mat.Concrete, riser); m.Flat(P(x, y0, z0), P(x, y0, z1), P(x, y1, z1), P(x, y1, z0), X * -s); }
            for (int b = -2; b <= 2; b++)
            {
                float c = b * Booth, z0 = c - SeatsHalf, z1 = c + SeatsHalf;
                for (int r = 0; r < 4; r++) { float y = 0.4875f + 0.5f * r; Tread(28f + r, r == 3 ? 33.05f : 29f + r, y, z0, z1); Riser(28f + r, r == 0 ? Low : y - 0.5f, y, z0, z1); }
                int block = b; Group($"seats {(s > 0 ? "east" : "west")} {b + 3}", P(30f, 1.3f, c), () => { Twice(() => Seats(P, s, block)); Fine(() => Left(P, s, block)); });
            }
            for (int b = -3; b <= 2; b++)
            {
                // Steps between the blocks, and at both ends of the stand. Their sides close what the seats leave open
                float z0 = b * Booth + SeatsHalf, z1 = (b + 1) * Booth - SeatsHalf; if (b == -3) z0 = -2f * Booth - Booth / 2f; if (b == 2) z1 = 2f * Booth + Booth / 2f;
                for (int k = 0; k < 8; k++)
                {
                    float x = 28f + 0.5f * k, y = 0.2375f + 0.25f * k; Tread(x, k == 7 ? 33.05f : x + 0.5f, y, z0, z1); Riser(x, k == 0 ? Low : y - 0.25f, y, z0, z1);
                    On(Mat.Concrete, riser); foreach (var (z, f) in new[] { (z0, -1f), (z1, 1f) }) if (MathF.Abs(z) > 31.7f) m.Flat(P(x, Low, z), P(k == 7 ? 33.05f : x + 0.5f, Low, z), P(k == 7 ? 33.05f : x + 0.5f, y, z), P(x, y, z), Z * f);
                    if (k % 2 == 0) foreach (var (z, f) in new[] { (z0, 1f), (z1, -1f) }) if (MathF.Abs(z) < 31.7f) m.Flat(P(x, y, z), P(x + (k == 6 ? 5.05f - 0.5f * k : 0.5f), y, z), P(x + (k == 6 ? 5.05f - 0.5f * k : 0.5f), y + 0.25f, z), P(x, y + 0.25f, z), Z * f);
                }
                // A rail to hold on to, up the middle, its posts on plates
                float mid = (z0 + z1) / 2f; if (b == -3) mid = z0 + 0.06f; if (b == 2) mid = z1 - 0.06f; var steel = Rgb(150, 154, 160, 0.9f); On(Mat.Steel, steel); m.Split = 1.4f; Vector3 T(float x, float lift) => P(x, 0.2375f + (x - 28f) * 0.5f + lift, mid);
                m.Tube([T(28.05f, 0.02f), T(28.05f, 0.80f), T(28.07f, 0.86f), T(28.13f, 0.885f), T(31.5f, 0.95f), P(32.3f, 2.915f, mid), P(32.37f, 2.89f, mid), P(32.4f, 2.83f, mid), P(32.4f, 1.99f, mid)], 0.024f, 12); m.Rod(T(28.05f, 0.5f), T(31.6f, 0.55f), 0.016f, 8); foreach (float x in new[] { 29.25f, 30.25f, 31.25f }) m.Rod(P(x, 0.2375f + 0.25f * MathF.Floor((x - 28f) * 2f), mid), T(x, 0.92f), 0.02f, 8);
                m.Split = 0f; foreach (float x in new[] { 28.05f, 29.25f, 30.25f, 31.25f, 32.4f })
                {
                    float y = MathF.Min(1.9875f, 0.2375f + 0.25f * MathF.Floor((x - 28f) * 2f + 0.001f)); if (x == 28.05f) { On(Mat.Steel, steel); m.Lathe(P(x, y, mid), Y, [new(0.05f, 0f), new(0.05f, 0.006f), new(0.03f, 0.008f), new(0.027f, 0.03f), new(0.024f, 0.03f)], 12, true); continue; }
                    On(Mat.Steel, steel); m.Lathe(P(x, y, mid), Y, [new(0.052f, 0f), new(0.052f, 0.006f), new(0.032f, 0.008f), new(0.029f, 0.032f), new(0.02f, 0.034f)], 12, true); On(Mat.Steel, Plated); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.5f; m.Lathe(P(x + MathF.Cos(a) * 0.041f, y + 0.0065f, mid + MathF.Sin(a) * 0.041f), Y, [new(0.0065f, 0f), new(0.0065f, 0.005f), new(0f, 0.0055f)], 6); }
                }
                // Small lamps show the way down
                foreach (int k in new[] { 1, 3, 5, 7 }) foreach (float e in new[] { -0.42f, 0.42f })
                {
                    if (MathF.Abs(mid - (z0 + z1) / 2f) > 0.1f && e * MathF.Sign(b + 0.5f) > 0f) continue; float x = 28f + 0.5f * k, y = 0.2375f + 0.25f * k - 0.12f, z = (z0 + z1) / 2f + e;
                    On(Mat.Steel, Rgb(120, 124, 130, 0.9f)); m.Oriented(P(x - 0.004f, y, z), Z, Y, X, new(0.075f, 0.026f, 0.004f), 0.003f); m.Shining(Rgb(255, 206, 138), 1.1f); m.Oriented(P(x - 0.0085f, y, z), Z, Y, X, new(0.06f, 0.013f, 0.001f)); m.Halo(P(x - 0.02f, y, z), 0.3f, Rgb(255, 196, 120), 0.2f, Shine.Steady, 0f, X * -s);
                }
                m.Split = Split;
            }
            // Behind the last row
            On(Mat.Steel, Rgb(150, 154, 160, 0.9f)); foreach (float y in new[] { 2.5f, 3.02f }) m.Rod(P(32.95f, y, -31.8f), P(32.95f, y, 31.8f), y > 3f ? 0.024f : 0.016f, 10, true);
            for (int k = 0; k <= 36; k++) { float z = -31.8f + k * 63.6f / 36f; On(Mat.Steel, Rgb(150, 154, 160, 0.9f)); m.Rod(P(32.95f, 1.98f, z), P(32.95f, 3.02f, z), 0.02f, 8); m.Split = 0f; m.Lathe(P(32.95f, 1.9875f, z), Y, [new(0.045f, 0f), new(0.045f, 0.006f), new(0.022f, 0.009f)], 10, true); m.Split = Split; }
            On(Mat.Concrete, riser); m.Flat(P(33.05f, Low, -31.8f), P(33.05f, Low, 31.8f), P(33.05f, 1.9875f, 31.8f), P(33.05f, 1.9875f, -31.8f), X * s);
        }
    }

    // ---- seats ----

    /// <summary>One seat from the lip at its front to the roll at the top of its back: how far back, how high.</summary>
    static readonly Vector2[] SeatLine = [new(0.026f, 0.004f), new(0.010f, 0.022f), new(0.015f, 0.045f), new(0.042f, 0.056f), new(0.11f, 0.056f), new(0.29f, 0.043f), new(0.358f, 0.051f), new(0.404f, 0.084f), new(0.431f, 0.142f), new(0.4555f, 0.24f), new(0.4825f, 0.375f), new(0.4875f, 0.401f), new(0.497f, 0.436f), new(0.512f, 0.453f), new(0.53f, 0.45f), new(0.538f, 0.436f)];

    void Seats(Func<float, float, float, Vector3> P, int s, int b)
    {
        float c = b * Booth;
        for (int r = 0; r < 4; r++)
        {
            float x0 = 28f + r, y = 0.4875f + 0.5f * r; m.Split = 0f; On(Mat.Steel, Rgb(74, 78, 84, 0.8f)); m.Beam(P(x0 + 0.24f, y + 0.022f, c - SeatsHalf + 0.06f), P(x0 + 0.24f, y + 0.022f, c + SeatsHalf - 0.06f), 0.07f, 0.035f, Edge(0.004f));
            for (int k = 0; k < 15; k++)
            {
                int seed = (s + 2) * 1000 + (b + 2) * 100 + r * 20 + k, number = s > 0 ? 15 - k : k + 1; float z = c + (k - 7) * Pace + 0.012f * (R(seed, 1) - 0.5f);
                In(Turn(1.6f * (R(seed, 5) - 0.5f)) * Stand(P(x0, y, z), X * s), () => Seat(seed, number));
            }
            // Which row this is, for whoever comes up the steps
            foreach (int e in new[] { -1, 1 }) In(Stand(P(x0, y - 0.13f, c + e * (SeatsHalf - 0.16f)), X * s), () => { On(Mat.Paint, White); Panel(0f, 0f, 0.15f, 0.1f, 0.01f, -0.004f, -0.0004f, 0.0008f, false); Number(r + 1, V(0f, 0f, -0.0045f), X, Y, 0.12f); Fine(() => { On(Mat.Steel, Plated); foreach (int q in new[] { -1, 1 }) Screw(q * 0.066f, 0f, -0.004f, -Z, 0.0045f); }); });
        }
        m.Split = Split;
    }

    /// <summary>One of the numbers from 1 to 24.</summary>
    void Number(int row, Vector3 centre, Vector3 right, Vector3 up, float w)
    {
        var (mat, tint, chart, own) = (m.Mat, m.Tint, m.Chart, m.OwnUv); var uv = art.Small("seats"); int k = row - 1; float du = (uv.Z - uv.X) / 12f, dv = (uv.W - uv.Y) / 2f, h = w / 1.5f; float x0 = uv.X + du * (k % 12), y0 = k < 12 ? uv.Y + dv : uv.Y; Vector3 r = D(right), u = D(up);
        On(Mat.Small, Vector4.One); m.Picture(this.P(centre) - r * (w / 2f) - u * (h / 2f), r * w, u * h, new(x0 + du * 0.06f, y0 + dv * 0.06f, x0 + du * 0.94f, y0 + dv * 0.94f)); (m.Mat, m.Tint, m.Chart, m.OwnUv) = (mat, tint, chart, own);
    }

    /// <summary>A shell of thick plastic: dished, its edge rolled over, a slot to carry it by, on two feet that are bolted down.</summary>
    void Seat(int seed, int number)
    {
        float shade = 0.86f + 0.28f * R(seed, 2); bool newer = R(seed, 3) > 0.94f; var blue = newer ? Rgb(48, 84, 214, 0.9f) : Rgb(30, 54, 158, 0.75f); blue = new(blue.X * shade, blue.Y * shade, blue.Z * shade, blue.W);
        float[] across = Rough ? [-1f, -0.5f, 0f, 0.5f, 1f] : [-1.1f, -1f, -0.82f, -0.52f, -0.21f, 0.21f, 0.52f, 0.82f, 1f, 1.1f]; int[] along = Rough ? [0, 2, 3, 5, 6, 8, 9, 13, 15] : Enumerable.Range(0, SeatLine.Length).ToArray();
        int nx = across.Length, ny = along.Length, last = SeatLine.Length - 1; const float thick = 0.0048f; int slot = Rough ? -1 : 10;
        Vector3 At(float u, int j)
        {
            var p = SeatLine[j]; float side = MathF.Min(1f, MathF.Abs(u)), cup = side * side * side, t = j / (float)last, narrow = 1f - 0.10f * t * t * t - (j == 0 || j == last ? 0.03f : 0f), back = Math.Clamp((j - 5) / 4f, 0f, 1f), top = Math.Clamp((j - 9) / 4f, 0f, 1f);
            float z = p.X - 0.045f * cup * back, y = p.Y + (j == 0 ? 0f : 0.028f * cup * (1f - back)) - 0.034f * side * side * cup * top, x = u * 0.247f * narrow;
            if (MathF.Abs(u) <= 1f) return V(x, y, z);
            // The edge goes round and away from whoever sits
            var way = SeatLine[Math.Min(last, j + 1)] - SeatLine[Math.Max(0, j - 1)]; way /= way.Length(); return V(MathF.Sign(u) * (0.247f * narrow + 0.004f), y - way.X * 0.016f, z + way.Y * 0.016f);
        }
        var front = new Model.Corner[nx, ny]; var behind = new Model.Corner[nx, ny]; float tile = 1f / Model.Tile[Mat.Paint];
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
        {
            Vector3 du = At(across[Math.Min(nx - 1, i + 1)], along[j]) - At(across[Math.Max(0, i - 1)], along[j]), dv = At(across[i], along[Math.Min(ny - 1, j + 1)]) - At(across[i], along[Math.Max(0, j - 1)]); var n = Vector3.Normalize(Vector3.Cross(dv, du)); var p = At(across[i], along[j]); var uv = new Vector2(p.X + seed * 0.37f, p.Y + p.Z) * tile;
            front[i, j] = new(this.P(p), D(n), uv); behind[i, j] = new(this.P(p - n * thick), -D(n), uv);
        }
        On(Mat.Paint, blue); Vector3 N(Model.Corner a, Model.Corner b) => a.N + b.N;
        for (int i = 0; i + 1 < nx; i++) for (int j = 0; j + 1 < ny; j++)
        {
            if (along[j] == slot && across[i] == -0.21f) continue;
            m.Quad(front[i, j], front[i + 1, j], front[i + 1, j + 1], front[i, j + 1], N(front[i, j], front[i + 1, j + 1]));
            // Under the seat nobody sees anything
            if (along[j] is > 0 and < 5) continue; m.Quad(behind[i, j], behind[i + 1, j], behind[i + 1, j + 1], behind[i, j + 1], N(behind[i, j], behind[i + 1, j + 1]));
        }
        if (Rough) return;
        void Rim(int i0, int j0, int i1, int j1, Vector3 o) { var d = D(o); Model.Corner a = front[i0, j0], b = front[i1, j1], c = behind[i1, j1], e = behind[i0, j0]; m.Quad(new(a.P, d, a.Uv), new(b.P, d, b.Uv), new(c.P, d, c.Uv), new(e.P, d, e.Uv), d); }
        for (int i = 0; i + 1 < nx; i++) { Rim(i, 0, i + 1, 0, Z); Rim(i, ny - 1, i + 1, ny - 1, -Y); }
        for (int j = 0; j + 1 < ny; j++) { Vector3 way = along[j] < 6 ? -Y : Z; Rim(0, j, 0, j + 1, way); Rim(nx - 1, j, nx - 1, j + 1, way); }
        // The slot, its corners round
        int l = Array.IndexOf(across, -0.21f); { Rim(l, slot, l + 1, slot, Y); Rim(l, slot + 1, l + 1, slot + 1, -Y); Rim(l, slot, l, slot + 1, X); Rim(l + 1, slot, l + 1, slot + 1, -X); }
        foreach (var sheet in new[] { front, behind }) foreach (int a in new[] { 0, 1 }) foreach (int e in new[] { 0, 1 })
        {
            Model.Corner o = sheet[l + a, slot + e], w = sheet[l + 1 - a, slot + e], h = sheet[l + a, slot + 1 - e]; Vector3 to = Vector3.Normalize(w.P - o.P) * 0.0125f, up = Vector3.Normalize(h.P - o.P) * 0.0125f; m.Three(o, new(o.P + to, o.N, o.Uv), new(o.P + up, o.N, o.Uv), o.N);
        }
        // Behind it is stiffened, and its number is on it
        foreach (int e in new[] { -1, 1 }) { Vector3 a = At(e * 0.5f, 8), z = At(e * 0.5f, 10); Strip(a + V(0f, 0.01f, thick + 0.006f), z + V(0f, -0.015f, thick + 0.006f), 0.012f, 0.016f, 0f); }
        var (low, high) = (At(0f, 9), At(0f, 10)); var tilt = Vector3.Normalize(high - low); var plate = Vector3.Lerp(low, high, 0.62f); float turn = MathF.Atan2(tilt.Z, tilt.Y) * 180f / MathF.PI;
        In(Tip(turn) * Move(plate.X, plate.Y, plate.Z), () => { On(Mat.Paint, White); Cut(Rounded(0.05f, 0.034f, 0.005f, 1), P(0f, 0f, 0f), D(X), D(Y), -D(Z), 0f, 0.0026f, 0f, false, true); Number(number, V(0f, 0f, -0.0029f), X, Y, 0.042f); });
        On(Mat.Steel, Plated); foreach (int e in new[] { -1, 1 }) { Turned(V(e * 0.09f, 0.0475f, 0.235f), Y, 7, V(0.0135f, 0f), V(0.007f, 0.0022f), V(0.0056f, 0.0052f), V(0f, 0.0056f)); Block(e * 0.09f - 0.02f, 0f, 0.15f, e * 0.09f + 0.02f, 0.044f, 0.36f, 0f, Model.Side.All & ~(Model.Side.Top | Model.Side.Bottom)); }
    }

    // ---- what is left between the rows ----

    static readonly Vector4[] Wool = [Crimson, Royal, Rgb(18, 104, 62), Rgb(240, 238, 230), Yellow, Navy];

    /// <summary>Cups, cans, programmes, popcorn, bells and scarves of the people who sit there.</summary>
    void Left(Func<float, float, float, Vector3> P, int s, int b)
    {
        int own = (s + 2) * 77 + (b + 2) * 13;
        for (int k = 0; k < 13; k++)
        {
            int seed = own * 31 + k, r = k % 4; float x = 28f + r + 0.64f + 0.24f * R(seed, 1), y = 0.4875f + 0.5f * r, z = b * Booth + (k - 6) * 0.8f + 0.35f * (R(seed, 2) - 0.5f), turn = 360f * R(seed, 3); int kind = (k * 5 + own) % 11; Vector4 one = Wool[(int)(R(seed, 4) * 5.99f)], two = Wool[(int)(R(seed, 5) * 5.99f)]; if (one == two) two = Rgb(240, 238, 230);
            In(Turn(turn) * Stand(P(x, y, z), X * s), () =>
            {
                switch (kind)
                {
                    case 0: PaperCup(true); break;
                    case 1: In(Tip(90f) * Move(0f, 0.042f, 0f), () => PaperCup(false)); In(Move(0.11f, 0f, 0.05f), () => Lids(1)); break;
                    case 2: Can(); In(Move(0.09f, 0f, 0.03f), () => Can()); break;
                    case 3: In(Tip(90f) * Move(0f, 0.034f, 0f), () => WaterBottle(0.03f)); break;
                    case 4: Popcorn(seed); break;
                    case 5: Programmes(1, seed); break;
                    case 6: Bell(one); break;
                    case 7: SportsBottle(one, "s club"); break;
                    case 8: Crumpled(V(0f, 0.026f, 0f), 0.028f, seed, Rgb(236, 234, 226, 0.8f)); Crumpled(V(0.12f, 0.021f, 0.05f), 0.022f, seed + 1, Rgb(214, 190, 150, 0.8f)); break;
                    case 9: Glove(one); In(Turn(140f) * Move(0.13f, 0f, 0.06f), () => Glove(one)); break;
                    default: Thermos(one); break;
                }
            });
        }
        // Scarves over the backs of seats
        for (int k = 0; k < 2; k++) { int seed = own * 57 + k, r = (own + k * 2 + 1) % 4; float z = b * Booth + (MathF.Floor(R(seed, 1) * 15f) - 7f) * Pace; Vector4 one = Wool[(int)(R(seed, 2) * 2.99f)], two = Wool[3 + (int)(R(seed, 3) * 1.99f)]; In(Stand(P(28f + r, 0.4875f + 0.5f * r, z), X * s), () => In(Move(0.09f * (R(seed, 4) - 0.5f), 0f, 0f), () => Scarf(one, two, seed))); }
    }

    /// <summary>A box of popcorn in stripes.</summary>
    void Popcorn(int seed)
    {
        const float h = 0.17f; Vector3 C(int side, float t, float y) { float k = y / h, w = 0.045f + 0.014f * k, d = 0.03f + 0.011f * k; t = t * 2f - 1f; return side switch { 0 => V(t * w, y, -d), 1 => V(w, y, t * d), 2 => V(-t * w, y, d), _ => V(-w, y, -t * d) }; } Vector3[] o = [-Z, X, Z, -X];
        for (int side = 0; side < 4; side++) for (int k = 0; k < 5; k++)
        {
            On(Mat.Paint, k % 2 == 0 ? Rgb(206, 24, 36, 0.9f) : Rgb(244, 242, 236, 0.9f)); float a = k / 5f, z = (k + 1) / 5f, top = h - 0.012f * MathF.Sin((a + 0.1f) * MathF.PI); m.Flat(P(C(side, a, 0f)), P(C(side, z, 0f)), P(C(side, z, top)), P(C(side, a, top)), D(o[side])); On(Mat.Paint, Rgb(236, 232, 224, 0.7f)); m.Flat(P(C(side, a, h * 0.6f) * 0.985f), P(C(side, z, h * 0.6f) * 0.985f), P(C(side, z, top)), P(C(side, a, top)), -D(o[side]));
        }
        On(Mat.Paint, Rgb(246, 226, 160, 0.6f)); m.Flat(P(-0.0562f, 0.138f, -0.0388f), P(0.0562f, 0.138f, -0.0388f), P(0.0562f, 0.138f, 0.0388f), P(-0.0562f, 0.138f, 0.0388f), D(Y));
        for (int k = 0; k < 20; k++) { var at = V(0.092f * (R(seed, k * 3 + 10) - 0.5f), 0.146f + 0.014f * R(seed, k * 3 + 11), 0.062f * (R(seed, k * 3 + 12) - 0.5f)); if (k > 16) at = V(0.09f + 0.07f * R(seed, k), 0.008f, 0.12f * (R(seed, k + 40) - 0.5f)); On(Mat.Paint, k % 3 == 0 ? Rgb(250, 214, 120, 0.7f) : Rgb(252, 244, 214, 0.6f)); m.Ball(P(at), 0.0085f + 0.004f * R(seed, k + 70), 6, 4); }
    }

    /// <summary>What a curling crowd makes its noise with.</summary>
    void Bell(Vector4 color)
    {
        On(Mat.Steel, Brass); Loft(Rounded(1f, 1f, 0.3f, 3), 5, t => { float k = 1f - 0.4f * MathF.Pow(t, 0.8f); return (V(0f, 0.008f + 0.1f * t, 0f), X * (0.092f * k), Z * (0.062f * k)); }); On(Mat.Paint, color with { W = 1.2f }); Loft(Rounded(1f, 1f, 0.3f, 3), 1, t => { float k = 1f - 0.4f * MathF.Pow(0.3f + 0.4f * t, 0.8f); return (V(0f, 0.008f + 0.1f * (0.3f + 0.4f * t), 0f), X * (0.0935f * k), Z * (0.0635f * k)); }, false);
        On(Mat.Steel, Brass); Pipe(0.004f, 8, false, V(-0.018f, 0.104f, 0f), V(-0.02f, 0.125f, 0f), V(-0.012f, 0.138f, 0f), V(0.012f, 0.138f, 0f), V(0.02f, 0.125f, 0f), V(0.018f, 0.104f, 0f)); m.Ball(P(0f, 0.01f, 0f), 0.01f, 10, 7); On(Mat.Cloth, Dark_); Band(Z, 0.016f, 0.0025f, false, Smooth(3, V(0f, 0.139f, 0f), V(-0.02f, 0.143f, 0f), V(-0.055f, 0.118f, 0.004f), V(-0.09f, 0.05f, 0.01f), V(-0.115f, 0.004f, 0.016f), V(-0.16f, 0.002f, 0.022f), V(-0.17f, 0.0045f, 0.0f), V(-0.12f, 0.0065f, -0.012f), V(-0.088f, 0.06f, -0.01f), V(-0.05f, 0.125f, -0.004f), V(-0.018f, 0.1475f, 0f), V(0.004f, 0.143f, 0f)));
    }

    void Thermos(Vector4 color)
    {
        On(Mat.Paint, color with { W = 1.2f }); Turned(0f, 0f, 0f, 24, Soft(0.003f, V(0f, 0f), V(0.039f, 0f), V(0.041f, 0.01f), V(0.041f, 0.2f), V(0.034f, 0.215f), V(0.03f, 0.215f))); On(Mat.Steel, Chrome); Turned(0f, 0.212f, 0f, 24, V(0.0335f, 0f), V(0.0335f, 0.006f)); Turned(0f, 0f, 0f, 24, V(0.0415f, 0.006f), V(0.0418f, 0.008f), V(0.0418f, 0.018f), V(0.0415f, 0.02f)); Turned(0f, 0.218f, 0f, 24, Soft(0.003f, V(0.034f, 0f), V(0.034f, 0.055f), V(0.028f, 0.061f), V(0f, 0.062f))); On(Mat.Paint, Coal); Pipe(0.0055f, 8, false, V(0.04f, 0.07f, 0f), V(0.062f, 0.08f, 0f), V(0.066f, 0.1f, 0f), V(0.066f, 0.15f, 0f), V(0.062f, 0.17f, 0f), V(0.04f, 0.18f, 0f)); Wrap("s club", 0f, 0f, 0.08f, 0.14f, 0.0413f, 0.0413f, -48f, 48f, 8);
    }

    /// <summary>A knitted scarf hung over the back of a seat: broad stripes, fringes at both ends.</summary>
    void Scarf(Vector4 one, Vector4 two, int seed)
    {
        // Along it: up the front, over the top, down behind
        var way = Smooth(5, V(0f, 0.17f, 0.4245f), V(0f, 0.28f, 0.4495f), V(0f, 0.4f, 0.4745f), V(0f, 0.452f, 0.4965f), V(0f, 0.4655f, 0.522f), V(0f, 0.448f, 0.55f), V(0f, 0.36f, 0.5535f), V(0f, 0.22f, 0.558f), V(0f, 0.09f, 0.561f)); float length = 0f; var gone = way.Select((p, i) => i == 0 ? 0f : length += (p - way[i - 1]).Length()).ToArray();
        Vector3 At(float u, float l) { l = Math.Clamp(l, 0f, length); int i = Math.Clamp(Array.FindIndex(gone, g => g >= l), 1, way.Length - 1); float f = (l - gone[i - 1]) / MathF.Max(1e-5f, gone[i] - gone[i - 1]); var p = Vector3.Lerp(way[i - 1], way[i], f); float a = u * 2f - 1f, drift = 0.02f * MathF.Sin(l * 5f + seed); return p + V(a * (0.078f + 0.004f * MathF.Sin(l * 21f + seed)) + drift, 0f, (l > length * 0.45f ? 1f : -1f) * 0.004f * MathF.Sin(a * 5f + l * 9f + seed)); }
        const int stripes = 11; for (int k = 0; k < stripes; k++) { On(Mat.Cloth, k % 2 == 0 ? one : two); float a = length * k / stripes, z = length * (k + 1) / stripes; foreach (int side in new[] { -1, 1 }) m.Sheet(5, 3, (u, v) => { var p = At(side > 0 ? u : 1f - u, a + (z - a) * v); float l = a + (z - a) * v; var o = Vector3.Normalize(Vector3.Cross(At(0.5f, l + 0.004f) - At(0.5f, l - 0.004f), X)); return P(p - o * (side * 0.0028f)); }, new(0.45f, 0.12f)); }
        for (int k = 0; k < 13; k++) { On(Mat.Cloth, k % 2 == 0 ? one : two); float u = (k + 0.5f) / 13f; foreach (float l in new[] { 0f, length }) { var p = At(u, l); Strip(p, p + V(0.006f * (R(seed, k) - 0.5f), -0.034f - 0.008f * R(seed, k + 20), l > 0f ? 0.002f : -0.012f), 0.0055f, 0.0035f); } }
    }
}
