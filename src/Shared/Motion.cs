using System;
using System.Collections.Generic;

namespace Curling
{
    /// <summary>Where a stone is at one moment, how it moves, and how fast it turns.</summary>
    internal struct Motion
    {
        public double X, Z, SpeedX, SpeedZ, Spin;

        public Disc ToDisc() => new Disc { X = X, Z = Z, SpeedX = SpeedX, SpeedZ = SpeedZ, Spin = Spin };
    }

    /// <summary>
    /// How a stone moves, worked out from where it was a moment ago. The game tells everybody where it is a hundred
    /// times a second, right to two millimetres. How fast it is it only says again once that has changed by 5 cm/s,
    /// and in a draw that much is most of a metre at the far end of the sheet.
    /// </summary>
    internal static class Track
    {
        private const double Shortest = 0.03, Dt = 0.02;
        /// <summary>The speed the game says is never further off than this.</summary>
        private const double Slack = 0.055;
        private const int Tries = 3;

        /// <summary>Now, by what was seen of it.</summary>
        /// <param name="seen">The newest one last.</param>
        /// <param name="over">Seconds to look back. More is steadier, and slower to follow somebody who pushes the stone.</param>
        /// <param name="swept">How well it is being swept.</param>
        public static Motion Now(IReadOnlyList<(double Time, Motion At)> seen, double over, double swept)
        {
            int last = seen.Count - 1, first = last;
            var (time, now) = seen[last];
            if (now.SpeedX == 0 && now.SpeedZ == 0) return now;
            while (first > 0 && time - seen[first - 1].Time <= over && !IsBroken(seen[first - 1], seen[first])) first--;
            var (began, start) = seen[first];
            double seconds = time - began;
            if (seconds < Shortest) return now;

            // It left there just as fast as it had to so that this ice brought it here.
            var ice = new Ice();
            var disc = new Disc();
            ice.Discs.Add(disc);
            int steps = (int)Math.Ceiling(seconds / Dt);
            double speedX = (now.X - start.X) / seconds, speedZ = (now.Z - start.Z) / seconds;
            for (int i = 0; i < Tries; i++)
            {
                (disc.X, disc.Z, disc.SpeedX, disc.SpeedZ, disc.Spin, disc.Swept) = (start.X, start.Z, speedX, speedZ, now.Spin, swept);
                for (int k = 0; k < steps; k++) ice.Step(seconds / steps);
                speedX += (now.X - disc.X) / seconds;
                speedZ += (now.Z - disc.Z) / seconds;
            }
            now.SpeedX = Math.Max(now.SpeedX - Slack, Math.Min(now.SpeedX + Slack, disc.SpeedX));
            now.SpeedZ = Math.Max(now.SpeedZ - Slack, Math.Min(now.SpeedZ + Slack, disc.SpeedZ));
            return now;
        }

        /// <summary>
        /// Something happened to it in between: it hit another one, was let go (it is a step of the physics behind
        /// while it is in a hand), or was put somewhere else.
        /// </summary>
        private static bool IsBroken((double Time, Motion At) a, (double Time, Motion At) b)
        {
            double seconds = Math.Max(0.01, b.Time - a.Time);
            double faster = Length(b.At.SpeedX - a.At.SpeedX, b.At.SpeedZ - a.At.SpeedZ);
            double off = Length(b.At.X - a.At.X - (a.At.SpeedX + b.At.SpeedX) * 0.5 * seconds, b.At.Z - a.At.Z - (a.At.SpeedZ + b.At.SpeedZ) * 0.5 * seconds);
            return faster > 0.1 + 15 * seconds || off > 0.012 + 0.1 * seconds;
        }

        private static double Length(double x, double z) => Math.Sqrt(x * x + z * z);
    }
}
