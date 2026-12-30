using HarmonyLib;
using UnityEngine;

namespace Curling
{
    internal enum DeliveryStage : byte
    {
        /// <summary>In the hack: aiming, and choosing which way the handle turns.</summary>
        InHack,
        /// <summary>Sliding out with the stone in hand.</summary>
        Sliding,
    }

    /// <summary>
    /// Server: somebody throwing a stone, from kneeling down in the hack until it leaves their hand.
    ///
    /// The mouse aims: it moves the spot on the far tee line they slide towards. A and D choose the turn of the
    /// handle, and so the side the stone curls to. W pushes off, harder with sprint, and only counts for much as
    /// long as the foot is still at the hack. After that it is gliding: W and S change the speed a little, and
    /// jump lets go. At the hog line the stone lets go by itself.
    /// </summary>
    internal sealed class Delivery
    {
        /// <summary>How far to the sides of the tee somebody can aim, and the turn of the stick that takes.</summary>
        public const float WidestAim = 3.9f, WidestAngle = 80f;

        private const float PushLength = 3.2f;
        private const float Push = 6.5f, HardPush = 13f;    // m/s² while the leg pushes
        private const float Paddle = 1.2f, Drag = 2.6f;     // and while gliding
        private const float TopSpeed = 10.5f;
        private const float HandleTurn = 0.55f;             // how the handle is set, radians
        public const float HandleSpin = 1.55f;              // and how fast it turns once let go

        private static readonly AccessTools.FieldRef<SynchronizedObject, bool> HasDrivenPose =
            AccessTools.FieldRefAccess<SynchronizedObject, bool>("hasDrivenPose");

        public readonly Player Player;
        public readonly int Sheet, From;
        public readonly Stone Stone;

        private PlayerBody body;
        private RigidbodyInterpolation interpolation;
        private bool keysUp, pushing;

        public DeliveryStage Stage { get; private set; }

        /// <summary>To the thrower's right of the tee, in metres.</summary>
        public float Aim { get; private set; }

        /// <summary>1 turns clockwise, which curls to the thrower's right, and -1 the other way.</summary>
        public int Handle { get; private set; } = 1;

        public float Slid { get; private set; }
        public float Speed { get; private set; }

        /// <summary>The far line of this hack's hog line was reached with the stone still in hand.</summary>
        public bool ReachedHogLine => Stone.Disc.Z * From <= Plan.Hog + Plan.StoneRadius;

        public Delivery(Player player, int sheet, int from, Stone stone)
        {
            Player = player;
            Sheet = sheet;
            From = from;
            Stone = stone;
            stone.Disc.Held = true;
        }

        // ---- places ----

        /// <summary>Where a stone starts from.</summary>
        public static Vector3 Start(int sheet, int from) => new Vector3(Plan.Centre(sheet), 0f, from * (Plan.Hack - Plan.StoneFromHack));

        /// <summary>The thrower's right at that end.</summary>
        public static Vector3 Right(int from) => new Vector3(-from, 0f, 0f);

        public Vector3 Way => (new Vector3(Plan.Centre(Sheet), 0f, -From * Plan.Tee) + Right(From) * Aim - Start(Sheet, From)).normalized;

        /// <summary>Behind the stone, with it in front of the hand that holds it.</summary>
        public static (Vector3 Position, Quaternion Rotation) BodyBehind(Vector3 stone, Vector3 way, PlayerHandedness hand)
        {
            var right = new Vector3(way.z, 0f, -way.x);
            float side = hand == PlayerHandedness.Left ? 1f : -1f;
            return (stone - way * 0.95f + right * (0.3f * side) + Vector3.up * -0.2f, Quaternion.LookRotation(way));
        }

        // ---- every physics step ----

