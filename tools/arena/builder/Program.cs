using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Curling;

static class Program
{
    public static readonly string Home = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
    static string Out(string what) => Path.Combine(Home, "out", what);

    /// <summary>From where the hall is mirrored, and the box that picture is stretched over.</summary>
    static readonly Room Mirror = new(new(0f, 4.6f, 0f), new(-30.5f, 0f, -51.8f), new(30.5f, 10.2f, 51.8f), 512);

    static int Main(string[] args)
    {
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var watch = Stopwatch.StartNew();
        switch (args.FirstOrDefault())
        {
            case "textures": Textures.Make(Path.Combine(Home, "sources"), Out("textures")); break;
            case "art": Art.Make(Out("textures")); break;
            // bake <quality> [pictures, e.g. end,side]: without an export when pictures are asked for
            case "bake": Bake(float.Parse(args[1]), args.Length > 2 ? args[2].Split(',') : null); break;
            // check [eyes]: looks around everywhere for holes, and for surfaces seen from behind
            case "check": { var (model, _) = Make(true); Check.Run(model, args.Length > 1 ? int.Parse(args[1]) : 30000); break; }
            // ask <view of shots.txt> <x,y in 1600x900>...: which lamps reach a place in one of the pictures
            case "ask": Ask(args[1], args.Skip(2).ToArray()); break;
            // costs [how many]: with COSTS set, which things take the most triangles
            case "costs": { var (model, _) = Make(); Console.WriteLine($"{model.Count / 1000}k triangles"); foreach (var (key, had) in Builder.Costs.OrderByDescending(c => c.Value.triangles).Take(args.Length > 1 ? int.Parse(args[1]) : 60)) Console.WriteLine($"{had.triangles / 1000f,8:0.0}k  {had.times,4} x {had.triangles / Math.Max(1, had.times),6}  {key}"); break; }
            default: Console.WriteLine("textures | art | bake <quality> [pictures] | check [eyes] | ask <view> <x,y>... | costs [how many]"); return 1;
        }
        Console.WriteLine($"done after {watch.Elapsed.TotalSeconds:0.0} s");
        return 0;
    }

    static (Model, List<Lamp>) Make(bool traced = false)
    {
        var art = Art.Load(Out("textures")); var model = new Model { Traced = traced }; var lamps = new List<Lamp>(); foreach (var letter in art.Glyphs) model.Glyphs.Add(letter);
        new Hall(model, lamps, art).Build(); new Outside(model, lamps, art).Build(); new Things(model, lamps, art).Build(); return (model, lamps);
    }

    static Dictionary<string, string[]> Shots() => File.ReadAllLines(Path.Combine(Home, "shots.txt")).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length > 3 && !p[0].StartsWith('#')).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.Last());
    static Vector3 V(string s) { var n = s.Split(',').Select(float.Parse).ToArray(); return new Vector3(n[0], n[1], n[2]); }

    static void Ask(string view, string[] places)
    {
        var (model, lamps) = Make(); var baker = new Baker(model); baker.Lamps.AddRange(lamps); var p = Shots()[view]; var (along, side, up) = Model.Axes(V(p[2]) - V(p[1])); float tan = MathF.Tan(float.Parse(p[3]) * MathF.PI / 360f);
        foreach (var place in places) { var at = place.Split(',').Select(float.Parse).ToArray(); float a = at[0] / 1600f * 2f - 1f, b = 1f - at[1] / 900f * 2f; Console.WriteLine(view + " " + place); baker.Ask(V(p[1]), Vector3.Normalize(along + side * (a * tan * 16f / 9f) + up * (b * tan)), Zone.Hall); }
    }

    static void Bake(float quality, string[] pictures)
    {
        var watch = Stopwatch.StartNew(); var (model, lamps) = Make();
        Console.WriteLine($"modelled after {watch.Elapsed.TotalSeconds:0.0} s: " + string.Join(", ", model.Parts.Values.OrderByDescending(p => p.Indices.Count).Select(p => $"{p.Name} {p.Indices.Count / 3000f:0.0}k")));
        foreach (var chart in model.Charts) chart.Density *= MathF.Min(1.5f, MathF.Sqrt(quality)); quality = MathF.Min(quality, 1.25f);
        var skins = new Skins(Out("textures"));
        var baker = new Baker(model) { Albedo = skins.At, DirectRays = Math.Max(16, (int)(110 * quality)), BounceRays = Math.Max(24, (int)(200 * quality)), Bounces = quality < 0.2f ? 2 : 4 };
        baker.Lamps.AddRange(lamps); baker.Run();
        foreach (var name in new[] { "ice", "carpet", "roof", "wall", "floor side", "tread" }) { var c = model.Charts.Where(x => x.Name == name).SelectMany(x => x.Light).ToArray(); if (c.Length > 0) { var mean = c.Aggregate(Vector3.Zero, (a, b) => a + b) / c.Length; var sorted = c.Select(Baker.Luma).OrderBy(x => x).ToArray(); Console.WriteLine($"  light on {name}: {mean.X:0.00} {mean.Y:0.00} {mean.Z:0.00}, from {sorted[sorted.Length / 20]:0.00} to {sorted[sorted.Length * 19 / 20]:0.00}"); } }
        if (pictures != null) Pictures.Take(baker, Shots(), pictures, Out("looks")); else Export.Write(model, baker, Out("model"), Mirror, 2048);
        Console.WriteLine($"baked after {watch.Elapsed.TotalSeconds:0.0} s");
    }
}

