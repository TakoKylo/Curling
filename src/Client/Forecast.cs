using System;
using System.Collections.Generic;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Where the stone everybody looks at is going, and where it will stop. From the hack that is a draw to the
    /// tee, as nobody knows yet how hard it will be. While sliding it is what happens if it is let go now. Once it
    /// runs it is worked out from how it runs, for when nobody sweeps and for when everybody does.
    /// </summary>
    internal static class Forecast
    {
        /// <summary>Seconds between two of them. They take turns: the stone left alone, then swept.</summary>
        private const float Every = 0.04f;
        private const double Dt = 0.04, Apart = 0.45;
        private const int MostSteps = 1200;

        /// <summary>The speed at the hog line that gets a stone nobody sweeps to the tee.</summary>
        public static readonly double Draw = Ice.SpeedFor(Plan.Hog + Plan.Tee);

        private static readonly Ice ice = new Ice();
        private static readonly List<Vector3> way = new List<Vector3>(), making = new List<Vector3>();
        private static float next;
        private static bool swept;
        private static StoneView of;
        private static DeliveryStage? stage;

        public static bool IsOn { get; private set; }

        /// <summary>Its way from here if nobody sweeps, a point about every half metre. It ends at another stone if there is one in the way.</summary>
        public static IReadOnlyList<Vector3> Way => way;

        public static Vector3 End { get; private set; }

        /// <summary>Where it gets with the best of sweeping.</summary>
        public static Vector3 SweptEnd { get; private set; }

        public static bool Hits { get; private set; }

        /// <summary>How fast it will be, or was, at the hog line of the end it is thrown from.</summary>
        public static double AtHogLine { get; private set; }

        public static void Clear()
        {
            IsOn = false;
            of = null;
            way.Clear();
        }

        public static void Tick()
        {
            if (!Turn.Stone || Turn.Runs && Turn.Stone.Info.Out)
            {
                Clear();
                return;
            }
            var now = Turn.Throw?.Stage;
            bool fresh = of != Turn.Stone || stage != now;
            of = Turn.Stone;
            stage = now;
            if (!fresh && Time.time < next) return;
            next = Time.time + Every;
            if (fresh) swept = true;
            swept = !swept;
            var disc = Now();
            if (!swept)
            {
                AtHogLine = SpeedAtHogLine(disc);
                making.Clear();
                Hits = Play(disc, making);
                way.Clear();
                way.AddRange(making);
                End = At(disc);
                if (fresh) SweptEnd = End;
                IsOn = true;
            }
            else
            {
                disc.Swept = 1;
                Play(disc, null);
                SweptEnd = At(disc);
            }
        }

        private static Vector3 At(Disc disc) => new Vector3((float)disc.X, 0f, (float)disc.Z);

        /// <summary>The stone as it is, or as it would be let go of.</summary>
        private static Disc Now()
        {
            var delivery = Turn.Throw;
            if (delivery is ThrowInfo t && t.Stage == DeliveryStage.InHack)
                return ShotFinder.Launch(new Shot { Speed = Draw, Aim = Turn.Aim, Handle = t.Handle }, t.Sheet, t.From);
            var stone = Turn.Stone;
            var moves = stone.Velocity;
            return new Disc
            {
                X = stone.Position.x, Z = stone.Position.z, SpeedX = moves.x, SpeedZ = moves.z,
                Spin = delivery is ThrowInfo held ? held.Handle * Delivery.HandleSpin : stone.Spin,
            };
        }

        /// <summary>Lets it run until it stops, leaves the ice or hits something.</summary>
        private static bool Play(Disc disc, List<Vector3> track)
        {
            ice.Discs.Clear();
            ice.Discs.Add(disc);
            double x = disc.X, z = disc.Z;
            track?.Add(At(disc));
            for (int i = 0; i < MostSteps && disc.IsMoving; i++)
            {
                ice.Step(Dt);
                bool hits = HitsSomething(disc);
                double gone = Math.Abs(disc.X - x) + Math.Abs(disc.Z - z);
                if (track != null && gone > Apart)
                {
                    track.Add(At(disc));
                    x = disc.X;
                    z = disc.Z;
                }
                if (hits) return true;
                if (Math.Abs(disc.Z) > Plan.End - 0.5 || Rules.IsOverSideLine(disc.X - Plan.Centre(Turn.Sheet))) break;
            }
            track?.Add(At(disc));
            return false;
        }

        private static bool HitsSomething(Disc disc)
        {
            const double reach = 4 * Plan.StoneRadius * Plan.StoneRadius;
            foreach (var other in StoneView.All)
            {
                if (other == Turn.Stone || other.Info.Out || other.Info.Sheet != Turn.Sheet) continue;
                double dx = other.Position.x - disc.X, dz = other.Position.z - disc.Z;
                if (dx * dx + dz * dz < reach && dx * disc.SpeedX + dz * disc.SpeedZ > 0) return true;
            }
            return false;
        }

        private static double SpeedAtHogLine(Disc disc)
        {
            // It gets as far as it gets: what is left of that at the hog line, or was.
            double gone = -Turn.From * disc.Z + Plan.Hog;      // past the hog line, or less than 0
            return Ice.SpeedFor(Ice.Reach(disc.Speed) + gone);
        }
    }
}
