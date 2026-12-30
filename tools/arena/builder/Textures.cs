using System.Numerics;

/// <summary>
/// The materials' pictures. Colours are stored around an average of <see cref="Even"/>, so that a tint is the colour
/// a surface ends up with; a few keep their own. Alpha of the colour is how smooth it is. Normal maps keep x and y, and
/// in blue how open the spot is.
/// </summary>
static class Textures
{
    public const float Even = 0.6f;         // the average of a tinted picture, linear

    /// <summary>Which picture a material shows, and if a tint only shades it.</summary>
    public static readonly Dictionary<Mat, (string file, bool own)> Of = new()
    {
        [Mat.Carpet] = ("carpet", false), [Mat.Concrete] = ("concrete", false), [Mat.Corrugated] = ("corrugated", false), [Mat.Paint] = ("paint", false), [Mat.Steel] = ("steel", false),
        [Mat.Cloth] = ("cloth", false), [Mat.Rubber] = ("rubber", false), [Mat.Print] = ("print", true), [Mat.Granite] = ("granite", true),
        [Mat.Wood] = ("wood", false), [Mat.Small] = ("small", true), [Mat.Snow] = ("snow", false),
    };

    static Img Read(string sources, string id, string what, bool data = true) =>
        Img.Load(Directory.EnumerateFiles(Path.Combine(sources, id), $"*_{what}.jpg").First(), data);

    static float Clamp(float v) => Math.Clamp(v, 0f, 1f);
    static float Luma(Vector4 c) => Img.Luma(c);
    static float Hash(int x, int y) => Model.Random(x, y);

