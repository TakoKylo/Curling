using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>How the end stands at this moment, from the stones as they lie in the house.</summary>
    internal static class Scoring
    {
        private static readonly HashSet<ulong> counting = new HashSet<ulong>();

        /// <summary>Who has the stone closest to the button. None when the house is empty.</summary>
        public static PlayerTeam Team { get; private set; }
        public static int Points { get; private set; }

        public static bool Counts(ulong stone) => counting.Contains(stone);

        /// <summary>From the middle of the sheet to the thrower's right, and past the tee line, for stones thrown from that end.</summary>
        public static Vector2 InHouse(Vector3 at, int sheet, int from) => new Vector2((at.x - Plan.Centre(sheet)) * -from, -from * at.z - Plan.Tee);

        public static void Tick()
        {
            counting.Clear();
            Team = PlayerTeam.None;
            Points = 0;
            var state = Wire.State;
            if (!state.Match) return;
            var lying = StoneView.All.Where(s => s.Info.Sheet == state.Sheet && !s.Info.Out && !IsHeld(s.Info.Id)).Select(s =>
            {
                var at = InHouse(s.Position, state.Sheet, state.From);
                return (Stone: s, Lies: new Rules.Lying((int)s.Info.Team, at.x, at.y));
            }).ToList();
            var (team, points) = Rules.Count(lying.Select(l => l.Lies));
            if (points == 0) return;
            Team = (PlayerTeam)team;
            Points = points;
            foreach (var l in lying.OrderBy(l => l.Lies.FromButton).Take(points)) counting.Add(l.Stone.Info.Id);
        }

        public static bool IsHeld(ulong stone)
        {
            foreach (var t in Wire.State.Throws)
                if (t.Stone == stone) return true;
            return false;
        }

        /// <summary>When an end is counted the stones that are worth something light up, but never so much that their colour is lost.</summary>
        public static float Shine(StoneView stone) =>
            Wire.State.Match && Wire.State.Stage == Stage.Counted && Counts(stone.Info.Id) ? 0.3f + 0.25f * Mathf.Sin(Time.time * 5f) : 0f;
    }
}
