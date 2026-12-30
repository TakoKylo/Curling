using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>Nobody has skates on in curling: the scraping of them is off, and people are heard to walk.</summary>
    internal static class Steps
    {
        private const float Stride = 0.82f;
        /// <summary>Slower than this it is only standing about.</summary>
        private const float Slowest = 0.5f;

        private sealed class Walk
        {
            public Vector3 Last;
            public float Gone;
            public AudioSource Skates;
        }

        private static readonly AccessTools.FieldRef<PlayerBody, SynchronizedAudio> Skating = AccessTools.FieldRefAccess<PlayerBody, SynchronizedAudio>("iceAudioSource");
        private static readonly Dictionary<PlayerBody, Walk> walks = new Dictionary<PlayerBody, Walk>();
        private static readonly List<PlayerBody> gone = new List<PlayerBody>();

        public static void Tick()
        {
            foreach (var body in PlayerRegistry.GetPlayerBodies())
            {
                if (!body) continue;
                if (!walks.TryGetValue(body, out var walk)) walks[body] = walk = Begin(body);
                var at = body.transform.position;
                var step = at - walk.Last;
                walk.Last = at;
                float height = at.y;
                step.y = 0f;
                float length = step.magnitude, speed = Time.deltaTime > 0f ? length / Time.deltaTime : 0f;
                // In the air, down on the ice, or suddenly somewhere else.
                if (speed < Slowest || speed > 20f || height > 0.25f || body.IsSliding || Wire.State.TryGetThrow(body.Player ? body.Player.NetworkObjectId : 0, out _)) continue;
                walk.Gone += length;
                // Longer steps when running.
                if (walk.Gone < Stride * (1f + 0.07f * speed)) continue;
                walk.Gone = 0f;
                bool onIce = Mathf.Abs(at.x - Plan.Centre(Plan.SheetAt(at.x))) <= Plan.HalfSheet && Mathf.Abs(at.z) <= Plan.End;
                Sounds.Play("step", new Vector3(at.x, 0.05f, at.z), (onIce ? 0.5f : 0.3f) * Mathf.Lerp(0.5f, 1f, speed / 7f), 2f, onIce ? 1f : 0.8f, 180);
            }
            foreach (var body in walks.Keys)
                if (!body) gone.Add(body);
            foreach (var body in gone) walks.Remove(body);
            gone.Clear();
        }

        private static Walk Begin(PlayerBody body)
        {
            var walk = new Walk { Last = body.transform.position };
            var skates = Skating(body);
            if (skates && skates.TryGetComponent(out AudioSource source) && !source.mute)
            {
                source.mute = true;
                walk.Skates = source;
            }
            return walk;
        }

        /// <summary>Skates on again.</summary>
        public static void Clear()
        {
            foreach (var walk in walks.Values)
                if (walk.Skates) walk.Skates.mute = false;
            walks.Clear();
        }
    }
}
