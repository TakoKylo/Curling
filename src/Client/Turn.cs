using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// The stone everybody looks at: the one in somebody's hand, or else the one on its way. A match has only one.
    /// In practice it is your own, or what goes on on the sheet you are at.
    /// </summary>
    internal static class Turn
    {
        /// <summary>It is still that for as long after it has stopped.</summary>
        private const float Lingers = 1.2f;

        private static ulong running;       // let go of, and not at rest yet
        private static bool runningIsMine;
        private static float movedAt;

        /// <summary>The sheet it is on, and the end it is thrown from.</summary>
        public static int Sheet { get; private set; }
        public static int From { get; private set; } = 1;

        /// <summary>Null when nobody has one and none is on its way.</summary>
        public static StoneView Stone { get; private set; }

        /// <summary>Whoever has it in hand. Null once it runs.</summary>
        public static ThrowInfo? Throw { get; private set; }

        /// <summary>You have it in hand.</summary>
        public static bool IsMine { get; private set; }

        public static bool Runs => Stone && Throw == null;

        /// <summary>To the thrower's right of the tee, in metres: where they aim.</summary>
        public static float Aim { get; private set; }

        /// <summary>It is your team's, or everybody's business: in practice, and for those who only watch.</summary>
        public static bool IsOurs { get; private set; }

        public static void Clear()
        {
            running = 0;
            Stone = null;
            Throw = null;
            IsMine = false;
        }

        public static void OnLetGo(GameEvent happening)
        {
            var me = PlayerRegistry.LocalPlayer;
            bool mine = me && happening.Subject == me.NetworkObjectId;
            // Your own one stays yours to look at while others throw as well.
            if (!Wire.State.Match && !mine && (runningIsMine && StillRuns() || Plan.SheetAt(happening.Where.x) != MySheet())) return;
            running = happening.A;
            runningIsMine = mine;
            movedAt = Time.time;
        }

        public static void Tick()
        {
            var state = Wire.State;
            var me = PlayerRegistry.LocalPlayer;
            var before = Throw;
            ThrowInfo mine = default;
            // That somebody let go and the state that says so are two messages. Either can be the first by a moment.
            IsMine = me && state.TryGetThrow(me.NetworkObjectId, out mine) && mine.Stone != running;
            Throw = IsMine ? mine : (ThrowInfo?)null;
            if (state.Match)
            {
                Sheet = state.Sheet;
                From = state.From;
                if (!IsMine && state.Throws.Length > 0 && state.Throws[0].Stone != running) Throw = state.Throws[0];
                // Somebody who joins while it runs hasn't heard that it was let go.
                if (Throw == null && running == 0 && StoneView.All.Where(s => s.Speed > 0.3f).OrderByDescending(s => s.Speed).FirstOrDefault() is StoneView fastest) Follow(fastest);
            }
            else if (!IsMine && !(runningIsMine && StillRuns()))
            {
                int sheet = MySheet();
                foreach (var t in state.Throws)
                    if (t.Sheet == sheet && t.Stone != running && (Throw == null || t.Stage == DeliveryStage.Sliding)) Throw = t;
                if (Throw == null && running == 0 && before is ThrowInfo last && last.Stage == DeliveryStage.Sliding && StoneView.Of(last.Stone) is StoneView gone && gone.Speed > 0.3f)
                {
                    Follow(gone);
                    runningIsMine = me && last.Player == me.NetworkObjectId;
                }
            }

            if (Throw is ThrowInfo now)
            {
                running = 0;
                Sheet = now.Sheet;
                From = now.From;
                Stone = StoneView.Of(now.Stone);
                Aim = AimOf(now.Player);
            }
            else
            {
                Stone = StoneView.Of(running);
                if (Stone && Stone.Speed > 0.02f) movedAt = Time.time;
                if (!Stone || !StillRuns())
                {
                    Stone = null;
                    running = 0;
                    runningIsMine = false;
                }
                else if (!state.Match)
                {
                    Sheet = Stone.Info.Sheet;
                    From = Stone.Info.From;
                }
            }
            if (!Stone && !state.Match) Sheet = MySheet();
            IsOurs = IsMine || !state.Match || !me || !PlayerUtils.IsPlayingTeam(me.Team) || Stone && Stone.Info.Team == me.Team;
        }

        private static void Follow(StoneView stone)
        {
            running = stone.Info.Id;
            movedAt = Time.time;
        }

        private static bool StillRuns() => running != 0 && Time.time < movedAt + Lingers;

        /// <summary>The same the server makes of it. What everybody else aims at comes from there.</summary>
        private static float AimOf(ulong id)
        {
            var player = PlayerRegistry.GetPlayers().FirstOrDefault(p => p && p.NetworkObjectId == id);
            if (!player || !player.PlayerInput) return 0f;
            var angle = player.PlayerInput.StickRaycastOriginAngleInput;
            return Mathf.Clamp((player.IsLocalPlayer ? angle.ClientValue : angle.ServerValue).y / Delivery.WidestAngle, -1f, 1f) * Delivery.WidestAim;
        }

        /// <summary>The sheet you are at, or that you look at from somewhere else.</summary>
        private static int MySheet()
        {
            var me = PlayerRegistry.LocalPlayer;
            var at = me && me.PlayerBody ? me.PlayerBody.transform : Camera.main ? Camera.main.transform : null;
            return at ? Plan.SheetAt(at.position.x) : 0;
        }
    }
}
