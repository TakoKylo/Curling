using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Curling as one of the game's own modes, running on the server.
    ///
    /// In warmup everyone can throw stones on all four sheets. A match is played on one of them: the teams take
    /// turns throwing stones at the house at the other end, and when all are thrown the team with the stone
    /// closest to the button gets a point for each of theirs that is closer than the other team's best. That is
    /// an end. The next one goes back the other way, and whoever scored throws first in it, so that the other
    /// team has the last stone: the hammer.
    ///
    /// Ends use the game's own phases: FaceOff (everyone takes their places), Play (all stones of the end, with
    /// the clock for each delivery), BlueScore/RedScore (the end was won) or Intermission (nobody scored). The
    /// period number is the end, and overtime is an extra one.
    /// </summary>
    public sealed partial class CurlingGameMode : PublicGameMode<CurlingConfig>
    {
        public const string ModeName = "curling";

        // How often the start of an end is put off for a team with nobody in position, before giving up.
        private const int MaxStartsWaited = 5;

        private static readonly PlayerTeam[] Teams = { PlayerTeam.Blue, PlayerTeam.Red };

        private readonly EventListener listener = new EventListener();
        private readonly Dictionary<PlayerPosition, (Vector3 Position, Quaternion Rotation)> hockeyStarts = new Dictionary<PlayerPosition, (Vector3, Quaternion)>();
        private readonly List<Delivery> deliveries = new List<Delivery>();
        private readonly HashSet<Player> jumped = new HashSet<Player>();
        private readonly Sweeping sweeping = new Sweeping();

        private Stones stones;
        private bool stateDirty;
        private int startsWaited;

        public CurlingGameMode()
            : base("./curling_game_mode_config.json", "--curlingGameModeConfigPath", "--curlingGameModeConfig", "PUCK_CURLING_GAME_MODE_CONFIG")
        {
        }

        // The game's backend records matches as hockey.
        protected override bool CanCreateMatch => false;
        protected override bool HasWarmupPucks => false;

        internal Stones OnIce => stones;
        internal IReadOnlyList<Delivery> Deliveries => deliveries;
        internal Sweeping Sweeps => sweeping;

        // ---- lifecycle ----

        // The first thing Initialize does that has both the level and the config, and still before warmup starts.
        protected override void HandleConfigLoaded()
        {
            base.HandleConfigLoaded();
            stones = new Stones();
            stones.Knocked += OnKnocked;
            stones.Bumped += (stone, speed) => Wire.Publish(new GameEvent { What = Happening.Bump, A = stone.Id, Amount = speed, Where = stone.Position });
            stones.HitWaiting += (stone, speed) => Wire.Publish(new GameEvent { What = Happening.Knock, A = stone.Id, Amount = speed, Where = stone.Position });
            stones.Changed += () => stateDirty = true;
            foreach (var position in PlayerRegistry.GetPlayerPositions())
                if (PlayerUtils.IsPlayingTeam(position.Team)) hockeyStarts[position] = (position.transform.localPosition, position.transform.localRotation);
            Hall.Use(this, Level);
            listener.Subscribe<PlayerBodySpawned>(message => Shoes.PutOn(message.PlayerBody));
            listener.Subscribe<StickSpawned>(message => Shoes.PutOn(message.Stick));
            listener.Subscribe<PlayerJumpInput>(message => jumped.Add(message.Player));
            Shoes.Start();
            ResetMatch();
            MoveStartsToHacks();
            PutOutWaiting(true);
            PhysicsManager.OnAfterSimulate += Tick;
            PublishState(true);
        }

        public override bool Dispose()
        {
            if (!IsInitialized) return false;
            PhysicsManager.OnAfterSimulate -= Tick;
            listener.Dispose();
            StopDeliveries();
            sweeping.Clear();
            stones?.Clear();
            EventManager.Trigger<PucksDespawnRequested>();
            Shoes.Stop();
            foreach (var start in hockeyStarts)
                if (start.Key) start.Key.transform.SetLocalPositionAndRotation(start.Value.Position, start.Value.Rotation);
            hockeyStarts.Clear();
            Hall.Leave(this);
            GameManager.Server_StartTicking();
            // Bots go back to playing hockey.
            BotManager.Server_SetBotBehavior(BotManager.DefaultBehavior);
            PublishState(false);
            return base.Dispose();
        }

        private static bool IsSomebody(Player player) => player && !player.IsReplay;

        // ---- match flow ----

        protected override void StartGame(GamePhase phase = GamePhase.Warmup)
        {
            ResetMatch();
            var seats = SeatsToKeep();
            base.StartGame(phase);
            foreach (var seat in seats)
                if (!seat.Value.IsClaimed) seat.Value.Server_Claim(seat.Key);
        }

        protected override void ClearGameResult()
        {
            base.ClearGameResult();
            foreach (var player in PlayerRegistry.GetPlayers()) ShowTally(player);
        }

        // Before the game puts everyone in their places.
        protected override void HandleGamePhaseStarted(GamePhase gamePhase)
        {
            Hall.Keep();
            if (gamePhase == GamePhase.Warmup || gamePhase == GamePhase.PreGame) MoveStartsToHacks();
            else if (gamePhase == GamePhase.FaceOff) PrepareEnd();
            PutOutWaiting(!IsMatchPhase(gamePhase));
            base.HandleGamePhaseStarted(gamePhase);
        }

        protected override void HandleWarmupStarted()
        {
            StopDeliveries();
            base.HandleWarmupStarted();
        }

        protected override void HandlePreGameStarted()
        {
            StopDeliveries();
            base.HandlePreGameStarted();
        }

        protected override void HandleFaceOffStarted()
        {
            StopDeliveries();
            base.HandleFaceOffStarted();
        }

        protected override void HandleFaceOffTimedOut()
        {
            var empty = Teams.Where(t => !Fielded(t).Any()).ToList();
            if (empty.Count > 0)
            {
                // Someone still choosing a position should not cost their team the end.
                if (startsWaited == 0) Broadcast($"Waiting for {string.Join(" and ", empty.Select(TeamName))} to pick positions...");
                if (++startsWaited > MaxStartsWaited)
                {
                    startsWaited = 0;
                    StartGame();
                    return;
                }
                GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.FaceOff]);
                return;
            }
            startsWaited = 0;
            GameManager.Server_SetGameState(GamePhase.Play, Config.phaseDurationMap[GamePhase.Play]);
        }

        private IEnumerable<Player> Fielded(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Where(p => CanPlayerEnterPhase(p, PlayerPhase.Play));

        // Not the base: it drops the hockey puck.
        protected override void HandlePlayStarted() => NextStone();

        protected override void HandlePlayEnded()
        {
            base.HandlePlayEnded();
            StopDeliveries();
            GameManager.Server_StartTicking();
        }

        // The base versions also time the cheer and the slow motion for a replay, and there is none.
        protected override void HandleBlueScoreStarted() => Cheer(GamePhase.BlueScore);
        protected override void HandleRedScoreStarted() => Cheer(GamePhase.RedScore);

        private void Cheer(GamePhase phase) => Level.Server_PlayCheerSound(Config.phaseDurationMap[phase]);

        // Without the horn of a period that is over.
        protected override void HandleIntermissionStarted()
        {
        }

        protected override void HandleBlueScoreTimedOut() => NextEnd();
        protected override void HandleRedScoreTimedOut() => NextEnd();
        protected override void HandleIntermissionTimedOut() => NextEnd();

        // ---- players coming and going ----

        protected override void HandlePlayerPositionClaimRequested(Player player, PlayerPosition position)
        {
            if (position.Role == PlayerRole.Goalie)
            {
                Server_SendErrorMessage(player, "There are no goalies in curling. Pick another position.");
                return;
            }
            base.HandlePlayerPositionClaimRequested(player, position);
        }

        protected override void HandlePlayerTeamChanged(Player player, PlayerTeam oldPlayerTeam, PlayerTeam newPlayerTeam)
        {
            base.HandlePlayerTeamChanged(player, oldPlayerTeam, newPlayerTeam);
            checkDue = true;
        }

        protected override void HandlePlayerLeft(Player player)
        {
            base.HandlePlayerLeft(player);
            tallies.Remove(player);
            checkDue = true;
            SendBotsHome(player);
        }

        protected override void HandlePlayerBodyDespawned(PlayerBody playerBody)
        {
            base.HandlePlayerBodyDespawned(playerBody);
            Kneeling.Up(playerBody);
            checkDue = true;
        }

        // ---- the game's own hockey ----

        protected override void HandlePuckTouched(Puck puck, Player player, bool isStick)
        {
        }

        protected override void HandlePuckReleased(Puck puck, Player player, bool isStick, Vector3 position, Vector3 velocity, float releasedAt)
        {
        }

        protected override void HandlePuckControlGained(Puck puck, Player player)
        {
        }

        protected override void HandlePuckControlLost(Puck puck, Player player, PuckControlLossReason reason)
        {
        }

        protected override void HandlePuckEnterGoal(PlayerTeam team, Puck puck)
        {
        }

        protected override void HandlePuckDespawned(Puck puck)
        {
            base.HandlePuckDespawned(puck);
            stones?.Forget(puck);
        }

        protected override void HandlePlayerBodyTackled(PlayerBody playerBody, PlayerBody targetPlayerBody)
        {
        }

        protected override void HandlePlayerPuckRespawnRequested(Player player, PuckSpawnLocation location)
        {
        }

        /// <summary>The stones that wait at both ends of every sheet in practice. In a match they are at the end nobody throws at.</summary>
        private void PutOutWaiting(bool practice)
        {
            stones.Ice.Waiting.Clear();
            if (!practice) return;
            for (int sheet = 0; sheet < Plan.Sheets; sheet++)
                foreach (int end in new[] { -1, 1 })
                    foreach (int side in new[] { -1, 1 })
                        for (int number = 0; number < PerTeam; number++)
                        {
                            var (x, z) = Plan.Waiting(sheet, end, side, number);
                            stones.Ice.Waiting.Add((x, z));
                        }
        }

        // ---- every physics step ----

        private void Tick(float deltaTime)
        {
            if (!IsInitialized) return;
            Shoes.Tick();
            StepDeliveries(deltaTime);
            sweeping.Step(stones.All, PlayerRegistry.GetPlayerBodies(), MaySweep, deltaTime);
            stones.Step(deltaTime);
            foreach (var stone in stones.All) WatchLines(stone);
            TellSwept();
            TellMotions();
            if (GameManager.Phase == GamePhase.Play) TickMatch();
            else if (GameManager.Phase == GamePhase.Warmup || GameManager.Phase == GamePhase.PreGame) TickPractice();
            jumped.Clear();
            if (checkDue)
            {
                checkDue = false;
                CheckTeams();
            }
            if (stateDirty) PublishState(true);
        }

        private bool checkDue;
        private float toldSwept;

        private void TellSwept()
        {
            if (Time.time < toldSwept + 0.1f) return;
            toldSwept = Time.time;
            foreach (var stone in stones.All)
                if (stone.Disc.Swept > 0.01) Wire.PublishSwept(stone.Id, (float)stone.Disc.Swept);
        }

        private readonly List<(ulong Stone, Motion Motion)> moving = new List<(ulong, Motion)>();
        private float toldMotions;

        /// <summary>
        /// Players see where a stone goes, worked out from how it moves. What the game sends of that is too rough for
        /// it. A stone in somebody's hand is said to move as if they let go now.
        /// </summary>
        private void TellMotions()
        {
            if (Time.time < toldMotions + 0.035f) return;
            toldMotions = Time.time;
            moving.Clear();
            foreach (var stone in stones.All)
            {
                if (!stone.Puck || !stone.Disc.IsMoving || stone.Disc.Out) continue;
                var disc = stone.Disc;
                double spin = disc.Spin;
                if (disc.Held && deliveries.FirstOrDefault(d => d.Stone == stone) is Delivery held) spin = held.Handle * Delivery.HandleSpin;
                moving.Add((stone.Id, new Motion { X = disc.X, Z = disc.Z, SpeedX = disc.SpeedX, SpeedZ = disc.SpeedZ, Spin = spin }));
            }
            if (moving.Count > 0) Wire.PublishMotions(moving);
        }

        private void StepDeliveries(float deltaTime)
        {
            foreach (var delivery in deliveries.ToList())
            {
                if (!delivery.Player || !delivery.Player.IsCharacterSpawned)
                {
                    // A new body may be on its way: that is up to whoever started it.
                    continue;
                }
                var (stage, handle) = (delivery.Stage, delivery.Handle);
                bool letGo = delivery.Step(deltaTime, jumped.Contains(delivery.Player));
                if (stage != delivery.Stage || handle != delivery.Handle) stateDirty = true;
                bool late = delivery.ReachedHogLine;
                if (letGo || late) Release(delivery, late);
            }
        }

        private void Release(Delivery delivery, bool atHogLine)
        {
            delivery.Release();
            deliveries.Remove(delivery);
            stateDirty = true;
            var stone = delivery.Stone;
            stone.Since = Time.time;
            Wire.Publish(new GameEvent { What = Happening.LetGo, Subject = Id(delivery.Player), Team = stone.Team, A = stone.Id, Amount = delivery.Speed, Where = stone.Position });
            if (atHogLine && Config.strictHogLine)
            {
                TakeOutOfPlay(stone);
                Announce(new GameEvent { What = Happening.HogLine, Subject = Id(delivery.Player), Team = stone.Team, A = stone.Id },
                    $"{PlayerUtils.GetColoredUsername(delivery.Player)} let go after the hog line, so the stone doesn't count");
            }
            OnReleased(delivery);
        }

        private void StopDeliveries()
        {
            foreach (var delivery in deliveries) delivery.Cancel();
            deliveries.Clear();
            stateDirty = true;
        }

        /// <summary>Over a side line or past the back line a stone is out at once, wherever it still slides to.</summary>
        private void WatchLines(Stone stone)
        {
            if (stone.Disc.Out || stone.Disc.Held || !stone.Disc.IsMoving) return;
            if (Rules.IsOverSideLine(stone.Across) || Rules.IsPastBackLine(stone.Along)) TakeOutOfPlay(stone);
        }

        private void TakeOutOfPlay(Stone stone)
        {
            if (stone.Disc.Out) return;
            stone.Disc.Out = true;
            stone.Since = Time.time;
            stateDirty = true;
        }

        /// <summary>
        /// Your own team sweeps its stones from the hog line on. Behind the tee line the other team may as well, to
        /// see it off through the house. In practice anybody helps anybody.
        /// </summary>
        private bool MaySweep(Player player, Stone stone)
        {
            if (deliveries.Any(d => d.Player == player)) return false;
            return GameManager.Phase != GamePhase.Play || player.Team == stone.Team || stone.Along > 0;
        }

        private void OnKnocked(Stone a, Stone b, float speed, Vector3 where)
        {
            Wire.Publish(new GameEvent { What = Happening.Knock, A = a.Id, B = b.Id, Amount = speed, Where = where });
        }

        // ---- telling everyone ----

        private sealed class Tally
        {
            public int Thrown;
            public int Counted;
        }

        private readonly Dictionary<Player, Tally> tallies = new Dictionary<Player, Tally>();

        private Tally TallyOf(Player player)
        {
            if (!tallies.TryGetValue(player, out var tally)) tallies[player] = tally = new Tally();
            return tally;
        }

        /// <summary>The scoreboard's goals and assists columns: stones of theirs that counted at the end of an end, and stones thrown.</summary>
        private void ShowTally(Player player)
        {
            if (!player) return;
            var tally = TallyOf(player);
            player.Server_SetPoints(tally.Counted, tally.Thrown);
        }

        private void PublishState(bool active)
        {
            stateDirty = false;
            Wire.Publish(new SharedState
            {
                Active = active,
                Match = active && IsMatchPhase(GameManager.Phase),
                Stage = stage,
                Sheet = (byte)matchSheet,
                From = (sbyte)from,
                Ends = (byte)Config.ends,
                PerTeam = (byte)PerTeam,
                BlueUsed = (byte)used[PlayerTeam.Blue],
                RedUsed = (byte)used[PlayerTeam.Red],
                Hammer = hammer,
                Guide = Config.guide,
                Score = score.ToArray(),
                Stones = !active || stones == null ? new StoneInfo[0] : stones.All.Where(s => s.Puck).Select(s => new StoneInfo
                {
                    Id = s.Id, Team = s.Team, Number = (byte)s.Number, Sheet = (byte)s.Sheet, From = (sbyte)s.From, Out = s.Disc.Out,
                }).ToArray(),
                Throws = deliveries.Where(d => d.Player).Select(d => new ThrowInfo
                {
                    Player = Id(d.Player), Stone = d.Stone.Id, Sheet = (byte)d.Sheet, From = (sbyte)d.From, Handle = (sbyte)d.Handle, Stage = d.Stage,
                }).ToArray(),
            });
        }

        private static bool IsMatchPhase(GamePhase phase) =>
            phase == GamePhase.FaceOff || phase == GamePhase.Play || phase == GamePhase.BlueScore || phase == GamePhase.RedScore || phase == GamePhase.Intermission || phase == GamePhase.GameOver;

        /// <param name="chat">The same news for clients without the mod.</param>
        private void Announce(GameEvent happening, string chat = null)
        {
            Wire.Publish(happening);
            if (chat == null) return;
            Log.Info(chat);
            var clients = Wire.WithoutMod();
            if (clients.Length > 0) ChatManager.Server_SendChatMessage(chat, Colors.Game, clients);
        }

        private void Broadcast(string text)
        {
            Log.Info(text);
            ChatManager.Server_BroadcastChatMessage(text, Colors.Game);
        }

        private void Tell(Player player, string text) => ChatManager.Server_SendChatMessage(text, Colors.Info, player.OwnerClientId);

        private static ulong Id(Player player) => player ? player.NetworkObjectId : 0;
        private static string TeamName(PlayerTeam team) => PlayerUtils.WrapInTeamColor(team.ToString(), team);
        private string Score(PlayerTeam team) =>
            PlayerUtils.WrapInTeamColor((team == PlayerTeam.Blue ? GameManager.BlueScore : GameManager.RedScore).ToString(), team);
    }
}
