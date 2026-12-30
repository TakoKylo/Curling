using System;
using System.Collections.Generic;

namespace Curling
{
    /// <summary>
    /// A stone on the ice as the physics see it: a disc. Turning clockwise seen from above is positive, which
    /// is the way Unity counts a yaw and the way that makes a stone curl to the right.
    /// </summary>
    internal sealed class Disc
    {
        public double X, Z, SpeedX, SpeedZ;
        public double Angle, Spin;
        /// <summary>How well the ice in front of it is being swept, 0 to 1.</summary>
        public double Swept;
        /// <summary>In somebody's hand: it is where they put it, and nothing pushes it.</summary>
        public bool Held;
        /// <summary>Out of play. It still slides, but goes past the others.</summary>
        public bool Out;
        /// <summary>It has touched another stone since it was let go.</summary>
        public bool HasHit;

        public double Speed => Math.Sqrt(SpeedX * SpeedX + SpeedZ * SpeedZ);
        public bool IsMoving => SpeedX != 0 || SpeedZ != 0;

        public void Stop() => SpeedX = SpeedZ = Spin = 0;
    }

    /// <summary>
    /// How stones slide, curl and knock into each other. Made for this and not left to the game's physics, which
    /// know nothing of curling and which other mods change.
    ///
    /// Friction gets stronger as a stone slows down, as on real pebbled ice, and part of it pulls sideways, to
    /// the side the handle turns to. That makes the path bend most at the end. Sweeping takes away some of both:
    /// a swept stone goes further and straighter, but never faster.
    /// </summary>
    internal sealed class Ice
    {
        // A draw from the hog line to the tee leaves at 5.8 m/s and takes 15 seconds.
        private const double Friction = 0.4606, Slower = 0.25;
        private const double SlowestForFriction = 0.03;
        /// <summary>The part of the friction that pulls to the side: about 2.4 m over a whole draw.</summary>
        private const double Curl = 0.109;
        /// <summary>What perfect sweeping takes off the friction, and off the curl on top of that.</summary>
        private const double SweptFriction = 0.17, SweptCurl = 0.5;

        /// <summary>Granite on granite: how much of the speed comes back, and how much the rims rub.</summary>
        private const double Bounce = 0.84, Rub = 0.12;
        private const double Carpet = 9.0;
        private const double Bumper = 0.12;

        private const double Radius = Plan.StoneRadius;

        public readonly List<Disc> Discs = new List<Disc>();

        /// <summary>Stones that wait at the ends of the sheets. They stand close together, so nothing that slides into them moves them much, and here not at all.</summary>
        public readonly List<(double X, double Z)> Waiting = new List<(double, double)>();

        /// <summary>Two stones, and how fast they came together.</summary>
        public event Action<Disc, Disc, double> Knocked;

        /// <summary>A stone ran into the foam at the end of the ice, that fast.</summary>
        public event Action<Disc, double> Bumped;

        /// <summary>And into one of those that wait there.</summary>
        public event Action<Disc, double> HitWaiting;

        public bool AnyMoving
        {
            get
            {
                foreach (var disc in Discs) if (disc.IsMoving && !disc.Held) return true;
                return false;
            }
        }

        // ---- what a speed is worth ----

        public static double SlowingAt(double speed, double swept = 0) =>
            Friction * Math.Pow(Math.Max(speed, SlowestForFriction), -Slower) * (1 - SweptFriction * swept);

        /// <summary>How far a stone gets on its own.</summary>
        public static double Reach(double speed) => Math.Pow(speed, 2 + Slower) / ((2 + Slower) * Friction);

        /// <summary>The speed it needs to get that far.</summary>
        public static double SpeedFor(double distance) => distance <= 0 ? 0 : Math.Pow((2 + Slower) * Friction * distance, 1 / (2 + Slower));

        public static double SecondsFor(double speed) => Math.Pow(speed, 1 + Slower) / ((1 + Slower) * Friction);

        /// <summary>How far to the side a stone has gone that nobody sweeps, after that much of its way or all of it.</summary>
        public static double CurlOver(double speed, double distance = double.MaxValue)
        {
            const double p = 2 + Slower;
            double start = Math.Pow(speed, p), now = start - p * Friction * Math.Min(distance, Reach(speed));
            if (now <= 1e-6) return Curl / Friction * start / (p * p);
            return Curl / Friction * ((start - now) / (p * p) - now * Math.Log(start / now) / (p * p));
        }

        // ---- moving on ----

        public void Step(double dt)
        {
            foreach (var disc in Discs)
                if (!disc.Held && disc.IsMoving) Slide(disc, dt);

            double left = dt;
            for (int knocks = 0; knocks < 32 && left > 0; knocks++)
            {
                double first = left;
                Disc a = null, b = null;
                for (int i = 0; i < Discs.Count; i++)
                    for (int j = i + 1; j < Discs.Count; j++)
                    {
                        double at = MeetAfter(Discs[i], Discs[j], first);
                        if (at >= first) continue;
                        first = at;
                        a = Discs[i];
                        b = Discs[j];
                    }
                Advance(first);
                left -= first;
                if (a == null) break;
                Knock(a, b);
            }
            // More knocks at once than that: go on without looking.
            if (left > 0) Advance(left);
            foreach (var disc in Discs)
                if (!disc.Held)
                {
                    if (disc.IsMoving && Waiting.Count > 0 && Math.Abs(disc.Z) > Plan.Hack) AtTheWaiting(disc);
                    AtTheEnd(disc);
                }
        }

