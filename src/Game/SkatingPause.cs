using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Curling
{
    /// <summary>
    /// Competitive Adjustments can bring its own way of skating, which sets the speed of players itself and so takes
    /// no notice of <see cref="Shoes"/>, and stops throwers who are out of its hands. It pauses while curling is
    /// on, on the server and for the keys of clients. Found by name: without that mod there is nothing to pause.
    /// </summary>
    internal static class SkatingPause
    {
        private const string Mod = "CompetitiveAdjustments", Skating = "CompetitiveSkatingMod.";

        private static readonly HashSet<MethodBase> paused = new HashSet<MethodBase>();
        private static int seen;

        /// <summary>Cheap when no mod has been loaded since the last time.</summary>
        public static void Look()
        {
            var all = AppDomain.CurrentDomain.GetAssemblies();
            if (all.Length == seen) return;
            seen = all.Length;
            foreach (var mod in all.Where(a => a.GetName().Name == Mod))
            {
                Pause(mod, "FixedUpdate_Patch", "Prefix", nameof(Steps));
                Pause(mod, "UpdateInputs_Patch", "Postfix", nameof(Keys));
            }
        }

        public static void Forget()
        {
            paused.Clear();
            seen = 0;
        }

        private static void Pause(Assembly mod, string type, string method, string with)
        {
            var its = mod.GetType(Skating + type)?.GetMethod(method, AccessTools.all);
            if (its == null)
            {
                Log.Warn($"{Mod} no longer has {Skating}{type}.{method}. With its own skating on, players move differently in curling");
                return;
            }
            if (paused.Add(its)) Plugin.Patches?.Patch(its, prefix: new HarmonyMethod(typeof(SkatingPause), with));
        }

        private static bool Steps() => !Wire.State.Active;

        private static bool Keys(PlayerInput __0)
        {
            if (!Wire.State.Active) return true;
            // It holds these down itself, and would only let go of them when it is asked again.
            __0.LateralLeftInput.ClientValue = false;
            __0.LateralRightInput.ClientValue = false;
            return false;
        }
    }
}
