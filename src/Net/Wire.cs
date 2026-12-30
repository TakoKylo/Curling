using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Curling
{
    internal enum Happening : byte
    {
        /// <summary>Stones A and B met at Amount m/s. B is 0 for one that waits at the end of a sheet.</summary>
        Knock,
        /// <summary>Stone A ran into the foam at the end of the ice at Amount m/s.</summary>
        Bump,
        /// <summary>Subject let go of stone A, at Amount m/s.</summary>
        LetGo,
        /// <summary>Subject didn't let go before the hog line.</summary>
        HogLine,
        /// <summary>Subject's stone never got to the other hog line.</summary>
        TooShort,
        /// <summary>Subject took too long.</summary>
        TimeUp,
        /// <summary>Subject's stone took out a guard within the first Amount stones, so everything is put back.</summary>
        GuardPutBack,
        /// <summary>Team gets Amount points for the end.</summary>
        EndScored,
        /// <summary>Nobody has a stone in the house.</summary>
        BlankEnd,
        /// <summary>It is a draw after the last end.</summary>
        ExtraEnd,
        /// <summary>Team has the hammer.</summary>
        HammerDrawn,
    }

    /// <summary>Where a match is within an end.</summary>
    internal enum Stage : byte
    {
        None,
        Delivering,
        Running,
        /// <summary>Everything lies still, and it is about to go on.</summary>
        Resting,
        /// <summary>The end has been counted.</summary>
        Counted,
    }

    /// <summary>Players and stones are named by their network ids; 0 is nobody.</summary>
    internal struct GameEvent
    {
        public Happening What;
        public ulong Subject;
        public PlayerTeam Team;
        public Vector3 Where;
        public float Amount;
        public ulong A, B;
    }

    /// <summary>A stone, by the puck that carries it.</summary>
    internal struct StoneInfo
    {
        public ulong Id;
        public PlayerTeam Team;
        public byte Number;
        public byte Sheet;
        public sbyte From;
        public bool Out;
    }

    /// <summary>Somebody with a stone in their hand.</summary>
    internal struct ThrowInfo
    {
        public ulong Player;
        public ulong Stone;
        public byte Sheet;
        public sbyte From;
        public sbyte Handle;
        public DeliveryStage Stage;
    }

    /// <summary>What a client needs to draw the mode.</summary>
    internal sealed class SharedState
    {
        public bool Active;
        /// <summary>An end is being played. Otherwise it is practice, on all sheets.</summary>
        public bool Match;
        public Stage Stage;
        public byte Sheet;
        /// <summary>The end the stones are thrown from: 1 is the one at +z.</summary>
        public sbyte From = 1;
        public byte Ends;
        public byte PerTeam;
        public byte BlueUsed, RedUsed;
        public PlayerTeam Hammer;
        /// <summary>Whether players see where a stone will go.</summary>
        public bool Guide = true;
        /// <summary>Each end that is over: blue's points, or red's as a negative number.</summary>
        public sbyte[] Score = Array.Empty<sbyte>();
        public StoneInfo[] Stones = Array.Empty<StoneInfo>();
        public ThrowInfo[] Throws = Array.Empty<ThrowInfo>();

        public bool TryGetStone(ulong id, out StoneInfo stone)
        {
            foreach (var s in Stones)
                if (s.Id == id) { stone = s; return true; }
            stone = default;
            return false;
        }

        public bool TryGetThrow(ulong player, out ThrowInfo delivery)
        {
            foreach (var t in Throws)
                if (t.Player == player) { delivery = t; return true; }
            delivery = default;
            return false;
        }
    }

    /// <summary>
    /// The mod's own messages. A client with the mod says hello; the server only sends to those, and sends
    /// everyone else the same news as chat (see <see cref="WithoutMod"/>).
    /// </summary>
    internal static class Wire
    {
        private const string HelloMessage = "Curling.Hello";
        private const string StateMessage = "Curling.State";
        private const string EventMessage = "Curling.Event";
        private const string SweptMessage = "Curling.Swept";
        /// <summary>Since 1.0.1. Who doesn't know it doesn't miss anything else, so it is no reason for another version.</summary>
        private const string MotionMessage = "Curling.Motion";
        private const byte Version = 1;
        private const int MaxEnds = 40, MaxStones = 96, MaxThrows = 16;
        /// <summary>Stones in one packet.</summary>
        private const int MaxMotions = 32;

        private static readonly HashSet<ulong> Listeners = new HashSet<ulong>();
        private static readonly Dictionary<ulong, (float Share, float Until)> swept = new Dictionary<ulong, (float, float)>();
        private static readonly Dictionary<ulong, (Motion Motion, float Until)> motions = new Dictionary<ulong, (Motion, float)>();
        private static CustomMessagingManager registeredWith;
        private static bool saidHello;

        public static SharedState State { get; private set; } = new SharedState();

        public static event Action StateChanged;
        public static event Action<GameEvent> Happened;

        private static NetworkManager Net => NetworkManager.Singleton;

        public static void Tick()
        {
            if (!Net || !Net.IsListening || Net.CustomMessagingManager == null)
            {
                if (registeredWith != null) Reset();
                return;
            }
            if (registeredWith != Net.CustomMessagingManager)
            {
                Reset();
                registeredWith = Net.CustomMessagingManager;
                Listen();
            }
            if (!Net.IsServer && Net.IsConnectedClient && !saidHello)
            {
                saidHello = true;
                using var writer = new FastBufferWriter(1, Allocator.Temp);
                writer.WriteValueSafe(Version);
                registeredWith.SendNamedMessage(HelloMessage, NetworkManager.ServerClientId, writer);
            }
        }

        private static void Listen()
        {
            if (Net.IsServer) registeredWith.RegisterNamedMessageHandler(HelloMessage, OnHello);
            else
            {
                registeredWith.RegisterNamedMessageHandler(StateMessage, OnState);
                registeredWith.RegisterNamedMessageHandler(EventMessage, OnEvent);
                registeredWith.RegisterNamedMessageHandler(SweptMessage, OnSwept);
                registeredWith.RegisterNamedMessageHandler(MotionMessage, OnMotions);
            }
        }

        /// <summary>After another copy of the mod had the messages. The server answers a hello with the state.</summary>
        public static void ListenAgain()
        {
            if (registeredWith == null || !Net || Net.CustomMessagingManager != registeredWith) return;
            Listen();
            saidHello = false;
        }

        public static void Shutdown()
        {
            if (registeredWith != null && Net && Net.CustomMessagingManager == registeredWith)
                foreach (var name in new[] { HelloMessage, StateMessage, EventMessage, SweptMessage, MotionMessage })
                    registeredWith.UnregisterNamedMessageHandler(name);
            Reset();
            StateChanged = null;
            Happened = null;
        }

        private static void Reset()
        {
            registeredWith = null;
            saidHello = false;
            Listeners.Clear();
            swept.Clear();
            motions.Clear();
            // On a server the running mode owns the state, and may have set it before the first tick.
            if (!Net || !Net.IsServer) Apply(new SharedState());
        }

        private static void Apply(SharedState state)
        {
            State = state;
            foreach (var gone in motions.Keys.Where(id => !state.TryGetStone(id, out _)).ToList()) motions.Remove(gone);
            foreach (var gone in swept.Keys.Where(id => !state.TryGetStone(id, out _)).ToList()) swept.Remove(gone);
            StateChanged?.Invoke();
        }

        // ---- server ----

        public static void Publish(SharedState state)
        {
            Apply(state);
            SendState(Reachable());
        }

        public static void Publish(GameEvent happening)
        {
            Happened?.Invoke(happening);
            var clients = Reachable();
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe((byte)happening.What);
            writer.WriteValueSafe(happening.Subject);
            writer.WriteValueSafe((byte)happening.Team);
            writer.WriteValueSafe(happening.Where);
            writer.WriteValueSafe(happening.Amount);
            writer.WriteValueSafe(happening.A);
            writer.WriteValueSafe(happening.B);
            registeredWith.SendNamedMessage(EventMessage, clients, writer);
        }

        /// <summary>How well a stone is being swept, 0 to 1. Said again and again for as long as it is, and it doesn't matter if one gets lost.</summary>
        public static void PublishSwept(ulong stone, float share)
        {
            Sweep(stone, share);
            var clients = Reachable();
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(stone);
            writer.WriteValueSafe((byte)Mathf.RoundToInt(Mathf.Clamp01(share) * 100f));
            registeredWith.SendNamedMessage(SweptMessage, clients, writer, NetworkDelivery.UnreliableSequenced);
        }

        private static void Sweep(ulong stone, float share) => swept[stone] = (share, Time.unscaledTime + 0.35f);

        /// <summary>How well a stone is being swept now, 0 to 1.</summary>
        public static float SweptOf(ulong stone) => swept.TryGetValue(stone, out var now) && Time.unscaledTime < now.Until ? now.Share : 0f;

        /// <summary>
        /// Where stones are and how they move, exactly, for a forecast of where they go. Said again and again, and it
        /// doesn't matter if one gets lost.
        /// </summary>
        public static void PublishMotions(IReadOnlyList<(ulong Stone, Motion Motion)> moving)
        {
            var clients = Reachable();
            if (clients.Count == 0) return;
            for (int first = 0; first < moving.Count; first += MaxMotions)
            {
                int count = Mathf.Min(MaxMotions, moving.Count - first);
                using var writer = new FastBufferWriter(1 + count * 28, Allocator.Temp);
                writer.WriteValueSafe((byte)count);
                for (int i = first; i < first + count; i++)
                {
                    var (stone, motion) = moving[i];
                    writer.WriteValueSafe(stone);
                    writer.WriteValueSafe((float)motion.X);
                    writer.WriteValueSafe((float)motion.Z);
                    writer.WriteValueSafe((float)motion.SpeedX);
                    writer.WriteValueSafe((float)motion.SpeedZ);
                    writer.WriteValueSafe((float)motion.Spin);
                }
                registeredWith.SendNamedMessage(MotionMessage, clients, writer, NetworkDelivery.UnreliableSequenced);
            }
        }

        /// <summary>What the server said last about how a stone moves, unless that is some time ago or never was.</summary>
        public static bool TryGetMotion(ulong stone, out Motion motion)
        {
            bool has = motions.TryGetValue(stone, out var said) && Time.unscaledTime < said.Until;
            motion = has ? said.Motion : default;
            return has;
        }

        /// <summary>Connected clients that don't have the mod.</summary>
        public static ulong[] WithoutMod() => Net && Net.IsServer
            ? Net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId && !Listeners.Contains(id)).ToArray()
            : Array.Empty<ulong>();

        private static List<ulong> Reachable()
        {
            if (registeredWith == null || !Net) return new List<ulong>();
            Listeners.IntersectWith(Net.ConnectedClientsIds);
            return Listeners.ToList();
        }

        private static void SendState(IReadOnlyList<ulong> clients)
        {
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(32 + MaxEnds + MaxStones * 13 + MaxThrows * 21, Allocator.Temp);
            var state = State;
            writer.WriteValueSafe(state.Active);
            writer.WriteValueSafe(state.Match);
            writer.WriteValueSafe((byte)state.Stage);
            writer.WriteValueSafe(state.Sheet);
            writer.WriteValueSafe(state.From);
            writer.WriteValueSafe(state.Ends);
            writer.WriteValueSafe(state.PerTeam);
            writer.WriteValueSafe(state.BlueUsed);
            writer.WriteValueSafe(state.RedUsed);
            writer.WriteValueSafe((byte)state.Hammer);
            writer.WriteValueSafe(state.Guide);
            byte ends = (byte)Mathf.Min(state.Score.Length, MaxEnds);
            writer.WriteValueSafe(ends);
            for (int i = 0; i < ends; i++) writer.WriteValueSafe(state.Score[i]);
            byte stones = (byte)Mathf.Min(state.Stones.Length, MaxStones);
            writer.WriteValueSafe(stones);
            for (int i = 0; i < stones; i++)
            {
                var stone = state.Stones[i];
                writer.WriteValueSafe(stone.Id);
                writer.WriteValueSafe((byte)stone.Team);
                writer.WriteValueSafe(stone.Number);
                writer.WriteValueSafe(stone.Sheet);
                writer.WriteValueSafe(stone.From);
                writer.WriteValueSafe(stone.Out);
            }
            byte throws = (byte)Mathf.Min(state.Throws.Length, MaxThrows);
            writer.WriteValueSafe(throws);
            for (int i = 0; i < throws; i++)
            {
                var delivery = state.Throws[i];
                writer.WriteValueSafe(delivery.Player);
                writer.WriteValueSafe(delivery.Stone);
                writer.WriteValueSafe(delivery.Sheet);
                writer.WriteValueSafe(delivery.From);
                writer.WriteValueSafe(delivery.Handle);
                writer.WriteValueSafe((byte)delivery.Stage);
            }
            // More than one packet with a lot of stones.
            registeredWith.SendNamedMessage(StateMessage, clients, writer, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private static void OnHello(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte version);
            if (version != Version)
            {
                Log.Warn($"client {sender} has another version of the mod (speaks {version}, this server {Version}); it gets the news as chat");
                return;
            }
            Listeners.Add(sender);
            SendState(new[] { sender });
        }

        // ---- client ----

        private static void OnState(ulong sender, FastBufferReader reader)
        {
            var state = new SharedState();
            reader.ReadValueSafe(out state.Active);
            reader.ReadValueSafe(out state.Match);
            reader.ReadValueSafe(out byte stage);
            state.Stage = (Stage)stage;
            reader.ReadValueSafe(out state.Sheet);
            reader.ReadValueSafe(out state.From);
            reader.ReadValueSafe(out state.Ends);
            reader.ReadValueSafe(out state.PerTeam);
            reader.ReadValueSafe(out state.BlueUsed);
            reader.ReadValueSafe(out state.RedUsed);
            reader.ReadValueSafe(out byte hammer);
            state.Hammer = (PlayerTeam)hammer;
            reader.ReadValueSafe(out state.Guide);
            reader.ReadValueSafe(out byte ends);
            state.Score = new sbyte[ends];
            for (int i = 0; i < ends; i++) reader.ReadValueSafe(out state.Score[i]);
            reader.ReadValueSafe(out byte stones);
            state.Stones = new StoneInfo[stones];
            for (int i = 0; i < stones; i++)
            {
                var stone = new StoneInfo();
                reader.ReadValueSafe(out stone.Id);
                reader.ReadValueSafe(out byte team);
                stone.Team = (PlayerTeam)team;
                reader.ReadValueSafe(out stone.Number);
                reader.ReadValueSafe(out stone.Sheet);
                reader.ReadValueSafe(out stone.From);
                reader.ReadValueSafe(out stone.Out);
                state.Stones[i] = stone;
            }
            reader.ReadValueSafe(out byte throws);
            state.Throws = new ThrowInfo[throws];
            for (int i = 0; i < throws; i++)
            {
                var delivery = new ThrowInfo();
                reader.ReadValueSafe(out delivery.Player);
                reader.ReadValueSafe(out delivery.Stone);
                reader.ReadValueSafe(out delivery.Sheet);
                reader.ReadValueSafe(out delivery.From);
                reader.ReadValueSafe(out delivery.Handle);
                reader.ReadValueSafe(out byte at);
                delivery.Stage = (DeliveryStage)at;
                state.Throws[i] = delivery;
            }
            Apply(state);
        }

        private static void OnSwept(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong stone);
            reader.ReadValueSafe(out byte share);
            Sweep(stone, share / 100f);
        }

        private static void OnMotions(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out ulong stone);
                reader.ReadValueSafe(out float x);
                reader.ReadValueSafe(out float z);
                reader.ReadValueSafe(out float speedX);
                reader.ReadValueSafe(out float speedZ);
                reader.ReadValueSafe(out float spin);
                motions[stone] = (new Motion { X = x, Z = z, SpeedX = speedX, SpeedZ = speedZ, Spin = spin }, Time.unscaledTime + 0.4f);
            }
        }

        private static void OnEvent(ulong sender, FastBufferReader reader)
        {
            var happening = new GameEvent();
            reader.ReadValueSafe(out byte what);
            reader.ReadValueSafe(out happening.Subject);
            reader.ReadValueSafe(out byte team);
            reader.ReadValueSafe(out happening.Where);
            reader.ReadValueSafe(out happening.Amount);
            reader.ReadValueSafe(out happening.A);
            reader.ReadValueSafe(out happening.B);
            happening.What = (Happening)what;
            happening.Team = (PlayerTeam)team;
            Happened?.Invoke(happening);
        }
    }
}
