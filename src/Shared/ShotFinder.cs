using System;
using System.Collections.Generic;
using System.Linq;

namespace Curling
{
    /// <summary>How to throw a stone: its speed at the hog line, the spot on the far tee line it is thrown at, and the turn of the handle.</summary>
    internal struct Shot
    {
        public double Speed;
        /// <summary>To the thrower's right of the tee.</summary>
        public double Aim;
        public int Handle;
        /// <summary>Where it would come to rest, from the button: across to the thrower's right, and along.</summary>
        public double Across, Along;
        public double Worth;
    }

    /// <summary>
    /// What a bot throws. It tries draws and guards to all kinds of places and hits on every stone that is in
    /// the way, by playing each of them out on ice like ours, and keeps the one it likes the outcome of most.
    /// The best few are tried again a little off, since a bot doesn't throw perfectly either.
    /// </summary>
    internal sealed class ShotFinder
    {
        /// <summary>From where the stone starts at the hack to the far tee line.</summary>
        public const double FullLength = Plan.Hack - Plan.StoneFromHack + Plan.Tee;
        private const double FromHog = Plan.Hog + Plan.Tee;
        private const double Dt = 0.02;
        private const int Finalists = 10;

        private struct Lying
        {
            public double X, Z;
            public int Team;
        }

        private readonly List<Lying> lying = new List<Lying>();
        private readonly List<Shot> tries = new List<Shot>();
        private readonly List<Shot> tried = new List<Shot>();
        private readonly int sheet, from, team, left;
        private readonly bool guarded;
        private int next;
        private bool finals;

        public Shot Best { get; private set; }
        public int Tried { get; private set; }

        /// <param name="left">Stones that are still to come after this one, from both teams.</param>
        /// <param name="guarded">Whether the other team's guards may not be taken out yet.</param>
        public ShotFinder(IEnumerable<(double X, double Z, int Team)> stones, int sheet, int from, int team, int left, bool guarded)
        {
            this.sheet = sheet;
            this.from = from;
            this.team = team;
            this.left = left;
            this.guarded = guarded;
            foreach (var s in stones) lying.Add(new Lying { X = s.X, Z = s.Z, Team = s.Team });
            Propose();
        }

        /// <summary>Goes on looking for that many shots. True when it has made up its mind.</summary>
        public bool Think(int shots)
        {
            for (int i = 0; i < shots; i++)
            {
                if (next < tries.Count)
                {
                    var shot = tries[next++];
                    shot.Worth = finals ? Steady(shot) : Play(ref shot);
                    tried.Add(shot);
                    continue;
                }
                if (finals)
                {
                    Best = tried.OrderByDescending(s => s.Worth).First();
                    return true;
                }
                finals = true;
                next = 0;
                tries.Clear();
                tries.AddRange(tried.OrderByDescending(s => s.Worth).Take(Finalists));
                tried.Clear();
            }
            return false;
        }

        // ---- which ones to try ----

        private void Propose()
        {
            foreach (int handle in new[] { -1, 1 })
            {
                foreach (double along in new[] { -6.5, -5.0, -3.6, -1.6, -0.6, 0.0, 0.6 })
                    foreach (double across in new[] { -2.2, -1.2, -0.6, 0.0, 0.6, 1.2, 2.2 })
                        tries.Add(To(across, along, Ice.SpeedFor(FromHog + along), handle));
                foreach (var stone in lying)
                {
                    double across = Across(stone.X), along = Along(stone.Z);
                    foreach (double speed in new[] { 7.2, 8.8 })
                        foreach (double off in new[] { -0.22, 0.0, 0.22 })
                            tries.Add(To(across + off, along, speed, handle));
                    // Just enough to nudge it, or to stop behind it.
                    if (stone.Team == team) tries.Add(To(across, along, Ice.SpeedFor(FromHog + along + 1.5), handle));
                }
            }
        }

        /// <summary>The shot that goes over a spot at that speed.</summary>
        private static Shot To(double across, double along, double speed, int handle)
        {
            double aim = (across - handle * Ice.CurlOver(speed, FromHog + along)) * FullLength / (FullLength + along);
            return new Shot { Speed = speed, Aim = Math.Max(-3.8, Math.Min(3.8, aim)), Handle = handle };
        }

        private double Across(double x) => (x - Plan.Centre(sheet)) * -from;
        private double Along(double z) => -from * z - Plan.Tee;

        // ---- playing them out ----

        /// <summary>A stone at the hog line with that shot in it.</summary>
        public static Disc Launch(Shot shot, int sheet, int from)
        {
            double x = shot.Aim * -from, z = -from * FullLength, length = Math.Sqrt(x * x + z * z);
            x /= length;
            z /= length;
            double slid = (Plan.Hack - Plan.StoneFromHack - Plan.Hog) / Math.Abs(z);
            return new Disc
            {
                X = Plan.Centre(sheet) + x * slid, Z = from * (double)Plan.Hog,
                SpeedX = x * shot.Speed, SpeedZ = z * shot.Speed, Spin = shot.Handle * 1.55,
            };
        }

        /// <summary>The average of the shot itself and what happens when it comes out a little wrong.</summary>
        private double Steady(Shot shot)
        {
            double worth = shot.Worth * 2;
            foreach (var (speed, aim) in new[] { (1.007, 0.0), (0.993, 0.0), (1.0, 0.09), (1.0, -0.09) })
            {
                var off = shot;
                off.Speed *= speed;
                off.Aim += aim;
                worth += Play(ref off);
            }
            return worth / 6;
        }

        private double Play(ref Shot shot)
        {
            Tried++;
            var ice = new Ice();
            foreach (var stone in lying) ice.Discs.Add(new Disc { X = stone.X, Z = stone.Z });
            var thrown = Launch(shot, sheet, from);
            ice.Discs.Add(thrown);
            for (int i = 0; i < 3000 && ice.AnyMoving; i++)
            {
                ice.Step(Dt);
                foreach (var disc in ice.Discs)
                    if (!disc.Out && disc.IsMoving && (Rules.IsOverSideLine(Across(disc.X)) || Rules.IsPastBackLine(Along(disc.Z)))) disc.Out = true;
            }
            shot.Across = Across(thrown.X);
            shot.Along = Along(thrown.Z);
            if (!thrown.HasHit && Rules.IsShort(shot.Along)) thrown.Out = true;
            if (guarded)
                for (int i = 0; i < lying.Count; i++)
                    if (ice.Discs[i].Out && lying[i].Team != team && Rules.IsGuard(Across(lying[i].X), Along(lying[i].Z))) return -50;
            return Like(ice);
        }

        /// <summary>How good a house looks for the team that just threw.</summary>
        private double Like(Ice ice)
        {
            var stones = new List<Rules.Lying>();
            for (int i = 0; i < ice.Discs.Count; i++)
                if (!ice.Discs[i].Out) stones.Add(new Rules.Lying(i < lying.Count ? lying[i].Team : team, Across(ice.Discs[i].X), Along(ice.Discs[i].Z)));
            var (side, points) = Rules.Count(stones);
            double worth = points * (side == team ? 10 : -10);
            if (left == 0) return worth;
            // Not over yet: stones near the button and guards in front of it are worth something as well.
            foreach (var stone in stones)
            {
                double value = 0;
                if (Rules.IsInHouse(stone.Across, stone.Along)) value = 4 - stone.FromButton;
                else if (Rules.IsGuard(stone.Across, stone.Along) && Math.Abs(stone.Across) < 1.6) value = Math.Min(left, 4) * 0.6;
                worth += stone.Team == team ? value : -value;
            }
            return worth;
        }
    }
}