/// <summary>The materials' colours for the bake and for pictures: small copies are enough. The ice with what is painted into it.</summary>
sealed class Skins
{
    readonly Dictionary<Mat, (Img img, float scale)> all = new();

    public Skins(string folder)
    {
        foreach (var (mat, img, scale) in Textures.Of.AsParallel().Select(p => { var img = Img.Load(Path.Combine(folder, p.Value.file + ".png")); return (p.Key, p.Key == Mat.Print ? img.Resize(2048, 2048) : p.Key == Mat.Small ? img.Resize(1024, 1024) : img.Resize(256, 256), p.Value.own ? 1f : 1f / Textures.Even); }).ToList()) all[mat] = (img, scale);
    }

    static readonly Vector4 Snow = Model.Rgb(238, 243, 248), Green = Model.Rgb(0, 104, 55), Lime = Model.Rgb(140, 198, 63), Line = Model.Rgb(30, 40, 70), Red = Model.Rgb(196, 24, 40);

    public static Vector4 Ice(Vector3 p)
    {
        int sheet = Plan.SheetAt(p.X); float x = p.X - Plan.Centre(sheet), z = MathF.Abs(p.Z), r = MathF.Sqrt(x * x + (z - Plan.Tee) * (z - Plan.Tee));
        if (MathF.Abs(z - Plan.Hog) < 0.085f) return Red; if (MathF.Abs(x) < 0.014f || MathF.Abs(z - Plan.Tee) < 0.014f || MathF.Abs(z - Plan.Back) < 0.014f) return Line;
        return r < Plan.Button ? Snow : r < Plan.FourFoot ? Lime : r < Plan.EightFoot ? Snow : r < Plan.TwelveFoot ? Green : Snow;
    }

    public Vector4 At(Mat mat, Vector3 place, Vector2 uv)
    {
        if (mat == Mat.Ice) return Ice(place); if (!all.TryGetValue(mat, out var skin)) return Vector4.One;
        return skin.img[(int)MathF.Floor(uv.X * skin.img.W), (int)MathF.Floor((1f - uv.Y) * skin.img.H)] * skin.scale;
    }
}

/// <summary>Quick pictures of the model with its light, without the game: rays from an eye.</summary>
static class Pictures
{
    public static void Take(Baker baker, Dictionary<string, string[]> shots, string[] names, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var name in names)
        {
            var p = shots[name]; Vector3 V(string s) { var n = s.Split(',').Select(float.Parse).ToArray(); return new Vector3(n[0], n[1], n[2]); } var from = V(p[1]);
            const int w = 1280, h = 720; var img = new Img(w, h); var (along, side, up) = Model.Axes(V(p[2]) - from); float tan = MathF.Tan(float.Parse(p[3]) * MathF.PI / 360f);
            Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) }, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    var sum = Vector3.Zero;
                    for (int s = 0; s < 4; s++) { float a = (x + 0.25f + 0.5f * (s & 1)) / w * 2f - 1f, b = 1f - (y + 0.25f + 0.5f * (s >> 1)) / h * 2f; sum += Shown(baker.Look(from, Vector3.Normalize(along + side * (a * tan * w / h) + up * (b * tan)))); }
                    img.P[y * w + x] = new Vector4(sum / 4f, 1f);
                }
            });
            img.Save(Path.Combine(to, name + ".png"));
        }
        Console.WriteLine("pictures: " + string.Join(" ", names));
    }

    static Vector3 Shown(Vector3 c)
    {
        c = Vector3.Max(c, Vector3.Zero); var over = Vector3.Max(c - new Vector3(0.7f), Vector3.Zero);
        static float E(float v) => 0.3f * (1f - MathF.Exp(-v / 0.3f));
        return Vector3.Min(c, new Vector3(0.7f)) + new Vector3(E(over.X), E(over.Y), E(over.Z));
    }
}