        private static void Slide(Disc disc, double dt)
        {
            double speed = disc.Speed;
            bool onIce = Math.Abs(disc.X - Plan.Centre(Plan.SheetAt(disc.X))) <= Plan.HalfSheet;
            double slowing = onIce ? SlowingAt(speed, disc.Swept) : Carpet;
            double next = speed - slowing * dt;
            if (next <= 0)
            {
                disc.Stop();
                return;
            }
            double x = disc.SpeedX / speed, z = disc.SpeedZ / speed;
            if (onIce)
            {
                // A handle that hardly turns doesn't hold a line, and a fast one doesn't curl any more than a slow one.
                double side = Math.Max(-1, Math.Min(1, disc.Spin / 0.25));
                double turn = side * Curl * (1 - SweptCurl * disc.Swept) * slowing * dt / speed;
                double sin = Math.Sin(turn), cos = Math.Cos(turn);
                (x, z) = (x * cos + z * sin, z * cos - x * sin);
            }
            disc.SpeedX = x * next;
            disc.SpeedZ = z * next;
            // It turns slower along with it, but not in step: at the end it still turns a little.
            disc.Spin *= Math.Pow(next / speed, 0.4);
        }

        private void Advance(double dt)
        {
            foreach (var disc in Discs)
            {
                if (disc.Held) continue;
                disc.X += disc.SpeedX * dt;
                disc.Z += disc.SpeedZ * dt;
                disc.Angle += disc.Spin * dt;
            }
        }

        /// <summary>When two stones touch, or the limit if that is not before it.</summary>
        private static double MeetAfter(Disc a, Disc b, double limit)
        {
            if (a.Held || b.Held || a.Out || b.Out || !a.IsMoving && !b.IsMoving) return limit;
            double x = b.X - a.X, z = b.Z - a.Z, vx = b.SpeedX - a.SpeedX, vz = b.SpeedZ - a.SpeedZ;
            double closing = x * vx + z * vz;
            if (closing >= 0) return limit;
            double gap = x * x + z * z - 4 * Radius * Radius;
            if (gap <= 0) return 0;
            double speed = vx * vx + vz * vz, root = closing * closing - speed * gap;
            if (root < 0) return limit;
            double at = (-closing - Math.Sqrt(root)) / speed;
            return at < limit ? Math.Max(at, 0) : limit;
        }

        private void Knock(Disc a, Disc b)
        {
            double x = b.X - a.X, z = b.Z - a.Z, apart = Math.Sqrt(x * x + z * z);
            if (apart < 1e-6) { x = 1; z = 0; apart = 1; }
            x /= apart;
            z /= apart;
            double closing = (a.SpeedX - b.SpeedX) * x + (a.SpeedZ - b.SpeedZ) * z;
            if (closing <= 0) return;

            double push = (1 + Bounce) / 2 * closing;
            // Along the rims, the way a clockwise turn moves the rim of the first one. Equal discs: a push there of
            // 1 changes how they slide past each other by 6, of which 2 is the discs and 4 is their turning.
            double tx = z, tz = -x;
            double sliding = (a.SpeedX - b.SpeedX) * tx + (a.SpeedZ - b.SpeedZ) * tz + Radius * (a.Spin + b.Spin);
            double rub = Math.Max(-Rub * push, Math.Min(Rub * push, sliding / 6));

            a.SpeedX -= push * x + rub * tx;
            a.SpeedZ -= push * z + rub * tz;
            b.SpeedX += push * x + rub * tx;
            b.SpeedZ += push * z + rub * tz;
            a.Spin -= 2 * rub / Radius;
            b.Spin -= 2 * rub / Radius;
            a.HasHit = b.HasHit = true;
            Knocked?.Invoke(a, b, closing);
        }

        private void AtTheWaiting(Disc disc)
        {
            foreach (var (x, z) in Waiting)
            {
                double dx = disc.X - x, dz = disc.Z - z, apart = Math.Sqrt(dx * dx + dz * dz);
                if (apart >= 2 * Radius || apart < 1e-6) continue;
                dx /= apart;
                dz /= apart;
                disc.X = x + dx * 2 * Radius;
                disc.Z = z + dz * 2 * Radius;
                double into = -(disc.SpeedX * dx + disc.SpeedZ * dz);
                if (into <= 0) continue;
                // What is left goes along the one it hit, and a little back.
                disc.SpeedX = (disc.SpeedX + into * dx) * 0.8 + into * 0.2 * dx;
                disc.SpeedZ = (disc.SpeedZ + into * dz) * 0.8 + into * 0.2 * dz;
                if (disc.Speed < 0.05) disc.Stop();
                HitWaiting?.Invoke(disc, into);
            }
        }

        private void AtTheEnd(Disc disc)
        {
            double edge = Plan.End - Radius;
            if (Math.Abs(disc.Z) <= edge) return;
            double side = Math.Sign(disc.Z), into = disc.SpeedZ * side;
            disc.Z = side * edge;
            if (into <= 0) return;
            disc.SpeedZ *= -Bumper;
            disc.SpeedX *= 0.4;
            if (Math.Abs(disc.SpeedZ) < 0.05) disc.SpeedZ = 0;
            Bumped?.Invoke(disc, into);
        }
    }
}
