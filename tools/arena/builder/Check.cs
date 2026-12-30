using System.Collections.Concurrent;
using System.Numerics;
using Curling;

/// <summary>
/// Looks around from everywhere a player or a spectator can be, and says what is wrong: surfaces seen from behind (the
/// game doesn't draw those, so one would see through them), and holes.
/// </summary>
static class Check
{
    static bool ThroughWindow(Vector3 eye, Vector3 d) { var at = eye + d * (((d.X > 0f ? Plan.HangarX : -Plan.HangarX) - eye.X) / d.X); return at.Y > Hall.PaneLow && at.Y < Hall.PaneHigh && Hall.Panes.Any(p => at.Z > p.from && at.Z < p.to); }

    public static int Run(Model model, int eyes)
    {
        var parts = model.Parts.Values.Where(p => p.Zone == Zone.Hall && !p.IsRough && p.Mat is not (Mat.Glass or Mat.Letters or Mat.Halo or Mat.Frozen)).ToArray();
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>(); var of = new List<int>(); var made = new List<int>();
        for (int k = 0; k < parts.Length; k++) for (int i = 0; i < parts[k].Indices.Count; i += 3) { a.Add(parts[k].Vertices[parts[k].Indices[i]].P); b.Add(parts[k].Vertices[parts[k].Indices[i + 1]].P); c.Add(parts[k].Vertices[parts[k].Indices[i + 2]].P); of.Add(k); made.Add(parts[k].Made[i / 3]); }
        string Line(int hit) => (made[hit] < 0 ? "?" : model.Lines[made[hit]]) + " " + parts[of[hit]].Name; var rays = new Rays(a.ToArray(), b.ToArray(), c.ToArray());
        // Of two sheets back to back in one place the game draws the one that faces you
        int Look(Vector3 eye, Vector3 d, out float far, out bool behind)
        {
            far = 400f; behind = false; int hit = rays.Hit(eye, d, ref far, out _, out _); if (hit < 0 || Vector3.Dot(Vector3.Cross(b[hit] - a[hit], c[hit] - a[hit]), d) <= 0f) return hit;
            float to = far + 0.002f; int front = rays.Hit(eye, d, ref to, out _, out _, false, true); if (front >= 0) { far = to; return front; } behind = true; return hit;
        }
        Vector3 Way(int n, int k, int seed) { float up = 2f * Model.Random(n * 7 + seed, 10 + 2 * k) - 1f, turn = Model.Random(n * 7 + seed, 11 + 2 * k) * MathF.Tau, r = MathF.Sqrt(1f - up * up); return new(r * MathF.Cos(turn), up, r * MathF.Sin(turn)); }
        var found = new ConcurrentDictionary<(string what, string part, int x, int y, int z), (int times, Vector3 from, Vector3 at)>(); int looks = 0;
        Parallel.For(0, eyes, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) }, n =>
        {
            float R(int k) => Model.Random(n * 7 + 1, k); bool playing = n % 3 != 0; float x = (2f * R(1) - 1f) * (playing ? Plan.WallX - 0.2f : Plan.HangarX - 1.2f), z = (2f * R(2) - 1f) * (playing ? Plan.WallZ - 0.2f : Plan.HangarZ - 0.6f);
            float y = playing ? 0.15f + R(3) * 2.6f : 0.4f + R(3) * 11f; if (y > Plan.Ridge - MathF.Abs(x) * (Plan.Ridge - Plan.Eaves) / Plan.HangarX - 0.4f) return; var eye = new Vector3(x, y, z);
            // Not where it touches something, and not inside of things
            int behind = 0; float nearest = 9f; for (int k = 0; k < 64; k++) { int hit = Look(eye, Way(n, k, 3), out float far, out bool back); if (hit < 0) continue; nearest = MathF.Min(nearest, far); if (back) behind++; } if (nearest < 0.25f || behind > 24) return;
            for (int k = 0; k < 256; k++)
            {
                var d = Way(n, k, 1); int hit = Look(eye, d, out float far, out bool back); Interlocked.Increment(ref looks); if (hit >= 0 && !back || hit < 0 && ThroughWindow(eye, d)) continue; var at = eye + d * (hit < 0 ? 3f : far);
                found.AddOrUpdate((hit < 0 ? "hole" : "from behind", hit < 0 ? "nothing" : Line(hit), (int)MathF.Round(at.X / 3f), (int)MathF.Round(at.Y / 3f), (int)MathF.Round(at.Z / 3f)), (1, eye, at), (_, was) => (was.times + 1, was.from, was.at));
            }
        });
        Console.WriteLine($"{looks} looks at {a.Count} triangles: {found.Values.Sum(f => f.times)} wrong, in {found.Count} places");
        foreach (var group in found.GroupBy(f => (f.Key.what, f.Key.part)).OrderByDescending(g => g.Sum(f => f.Value.times)).Take(40)) { var f = group.OrderByDescending(f => f.Value.times).First().Value; Console.WriteLine($"{group.Sum(g => g.Value.times),6} {group.Key.what}: {group.Key.part}, at {f.at.X:0.00},{f.at.Y:0.00},{f.at.Z:0.00} seen from {f.from.X:0.0},{f.from.Y:0.0},{f.from.Z:0.0}"); }
        return found.Count;
    }
}
