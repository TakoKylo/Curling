using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Server: who is sweeping what, and how well. What counts is how fast the broom goes back and forth on the
    /// ice in front of a stone. Skating along with the broom held still does nothing.
    /// </summary>
    internal sealed class Sweeping
    {
        /// <summary>How far ahead of the middle of the stone a broom still helps, and how far beside its path.</summary>
        private const float Ahead = 2.1f, Behind = 0.1f, Beside = Plan.StoneRadius + 0.5f;
        private const float HighestBroom = 0.3f;
        /// <summary>Broom speeds, against the sweeper's own: from here it does something, and at this it is perfect.</summary>
        private const float SlowStroke = 1.2f, FullStroke = 4.2f;
        /// <summary>A broom stops at the end of every stroke, and that is not a pause.</summary>
        private const float Fade = 0.45f;

        /// <summary>What the best sweeper of a stone is worth, and the second one on top of that. Any more get in each other's way.</summary>
        private const float First = 0.68f, Second = 0.32f;

        private readonly Dictionary<(Player, Stone), float> efforts = new Dictionary<(Player, Stone), float>();
        private readonly List<(Player, Stone)> done = new List<(Player, Stone)>();

        /// <summary>For the checks: how well somebody sweeps a stone at this moment.</summary>
        public float EffortOf(Player player, Stone stone) => efforts.TryGetValue((player, stone), out float effort) ? effort : 0f;

        public void Clear() => efforts.Clear();

        /// <param name="maySweep">Whether this player may sweep that stone where it is now.</param>
        public void Step(IReadOnlyList<Stone> stones, IEnumerable<PlayerBody> bodies, System.Func<Player, Stone, bool> maySweep, float deltaTime)
        {
            foreach (var key in efforts.Keys.ToList())
            {
                float left = efforts[key] - deltaTime / Fade;
                if (left > 0f && key.Item1 && key.Item2.Disc.IsMoving) efforts[key] = left;
                else efforts.Remove(key);
            }

            foreach (var stone in stones)
            {
                stone.Disc.Swept = 0;
                if (!stone.Disc.IsMoving || stone.Disc.Held || stone.Disc.Out) continue;
                foreach (var body in bodies)
                {
                    var player = body ? body.Player : null;
                    if (!player || player.IsReplay || !player.Stick || !maySweep(player, stone)) continue;
                    float effort = Effort(body, player.Stick, stone);
                    if (effort > EffortOf(player, stone)) efforts[(player, stone)] = effort;
                }
                float best = 0f, next = 0f;
                foreach (var effort in efforts)
                {
                    if (effort.Key.Item2 != stone) continue;
                    if (effort.Value > best) (best, next) = (effort.Value, best);
                    else next = Mathf.Max(next, effort.Value);
                }
                stone.Disc.Swept = best * First + next * Second;
            }
        }

        private static float Effort(PlayerBody body, Stick stick, Stone stone)
        {
            var broom = stick.BladeHandlePosition;
            if (broom.y > HighestBroom) return 0f;
            var way = new Vector3((float)stone.Disc.SpeedX, 0f, (float)stone.Disc.SpeedZ).normalized;
            var from = broom - stone.Position;
            from.y = 0f;
            float ahead = Vector3.Dot(from, way);
            if (ahead < -Behind || ahead > Ahead || (from - way * ahead).magnitude > Beside) return 0f;
            var stroke = stick.Rigidbody.GetPointVelocity(broom) - body.Rigidbody.linearVelocity;
            stroke.y = 0f;
            return Mathf.InverseLerp(SlowStroke, FullStroke, stroke.magnitude);
        }
    }
}
