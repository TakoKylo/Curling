using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>What shiny things mirror: seen from where, in a box of what size.</summary>
readonly record struct Room(Vector3 From, Vector3 Min, Vector3 Max, int Pixels);

/// <summary>Packs the light maps and writes everything for Unity to pick up (unity\Assets\Editor\Arena.cs).</summary>
static class Export
{
    const int Border = 2;

    sealed class Map { public int Width, Height; }

    public static void Write(Model model, Baker baker, string to, Room room, int size)
    {
        if (Directory.Exists(to)) foreach (var old in Directory.EnumerateFiles(to)) File.Delete(old);
        Directory.CreateDirectory(to);
        var maps = new Dictionary<Zone, Map>(); var zones = new List<object>();
        foreach (var zone in model.Parts.Keys.Select(k => k.Item1).Distinct().OrderBy(z => z))
        {
            var charts = model.Charts.Where(c => c.Zone == zone).ToList();
            var map = new Map { Width = size }; map.Height = Pack(charts, size);
            maps[zone] = map;
            Light(charts, to, zone, map);
            zones.Add(new { name = zone.ToString(), width = map.Width, height = map.Height });
        }
        Cube(baker, to, room);
        var parts = new List<object>(); long bytes = 0;
        foreach (var part in model.Parts.Values)
        {
            if (part.Indices.Count == 0) continue;
            var map = maps[part.Zone];
            var (vertices, indices) = Weld(model, part, map.Width, map.Height);
            var pivot = part.Own != null && model.Pivots.TryGetValue(part.Own, out var p) ? p : Vector3.Zero;
            using var stream = new MemoryStream(); using var file = new BinaryWriter(stream);
            file.Write(vertices.Count); file.Write(indices.Count);
            // Rounded to what still matters, and one kind of number after the other: that way a bundle packs them far better.
            // Places to a sixteenth of a millimetre, textures finer where they are pictures, light to seven bits
            float fine = part.Mat is Mat.Print or Mat.Small or Mat.Frozen or Mat.Letters or Mat.Leaf ? 65536f : 16384f; float To(float v, float k) => MathF.Round(v * k) / k; Half Dim(float v) => BitConverter.UInt16BitsToHalf((ushort)((BitConverter.HalfToUInt16Bits((Half)MathF.Max(0f, v)) + 4) & ~7));
            void Place(Vertex v) { file.Write(To(v.P.X - pivot.X, 16384f)); file.Write(To(v.P.Y - pivot.Y, 16384f)); file.Write(To(v.P.Z - pivot.Z, 16384f)); }
            void Skin(Vertex v)
            {
                Signed(file, new Vector4(v.N, 0f)); Signed(file, v.T);
                // Tints as square roots: eight bits go further that way in the dark
                file.Write(Byte(MathF.Sqrt(v.Tint.X))); file.Write(Byte(MathF.Sqrt(v.Tint.Y))); file.Write(Byte(MathF.Sqrt(v.Tint.Z))); file.Write(Byte(v.Tint.W / 2f));
            }
            void Uv(Vertex v) { file.Write(To(v.Uv.X, fine)); file.Write(To(v.Uv.Y, fine)); file.Write((ushort)Math.Clamp(v.Uv1.X * 65535f + 0.5f, 0f, 65535f)); file.Write((ushort)Math.Clamp(v.Uv1.Y * 65535f + 0.5f, 0f, 65535f)); }
            void Shone(Vertex v) { file.Write(Dim(v.Light.X)); file.Write(Dim(v.Light.Y)); file.Write(Dim(v.Light.Z)); file.Write((Half)1f); }
            // The mod joins the things' meshes itself (Rack.cs) and wants a corner in one piece
            if (part.Zone == Zone.Things) foreach (var v in vertices) { Place(v); Skin(v); Uv(v); Shone(v); }
            else { foreach (var v in vertices) Place(v); foreach (var v in vertices) Skin(v); foreach (var v in vertices) Uv(v); foreach (var v in vertices) Shone(v); }
            foreach (int i in indices) file.Write(i);
            file.Flush(); File.WriteAllBytes(Path.Combine(to, part.Name + ".mesh"), stream.ToArray()); bytes += stream.Length;
            parts.Add(new { name = part.Name, zone = part.Zone.ToString(), mat = part.Mat.ToString(), own = part.Own ?? "", corners = vertices.Count, triangles = indices.Count / 3, pivot = V(pivot) });
        }
        var places = model.Places.Select(p => new { p.name, at = V(p.at), towards = V(p.towards), size = new { x = p.size.X, y = p.size.Y, z = p.size.Z, w = p.size.W } }).ToArray();
        File.WriteAllText(Path.Combine(to, "arena.json"), JsonSerializer.Serialize(new { mirror = new { pixels = room.Pixels, from = V(room.From), min = V(room.Min), max = V(room.Max) }, zones, parts, places, glyphs = model.Glyphs.Select(g => new { letter = g.letter.ToString(), left = g.uv.X, bottom = g.uv.Y, right = g.uv.Z, top = g.uv.W, g.lead, g.drop, g.width, g.height, g.advance }) }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"{parts.Count} meshes, {model.Parts.Values.Sum(p => p.Indices.Count / 3)} triangles, {bytes / 1e6:0.0} MB");
        foreach (var (zone, map) in maps) Console.WriteLine($"  {zone}: light {map.Width} x {map.Height}, {model.Parts.Values.Where(p => p.Zone == zone).Sum(p => p.Indices.Count / 3)} triangles");
    }

    static object V(Vector3 v) => new { x = v.X, y = v.Y, z = v.Z };
    static byte Byte(float v) => (byte)Math.Clamp(v * 255f + 0.5f, 0f, 255f);
    static void Signed(BinaryWriter file, Vector4 v) { for (int i = 0; i < 4; i++) file.Write((sbyte)Math.Clamp(MathF.Round(v[i] * 127f), -127f, 127f)); }

    /// <summary>Corners that are the same become one, with the average of their light.</summary>
    static (List<Vertex>, List<int>) Weld(Model model, Part part, int width, int height)
    {
        var charts = part.ChartOf;
        var seen = new Dictionary<(int, int, int, int, int, int, int, int, int, int), int>();
        var made = new List<Vertex>(); var count = new List<int>(); var where = new int[part.Vertices.Count];
        for (int i = 0; i < part.Vertices.Count; i++)
        {
            var v = part.Vertices[i]; int at = -1;
            int R(float f, float k) => (int)MathF.Round(f * k);
            // Around something round the texture's direction turns with it: those that go nearly the same way become one, with their mean
            for (int turn = 0; turn < 8; turn++)
            {
                var key = (R(v.P.X, 4000f), R(v.P.Y, 4000f), R(v.P.Z, 4000f), R(v.N.X, 60f) * 1000 + R(v.N.Y, 60f), R(v.N.Z, 60f), R(v.Uv.X, 2000f), R(v.Uv.Y, 2000f), turn * 2 + (v.T.W > 0f ? 1 : 0), HashCode.Combine(v.Tint), charts[i]);
                if (seen.TryGetValue(key, out at))
                {
                    var old = made[at]; Vector3 one = new(old.T.X, old.T.Y, old.T.Z), two = new(v.T.X, v.T.Y, v.T.Z); if (Vector3.Dot(Vector3.Normalize(one), two) < 0.5f) continue;
                    old.Light += v.Light; old.T = new Vector4(one + two, old.T.W); made[at] = old; count[at]++; break;
                }
                at = made.Count; seen[key] = at;
                if (charts[i] < 0) v.Uv1 = new Vector2(2f / width, 2f / height);     // the white spot
                else
                {
                    var chart = model.Charts[charts[i]];
                    float x = v.Uv1.X * chart.W, y = v.Uv1.Y * chart.H;
                    x = Math.Clamp(x, -1f, chart.W + 1f); y = Math.Clamp(y, -1f, chart.H + 1f);
                    v.Uv1 = chart.Turned ? new Vector2((chart.X + y) / width, (chart.Y + x) / height) : new Vector2((chart.X + x) / width, (chart.Y + y) / height);
                    v.Light = Vector3.One;
                }
                made.Add(v); count.Add(1); break;
            }
            where[i] = at;
        }
        for (int i = 0; i < made.Count; i++) { var v = made[i]; v.Light /= count[i]; if (count[i] > 1) { var along = new Vector3(v.T.X, v.T.Y, v.T.Z); along -= v.N * Vector3.Dot(v.N, along); v.T = new Vector4(along.LengthSquared() > 1e-10f ? Vector3.Normalize(along) : Vector3.Normalize(new Vector3(v.T.X, v.T.Y, v.T.Z)), v.T.W); } made[i] = v; }
        var kept = new List<int>(part.Indices.Count);
        for (int i = 0; i < part.Indices.Count; i += 3)
        {
            int a = where[part.Indices[i]], b = where[part.Indices[i + 1]], c = where[part.Indices[i + 2]];
            if (a != b && a != c && b != c || part.Mat == Mat.Halo) { kept.Add(a); kept.Add(b); kept.Add(c); }
        }
        return (made, kept);
    }

    /// <summary>Longest first, each into the lowest gap along a skyline. Returns the height used.</summary>
    static int Pack(List<Chart> charts, int size)
    {
        var line = new int[size]; for (int i = 0; i < 6; i++) line[i] = 6;     // the white spot, in the corner
        foreach (var chart in charts.OrderByDescending(c => Math.Max(c.W, c.H)))
        {
            int Try(int w, int h, out int bx)
            {
                w += 2 * Border; int best = int.MaxValue; bx = -1;
                if (w > size) return best;
                for (int x = 0; x + w <= size; x += 2) { int top = 0; for (int k = x; k < x + w; k++) if (line[k] > top) { top = line[k]; if (top >= best) break; } if (top < best) { best = top; bx = x; } }
                return best;
            }
            int a = Try(chart.W, chart.H, out int ax), b = Try(chart.H, chart.W, out int bx2);
            long costA = a == int.MaxValue ? long.MaxValue : a + chart.H, costB = b == int.MaxValue ? long.MaxValue : b + chart.W;
            chart.Turned = costB < costA;
            int x0 = chart.Turned ? bx2 : ax, y0 = chart.Turned ? b : a, w2 = chart.Turned ? chart.H : chart.W, h2 = chart.Turned ? chart.W : chart.H;
            if (x0 < 0) throw new InvalidOperationException($"{chart.Name} ({chart.W} x {chart.H}) does not fit the light map");
            chart.X = x0 + Border; chart.Y = y0 + Border;
            for (int k = x0; k < x0 + w2 + 2 * Border; k++) line[k] = y0 + h2 + 2 * Border;
        }
        return Math.Max(16, (line.Max() + 3) / 4 * 4);
    }

    static void Light(List<Chart> charts, string to, Zone zone, Map map)
    {
        int width = map.Width, height = map.Height;
        var light = new Half[width * height * 4]; var toward = new byte[width * height * 4];
        for (int i = 0; i < width * height; i++) { light[i * 4 + 3] = (Half)1f; toward[i * 4] = toward[i * 4 + 1] = toward[i * 4 + 2] = 128; toward[i * 4 + 3] = 255; }
        for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) for (int k = 0; k < 4; k++) light[(y * width + x) * 4 + k] = (Half)1f;
        Parallel.ForEach(charts, chart =>
        {
            int w = chart.Turned ? chart.H : chart.W, h = chart.Turned ? chart.W : chart.H;
            for (int y = -Border; y < h + Border; y++)
            for (int x = -Border; x < w + Border; x++)
            {
                int cx = Math.Clamp(chart.Turned ? y : x, 0, chart.W - 1), cy = Math.Clamp(chart.Turned ? x : y, 0, chart.H - 1), from = cy * chart.W + cx;
                int px = chart.X + x, py = chart.Y + y;
                if (px < 0 || py < 0 || px >= width || py >= height) continue;
                int i = (py * width + px) * 4;
                var l = chart.Light[from]; var d = chart.Toward[from] / MathF.Max(1e-5f, Baker.Luma(l));
                if (d.Length() > 1f) d = Vector3.Normalize(d);
                light[i] = (Half)l.X; light[i + 1] = (Half)l.Y; light[i + 2] = (Half)l.Z;
                toward[i] = Byte(d.X * 0.5f + 0.5f); toward[i + 1] = Byte(d.Y * 0.5f + 0.5f); toward[i + 2] = Byte(d.Z * 0.5f + 0.5f);
            }
        });
        File.WriteAllBytes(Path.Combine(to, $"light-{zone}.bin"), MemoryMarshal.AsBytes(light.AsSpan()).ToArray());
        File.WriteAllBytes(Path.Combine(to, $"toward-{zone}.bin"), toward);
        var img = new Img(width, height); for (int i = 0; i < width * height; i++) img.P[(height - 1 - i / width) * width + i % width] = new Vector4((float)light[i * 4], (float)light[i * 4 + 1], (float)light[i * 4 + 2], 1f);
        img.Save(Path.Combine(to, $"light-{zone}.png"));
    }

