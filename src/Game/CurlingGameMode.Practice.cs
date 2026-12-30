using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Warmup: anybody can throw from any hack. Kneeling down at one, with the key the game slides with, takes a
    /// stone, and doing it again puts it away.
    /// </summary>
    public sealed partial class CurlingGameMode
    {
        /// <summary>How close to a hack you have to be.</summary>
        internal const float HackReach = 1.9f;
        private const float OutFor = 1.5f;

        private readonly System.Collections.Generic.HashSet<Player> kneeling = new System.Collections.Generic.HashSet<Player>();

        /// <summary>The nearest hack somebody can reach from where they are.</summary>
        internal static bool TryGetHack(Vector3 at, out int sheet, out int from)
        {
            sheet = Plan.SheetAt(at.x);
            from = at.z > 0f ? 1 : -1;
            var hack = new Vector2(Plan.Centre(sheet), from * Plan.Hack);
            return (new Vector2(at.x, at.z) - hack).sqrMagnitude <= HackReach * HackReach;
        }

        private void TickPractice()
        {
            kneeling.RemoveWhere(p => !p);
            foreach (var body in PlayerRegistry.GetPlayerBodies())
            {
                var player = body ? body.Player : null;
                if (!IsSomebody(player)) continue;
                bool down = player.PlayerInput.SlideInput.ServerValue;
                if (!down)
                {
                    kneeling.Remove(player);
                    continue;
                }
                if (!kneeling.Add(player)) continue;
                var delivery = deliveries.FirstOrDefault(d => d.Player == player);
                if (delivery != null)
                {
                    if (delivery.Stage == DeliveryStage.InHack) PutAway(delivery);
                }
                else if (TryGetHack(body.transform.position, out int sheet, out int side) && !deliveries.Any(d => d.Sheet == sheet && d.From == side && d.Slid < 3f))
                    TakeStone(player, sheet, side);
            }

            // Whoever left, or got a new body somewhere else.
            foreach (var delivery in deliveries.ToList())
                if (!delivery.Player || !delivery.Player.IsCharacterSpawned) PutAway(delivery);

            foreach (var stone in stones.All.Where(s => s.Disc.Out && !s.Disc.IsMoving && Time.time - s.Since > OutFor).ToList()) stones.Remove(stone);
        }

        private Delivery TakeStone(Player player, int sheet, int side)
        {
            while (true)
            {
                var lying = stones.All.Where(s => s.Sheet == sheet && !s.Disc.Held).ToList();
                if (lying.Count < Mathf.Max(1, Config.practiceStones)) break;
                stones.Remove(lying.OrderBy(s => s.Disc.IsMoving).ThenBy(s => s.Since).First());
            }
            var team = PlayerUtils.IsPlayingTeam(player.Team) ? player.Team : PlayerTeam.Blue;
            var stone = stones.Add(team, 1, player, sheet, side, Delivery.Start(sheet, side), 0f);
            if (stone == null) return null;
            var delivery = new Delivery(player, sheet, side, stone);
            deliveries.Add(delivery);
            stateDirty = true;
            return delivery;
        }

        private void PutAway(Delivery delivery)
        {
            delivery.Cancel();
            deliveries.Remove(delivery);
            stones.Remove(delivery.Stone);
            stateDirty = true;
        }
    }
}
