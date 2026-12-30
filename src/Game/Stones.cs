using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>One stone: a disc on our ice, and the puck that shows everyone where it is.</summary>
    internal sealed class Stone
    {
        public readonly Disc Disc = new Disc();
        public Puck Puck;
        public PlayerTeam Team;
        /// <summary>Which of its team's stones, from 1.</summary>
        public int Number;
        public Player Thrower;
        public int Sheet;
        /// <summary>The end it was thrown from: 1 is the one at +z.</summary>
        public int From;
        /// <summary>When it last came to rest or was taken out of play, in game time.</summary>
        public float Since;

        public ulong Id => Puck ? Puck.NetworkObjectId : 0;

        /// <summary>From the middle of the sheet, to the thrower's right.</summary>
        public double Across => (Disc.X - Plan.Centre(Sheet)) * -From;

        /// <summary>How far past the tee line it is thrown at. Short of it is negative.</summary>
        public double Along => -From * Disc.Z - Plan.Tee;

        public Vector3 Position => new Vector3((float)Disc.X, 0f, (float)Disc.Z);
    }

    /// <summary>Server: the stones that are out, and what moves them.</summary>
    internal sealed class Stones
    {
        /// <summary>Where the puck of a stone is. Those who don't have the mod see it there, and the stone is drawn from it.</summary>
        public const float PuckHeight = 0.05f;

        private readonly List<Stone> all = new List<Stone>();

        public readonly Ice Ice = new Ice();

        public IReadOnlyList<Stone> All => all;

        /// <summary>Two stones, how fast they met, and where.</summary>
        public event Action<Stone, Stone, float, Vector3> Knocked;
        public event Action<Stone, float> Bumped;
        public event Action<Stone, float> HitWaiting;
        /// <summary>One came or went.</summary>
        public event Action Changed;

        public Stones()
        {
            Ice.Knocked += (a, b, speed) => Knocked?.Invoke(Of(a), Of(b), (float)speed, new Vector3((float)(a.X + b.X) / 2f, 0.1f, (float)(a.Z + b.Z) / 2f));
            Ice.Bumped += (disc, speed) => Bumped?.Invoke(Of(disc), (float)speed);
            Ice.HitWaiting += (disc, speed) => HitWaiting?.Invoke(Of(disc), (float)speed);
        }

        private Stone Of(Disc disc) => all.Find(s => s.Disc == disc);

        public Stone Add(PlayerTeam team, int number, Player thrower, int sheet, int from, Vector3 at, float angle)
        {
            var stone = new Stone { Team = team, Number = number, Thrower = thrower, Sheet = sheet, From = from, Since = Time.time };
            stone.Disc.X = at.x;
            stone.Disc.Z = at.z;
            stone.Disc.Angle = angle;
            EventManager.Trigger(new PuckSpawnRequested(PoseOf(stone).Position, PoseOf(stone).Rotation, false, puck => stone.Puck = puck));
            if (!stone.Puck)
            {
                Log.Error("the game made no puck for a stone");
                return null;
            }
            Take(stone.Puck);
            all.Add(stone);
            Ice.Discs.Add(stone.Disc);
            Changed?.Invoke();
            return stone;
        }

        /// <summary>From here on nothing but us moves this puck, and it is in nobody's way.</summary>
        private static void Take(Puck puck)
        {
            puck.SynchronizedObject.DriveExternally(SynchronizedObjectDriveCadence.PerTick);
            puck.Rigidbody.detectCollisions = false;
            // There is hardly ever more than one on its way, and that one everybody looks at.
            puck.SynchronizedObject.UseLod = false;
            puck.SynchronizedObject.UseCulling = false;
        }

        public void Remove(Stone stone)
        {
            if (!all.Remove(stone)) return;
            Ice.Discs.Remove(stone.Disc);
            if (stone.Puck && stone.Puck.IsSpawned) EventManager.Trigger(new PuckDespawnRequested(stone.Puck));
            Changed?.Invoke();
        }

        public void Clear()
        {
            foreach (var stone in all.ToList()) Remove(stone);
        }

        /// <summary>The game takes pucks away as well, all of them at the start of a phase.</summary>
        public void Forget(Puck puck)
        {
            var stone = all.Find(s => s.Puck == puck);
            if (stone == null) return;
            all.Remove(stone);
            Ice.Discs.Remove(stone.Disc);
            Changed?.Invoke();
        }

        public void Step(float deltaTime)
        {
            foreach (var stone in all) if (stone.Disc.IsMoving) stone.Since = Time.time;
            Ice.Step(deltaTime);
            foreach (var stone in all)
                if (stone.Puck) stone.Puck.SynchronizedObject.SetDrivenPose(PoseOf(stone));
        }

        private static SynchronizedObjectPose PoseOf(Stone stone) => new SynchronizedObjectPose
        {
            Position = new Vector3((float)stone.Disc.X, PuckHeight, (float)stone.Disc.Z),
            Rotation = Quaternion.Euler(0f, (float)(stone.Disc.Angle * Mathf.Rad2Deg % 360.0), 0f),
            LinearVelocity = new Vector3((float)stone.Disc.SpeedX, 0f, (float)stone.Disc.SpeedZ),
            AngularVelocity = new Vector3(0f, (float)stone.Disc.Spin, 0f),
        };
    }
}