    /// <summary>Without the big lamps: the shaders work out where those are mirrored.</summary>
    static void Cube(Baker baker, string to, Room room)
    {
        int n = room.Pixels;
        var data = new Half[6 * n * n * 4];
        Parallel.For(0, 6 * n, line =>
        {
            int face = line / n, y = line % n;
            for (int x = 0; x < n; x++)
            {
                var sum = Vector3.Zero;
                for (int s = 0; s < 4; s++)
                {
                    float u = (x + 0.25f + 0.5f * (s & 1)) / n * 2f - 1f, v = (y + 0.25f + 0.5f * (s >> 1)) / n * 2f - 1f;
                    var d = face switch { 0 => new Vector3(1f, -v, -u), 1 => new Vector3(-1f, -v, u), 2 => new Vector3(u, 1f, v), 3 => new Vector3(u, -1f, -v), 4 => new Vector3(u, -v, 1f), _ => new Vector3(-u, -v, -1f) };
                    sum += Vector3.Min(baker.Look(room.From, Vector3.Normalize(d), false), new Vector3(12f));
                }
                int i = (line * n + x) * 4; sum /= 4f;
                data[i] = (Half)sum.X; data[i + 1] = (Half)sum.Y; data[i + 2] = (Half)sum.Z; data[i + 3] = (Half)1f;
            }
        });
        File.WriteAllBytes(Path.Combine(to, "mirror.bin"), MemoryMarshal.AsBytes(data.AsSpan()).ToArray());
    }
}
