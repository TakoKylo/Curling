using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Server: how players get about in curling. They wear shoes: they set off, stop and turn quicker than on
    /// skates, so that a sweeper can stay with a stone, and still slide a little. Players and brooms go through
    /// each other, because three of them crowd around one stone.
    ///
    /// Competitive Adjustments has its own idea of most of these numbers, and may run on the same server. Here
    /// they are held, so that curling plays the same with it and without, whatever it is set to.
    /// </summary>
    internal static class Shoes
    {
        private static readonly Held<Movement> Steps = new Held<Movement>(
            ("forwardsAcceleration", 8f), ("forwardsSprintAcceleration", 11f), ("forwardsSprintOverspeedAcceleration", 5f),
            ("backwardsAcceleration", 7f), ("backwardsSprintAcceleration", 9f), ("backwardsSprintOverspeedAcceleration", 4f),
            ("brakeAcceleration", 11f), ("drag", 0.7f), ("overspeedDrag", 1.2f),
            ("maxForwardsSpeed", 6.4f), ("maxForwardsSprintSpeed", 8.6f), ("maxBackwardsSpeed", 5.6f), ("maxBackwardsSprintSpeed", 7f),
            ("turnAcceleration", 9f), ("turnBrakeAcceleration", 16f), ("turnMaxSpeed", 2.3f), ("turnDrag", 8f), ("turnOverspeedDrag", 5f));

        private static readonly Held<Skate> Soles = new Held<Skate>(("traction", 9f));

        // These are the game's own.
        private static readonly Held<PlayerBody> Bodies = new Held<PlayerBody>(
            ("slideTurnMultiplier", 2f), ("slideDrag", 0.1f), ("stopDrag", 2.5f), ("balanceRecoveryTime", 5f),
            ("staminaRegenerationRate", 10f), ("sprintStaminaDrainRate", 1.4f), ("jumpStaminaDrain", 0.125f), ("twistStaminaDrain", 0.125f));
        private static readonly Held<VelocityLean> Leans = new Held<VelocityLean>(("angularForceMultiplier", 6f));
        private static readonly Held<Stick> Shafts = new Held<Stick>(("shaftHandleProportionalGain", 500f));
        private static readonly Held<StickPositioner> Hands = new Held<StickPositioner>(("outputMin", -750f), ("outputMax", 750f), ("softCollisionForce", 20f));

        private static readonly int People = LayerMask.GetMask("Player"), AllOfPeople = LayerMask.GetMask("Player", "Player Mesh"),
            Sticks = LayerMask.GetMask("Stick"), Pucks = LayerMask.GetMask("Puck");
        private static readonly AccessTools.FieldRef<SoftCollider, LayerMask> SoftMask = AccessTools.FieldRefAccess<SoftCollider, LayerMask>("layerMask");

        private static float nextLook;

        /// <summary>Curling is on, on this server.</summary>
        private static bool on;

        public static void Start()
        {
            on = true;
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                if (!IsSomebody(player)) continue;
                if (player.PlayerBody) PutOn(player.PlayerBody);
                if (player.Stick) PutOn(player.Stick);
            }
            spawned = null;
        }

        public static void Stop()
        {
            on = false;
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                if (!player) continue;
                if (player.PlayerBody) TakeOff(player.PlayerBody);
                if (player.Stick) TakeOff(player.Stick);
            }
            foreach (var part in passing)
                if (part.Key) part.Key.excludeLayers &= ~part.Value;
            passing.Clear();
        }

        private static bool IsSomebody(Player player) => player && !player.IsReplay;

        public static void PutOn(PlayerBody body)
        {
            if (!on || !IsSomebody(body.Player)) return;
            SkatingPause.Look();
            Steps.Take(body.Movement);
            Soles.Take(body.Skate);
            Bodies.Take(body);
            Leans.Take(body.VelocityLean);
            // Besides what is solid about them, players keep each other at a distance.
            if (body.TryGetComponent<SoftCollider>(out var soft)) SoftMask(soft) &= ~People;
            spawned = body;
            spawnedAt = body.transform.position;
            nextLook = 0f;
        }

        public static void PutOn(Stick stick)
        {
            if (!on || !IsSomebody(stick.Player)) return;
            Shafts.Take(stick);
            Hands.Take(stick.StickPositioner);
            Aim.Take(stick.StickPositioner);
            nextLook = 0f;
        }

        private static void TakeOff(PlayerBody body)
        {
            Steps.Give(body.Movement);
            Soles.Give(body.Skate);
            Bodies.Give(body);
            Leans.Give(body.VelocityLean);
            if (body.TryGetComponent<SoftCollider>(out var soft)) SoftMask(soft) |= People;
        }

        private static void TakeOff(Stick stick)
        {
            Shafts.Give(stick);
            Hands.Give(stick.StickPositioner);
            Aim.Give(stick.StickPositioner);
        }

        // ---- going through each other ----

        /// <summary>What each collider lets through because of us.</summary>
        private static readonly Dictionary<Collider, LayerMask> passing = new Dictionary<Collider, LayerMask>();

        /// <summary>
        /// Every step. Now and then it looks at all colliders again: others make new ones after a player has spawned,
        /// or let sticks hit bodies.
        /// </summary>
        public static void Tick()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 1f;
            foreach (var gone in passing.Keys.Where(c => !c).ToList()) passing.Remove(gone);
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                if (!IsSomebody(player)) continue;
                if (player.PlayerBody) Pass(player.PlayerBody, AllOfPeople | Sticks);
                if (player.Stick) Pass(player.Stick, AllOfPeople | Sticks | Pucks);
            }
        }

        private static void Pass(Component part, int layers)
        {
            foreach (var collider in part.GetComponentsInChildren<Collider>(true))
            {
                int more = layers & ~collider.excludeLayers;
                if (more == 0) continue;
                collider.excludeLayers |= more;
                passing[collider] = passing.TryGetValue(collider, out var before) ? before | more : (LayerMask)more;
            }
        }

        // ---- holding on to it ----

        [HarmonyPatch(typeof(Movement), "FixedUpdate")]
        private static class Walking
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(Movement __instance) => Steps.Hold(__instance);
        }

        [HarmonyPatch(typeof(PlayerBody), "FixedUpdate")]
        private static class Standing
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(PlayerBody __instance) => Bodies.Hold(__instance);
        }

        [HarmonyPatch(typeof(StickPositioner), "FixedUpdate")]
        private static class Reaching
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(StickPositioner __instance) => Hands.Hold(__instance);
        }

        [HarmonyPatch(typeof(Stick), "FixedUpdate")]
        private static class Holding
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(Stick __instance) => Shafts.Hold(__instance);
        }

        // ---- where players start ----

        private static PlayerBody spawned;
        private static Vector3 spawnedAt;

        /// <summary>Players start where curling has them start. Others move them after they have spawned.</summary>
        [HarmonyPatch(typeof(PlayerBody), "OnNetworkPostSpawn")]
        private static class Starting
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(PlayerBody __instance)
            {
                if (on && spawned == __instance && __instance.transform.position != spawnedAt) __instance.transform.position = spawnedAt;
                spawned = null;
            }
        }

        /// <summary>The point a stick is aimed from. Others can move it up or down when they see it made.</summary>
        [HarmonyPatch(typeof(StickPositioner), "Awake")]
        private static class Aim
        {
            private sealed class Point
            {
                public Vector3 Made, Theirs;
                public bool IsOurs;
            }

            private static readonly AccessTools.FieldRef<StickPositioner, Vector3> From = AccessTools.FieldRefAccess<StickPositioner, Vector3>("bladeTargetFocusPointInitialLocalPosition");
            private static readonly ConditionalWeakTable<StickPositioner, Point> points = new ConditionalWeakTable<StickPositioner, Point>();

            // The first one after the game's own.
            [HarmonyPriority(Priority.First)]
            private static void Postfix(StickPositioner __instance) => points.Add(__instance, new Point { Made = From(__instance) });

            public static void Take(StickPositioner hands)
            {
                if (!hands || !points.TryGetValue(hands, out var point) || point.IsOurs) return;
                point.IsOurs = true;
                point.Theirs = From(hands);
                From(hands) = point.Made;
            }

            public static void Give(StickPositioner hands)
            {
                if (!hands || !points.TryGetValue(hands, out var point) || !point.IsOurs) return;
                point.IsOurs = false;
                From(hands) = point.Theirs;
            }
        }
    }
}
