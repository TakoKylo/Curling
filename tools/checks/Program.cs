using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Curling
{
    internal static class Program
    {
        private const double Dt = 0.01;
        private static int failed;

        private static int Main()
        {
            Draws();
            Sweeping();
            Takeouts();
            Energy();
            Counting();
            Finding();
            Speed();
            Guessing();
            Tracking();
            Console.WriteLine(failed == 0 ? "all good" : failed + " FAILED");
            return failed;
        }

        private static void Check(string what, bool ok, string value)
        {
            if (!ok) failed++;
            Console.WriteLine($"{(ok ? "ok    " : "FAILED")} {what}: {value}");
        }

        /// <summary>A stone let go at the hog line of the +z side, on its way to -z.</summary>
        private static Disc Throw(Ice ice, double speed, int handle, double aim = 0, double swept = 0)
        {
            double x = Plan.Centre(1), length = Plan.Hog + Plan.Tee, far = Math.Sqrt(length * length + aim * aim);
            var disc = new Disc { X = x, Z = Plan.Hog, SpeedX = speed * aim / far, SpeedZ = -speed * length / far, Spin = handle * 1.5, Swept = swept };
            ice.Discs.Add(disc);
            return disc;
        }

        private static double Run(Ice ice, Action<double> each = null)
        {
            double time = 0;
            while (ice.AnyMoving && time < 120)
            {
                ice.Step(Dt);
                time += Dt;
                each?.Invoke(time);
            }
            return time;
        }

        private static void Draws()
        {
            double length = Plan.Hog + Plan.Tee, speed = Ice.SpeedFor(length);
            foreach (int handle in new[] { 1, -1 })
            {
                var ice = new Ice();
                var stone = Throw(ice, speed, handle);
                double time = Run(ice), gone = Plan.Hog - stone.Z, curl = stone.X - Plan.Centre(1);
                Check("a draw reaches the tee", Math.Abs(gone - length) < 0.35, $"{speed:F2} m/s, {gone:F2} of {length:F2} m in {time:F1} s, turned {stone.Angle / 2 / Math.PI:F1} times");
                // On its way to -z, the thrower's right is -x.
                Check("it curls to the side it turns to", -curl * handle > 1.8 && -curl * handle < 3.2, $"handle {handle}: {-curl:F2} m to the thrower's right, said {Ice.CurlOver(speed):F2}");
            }
            foreach (double hard in new[] { 5.0, 6.0, 7.0, 8.0, 9.0, 10.0 })
                Console.WriteLine($"       {hard:F0} m/s: reaches {Ice.Reach(hard):F1} m, {Ice.Reach(hard) - length:F1} past the tee, {Ice.SecondsFor(hard):F1} s, curls {Ice.CurlOver(hard):F2} m if it gets there");
            foreach (double wrong in new[] { -0.1, 0.1 })
                Console.WriteLine($"       {wrong:+0.0;-0.0} m/s on a draw: {Ice.Reach(speed + wrong) - length:F2} m");
        }

        private static void Sweeping()
        {
            double speed = Ice.SpeedFor(Plan.Hog + Plan.Tee), before = 0, beforeX = 0;
            foreach (double swept in new[] { 0.0, 0.62, 0.86, 1.0 })
            {
                var ice = new Ice();
                var stone = Throw(ice, speed, 1, 0, swept);
                double fastest = 0;
                Run(ice, _ => fastest = Math.Max(fastest, stone.Speed));
                if (swept == 0) { before = stone.Z; beforeX = stone.X; }
                else Check($"swept {swept:F2} all the way", before - stone.Z > 2 && before - stone.Z < 13 && fastest <= speed, $"{before - stone.Z:F1} m further, {Math.Abs(stone.X - beforeX):F2} m straighter, never over {fastest:F2} m/s");
            }
        }

        private static void Takeouts()
        {
            foreach (double off in new[] { 0.0, 0.12, 0.25, 0.4 })
            {
                var ice = new Ice();
                double knock = 0;
                ice.Knocked += (a, b, how) => knock = how;
                var target = new Disc { X = Plan.Centre(1), Z = -Plan.Tee };
                ice.Discs.Add(target);
                var stone = Throw(ice, 9, 0);
                stone.X += off;
                stone.Spin = 0;
                Run(ice);
                Check($"a takeout {off:F2} m off centre", target.HasHit && Rules.IsPastBackLine(-target.Z - Plan.Tee), $"met at {knock:F1} m/s, shooter stays at {stone.X - Plan.Centre(1):F2}, {-stone.Z - Plan.Tee:F2}, the other goes to {target.X - Plan.Centre(1):F2}, {-target.Z - Plan.Tee:F2}");
            }
        }

        private static void Energy()
        {
            var random = new Random(4);
            double worst = 0, overlap = 0;
            for (int round = 0; round < 300; round++)
            {
                var ice = new Ice();
                double last = double.MaxValue;
                for (int i = 0; i < 16; i++)
                {
                    var disc = new Disc { X = Plan.Centre(2) + random.NextDouble() * 5 - 2.5, Z = -Plan.Tee + random.NextDouble() * 8 - 4, SpeedX = random.NextDouble() * 12 - 6, SpeedZ = random.NextDouble() * 12 - 6, Spin = random.NextDouble() * 6 - 3 };
                    if (ice.Discs.All(d => Apart(d, disc) > 2 * Plan.StoneRadius)) ice.Discs.Add(disc);
                }
                Run(ice, _ =>
                {
                    double energy = ice.Discs.Sum(d => d.Speed * d.Speed / 2 + Plan.StoneRadius * Plan.StoneRadius * d.Spin * d.Spin / 4);
                    worst = Math.Max(worst, energy - last);
                    last = energy;
                    for (int i = 0; i < ice.Discs.Count; i++)
                        for (int j = i + 1; j < ice.Discs.Count; j++) overlap = Math.Max(overlap, 2 * Plan.StoneRadius - Apart(ice.Discs[i], ice.Discs[j]));
                });
            }
            Check("300 crowded houses never gain energy", worst < 1e-6, worst.ToString("E1"));
            Check("and stones don't go into each other", overlap < 0.02, $"{overlap * 1000:F1} mm at most");
        }

        private static double Apart(Disc a, Disc b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        private static void Counting()
        {
            void Is(string what, (int, int) expected, params (int Team, double Across, double Along)[] stones)
            {
                var count = Rules.Count(stones.Select(s => new Rules.Lying(s.Team, s.Across, s.Along)));
                Check(what, count == expected, $"team {count.Team}, {count.Points}");
            }
            Is("an empty house", (0, 0));
            Is("only guards", (0, 0), (2, 0, -5), (3, 1, -4));
            Is("one for the closest", (2, 1), (2, 0, 0.5), (3, 1, 0), (2, 2, 0));
            Is("two closer than their best", (3, 2), (3, 0.2, 0), (3, 0, 1), (2, 1.5, 0), (3, 3, 0));
            Is("a biter counts", (2, 1), (2, 0, Plan.TwelveFoot + Plan.StoneRadius - 0.01));
            Is("one just outside doesn't", (0, 0), (2, 0, Plan.TwelveFoot + Plan.StoneRadius + 0.01));
            Check("a guard is one", Rules.IsGuard(0, -5) && !Rules.IsGuard(0, -3) && !Rules.IsGuard(0, -11.3) && Rules.IsGuard(3.2, -2), "before the house, or beside it in front of the tee line");
        }

        private static void Finding()
        {
            void Find(string what, int left, bool guarded, Func<Shot, bool> right, params (double Across, double Along, int Team)[] stones)
            {
                // Thrown from the +z end, where the thrower's right is -x.
                var watch = Stopwatch.StartNew();
                var finder = new ShotFinder(stones.Select(s => (Plan.Centre(1) - s.Across, -Plan.Tee - s.Along, s.Team)), 1, 1, 2, left, guarded);
                while (!finder.Think(10)) { }
                var best = finder.Best;
                Check("a bot with " + what, right(best), $"{best.Speed:F2} m/s, aim {best.Aim:F2}, handle {best.Handle}, comes to {best.Across:F2}, {best.Along:F2}, worth {best.Worth:F1}, {finder.Tried} tries in {watch.ElapsedMilliseconds} ms");
            }
            Find("the last stone and an empty house draws in", 0, false, s => Math.Sqrt(s.Across * s.Across + s.Along * s.Along) < 3.2);
            Find("the last stone and theirs on the button takes it out or gets closer", 0, false, s => s.Worth > 5, (0, 0.1, 3));
            Find("the last stone and theirs behind a guard comes around it", 0, false, s => s.Worth > 0, (0, 0.6, 3), (0, -5, 3));
            Find("the first stone puts something down", 7, true, s => s.Along > -8 && s.Along < 3);
            Find("a guard in the way that may not go", 5, true, s => s.Worth > -20, (0.1, -5, 3), (0, 0, 3));
        }

        private static void Speed()
        {
            var watch = Stopwatch.StartNew();
            int steps = 0;
            for (int i = 0; i < 20; i++)
            {
                var ice = new Ice();
                for (int k = 0; k < 15; k++) ice.Discs.Add(new Disc { X = Plan.Centre(1) - 2 + k % 5, Z = -Plan.Tee + 2 * (k / 5) - 2 });
                Throw(ice, 8, 1);
                Run(ice, _ => steps++);
            }
            Console.WriteLine($"       {watch.Elapsed.TotalMilliseconds * 1000 / steps:F2} microseconds for a step with 16 stones");
        }

        /// <summary>What players are shown of where a stone will stop is worked out in larger steps. It has to be right all the same.</summary>
        private static void Guessing()
        {
            double worst = 0;
            foreach (double speed in new[] { 4.6, 5.4, 5.76, 6.3, 7.5, 9.5 })
                foreach (double swept in new[] { 0.0, 1.0 })
                {
                    var ends = new List<(double X, double Z)>();
                    foreach (double dt in new[] { Dt, 0.04 })
                    {
                        var ice = new Ice();
                        var stone = Throw(ice, speed, 1, 0, swept);
                        for (double time = 0; ice.AnyMoving && time < 60 && Math.Abs(stone.Z) < Plan.End - 0.5; time += dt) ice.Step(dt);
                        ends.Add((stone.X, stone.Z));
                    }
                    worst = Math.Max(worst, Math.Abs(ends[0].X - ends[1].X));
                    if (Math.Abs(ends[0].Z) < Plan.End - 0.5) worst = Math.Max(worst, Math.Abs(ends[0].Z - ends[1].Z));
                }
            Check("where a stone stops, in steps four times as large", worst < 0.12, $"{worst * 100:F1} cm off at most");
        }

        /// <summary>
        /// The same worked out from no more than the game sends its players: places in steps of 1.5 mm, and a speed
        /// only when it has changed by 5 cm/s.
        /// </summary>
        private static void Tracking()
        {
            double worst = 0, sum = 0, rough = 0, hand = 0;
            int tries = 0;
            foreach (double speed in new[] { 4.9, 5.76, 7.5 })
                foreach (double swept in new[] { 0.0, 0.7 })
                    foreach (int handle in new[] { 1, -1 })
                    {
                        var ice = new Ice();
                        var stone = Throw(ice, speed, handle, 1.3 * handle, swept);
                        var seen = new List<(double Time, Motion At)>();
                        var sent = new Motion { X = 99 };
                        for (int i = 0; ice.AnyMoving && Math.Abs(stone.Z) < Plan.End - 1; i++)
                        {
                            ice.Step(Dt);
                            Send(ref sent, stone);
                            seen.Add((i * Dt, sent));
                            if (seen.Count > 64) seen.RemoveAt(0);
                            if (i < 40 || i % 7 != 0) continue;
                            var (x, z) = Stops(new Motion { X = stone.X, Z = stone.Z, SpeedX = stone.SpeedX, SpeedZ = stone.SpeedZ, Spin = stone.Spin });
                            double Off(Motion from)
                            {
                                var (atX, atZ) = Stops(from);
                                return Math.Sqrt((atX - x) * (atX - x) + (atZ - z) * (atZ - z));
                            }
                            double off = Off(Track.Now(seen, 0.3, swept));
                            worst = Math.Max(worst, off);
                            sum += off;
                            tries++;
                            hand = Math.Max(hand, Off(Track.Now(seen, 0.12, swept)));
                            rough = Math.Max(rough, Off(sent));
                        }
                    }
            Check("where a stone stops, from what the game sends", worst < 0.25 && hand < 0.6, $"{sum / tries * 100:F1} cm off on average and {worst * 100:F0} at most; in hand {hand * 100:F0}, by the speed the game says {rough * 100:F0}");

            // Let go: until then it is seen a step of the physics behind.
            double first = 0;
            foreach (double speed in new[] { 4.9, 5.76, 7.5 })
            {
                var ice = new Ice();
                var stone = Throw(ice, speed, 1, -1.3, 0);
                var seen = new List<(double Time, Motion At)>();
                var sent = new Motion { X = 99 };
                for (int i = 0; i < 80; i++)
                {
                    ice.Step(Dt);
                    var shown = new Disc { X = stone.X, Z = stone.Z, SpeedX = stone.SpeedX, SpeedZ = stone.SpeedZ, Spin = stone.Spin };
                    if (i < 40) (shown.X, shown.Z) = (stone.X - stone.SpeedX * Dt, stone.Z - stone.SpeedZ * Dt);
                    Send(ref sent, shown);
                    seen.Add((i * Dt, sent));
                    if (i < 40) continue;
                    var (_, z) = Stops(new Motion { X = stone.X, Z = stone.Z, SpeedX = stone.SpeedX, SpeedZ = stone.SpeedZ, Spin = stone.Spin });
                    first = Math.Max(first, Math.Abs(Stops(Track.Now(seen, 0.3, 0)).Z - z));
                }
            }
            Check("and right after it was let go", first < 0.8, $"{first * 100:F0} cm off at most");

            // One that is knocked away stops where it stops from the first moment on, and not where it was going before.
            var after = new List<(double Time, Motion At)>();
            var goes = new Motion { X = Plan.Centre(1), SpeedZ = -4, Spin = 1 };
            for (int i = 0; i < 40; i++) { after.Add((i * Dt, goes)); goes.Z += goes.SpeedZ * Dt; }
            goes.SpeedZ = -1;
            for (int i = 40; i < 46; i++) { goes.Z += goes.SpeedZ * Dt; after.Add((i * Dt, goes)); }
            double left = -Track.Now(after, 0.3, 0).SpeedZ;
            Check("and one that has just hit another", Math.Abs(left - 1) < 0.1, $"goes on with {left:F2} of 1 m/s");
        }

        private static void Send(ref Motion sent, Disc stone)
        {
            double Round(double value, double range) => Math.Round((value + range) / (2 * range) * 65535) / 65535 * 2 * range - range;
            void One(ref double last, double value, double range, double least)
            {
                value = Round(value, range);
                if (Math.Abs(value - last) > least) last = value;
            }
            One(ref sent.X, stone.X, 25, 0.002);
            One(ref sent.Z, stone.Z, 50, 0.002);
            One(ref sent.SpeedX, stone.SpeedX, 100, 0.05);
            One(ref sent.SpeedZ, stone.SpeedZ, 100, 0.05);
            One(ref sent.Spin, stone.Spin, 100, 0.1);
        }

        private static (double X, double Z) Stops(Motion from)
        {
            var ice = new Ice();
            var disc = from.ToDisc();
            ice.Discs.Add(disc);
            for (int i = 0; i < 1500 && disc.IsMoving && Math.Abs(disc.Z) < Plan.End - 0.5; i++) ice.Step(0.04);
            return (disc.X, disc.Z);
        }
    }
}
