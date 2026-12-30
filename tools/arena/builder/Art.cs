using System.Numerics;
using System.Text.Json;
using SkiaSharp;

/// <summary>
/// Everything printed or painted: the ads, what is frozen into the ice, banners, papers, and the letters the game puts on
/// the scoreboards. All the firms are made up. Drawn once ("art"), then only looked up.
/// </summary>
sealed partial class Art
{
    readonly Dictionary<string, float[]> prints, small, frozen, signs, leaves;
    public readonly List<(char letter, Vector4 uv, float lead, float drop, float width, float height, float advance)> Glyphs = new();

    sealed class Index
    {
        public Dictionary<string, float[]> prints { get; set; }
        public Dictionary<string, float[]> small { get; set; }
        public Dictionary<string, float[]> frozen { get; set; }
        public Dictionary<string, float[]> signs { get; set; }
        public Dictionary<string, float[]> leaves { get; set; }
        public Dictionary<string, float[]> glyphs { get; set; }
    }

    Art(Index index)
    {
        prints = index.prints; small = index.small; frozen = index.frozen; signs = index.signs; leaves = index.leaves;
        foreach (var (k, g) in index.glyphs) Glyphs.Add((k[0], new Vector4(g[0], g[1], g[2], g[3]), g[4], g[5], g[6], g[7], g[8]));
    }

    public static Art Load(string folder) => new(JsonSerializer.Deserialize<Index>(File.ReadAllText(Path.Combine(folder, "art.json"))));

    static Vector4 Uv(Dictionary<string, float[]> all, string name) { var p = all.TryGetValue(name, out var v) ? v : throw new KeyNotFoundException("no picture " + name); return new Vector4(p[0], p[1], p[2], p[3]); }
    public Vector4 Print(string name) => Uv(prints, name);
    /// <summary>How wide it is for its height.</summary>
    public float PrintAspect(string name) => prints[name][4];
    public Vector4 Small(string name) => Uv(small, name);
    public float SmallAspect(string name) => small[name][4];
    public Vector4 Frozen(string name) => Uv(frozen, name);
    public float FrozenAspect(string name) => frozen[name][4];
    /// <summary>Of what grows outside (Trees).</summary>
    public Vector4 Leaf(string name) => Uv(leaves, name);
    public Vector4 Sign(string name) => Uv(signs, name);
    public float SignAspect(string name) => signs[name][4];

    /// <summary>What the game can write on the scoreboards.</summary>
    /// <summary>What is painted on the cases.</summary>
    public static readonly string[] Stencils = ["sound", "camera", "cables", "brooms", "lights", "ice", "puck cc"];

    public const string BoardLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,!?'-:&+#/()";

