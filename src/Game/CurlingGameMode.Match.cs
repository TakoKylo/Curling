using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>The match: whose stone it is, what becomes of it, and the count at the end.</summary>
    public sealed partial class CurlingGameMode
    {
        /// <summary>How long everything has to lie still before it is judged, and the pause after that.</summary>
        private const float StillFor = 0.35f, Rest = 1.6f;

        /// <summary>The order people throw in, by the names of the hockey positions they took: lead, second, third, fifth and skip.</summary>
        private static readonly string[] Order = { "C", "LW", "RW", "RD", "LD", "G" };

        private readonly List<sbyte> score = new List<sbyte>();
        private readonly Dictionary<PlayerTeam, int> used = new Dictionary<PlayerTeam, int> { [PlayerTeam.Blue] = 0, [PlayerTeam.Red] = 0 };
        /// <summary>Stones a team has thrown in this match, to go round its players.</summary>
        private readonly Dictionary<PlayerTeam, int> turns = new Dictionary<PlayerTeam, int> { [PlayerTeam.Blue] = 0, [PlayerTeam.Red] = 0 };
        /// <summary>Where the others lay before this stone was thrown.</summary>
        private readonly List<(Stone Stone, double X, double Z, double Angle)> before = new List<(Stone, double, double, double)>();

        private Stage stage;
        private Stone current;
        private int from = 1;
        private PlayerTeam hammer;
        private float until;

        private int PerTeam => Mathf.Clamp(Config.stonesPerTeam, 1, 8);
        private int GuardedStones => Config.guardedStones >= 0 ? Config.guardedStones : Mathf.RoundToInt(PerTeam * 5f / 8f);
        private int matchSheet => string.IsNullOrEmpty(Config.sheet) ? 1 : Mathf.Clamp(char.ToUpperInvariant(Config.sheet[0]) - 'A', 0, Plan.Sheets - 1);

        private static PlayerTeam Other(PlayerTeam team) => team == PlayerTeam.Blue ? PlayerTeam.Red : PlayerTeam.Blue;

        private void ResetMatch()
        {
            StopDeliveries();
            stones?.Clear();
            sweeping.Clear();
            tallies.Clear();
            score.Clear();
            before.Clear();
            foreach (var team in Teams) used[team] = turns[team] = 0;
            stage = Stage.None;
            current = null;
            from = 1;
            hammer = PlayerTeam.None;
            stateDirty = true;
        }

        private void PrepareEnd()
        {
            stones.Clear();
            foreach (var team in Teams) used[team] = 0;
            before.Clear();
            stage = Stage.None;
            current = null;
            if (hammer == PlayerTeam.None)
            {
                hammer = Random.value < 0.5f ? PlayerTeam.Blue : PlayerTeam.Red;
                Announce(new GameEvent { What = Happening.HammerDrawn, Team = hammer }, $"{TeamName(hammer)} drew the hammer: the last stone of the first end");
            }
            MoveStartsToEnd();
            stateDirty = true;
        }

        // ---- one stone ----

        private void NextStone()
        {
            current = null;
            while (used[PlayerTeam.Blue] + used[PlayerTeam.Red] < 2 * PerTeam)
            {
                var team = (used[PlayerTeam.Blue] + used[PlayerTeam.Red]) % 2 == 0 ? Other(hammer) : hammer;
                var thrower = NextThrower(team);
                used[team]++;
                if (thrower && StartThrow(thrower, team)) return;
                turns[team]++;
            }
            CountEnd();
        }

        private Player NextThrower(PlayerTeam team)
        {
            var players = Fielded(team).Where(p => p.IsCharacterSpawned).OrderBy(p => Seat(p.PlayerPosition)).ThenBy(p => p.NetworkObjectId).ToList();
            if (players.Count == 0) return null;
            int each = Mathf.CeilToInt((float)PerTeam / players.Count);
            return players[turns[team] / each % players.Count];
        }

        private static int Seat(PlayerPosition position)
        {
            int seat = position ? System.Array.IndexOf(Order, position.Name) : -1;
            return seat < 0 ? Order.Length : seat;
        }

        private bool StartThrow(Player thrower, PlayerTeam team)
        {
            before.Clear();
            foreach (var s in stones.All) before.Add((s, s.Disc.X, s.Disc.Z, s.Disc.Angle));

            var at = Delivery.Start(matchSheet, from);
            var (position, rotation) = Delivery.BodyBehind(at, Vector3.back * from, thrower.Handedness);
            // From the other end of the sheet in one go, like after a face-off.
            thrower.Server_SpawnCharacter(position, rotation, thrower.Role);
            var stone = stones.Add(team, used[team], thrower, matchSheet, from, at, 0f);
            if (stone == null) return false;
            current = stone;
            deliveries.Add(new Delivery(thrower, matchSheet, from, stone));
            stage = Stage.Delivering;
            GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.Play]);
            GameManager.Server_StartTicking();
            stateDirty = true;
            var others = Wire.WithoutMod();
            if (others.Contains(thrower.OwnerClientId))
                ChatManager.Server_SendChatMessage("Your stone. Aim with the mouse, A/D choose the curl, W pushes off, S slows down, jump lets go.", Colors.Info, thrower.OwnerClientId);
            return true;
        }

        private void OnReleased(Delivery delivery)
        {
            var tally = TallyOf(delivery.Player);
            tally.Thrown++;
            ShowTally(delivery.Player);
            if (GameManager.Phase != GamePhase.Play || delivery.Stone != current) return;
            turns[delivery.Stone.Team]++;
            stage = Stage.Running;
            // It isn't the thrower's time any more.
            GameManager.Server_StopTicking();
        }

        private void TickMatch()
        {
            switch (stage)
            {
                case Stage.Delivering:
                    // They left, or changed teams. The stone goes to whoever is next.
                    if (deliveries.Count == 0 || !deliveries[0].Player || deliveries[0].Player.Team != current?.Team || !deliveries[0].Player.IsCharacterSpawned)
                    {
                        StopDeliveries();
                        if (current != null)
                        {
                            used[current.Team]--;
                            stones.Remove(current);
                        }
                        NextStone();
                    }
                    break;
                case Stage.Running:
                    if (!stones.Ice.AnyMoving && stones.All.All(s => Time.time - s.Since >= StillFor)) Judge();
                    break;
                case Stage.Resting:
                    if (Time.time >= until) NextStone();
                    break;
            }
        }

        /// <summary>The clock for a delivery ran out, or a moderator skips.</summary>
        protected override void HandlePlayTimedOut()
        {
            GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.Play]);
            if (stage != Stage.Delivering || deliveries.Count == 0 || deliveries[0].Stage != DeliveryStage.InHack) return;
            var delivery = deliveries[0];
            StopDeliveries();
            turns[delivery.Stone.Team]++;
            Announce(new GameEvent { What = Happening.TimeUp, Subject = Id(delivery.Player), Team = delivery.Stone.Team },
                $"{PlayerUtils.GetColoredUsername(delivery.Player)} took too long and loses the stone");
            stones.Remove(delivery.Stone);
            RestFor(Rest);
        }

        private void RestFor(float seconds)
        {
            GameManager.Server_StopTicking();
            stage = Stage.Resting;
            until = Time.time + seconds;
            stateDirty = true;
        }

        private void Judge()
        {
            var stone = current;
            int which = used[PlayerTeam.Blue] + used[PlayerTeam.Red];
            if (stone != null)
            {
                if (!stone.Disc.Out && !stone.Disc.HasHit && Rules.IsShort(stone.Along))
                {
                    TakeOutOfPlay(stone);
                    Announce(new GameEvent { What = Happening.TooShort, Subject = Id(stone.Thrower), Team = stone.Team, A = stone.Id },
                        $"{TeamName(stone.Team)}'s stone didn't get to the hog line and is out");
                }
                if (which <= GuardedStones && before.Any(b => b.Stone.Team != stone.Team && b.Stone.Disc.Out && WasGuard(b)))
                {
                    foreach (var b in before)
                    {
                        b.Stone.Disc.X = b.X;
                        b.Stone.Disc.Z = b.Z;
                        b.Stone.Disc.Angle = b.Angle;
                        b.Stone.Disc.Out = false;
                        b.Stone.Disc.Stop();
                    }
                    TakeOutOfPlay(stone);
                    Announce(new GameEvent { What = Happening.GuardPutBack, Subject = Id(stone.Thrower), Team = stone.Team, Amount = GuardedStones },
                        $"No guards may be taken out before stone {GuardedStones + 1}. Everything is put back, and {TeamName(stone.Team)}'s stone is out");
                }
            }
            foreach (var gone in stones.All.Where(s => s.Disc.Out).ToList()) stones.Remove(gone);
            RestFor(Rest);
        }

        private bool WasGuard((Stone Stone, double X, double Z, double Angle) lay) =>
            Rules.IsGuard((lay.X - Plan.Centre(matchSheet)) * -from, -from * lay.Z - Plan.Tee);

        // ---- the count ----

        private void CountEnd()
        {
            stage = Stage.Counted;
            var (side, points) = Rules.Count(stones.All.Select(s => new Rules.Lying((int)s.Team, s.Across, s.Along)));
            var team = (PlayerTeam)side;
            score.Add((sbyte)(points == 0 ? 0 : team == PlayerTeam.Blue ? points : -points));
            stateDirty = true;
            if (points == 0)
            {
                Broadcast($"A blank end. {TeamName(hammer)} keeps the hammer");
                Announce(new GameEvent { What = Happening.BlankEnd, Team = hammer });
                GameManager.Server_SetGameState(GamePhase.Intermission, Config.phaseDurationMap[GamePhase.Intermission]);
                return;
            }

            foreach (var stone in stones.All.OrderBy(s => new Rules.Lying(0, s.Across, s.Along).FromButton).Take(points))
                if (stone.Thrower)
                {
                    TallyOf(stone.Thrower).Counted++;
                    ShowTally(stone.Thrower);
                }
            // Whoever scored gives the last stone away.
            hammer = Other(team);
            if (team == PlayerTeam.Blue)
                GameManager.Server_SetGameState(GamePhase.BlueScore, Config.phaseDurationMap[GamePhase.BlueScore], blueScore: GameManager.BlueScore + points);
            else
                GameManager.Server_SetGameState(GamePhase.RedScore, Config.phaseDurationMap[GamePhase.RedScore], redScore: GameManager.RedScore + points);
            UpdateGameResult();
            Broadcast($"{TeamName(team)} scores {points}. {Score(PlayerTeam.Blue)} - {Score(PlayerTeam.Red)}");
            Announce(new GameEvent { What = Happening.EndScored, Team = team, Amount = points });
        }

        private void NextEnd()
        {
            bool over = GameManager.Period >= Config.ends;
            if (over && GameManager.BlueScore != GameManager.RedScore)
            {
                EndGame();
                return;
            }
            if (over)
            {
                Broadcast("It is a draw, so there is an extra end");
                Announce(new GameEvent { What = Happening.ExtraEnd, Team = hammer });
            }
            from = -from;
            GameManager.Server_SetGameState(GamePhase.FaceOff, Config.phaseDurationMap[GamePhase.FaceOff], GameManager.Period + 1, isOvertime: over);
        }

        private void CheckTeams()
        {
            if (!GameplayUtils.IsGameInProgress(GameManager.Phase)) return;
            var gone = Teams.Where(t => PlayerRegistry.CountPlayersByTeam(t) == 0).ToList();
            if (gone.Count == 0) return;
            Broadcast($"{string.Join(" and ", gone.Select(TeamName))} {(gone.Count > 1 ? "have" : "has")} nobody left. Back to practice.");
            StartGame();
        }

        // ---- where everyone starts ----

        /// <summary>For a match: the sweepers beside the sheet at the hog line of the end that throws, the skip in the house at the other end.</summary>
        private void MoveStartsToEnd()
        {
            float centre = Plan.Centre(matchSheet);
            foreach (var position in hockeyStarts.Keys)
            {
                if (!position) continue;
                int side = position.Team == PlayerTeam.Blue ? 1 : -1, seat = Seat(position);
                if (position.Name == "LD")
                    Put(position, new Vector3(centre + side * 1.3f, 0f, -from * (Plan.Back + 1.2f)), from);
                else
                    Put(position, new Vector3(centre + side * (Plan.HalfSheet + Plan.Gap / 2f), 0f, from * (Plan.Hog + 1.2f + 1.9f * seat)), -from);
            }
        }

        /// <summary>For practice: everyone at a hack of their own, blue at one end and red at the other.</summary>
        private void MoveStartsToHacks()
        {
            foreach (var position in hockeyStarts.Keys)
            {
                if (!position) continue;
                int side = position.Team == PlayerTeam.Blue ? 1 : -1, seat = Seat(position);
                float x = seat < Plan.Sheets ? Plan.Centre((seat + 1) % Plan.Sheets) + 1.5f : seat == Plan.Sheets ? Plan.Pitch / 2f - 1f : -Plan.Pitch / 2f + 1f;
                Put(position, new Vector3(x, 0f, side * (Plan.Hack + 0.8f)), -side);
            }
        }

        private static void Put(PlayerPosition position, Vector3 at, int facing) =>
            position.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.forward * facing));
    }
}
