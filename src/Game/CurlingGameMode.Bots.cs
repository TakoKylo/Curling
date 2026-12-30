using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Bots to play with when there aren't enough people. <c>/test</c> seats you, fills both teams and starts a
    /// match; <c>/bots</c> adds and removes them. The game has a /bots of its own, but only for its developers,
    /// and those bots skate after the puck.
    /// </summary>
    public sealed partial class CurlingGameMode
    {
        private const int TestTeamSize = 2;
        private const string BotsUsage = "Usage: /bots [blue|red] <count>, /bots play, /bots still or /bots clear";

        private bool botsPlay = true;
        private bool keepSeats;

        protected override void RegisterChatCommands()
        {
            base.RegisterChatCommands();
            ChatCommands.Remove("/bots");
            ChatCommands.Add(new ChatCommand(new[] { "/bots" }, "[blue|red] <count> | play | still | clear",
                "Add bots, make them play or stand still, or remove them", RunBots, PlayerPermission.Moderator, 1));
            ChatCommands.Add(new ChatCommand(new[] { "/test" }, "[players per team]",
                "Fill both teams with bots and start a match now", RunTest, PlayerPermission.Moderator));
            ChatCommands.Add(new ChatCommand(new[] { "/clear" }, "", "Take the stones off the ice in practice", RunClear, PlayerPermission.Moderator));
        }

        private void RunClear(Player player, string[] args)
        {
            if (IsMatchPhase(GameManager.Phase))
            {
                Server_SendErrorMessage(player, "Not during a match");
                return;
            }
            foreach (var stone in stones.All.Where(s => !s.Disc.Held).ToList()) stones.Remove(stone);
        }

        private void RunBots(Player player, string[] args)
        {
            string what = args[0].ToLowerInvariant();
            if (what == "clear")
            {
                Tell(player, $"Removed {BotManager.Server_DespawnBots()} bots");
                return;
            }
            if (what == "stop") what = "still";
            if (what == "play" || what == "still")
            {
                botsPlay = what == "play";
                TeachBots();
                Tell(player, botsPlay ? "The bots play" : "The bots stand still");
                return;
            }

            PlayerTeam? team = what == "blue" ? PlayerTeam.Blue : what == "red" ? PlayerTeam.Red : (PlayerTeam?)null;
            int count = 1;
            string number = args.ElementAtOrDefault(team.HasValue ? 1 : 0);
            if ((number != null || !team.HasValue) && (!int.TryParse(number, out count) || count < 1))
            {
                Server_SendErrorMessage(player, BotsUsage);
                return;
            }
            int added = 0;
            while (added < count && AddBot(team ?? SmallerTeam())) added++;
            TeachBots();
            Tell(player, $"Added {added} bots" + (added < count ? ", there are no more positions" : ""));
        }

        private void RunTest(Player player, string[] args)
        {
            int size = TestTeamSize;
            if (args.Length > 0 && (!int.TryParse(args[0], out size) || size < 1))
            {
                ChatCommands.SendUsage(player, "/test");
                return;
            }
            if (!TakeSeat(player))
            {
                Server_SendErrorMessage(player, "There is no free position for you. Use /bots clear first");
                return;
            }
            foreach (var team in Teams)
                while (PlayerRegistry.GetPlayers().Count(p => p && p.Team == team && (p.PlayerPosition || !p.IsBot)) < size && AddBot(team)) { }
            TeachBots();

            // Straight to the first end, without choosing positions again.
            keepSeats = true;
            StartGame(GamePhase.FaceOff);
            keepSeats = false;
            Tell(player, "A match with bots. /skip gives up the stone in hand, /warmup goes back to practice, /bots clear removes them");
        }

        /// <summary>Puts a player who isn't playing yet in the first free position of a team, their own if none is given.</summary>
        private bool TakeSeat(Player player, PlayerTeam? wanted = null)
        {
            if (player.PlayerPosition) return true;
            var team = wanted ?? (PlayerUtils.IsPlayingTeam(player.Team) ? player.Team : SmallerTeam());
            var seat = FreeSeats(team).FirstOrDefault();
            if (!seat) return false;
            if (player.Team != team) player.Server_SetGameState(PlayerPhase.PositionSelect, team);
            seat.Server_Claim(player);
            return true;
        }

        private static IEnumerable<PlayerPosition> FreeSeats(PlayerTeam team) =>
            PlayerRegistry.GetPlayerPositions().Where(p => p.Team == team && p.Role == PlayerRole.Attacker && !p.IsClaimed);

        private static PlayerTeam SmallerTeam() =>
            PlayerRegistry.CountPlayersByTeam(PlayerTeam.Red) < PlayerRegistry.CountPlayersByTeam(PlayerTeam.Blue) ? PlayerTeam.Red : PlayerTeam.Blue;

        private bool AddBot(PlayerTeam team)
        {
            // The game would put one in goal once the other positions are taken.
            if (!FreeSeats(team).Any()) return false;
            // Changing the game mode leaves the bots that were there without a position.
            var idle = Bots.FirstOrDefault(b => !b.PlayerPosition);
            return idle ? TakeSeat(idle, team) : BotManager.Server_SpawnBots(1, team) == 1;
        }

        private static IEnumerable<Player> Bots => PlayerRegistry.GetPlayers().Where(p => p && p.IsBot);

        private void TeachBots()
        {
            foreach (var bot in Bots)
                if (bot.TryGetComponent<BotInputDriver>(out var driver)) driver.SetBrain(new CurlerBrain(this, botsPlay));
        }

        // ---- what bots ask ----

        internal Stone Current => current;
        internal int MatchSheet => matchSheet;

        /// <summary>What a bot means to do with the stones it has thrown: how far past the tee they should come to rest.</summary>
        private readonly Dictionary<Stone, double> called = new Dictionary<Stone, double>();

        internal ShotFinder FindShotFor(Delivery delivery)
        {
            bool match = GameManager.Phase == GamePhase.Play;
            int which = used[PlayerTeam.Blue] + used[PlayerTeam.Red];
            return new ShotFinder(stones.All.Where(s => s != delivery.Stone && s.Sheet == delivery.Sheet && !s.Disc.Out && !s.Disc.Held).Select(s => (s.Disc.X, s.Disc.Z, (int)s.Team)),
                delivery.Sheet, delivery.From, (int)delivery.Stone.Team, match ? 2 * PerTeam - which : 4, match && which <= GuardedStones);
        }

        internal void Called(Delivery delivery, Shot shot)
        {
            foreach (var gone in called.Keys.Where(s => !stones.All.Contains(s)).ToList()) called.Remove(gone);
            // Hits are not swept for length.
            called[delivery.Stone] = shot.Speed > 6.6 ? double.MinValue : shot.Along;
            Log.Info($"{delivery.Player.Username} throws {shot.Speed:F2} m/s at {shot.Aim:F2}, handle {shot.Handle}, to end up at {shot.Across:F2}, {shot.Along:F2}");
        }

        /// <summary>How far a stone should get. A person's is helped to the tee line and no further.</summary>
        internal double WantedAlong(Stone stone) => called.TryGetValue(stone, out double along) ? along : 0.0;

        /// <summary>
        /// A new game makes everyone choose a position again, which a bot never does, so it would sit out
        /// for good and leave its team empty.
        /// </summary>
        private Dictionary<Player, PlayerPosition> SeatsToKeep() =>
            PlayerRegistry.GetPlayers().Where(p => p && p.PlayerPosition && (p.IsBot || keepSeats)).ToDictionary(p => p, p => p.PlayerPosition);

        /// <summary>Once the last person has left there is nobody to play for.</summary>
        private static void SendBotsHome(Player left)
        {
            if (left.IsBot || PlayerRegistry.GetPlayers().Any(p => p && p != left && !p.IsBot)) return;
            Runner.NextFrame(() => BotManager.Server_DespawnBots());
        }
    }
}