    public static void Make(string folder)
    {
        Directory.CreateDirectory(folder);
        var index = new Index { prints = new(), small = new(), frozen = new(), signs = new(), leaves = new(), glyphs = new() };
        void Fill(Atlas atlas, Dictionary<string, float[]> to, string file, Func<Img, Img> after, Action<Action<string, int, int, Action<SKCanvas, float, float>>> list)
        {
            var all = new List<(string name, int w, int h, Action<SKCanvas, float, float> draw)>(); list((name, w, h, draw) => all.Add((name, w, h, draw)));
            foreach (var (name, w, h, draw) in all.OrderByDescending(p => p.h).ThenByDescending(p => p.w)) atlas.Add(name, w, h, draw);
            var picture = atlas.Picture(); if (after != null) picture = after(picture); picture.Save(Path.Combine(folder, file));
            foreach (var (name, _, _, _) in all) { var r = atlas[name]; to[name] = [r.X, r.Y, r.Z, r.W, atlas.Aspect(name)]; }
            Console.WriteLine($"{file}: {all.Count} pictures fill {atlas.Used:0%}");
        }
        Parallel.Invoke(
            () => Fill(new Atlas(4096, 2176), index.prints, "print.png", null, add => { Boards(add); Banners(add); Papers(add); }),
            () => Fill(new Atlas(2048, 2912), index.small, "small.png", null, Small),
            () => Fill(new Atlas(4096, 1280, true), index.frozen, "frozen.png", i => i.Each((_, _, p) => new Vector4(p.X * p.W, p.Y * p.W, p.Z * p.W, p.W)), OnIce),
            () => { var trees = new Atlas(2048, 2048, true); Fill(trees, index.leaves, "leaf.png", Trees.Spread, add => Trees.Make(trees, add)); },
            () => Trees.Frost(1024, 512).Save(Path.Combine(folder, "frost.png"), true),
            () =>
            {
                var sdf = new Letters(4096, Letters.High); var names = new List<string>();
                void Sign(string name, string text, string face, int h, float spacing = 0f) { sdf.Add(name, text, face, h, spacing); names.Add(name); }
                foreach (char c in BoardLetters) { var g = sdf.Glyph(c, "SairaCondensed-Bold", 96f); index.glyphs[c.ToString()] = [g.uv.X, g.uv.Y, g.uv.Z, g.uv.W, g.lead, g.drop, g.width, g.height, g.advance]; }
                foreach (var letter in "ABCD") Sign(letter.ToString(), letter.ToString(), "Anton", 200);
                Sign("sheet", "SHEET", "SairaCondensed-Bold", 100, 0.05f); Sign("gate", "GATE", "SairaCondensed-Bold", 100, 0.05f); Sign("mind", "MIND THE ICE", "SairaCondensed-Bold", 100, 0.05f); Sign("media", "MEDIA", "SairaCondensed-Bold", 100, 0.08f); Sign("timers", "TIMERS", "SairaCondensed-Bold", 100, 0.08f); Sign("umpires", "UMPIRES", "SairaCondensed-Bold", 100, 0.08f);
                foreach (string word in Stencils) Sign("case " + word, word.ToUpperInvariant(), "SairaCondensed-Bold", 84, 0.06f);
                sdf.Picture().Save(Path.Combine(folder, "letters.png"), true);
                foreach (var n in names) { var r = sdf[n]; index.signs[n] = [r.X, r.Y, r.Z, r.W, sdf.Aspect(n)]; }
            });
        File.WriteAllText(Path.Combine(folder, "art.json"), JsonSerializer.Serialize(index));
    }

    // ---- tools ----