    /// <summary>From a height map in metres (wraps around).</summary>
    static Img Normals(int w, int h, float[] height, float metresPerPixel, Func<int, float> open)
    {
        var made = new Img(w, h);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float H(int xx, int yy) => height[(yy + h) % h * w + (xx + w) % w];
                float dx = (H(x + 1, y) - H(x - 1, y)) / (2f * metresPerPixel), dy = (H(x, y - 1) - H(x, y + 1)) / (2f * metresPerPixel);    // v goes up
                var n = Vector3.Normalize(new Vector3(-dx, -dy, 1f));
                made.P[y * w + x] = new Vector4(n.X * 0.5f + 0.5f, n.Y * 0.5f + 0.5f, open(y * w + x), 1f);
            }
        });
        return made;
    }

    public static void Make(string sources, string to)
    {
        Directory.CreateDirectory(to);
        Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = 5 },
            () => Ice(sources, to), () => Carpet(sources, to), () => Concrete(sources, to), () => Corrugated(sources, to), () => Paint(sources, to), () => Steel(sources, to),
            () => Cloth(sources, to), () => Rubber(sources, to), () => Granite(sources, to), () => Marks(sources, to), () => Wood(sources, to), () => Snow(sources, to), () => Hills.Picture(4096, 512).Save(Path.Combine(to, "hills.png")));
    }

    /// <summary>
    /// Pebbled ice: drops of water that froze where they fell, their tops nipped off flat. Half a metre of it. Blue is
    /// where a top is, alpha the finest frost.
    /// </summary>
    static void Ice(string sources, string to)
    {
        const int size = 1024; const float tile = 0.5f, pixel = tile / size;
        var height = new float[size * size]; var top = new float[size * size];
        // Each drop is a low dome that ends in a flat. Bigger ones fell first, a fine second pass on top of them
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < (pass == 0 ? 2300 : 3200); i++)
            {
                float cx = Hash(i, 81 + pass * 10) * size, cy = Hash(i, 82 + pass * 10) * size, r = (pass == 0 ? 0.0021f + 0.0024f * MathF.Pow(Hash(i, 83), 2f) : 0.0009f + 0.0011f * Hash(i, 93)) / pixel, tall = r * pixel * (0.075f + 0.05f * Hash(i, 84 + pass)), nip = 0.55f + 0.25f * Hash(i, 85 + pass);
                float stretch = 1f + 0.35f * (Hash(i, 86 + pass) - 0.5f), turn = Hash(i, 87 + pass) * MathF.Tau, cos = MathF.Cos(turn), sin = MathF.Sin(turn); int reach = (int)(r * 1.3f) + 1;
                for (int y = -reach; y <= reach; y++) for (int x = -reach; x <= reach; x++)
                {
                    float dx = x - cx % 1f, dy = y - cy % 1f, u = (dx * cos + dy * sin) * stretch, v = (dy * cos - dx * sin) / stretch, d = MathF.Sqrt(u * u + v * v) / r; if (d >= 1f) continue;
                    int k = ((int)cy + y + size) % size * size + ((int)cx + x + size) % size; float h = tall * MathF.Min(nip, 1f - d * d);
                    if (h > height[k]) { height[k] = h; top[k] = 1f - d * d > nip ? 1f : top[k] * 0.4f; }
                }
            }
        // The sheet itself is never quite even
        Img slow = Read(sources, "Concrete046", "Roughness").Resize(size, size).Blur(9); float mean = slow.Average().X; for (int i = 0; i < height.Length; i++) height[i] += (slow.P[i].X - mean) * 0.0006f;
        var frost = Read(sources, "SurfaceImperfections003", "Color").Resize(size, size); float average = frost.Average().X;
        var made = Normals(size, size, height, pixel, i => top[i]); made.Each((x, y, n) => new Vector4(n.X, n.Y, n.Z, Clamp(0.5f + (frost[x, y].X - average) * 1.6f))).Save(Path.Combine(to, "ice_n.png"), true);
    }

    /// <summary>The short pile of event carpet: 0.7 m of it.</summary>
    static void Carpet(string sources, string to)
    {
        const string id = "Carpet012"; const int size = 1024;
        Img color = Read(sources, id, "Color", false).Resize(size, size), normal = Read(sources, id, "NormalGL").Resize(size, size), shade = Read(sources, id, "AmbientOcclusion").Resize(size, size);
        float shadeAverage = shade.Average().X; var low = color.Blur(60);
        var plain = color.Each((x, y, c) => { float v = Even * (0.5f + 0.5f * MathF.Min(2.2f, Luma(c) / Luma(low[x, y]))) * (0.6f + 0.4f * shade[x, y].X / shadeAverage); return new Vector4(v, v, v, 0.12f); });
        Balance(plain); plain.Save(Path.Combine(to, "carpet.png"));
        normal.Each((x, y, n) => new Vector4(n.X, n.Y, 0.4f + 0.6f * shade[x, y].X, 1f)).Save(Path.Combine(to, "carpet_n.png"), true);
    }

    static void Concrete(string sources, string to)
    {
        const string id = "Concrete046"; const int size = 1024;
        Img color = Read(sources, id, "Color", false).Resize(size, size), rough = Read(sources, id, "Roughness").Resize(size, size), normal = Read(sources, id, "NormalGL").Resize(size, size);
        var average = color.Average(); float roughAverage = rough.Average().X;
        var made = color.Each((x, y, c) => new Vector4(c.X / average.X * Even, c.Y / average.Y * Even, c.Z / average.Z * Even, Clamp(0.52f - (rough[x, y].X - roughAverage) * 1.1f)));
        Balance(made); made.Save(Path.Combine(to, "concrete.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.8f + 0.5f), Clamp((n.Y - 0.5f) * 0.8f + 0.5f), 1f, 1f)).Save(Path.Combine(to, "concrete_n.png"), true);
    }

    /// <summary>Trapezoid sheeting, four ribs in 1.2 m, running up v. Streaks where water ran, and rust at the screws.</summary>
    static void Corrugated(string sources, string to)
    {
        const string id = "CorrugatedSteel007A"; const int size = 1024;
        Img color = Read(sources, id, "Color", false).Resize(size, size), rough = Read(sources, id, "Roughness").Resize(size, size), normal = Read(sources, id, "NormalGL").Resize(size, size), shade = Read(sources, id, "AmbientOcclusion").Resize(size, size), height = Read(sources, id, "Displacement").Resize(size, size);
        Img streaks = Read(sources, "Concrete046", "Roughness").Resize(size, size).Blur(2, 60), low = color.Blur(90);
        var average = color.Average(); float streakAverage = streaks.Average().X, heightAverage = height.Average().X, roughAverage = rough.Average().X;
        var made = color.Each((x, y, c) =>
        {
            // The scan is teal: only its shades and its rust are of use
            float l = MathF.Pow(Luma(c) / Luma(low[x, y]), 0.8f), rust = Clamp((c.X / MathF.Max(0.01f, c.Z) - average.X / average.Z) * 1.4f - 0.15f), k = l * (1f + 0.45f * (streaks[x, y].X / streakAverage - 1f)) * (0.62f + 0.38f * Clamp((height[x, y].X - heightAverage) * 2f + 0.5f));
            var v = Vector4.Lerp(new Vector4(k, k, k, 0f) * Even, new Vector4(0.30f, 0.17f, 0.10f, 0f), rust * 0.8f); v.W = Clamp(0.50f - (rough[x, y].X - roughAverage) * 0.6f - 0.35f * rust); return v;
        });
        Balance(made); made.Save(Path.Combine(to, "corrugated.png"));
        normal.Each((x, y, n) => new Vector4(n.X, n.Y, 0.25f + 0.75f * shade[x, y].X, 1f)).Save(Path.Combine(to, "corrugated_n.png"), true);
    }

    static void Cloth(string sources, string to)
    {
        Img normal = Read(sources, "Fabric030", "NormalGL").Resize(512, 512), shade = Read(sources, "Fabric030", "AmbientOcclusion").Resize(512, 512), crush = Read(sources, "Concrete046", "Roughness").Resize(512, 512).Blur(5);
        float crushAverage = crush.Average().X;
        var made = shade.Each((x, y, s) => { float v = Even * (0.75f + 0.25f * s.X) * (1f + 0.6f * (crush[x, y].X / crushAverage - 1f)); return new Vector4(v, v, v, 0.18f); });
        Balance(made); made.Save(Path.Combine(to, "cloth.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.6f + 0.5f), Clamp((n.Y - 0.5f) * 0.6f + 0.5f), 0.6f + 0.4f * shade[x, y].X, 1f)).Save(Path.Combine(to, "cloth_n.png"), true);
    }

    static void Rubber(string sources, string to)
    {
        const string id = "Rubber003"; Img color = Read(sources, id, "Color", false).Resize(512, 512), normal = Read(sources, id, "NormalGL").Resize(512, 512), rough = Read(sources, id, "Roughness").Resize(512, 512);
        float average = Luma(color.Average()), roughAverage = rough.Average().X;
        var made = color.Each((x, y, c) => { float v = Even * (1f + 0.8f * (Luma(c) / average - 1f)); return new Vector4(v, v, v, Clamp(0.34f - (rough[x, y].X - roughAverage) * 0.7f)); });
        Balance(made); made.Save(Path.Combine(to, "rubber.png"));
        normal.Each((x, y, n) => new Vector4(n.X, n.Y, 1f, 1f)).Save(Path.Combine(to, "rubber_n.png"), true);
    }

    /// <summary>The grey blue granite that stones are cut from: fine and even, without big crystals. 0.32 m of it.</summary>
    static void Granite(string sources, string to)
    {
        const int size = 1024; Img color = Read(sources, "Granite002A", "Color", false).Resize(size, size), cloud = Read(sources, "Concrete046", "Roughness").Resize(size, size).Blur(8);
        float average = Luma(color.Average()), cloudAverage = cloud.Average().X;
        var made = color.Each((x, y, c) =>
        {
            float l = Luma(c) / average, k = MathF.Pow(l, 1.15f) * (1f + 0.5f * (cloud[x, y].X / cloudAverage - 1f)); var dark = new Vector3(0.030f, 0.034f, 0.042f); var light = new Vector3(0.40f, 0.43f, 0.47f);
            var v = Vector3.Lerp(dark, light, Clamp(k * 0.62f)); return new Vector4(v, 0.86f);
        });
        made.Save(Path.Combine(to, "granite.png"));
    }

    /// <summary>Wood that was brushed and oiled, its grain along u. What kind it is, its tint says. 0.8 m of it.</summary>
    static void Wood(string sources, string to)
    {
        const string id = "Wood049"; const int size = 1024;
        Img color = Read(sources, id, "Color", false).Resize(size, size), rough = Read(sources, id, "Roughness").Resize(size, size), normal = Read(sources, id, "NormalGL").Resize(size, size);
        var average = color.Average(); float roughAverage = rough.Average().X;
        var made = color.Each((x, y, c) => { float l = Luma(c) / Luma(average); return new Vector4(Even * MathF.Pow(l, 0.95f), Even * MathF.Pow(l, 1.06f), Even * MathF.Pow(l, 1.2f), Clamp(0.42f - (rough[x, y].X - roughAverage) * 0.9f)); });
        Balance(made); made.Save(Path.Combine(to, "wood.png"));
        normal.Resize(512, 512).Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.6f + 0.5f), Clamp((n.Y - 0.5f) * 0.6f + 0.5f), 1f, 1f)).Save(Path.Combine(to, "wood_n.png"), true);
    }

    /// <summary>Snow that the wind has packed. 2.6 m of it.</summary>
    static void Snow(string sources, string to)
    {
        const string id = "Snow010A"; const int size = 512;
        Img color = Read(sources, id, "Color", false).Resize(size, size), normal = Read(sources, id, "NormalGL").Resize(size, size), height = Read(sources, id, "Displacement").Resize(size, size);
        // Only what is small in it: larger shapes would show as stripes over the fields
        Img low = color.Blur(26), deep = height.Blur(26);
        var made = color.Each((x, y, c) => { float v = Even * (1f + 0.9f * (Luma(c) / Luma(low[x, y]) - 1f)) * (1f + 0.5f * (height[x, y].X - deep[x, y].X)); return new Vector4(v * 0.985f, v, v * 1.02f, 0.3f); });
        Balance(made); made.Save(Path.Combine(to, "snow.png"));
        normal.Each((x, y, n) => new Vector4(n.X, n.Y, 1f, 1f)).Save(Path.Combine(to, "snow_n.png"), true);
    }

    static void Paint(string sources, string to)
    {
        // Paint on steel and wood: nearly even, with the finest orange peel, some dust, a few scratches
        Img normal = Read(sources, "PaintedMetal004", "NormalGL"), scratch = Read(sources, "PaintedMetal004", "Opacity"), smear = Read(sources, "SurfaceImperfections003", "Color").Resize(1024, 1024);
        float smearAverage = smear.Average().X;
        var made = normal.Each((x, y, _) =>
        {
            float dust = smear[x, y].X / smearAverage - 1f, bare = 1f - scratch[x, y].X;
            float v = Even * (1f + 0.05f * Math.Clamp(dust, -1f, 1f) - 0.06f * bare);
            return new Vector4(v, v, v * (1f - 0.01f * dust), Clamp(0.6f - 0.1f * dust - 0.1f * bare));
        });
        Balance(made); made.Resize(512, 512).Save(Path.Combine(to, "paint.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.3f + 0.5f), Clamp((n.Y - 0.5f) * 0.3f + 0.5f), 1f, 1f)).Resize(512, 512).Save(Path.Combine(to, "paint_n.png"), true);
    }

    static void Steel(string sources, string to)
    {
        // Aluminium and plated steel: brushed along u, with fingerprints and dull spots
        const int size = 512; Img smear = Read(sources, "Fingerprints002", "Color").Resize(size, size), spots = Read(sources, "Concrete046", "Roughness").Resize(size, size).Blur(4);
        float smearAverage = smear.Average().X, spotsAverage = spots.Average().X;
        var streak = new float[size]; for (int y = 0; y < size; y++) streak[y] = Hash(y, 71) + 0.5f * Hash(y / 3, 72);
        var height = new float[size * size];
        var made = new Img(size, size);
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float s = streak[y] / 1.5f - 0.5f, wobble = 0.5f + 0.5f * MathF.Sin(x * MathF.Tau / size + y * 0.9f), dull = Math.Clamp(spots[x, y].X / spotsAverage - 1f, -0.5f, 0.5f), hand = smear[x, y].X - smearAverage;
                float v = Even * (1f + 0.05f * s * wobble - 0.25f * dull);
                made.P[y * size + x] = new Vector4(v, v, v, Clamp(0.72f - 0.12f * s * wobble - 0.35f * hand - 0.5f * MathF.Max(0f, dull)));
                height[y * size + x] = s * wobble * 0.000012f;
            }
        });
        Balance(made); made.Save(Path.Combine(to, "steel.png"));
        Normals(size, size, height, 0.5f / size, _ => 1f).Save(Path.Combine(to, "steel_n.png"), true);
    }

    /// <summary>Scuffs (red), smears (green), soft spots (blue): laid over everything at sizes that don't fit each other, against repeats.</summary>
    static void Marks(string sources, string to)
    {
        Img scuffs = Read(sources, "SurfaceImperfections013", "Color").Resize(1024, 1024), smears = Read(sources, "SurfaceImperfections003", "Color").Resize(1024, 1024), spots = Read(sources, "Concrete046", "Roughness").Resize(1024, 1024).Blur(5);
        float Low(Img i, float share) { var v = new float[i.P.Length / 16]; for (int k = 0; k < v.Length; k++) v[k] = i.P[k * 16].X; Array.Sort(v); return v[(int)(share * (v.Length - 1))]; }
        var range = new[] { scuffs, smears, spots }.Select(i => (Low(i, 0.02f), Low(i, 0.98f))).ToArray();
        float Stretch(float v, int k) => Clamp((v - range[k].Item1) / MathF.Max(1e-4f, range[k].Item2 - range[k].Item1));
        scuffs.Each((x, y, s) => new Vector4(Stretch(s.X, 0), Stretch(smears[x, y].X, 1), Stretch(spots[x, y].X, 2), 1f)).Save(Path.Combine(to, "marks.png"), true);
    }

    /// <summary>Scales a picture so that its average is <see cref="Even"/>.</summary>
    static void Balance(Img img)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            var a = img.Average(); var k = new Vector4(Even / a.X, Even / a.Y, Even / a.Z, 1f);
            for (int i = 0; i < img.P.Length; i++) { var p = img.P[i]; img.P[i] = new Vector4(MathF.Min(1f, p.X * k.X), MathF.Min(1f, p.Y * k.Y), MathF.Min(1f, p.Z * k.Z), p.W); }
        }
    }
}