        /// <summary>Whether the stone is let go now.</summary>
        public bool Step(float deltaTime, bool jumped)
        {
            var input = Player.PlayerInput;
            var move = input.MoveInput.ServerValue;
            if (move.x > 0.05f) Handle = 1;
            else if (move.x < -0.05f) Handle = -1;
            // Whoever is still running when their turn comes doesn't push off by that.
            if (move.y <= 0.05f) keysUp = true;

            bool letGo = false;
            if (Stage == DeliveryStage.InHack)
            {
                Aim = Mathf.Clamp(input.StickRaycastOriginAngleInput.ServerValue.y / WidestAngle, -1f, 1f) * WidestAim;
                if (keysUp && move.y > 0.05f)
                {
                    Stage = DeliveryStage.Sliding;
                    pushing = true;
                    Speed = 0f;
                }
            }
            else
            {
                float faster;
                if (pushing && (move.y <= 0.05f || Slid >= PushLength)) pushing = false;
                if (pushing) faster = input.SprintInput.ServerValue ? HardPush : Push;
                else faster = -(float)Ice.SlowingAt(Speed) + (move.y > 0.05f ? Paddle : move.y < -0.05f ? -Drag : 0f);
                Speed = Mathf.Clamp(Speed + faster * deltaTime, 0f, TopSpeed);
                Slid += Speed * deltaTime;
                if (Speed < 0.1f && !pushing)
                {
                    // Stopped with the stone in hand: before the tee line that is a new try, after it the stone just stays there.
                    if (Stone.Disc.Z * From > Plan.Tee) BackToHack();
                    else letGo = true;
                }
                if (jumped && !pushing) letGo = true;
            }
            Place();
            return letGo;
        }

        private void BackToHack()
        {
            Stage = DeliveryStage.InHack;
            Slid = Speed = 0f;
            keysUp = pushing = false;
        }

        private void Place()
        {
            var way = Way;
            var at = Start(Sheet, From) + way * Slid;
            Stone.Disc.X = at.x;
            Stone.Disc.Z = at.z;
            Stone.Disc.SpeedX = way.x * Speed;
            Stone.Disc.SpeedZ = way.z * Speed;
            // Handle straight down the sheet is 0. It is set against the turn it is going to make.
            Stone.Disc.Angle = Mathf.Atan2(way.x, way.z) - Handle * HandleTurn;
            Stone.Disc.Spin = 0;

            if (!Hold()) return;
            var (position, rotation) = BodyBehind(at, way, Player.Handedness);
            body.SynchronizedObject.SetDrivenPose(new SynchronizedObjectPose { Position = position, Rotation = rotation, LinearVelocity = way * Speed });
        }

        /// <summary>Takes hold of the thrower's body, also when the game has given them a new one.</summary>
        private bool Hold()
        {
            if (body == Player.PlayerBody) return body;
            Free(Vector3.zero);
            body = Player.PlayerBody;
            if (!body) return false;
            interpolation = body.Rigidbody.interpolation;
            body.SynchronizedObject.DriveExternally(SynchronizedObjectDriveCadence.PerTick);
            Kneeling.Down(body);
            return true;
        }

        // ---- letting go ----

        public void Release()
        {
            var disc = Stone.Disc;
            disc.Held = false;
            disc.Spin = Handle * HandleSpin;
            Free(Way * (Speed * 0.9f));
        }

        /// <summary>The stone doesn't go anywhere, and whoever had it can get up.</summary>
        public void Cancel()
        {
            Stone.Disc.Held = false;
            Stone.Disc.Stop();
            Free(Vector3.zero);
        }

        private void Free(Vector3 velocity)
        {
            if (body)
            {
                Kneeling.Up(body);
                HasDrivenPose(body.SynchronizedObject) = false;
                body.Rigidbody.interpolation = interpolation;
                body.Rigidbody.isKinematic = false;
                body.Rigidbody.linearVelocity = velocity;
                body.Rigidbody.angularVelocity = Vector3.zero;
            }
            body = null;
        }
    }
}