    static SKColor C(uint rgb, float a = 1f) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(a * 255f + 0.5f));
    static SKRect R(float x, float y, float w, float h) => SKRect.Create(x, y, w, h);
    static void Rect(SKCanvas c, float x, float y, float w, float h, SKColor color) { using var p = Atlas.Fill(color); c.DrawRect(x, y, w, h, p); }
    static void Round(SKCanvas c, float x, float y, float w, float h, float r, SKColor color) { using var p = Atlas.Fill(color); c.DrawRoundRect(R(x, y, w, h), r, r, p); }
    static void Frame(SKCanvas c, float x, float y, float w, float h, float r, SKColor color, float width) { using var p = Atlas.Line(color, width); c.DrawRoundRect(R(x, y, w, h), r, r, p); }
    static void Dot(SKCanvas c, float x, float y, float r, SKColor color) { using var p = Atlas.Fill(color); c.DrawCircle(x, y, r, p); }
    static void Hoop(SKCanvas c, float x, float y, float r, SKColor color, float width) { using var p = Atlas.Line(color, width); c.DrawCircle(x, y, r, p); }
    static void Oval(SKCanvas c, float x, float y, float rx, float ry, SKColor color) { using var p = Atlas.Fill(color); c.DrawOval(x, y, rx, ry, p); }
    static void Line(SKCanvas c, float x0, float y0, float x1, float y1, SKColor color, float width) { using var p = Atlas.Line(color, width); c.DrawLine(x0, y0, x1, y1, p); }
    static void Poly(SKCanvas c, SKColor color, params float[] xy) { using var path = new SKPath(); path.MoveTo(xy[0], xy[1]); for (int i = 2; i < xy.Length; i += 2) path.LineTo(xy[i], xy[i + 1]); path.Close(); using var p = Atlas.Fill(color); c.DrawPath(path, p); }
    static void Curve(SKCanvas c, string data, SKColor color, float x, float y, float scale, float stroke = 0f)
    {
        using var path = SKPath.ParseSvgPathData(data); c.Save(); c.Translate(x, y); c.Scale(scale);
        using var p = stroke > 0f ? Atlas.Line(color, stroke) : Atlas.Fill(color); c.DrawPath(path, p); c.Restore();
    }
    static void Down(SKCanvas c, float x, float y, float w, float h, params SKColor[] colors)
    {
        using var shader = SKShader.CreateLinearGradient(new SKPoint(x, y), new SKPoint(x, y + h), colors, SKShaderTileMode.Clamp); using var p = new SKPaint { Shader = shader, IsAntialias = true }; c.DrawRect(x, y, w, h, p);
    }
    static float Text(SKCanvas c, string text, string face, float x, float y, float w, float h, SKColor color, float outline = 0f, SKColor edge = default, SKTextAlign align = SKTextAlign.Center) => Atlas.Text(c, text, face, R(x, y, w, h), color, 0f, align, outline, edge);
    static void Write(SKCanvas c, string text, string face, float x, float y, float size, SKColor color, SKTextAlign align = SKTextAlign.Center) => Atlas.Write(c, text, face, x, y, size, color, align);
    static float Width(string text, string face, float size) { using var f = new SKFont(Atlas.Face(face), size); return f.MeasureText(text); }
    /// <summary>Text leaning to the right, as fast things are written.</summary>
    static void Leaning(SKCanvas c, string text, string face, float x, float y, float w, float h, SKColor color, float lean = 0.2f)
    {
        c.Save(); c.Translate(x + w / 2f, y + h / 2f); c.Skew(-lean, 0f); Text(c, text, face, -w / 2f + h * lean / 2f, -h / 2f, w - h * lean, h, color); c.Restore();
    }
    static void Around(SKCanvas c, string text, string face, float x, float y, float r, float size, SKColor color, float middle, bool below = false)
    {
        // Letter by letter along a circle; the middle of the text at an angle (radians, from the top, clockwise)
        float whole = Width(text, face, size) / r, at = middle - (below ? -whole : whole) / 2f; using var font = new SKFont(Atlas.Face(face), size) { Subpixel = true, Edging = SKFontEdging.Antialias }; using var ink = Atlas.Fill(color);
        foreach (char l in text) { float wide = font.MeasureText(l.ToString()) / r, a = at + (below ? -wide : wide) / 2f; c.Save(); c.Translate(x + MathF.Sin(a) * r, y - MathF.Cos(a) * r); c.RotateRadians(below ? a + MathF.PI : a); c.DrawText(l.ToString(), 0f, 0f, SKTextAlign.Center, font, ink); c.Restore(); at += below ? -wide : wide; }
    }
    static void Grain(SKCanvas c, float w, float h, int seed, float k = 0.4f) { Atlas.Grain(c, w, h, seed, k * 0.32f, 0.006f); Atlas.Grain(c, w, h, seed + 9, k * 0.45f, 0.35f); }

    /// <summary>A curling stone from the side, 2 r wide. y: the ice it stands on.</summary>
    static void Stone(SKCanvas c, float x, float y, float r, SKColor body, SKColor band, SKColor handle, SKColor light)
    {
        float h = r * 0.98f; using (var p = Atlas.Fill(body)) { using var path = SKPath.ParseSvgPathData("M -0.62 0 C -0.9 -0.05 -1 -0.25 -1 -0.45 C -1 -0.68 -0.86 -0.86 -0.55 -0.92 L 0.55 -0.92 C 0.86 -0.86 1 -0.68 1 -0.45 C 1 -0.25 0.9 -0.05 0.62 0 Z"); c.Save(); c.Translate(x, y); c.Scale(r, h); c.DrawPath(path, p); c.Restore(); }
        Rect(c, x - r, y - h * 0.6f, 2f * r, h * 0.26f, band); Rect(c, x - r * 0.72f, y - h * 0.83f, r * 0.75f, h * 0.045f, light);
        Curve(c, "M -0.28 -0.9 L -0.28 -1.2 C -0.28 -1.42 -0.12 -1.46 0.05 -1.46 L 0.62 -1.46 C 0.8 -1.46 0.8 -1.26 0.62 -1.26 L 0.1 -1.26 C 0 -1.26 -0.04 -1.22 -0.04 -1.12 L -0.04 -0.9 Z", handle, x - r * 0.12f, y, r);
    }

    /// <summary>The same from above.</summary>
    static void FromAbove(SKCanvas c, float x, float y, float r, SKColor granite, SKColor handle, float turn)
    {
        Dot(c, x, y, r, granite); Dot(c, x, y, r * 0.62f, C(0xd8dde2)); Hoop(c, x, y, r * 0.8f, C(0x50585f), r * 0.03f); c.Save(); c.Translate(x, y); c.RotateDegrees(turn); Round(c, -r * 0.2f, -r * 0.17f, r * 0.9f, r * 0.34f, r * 0.17f, handle); Dot(c, 0f, 0f, r * 0.3f, handle); c.Restore();
    }

    /// <summary>A broom, from the end of its handle to its head.</summary>
    static void Broom(SKCanvas c, float x0, float y0, float x1, float y1, float s, SKColor shaft, SKColor head)
    {
        Line(c, x0, y0, x1, y1, shaft, s * 0.16f); float a = MathF.Atan2(y1 - y0, x1 - x0); c.Save(); c.Translate(x1, y1); c.RotateRadians(a); Round(c, -s * 0.1f, -s * 0.75f, s * 0.42f, s * 1.5f, s * 0.12f, head); Rect(c, s * 0.3f, -s * 0.7f, s * 0.2f, s * 1.4f, C(0xf0e6c8)); c.Restore();
    }

    static void Leaf(SKCanvas c, float x, float y, float s, SKColor color, float turn) { c.Save(); c.Translate(x, y); c.RotateDegrees(turn); Curve(c, "M 0 0 C 0.1 -0.35 0.5 -0.5 1 -0.45 C 0.85 -0.05 0.45 0.15 0 0 Z", color, 0f, 0f, s); c.Restore(); }

    static readonly SKColor Green = C(0x006b3a), Lime = C(0x8dc63f), Navy = C(0x14213f), Royal = C(0x1c3fc4), Crimson = C(0xd2132c), Cream = C(0xf6ecd4), Ink = C(0x14171c), Snow = C(0xfbfcfd);

    /// <summary>The event's own badge: a stone in the rings, its name around it.</summary>
    static void Badge(SKCanvas c, float x, float y, float r, bool onIce)
    {
        Dot(c, x, y, r, Navy); Hoop(c, x, y, r * 0.955f, Snow, r * 0.022f); Dot(c, x, y, r * 0.64f, Snow); Dot(c, x, y, r * 0.60f, Green); Dot(c, x, y, r * 0.44f, Snow); Dot(c, x, y, r * 0.25f, Lime);
        Broom(c, x - r * 0.5f, y + r * 0.42f, x + r * 0.34f, y - r * 0.40f, r * 0.15f, C(0x22262c), Royal); Broom(c, x + r * 0.5f, y + r * 0.42f, x - r * 0.34f, y - r * 0.40f, r * 0.15f, C(0x22262c), Crimson);
        Stone(c, x, y + r * 0.30f, r * 0.40f, C(0x5b646d), C(0x8e989f), Crimson, C(0xb8c2c9));
        Around(c, "PUCK BONSPIEL", "Anton", x, y, r * 0.715f, r * 0.2f, Snow, 0f); Around(c, "FOUR SHEETS  ·  ONE BUTTON", "SairaCondensed-Bold", x, y, r * 0.86f, r * 0.115f, Lime, MathF.PI, true); _ = onIce;
    }

    // ---- the ads along the walls: 1344 x 256, 4.4 m of board ----

    static void Boards(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        const int w = 1344, h = 256;
        void Ad(string name, Action<SKCanvas> draw, int seed) => add("ad " + name, w, h, (c, a, b) => { draw(c); Grain(c, a, b, seed, 0.14f); });
        Ad("bonspiel", c => { Rect(c, 0, 0, w, h, Navy); Badge(c, 132, 128, 112, false); Text(c, "PUCK BONSPIEL", "Anton", 270, 38, 1020, 128, Snow); Text(c, "FOUR SHEETS · TWO TEAMS · ONE BUTTON", "SairaCondensed-Bold", 270, 188, 1020, 34, Lime); }, 1);
        Ad("sweep", c => { Rect(c, 0, 0, w, h, Snow); Leaning(c, "SWEEP & SONS", "Anton", 210, 40, 900, 150, Crimson, 0.24f); Broom(c, 30, 226, 196, 70, 62f, C(0x2a2d33), Crimson); Text(c, "BROOMS · CHIMNEYS · GRUDGES", "SairaCondensed-Medium", 270, 204, 760, 30, C(0x40454d)); for (int i = 0; i < 4; i++) Poly(c, Crimson, 1150 + i * 44, 256, 1172 + i * 44, 256, 1236 + i * 44, 0, 1214 + i * 44, 0); }, 2);
        Ad("hogline", c => { Rect(c, 0, 0, w, h, C(0x0c4a2c)); Cup(c, 150, 140, 78f, Cream, C(0x0c4a2c)); Text(c, "Hogline", "Lobster", 280, 26, 560, 160, Cream); Text(c, "COFFEE", "SairaCondensed-Bold", 880, 78, 400, 104, Lime); Text(c, "LET GO BEFORE THE LINE. NOT OF THE CUP.", "SairaCondensed-Medium", 290, 206, 980, 28, C(0xbfd8c2)); }, 3);
        Ad("lastrock", c => { Rect(c, 0, 0, w, h, Snow); Rect(c, 0, 0, 250, h, C(0x1d4f91)); Stone(c, 125, 188, 84, C(0xdfe7ee), C(0x9fb6cc), C(0xffb81c), Snow); Text(c, "LAST ROCK", "AlfaSlabOne", 290, 44, 620, 110, C(0x1d4f91)); Text(c, "INSURANCE", "SairaCondensed-Bold", 935, 58, 370, 88, C(0x33383f)); Text(c, "WE'VE GOT THE HAMMER", "SairaCondensed-Bold", 294, 184, 700, 38, C(0xe08a00), align: SKTextAlign.Left); }, 4);
        Ad("northern", c => { Rect(c, 0, 0, w, h, Ink); for (int i = 0; i < 9; i++) Poly(c, C(0xffd400, 0.95f - i * 0.1f), 40 + i * 30, h, 54 + i * 30, h, 124 + i * 30, 0, 110 + i * 30, 0); Leaning(c, "NORTHERN SLIDE", "RacingSansOne", 370, 46, 760, 116, C(0xffd400), 0.05f); Text(c, "SHOES THAT DON'T STOP", "SairaCondensed-Medium", 380, 188, 760, 34, Snow); Oval(c, 1236, 170, 74, 18, C(0xffd400)); Curve(c, "M -60 40 L -60 -30 L -20 -34 L 0 -6 C 20 6 66 8 70 30 L 70 40 Z", Snow, 1236, 122, 1f); }, 5);
        Ad("pebble", c => { Rect(c, 0, 0, w, h, C(0x7fd0e6)); for (int i = 0; i < 260; i++) { float r = 3f + 7f * Model.Random(i, 3); Dot(c, Model.Random(i, 1) * w, Model.Random(i, 2) * h, r, C(0xe9f8fd, 0.5f)); } Text(c, "pebble & co.", "Righteous", 230, 34, 880, 146, C(0x0d3b52)); Text(c, "WATER, BUT BUMPY", "SairaCondensed-Bold", 420, 200, 500, 32, C(0x0d3b52)); }, 6);
        Ad("extra", c => { Rect(c, 0, 0, w, h, C(0x4a1420)); Frame(c, 16, 16, w - 32, h - 32, 22, C(0xe3b565), 5f); Text(c, "The Extra End", "KaushanScript", 270, 32, 800, 140, C(0xf4dba6)); Text(c, "PUB & GRILL · LOSERS PAY", "SairaCondensed-Bold", 400, 186, 540, 34, C(0xe3b565)); Pint(c, 150, 200, 62, C(0xe3b565)); Pint(c, 1194, 200, 62, C(0xe3b565)); }, 7);
        Ad("hurry", c => { Rect(c, 0, 0, w, h, C(0xf26a1b)); Rect(c, 0, 0, w, 26, Ink); Rect(c, 0, h - 26, w, 26, Ink); Text(c, "HURRY! HARD!", "Anton", 60, 52, 760, 152, Snow); Text(c, "HARDWARE", "SairaCondensed-Bold", 860, 62, 430, 92, Ink); Text(c, "OPEN TILL THE LAST ROCK", "SairaCondensed-Medium", 862, 174, 426, 30, Ink); }, 8);
        // The white head of the scoreboard, and the narrow band under it
        add("header", 1344, 200, (c, a, b) => { Rect(c, 0, 0, a, b, Snow); Badge(c, 108, 100, 88, false); Text(c, "PUCK BONSPIEL", "Anton", 230, 40, 880, 120, Navy); Badge(c, a - 108, 100, 88, false); });
        add("band", 1344, 96, (c, a, b) => { Rect(c, 0, 0, a, b, Ink); string[] all = ["SWEEP & SONS", "HOGLINE COFFEE", "LAST ROCK INSURANCE", "PEBBLE & CO."]; SKColor[] ink = [Crimson, Lime, C(0xffb81c), C(0x7fd0e6)]; for (int i = 0; i < 4; i++) Text(c, all[i], "SairaCondensed-Bold", 26 + i * 336, 22, 284, 52, ink[i]); });
    }

    static void Cup(SKCanvas c, float x, float y, float s, SKColor color, SKColor ground)
    {
        Curve(c, "M -0.7 -0.35 L 0.55 -0.35 C 0.55 0.3 0.35 0.75 -0.07 0.75 C -0.5 0.75 -0.7 0.3 -0.7 -0.35 Z", color, x, y, s); Hoop(c, x + s * 0.62f, y - s * 0.02f, s * 0.24f, color, s * 0.12f); Oval(c, x - s * 0.07f, y + s * 0.92f, s * 0.8f, s * 0.09f, color);
        foreach (float k in new[] { -0.38f, -0.07f, 0.24f }) Curve(c, "M 0 0 C -0.16 -0.18 0.16 -0.32 0 -0.55", color, x + k * s, y - s * 0.5f, s, 0.09f); Stone(c, x - s * 0.07f, y + s * 0.42f, s * 0.3f, ground, ground, ground, color);
    }

    static void Pint(SKCanvas c, float x, float y, float s, SKColor color)
    {
        Curve(c, "M -0.5 0 L -0.62 -1.7 L 0.62 -1.7 L 0.5 0 Z", color, x, y, s); foreach (var (dx, r) in new[] { (-0.42f, 0.26f), (0f, 0.32f), (0.42f, 0.26f) }) Dot(c, x + dx * s, y - s * 1.75f, r * s, C(0xfff6e0));
    }

    // ---- cloth ----

    static void Banners(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        add("banner event", 720, 1280, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, Navy); Badge(c, w / 2f, 420, 300, false); Text(c, "PUCK", "Anton", 70, 770, w - 140, 190, Snow); Text(c, "BONSPIEL", "Anton", 70, 990, w - 140, 130, Lime); Text(c, "SWEEP FIRST, ARGUE LATER", "SairaCondensed-Bold", 80, 1166, w - 160, 40, Snow); Rect(c, 0, 0, w, 18, Lime); Rect(c, 0, h - 18, w, 18, Lime); Grain(c, w, h, 21, 0.25f);
        });
        add("banner house", 720, 1280, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, Snow); float x = w / 2f, y = 560f; Line(c, x, 0, x, h, C(0x9aa4ac), 4f); Dot(c, x, y, 470f, Green); Dot(c, x, y, 313f, Snow); Dot(c, x, y, 157f, Lime); Dot(c, x, y, 40f, Snow); Hoop(c, x, y, 40f, C(0x5b646d), 3f);
            FromAbove(c, x + 60, y - 70, 70, C(0x6a737b), Crimson, 30f); FromAbove(c, x - 170, y + 120, 70, C(0x6a737b), Royal, 200f); FromAbove(c, x + 220, y + 260, 70, C(0x6a737b), Crimson, 110f);
            Rect(c, 0, 1010, w, 270, Crimson); Text(c, "HURRY HARD", "Anton", 50, 1050, w - 100, 150, Snow); Text(c, "(BUT NICELY)", "SairaCondensed-Bold", 200, 1216, w - 400, 36, Snow); Grain(c, w, h, 22, 0.25f);
        });
        (string who, string what, uint color, uint ink)[] won = [("CLUB", "CHAMPIONS", 0x8a1022, 0xf6ecd4), ("MIXED", "DOUBLES", 0x0c4a2c, 0xf6ecd4), ("SENIORS", "TROPHY", 0x14213f, 0xe3b565), ("JUNIOR", "SPIEL", 0x1c3fc4, 0xffffff), ("MOST", "BURNED ROCKS", 0x33383f, 0xffd400), ("SPIRIT", "AWARD", 0x6b2a7a, 0xf6ecd4)];
        for (int i = 0; i < won.Length; i++)
        {
            var (who, what, color, ink) = won[i];
            add("pennant " + i, 320, 480, (c, w, h) => { Rect(c, 0, 0, w, h, C(color)); Frame(c, 12, 12, w - 24, h - 24, 4, C(ink), 5f); Text(c, who, "Graduate", 40, 44, w - 80, 46, C(ink)); Text(c, what, "Graduate", 34, 108, w - 68, 34, C(ink)); Stone(c, w / 2f, 300, 74, C(ink), C(color), C(ink), C(color)); Text(c, "PUCK CURLING CLUB", "SairaCondensed-Bold", 40, 378, w - 80, 26, C(ink)); Grain(c, w, h, 30 + i, 0.3f); });
        }
    }

    // ---- small things on tables and walls ----

    static void Papers(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        add("scorecard", 300, 380, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0xf4f2ea)); Text(c, "OFFICIAL SCORECARD", "SairaCondensed-Bold", 30, 16, w - 60, 24, Ink); var random = new Random(8);
            for (int row = 0; row < 9; row++) { Line(c, 18, 60 + row * 26, w - 18, 60 + row * 26, C(0x8c96a0), 1.4f); } for (int k = 0; k <= 10; k++) Line(c, 18 + k * 26.4f, 60, 18 + k * 26.4f, 268, C(0x8c96a0), 1.4f);
            for (int row = 0; row < 8; row++) for (int k = 0; k < 10; k++) if (random.Next(3) > 0) Write(c, random.Next(5).ToString(), "KaushanScript", 31 + k * 26.4f, 80 + row * 26, 19, C(random.Next(2) == 0 ? 0x1c3fc4u : 0x2a2d33u)); for (int k = 0; k < 4; k++) Line(c, 24, 300 + k * 18, 150 + random.Next(110), 298 + k * 18, C(0x3a4254), 2f);
        });
        add("laptop", 480, 300, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0x101a2c)); Rect(c, 0, 0, w, 30, C(0x1c3fc4)); Text(c, "SHEET B · END 5", "SairaCondensed-Bold", 12, 6, 180, 18, Snow, align: SKTextAlign.Left); Rect(c, 14, 44, 190, 242, C(0xeef3f7)); Dot(c, 109, 130, 74, Green); Dot(c, 109, 130, 49, C(0xeef3f7)); Dot(c, 109, 130, 25, Lime);
            foreach (var (x, y, color) in new[] { (122f, 118f, Crimson), (86f, 160f, Royal), (150f, 176f, Crimson), (104f, 236f, Royal) }) { Dot(c, x, y, 9, C(0x5b646d)); Dot(c, x, y, 5.5f, color); }
            for (int i = 0; i < 6; i++) { Rect(c, 224, 52 + i * 38, 240, 26, C(0x1c2a44)); Rect(c, 224, 52 + i * 38, 60 + 160 * Model.Random(i, 40), 26, i % 2 == 0 ? Crimson : Royal); Write(c, (55 + (int)(40 * Model.Random(i, 41))) + "%", "SairaCondensed-Bold", 446, 71 + i * 38, 18, Snow); }
        });
        add("exit", 256, 128, (c, w, h) => { Rect(c, 0, 0, w, h, C(0x0b7a3b)); Text(c, "EXIT", "SairaCondensed-Bold", 24, 24, 150, 80, Snow); Curve(c, "M -20 0 L 10 0 L 10 -16 L 36 8 L 10 32 L 10 16 L -20 16 Z", Snow, 200, 56, 1f); });
        add("rules", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, C(0xfaf6ea)); Rect(c, 0, 0, w, 96, Royal); Text(c, "HOUSE RULES", "Anton", 40, 20, w - 80, 58, Snow); string[] rules = ["Shake hands before the first rock.", "Clean shoes on clean ice.", "Yell at the stone, not the people.", "A burned rock is a burned rock.", "The skip is always right.", "The skip was wrong? See above.", "Winners buy the first round."];
            for (int i = 0; i < rules.Length; i++) { Dot(c, 52, 146 + i * 58, 17, i % 2 == 0 ? Crimson : Green); Write(c, (i + 1).ToString(), "SairaCondensed-Bold", 52, 154 + i * 58, 24, Snow); Write(c, rules[i], "SairaCondensed-Medium", 84, 154 + i * 58, 25, Ink, SKTextAlign.Left); } Stone(c, w / 2f, 582, 38, C(0x5b646d), C(0x8e989f), Royal, Snow);
        });
        add("draw", 420, 594, (c, w, h) =>
        {
            Rect(c, 0, 0, w, h, Snow); Text(c, "THE DRAW", "Anton", 90, 22, w - 180, 62, Navy); string[] teams = ["Hoglers", "Pebblers", "Rink Rats", "House Party", "Guard Dogs", "Biters", "Old Brooms", "Freezers"];
            for (int i = 0; i < 8; i++) { float y = 118 + i * 54; Round(c, 26, y, 150, 36, 6, i % 2 == 0 ? C(0xdfe7f5) : C(0xf7dfe2)); Text(c, teams[i], "SairaCondensed-Bold", 36, y + 7, 130, 22, Ink); if (i % 2 == 0) { Line(c, 176, y + 18, 206, y + 18, Navy, 3); Line(c, 206, y + 18, 206, y + 72, Navy, 3); Line(c, 176, y + 72, 206, y + 72, Navy, 3); Line(c, 206, y + 45, 236, y + 45, Navy, 3); Round(c, 236, y + 27, 84, 36, 6, C(0xeef0f3)); } if (i % 4 == 0) { Line(c, 320, y + 45, 344, y + 45, Navy, 3); Line(c, 344, y + 45, 344, y + 153, Navy, 3); Line(c, 320, y + 153, 344, y + 153, Navy, 3); } }
        });
        add("label", 256, 200, (c, w, h) => { Rect(c, 0, 0, w, h, C(0x1d4f91)); Text(c, "PEBBLE", "Anton", 30, 30, w - 60, 66, Snow); Text(c, "KEEP WARM · KEEP LEVEL", "SairaCondensed-Bold", 24, 116, w - 48, 26, C(0x7fd0e6)); Stone(c, w / 2f, 194, 26, C(0xdfe7ee), C(0x9fb6cc), C(0xffb81c), Snow); });
        add("danger", 256, 256, (c, w, h) => { Rect(c, 0, 0, w, h, C(0xffd400)); Poly(c, Ink, 128, 26, 236, 210, 20, 210); Poly(c, C(0xffd400), 128, 62, 204, 192, 52, 192); Rect(c, 118, 100, 20, 56, Ink); Dot(c, 128, 174, 11, Ink); });
    }

    // ---- what is frozen into the ice; 300 pixels to a metre ----

    static void OnIce(Action<string, int, int, Action<SKCanvas, float, float>> add)
    {
        add("badge", 1000, 1000, (c, w, h) => Badge(c, w / 2f, h / 2f, 490, true));
        add("hogline", 1500, 420, (c, w, h) => { Cup(c, 190, 215, 150, Green, Snow); Text(c, "Hogline", "Lobster", 380, 10, 1080, 270, Green); Text(c, "C O F F E E", "SairaCondensed-Bold", 560, 316, 720, 86, C(0x5e9a1e)); });
        add("sweep", 1500, 320, (c, w, h) => { Leaning(c, "SWEEP & SONS", "Anton", 10, 10, w - 20, 236, Crimson, 0.24f); Rect(c, 40, 280, w - 120, 18, Crimson); });
        add("lastrock", 1500, 300, (c, w, h) => { Stone(c, 150, 250, 130, C(0x1d4f91), C(0x7aa0cc), C(0xe08a00), Snow); Text(c, "LAST ROCK", "AlfaSlabOne", 320, 20, 1160, 176, C(0x1d4f91)); Text(c, "INSURANCE", "SairaCondensed-Bold", 330, 222, 640, 66, C(0x33383f), align: SKTextAlign.Left); });
        add("pebble", 1300, 260, (c, w, h) => { Text(c, "pebble & co.", "Righteous", 10, 10, w - 20, h - 20, C(0x0f86a8)); });
        add("extra", 1300, 330, (c, w, h) => { Text(c, "The Extra End", "KaushanScript", 10, 6, w - 20, 236, C(0x7a1a2e)); Text(c, "PUB & GRILL", "SairaCondensed-Bold", 440, 262, 420, 56, C(0x33383f)); });
        add("hurry", 1300, 260, (c, w, h) => { Text(c, "HURRY! HARD!", "Anton", 10, 10, w - 20, h - 20, C(0xe2590c)); });
        foreach (char letter in "ABCD") add(letter.ToString(), 260, 330, (c, w, h) => Text(c, letter.ToString(), "SairaCondensed-Bold", 10, 10, w - 20, h - 20, C(0x14171c)));
    }
}
