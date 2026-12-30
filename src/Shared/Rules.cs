using System;
using System.Collections.Generic;
using System.Linq;

namespace Curling
{
    /// <summary>Which stones count, and where a stone may be. Places are measured from the middle of the house that is thrown at, along the way the stones come.</summary>
    internal static class Rules
    {
        /// <summary>A stone at rest: across, along (past the tee is positive), and whose it is.</summary>
        public readonly struct Lying
        {
            public readonly int Team;
            public readonly double Across, Along;

            public Lying(int team, double across, double along)
            {
                Team = team;
                Across = across;
                Along = along;
            }

            public double FromButton => Math.Sqrt(Across * Across + Along * Along);
        }

        /// <summary>Touching the outer ring is enough.</summary>
        public static bool IsInHouse(double across, double along) =>
            across * across + along * along <= (Plan.TwelveFoot + Plan.StoneRadius) * (Plan.TwelveFoot + Plan.StoneRadius);

        /// <summary>Between the hog line and the tee line and not in the house: a guard.</summary>
        public static bool IsGuard(double across, double along) =>
            along > Plan.Hog - Plan.Tee && along + Plan.StoneRadius < 0 && !IsInHouse(across, along);

        public static bool IsOverSideLine(double across) => Math.Abs(across) > Plan.HalfSheet - Plan.StoneRadius;

        /// <summary>All of it is past the back line.</summary>
        public static bool IsPastBackLine(double along) => along > Plan.Back - Plan.Tee + Plan.StoneRadius;

        /// <summary>Not all of it is over the hog line.</summary>
        public static bool IsShort(double along) => along < Plan.Hog - Plan.Tee + Plan.StoneRadius;

        /// <summary>Who has the stone closest to the button, and how many of theirs are closer than the other team's best. No points if the house is empty.</summary>
        public static (int Team, int Points) Count(IEnumerable<Lying> stones)
        {
            var inHouse = stones.Where(s => IsInHouse(s.Across, s.Along)).OrderBy(s => s.FromButton).ToList();
            if (inHouse.Count == 0) return (0, 0);
            int team = inHouse[0].Team;
            return (team, inHouse.TakeWhile(s => s.Team == team).Count());
        }
    }
}
