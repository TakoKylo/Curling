using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Numbers inside one of the game's parts that are curling's for as long as it is on, whoever else writes there.
    /// Competitive Adjustments sets many of them, some when a player spawns and some in every step. What somebody
    /// else wrote last is what the part gets back at the end, so that hockey goes on with it.
    /// </summary>
    internal sealed class Held<T> where T : Component
    {
        private readonly List<AccessTools.FieldRef<T, float>> fields = new List<AccessTools.FieldRef<T, float>>();
        private readonly List<float> ours = new List<float>();
        private readonly Dictionary<T, float[]> theirs = new Dictionary<T, float[]>();

        public Held(params (string Name, float Value)[] numbers)
        {
            foreach (var (name, value) in numbers)
            {
                if (AccessTools.Field(typeof(T), name)?.FieldType != typeof(float))
                {
                    Log.Warn($"the game no longer has {typeof(T).Name}.{name}, so curling plays a little differently");
                    continue;
                }
                fields.Add(AccessTools.FieldRefAccess<T, float>(name));
                ours.Add(value);
            }
        }

        public void Take(T part)
        {
            if (!part || theirs.ContainsKey(part)) return;
            foreach (var gone in theirs.Keys.Where(p => !p).ToList()) theirs.Remove(gone);
            theirs[part] = fields.Select(field => field(part)).ToArray();
            for (int i = 0; i < fields.Count; i++) fields[i](part) = ours[i];
        }

        /// <summary>Ours again, where somebody wrote since.</summary>
        public void Hold(T part)
        {
            if (theirs.Count == 0 || !theirs.TryGetValue(part, out var was)) return;
            for (int i = 0; i < was.Length; i++)
            {
                ref float now = ref fields[i](part);
                if (now == ours[i]) continue;
                was[i] = now;
                now = ours[i];
            }
        }

        public void Give(T part)
        {
            if (!part || !theirs.TryGetValue(part, out var was)) return;
            Hold(part);
            theirs.Remove(part);
            for (int i = 0; i < was.Length; i++) fields[i](part) = was[i];
        }
    }
}
