using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Dem's Scenery Loader, a mod that some players have, puts another building around the rink. That one and our hall
    /// would stand in each other, so it is down while ours is up, and put up again after. The loader does both itself,
    /// and what the player has chosen in it stays as it is. For players without that mod nothing happens here.
    /// </summary>
    internal static class OtherScenery
    {
        private const string Mod = "SceneryChanger", Loader = "SceneryChanger.Services.RinkSceneLoader";

        private static Harmony patches;
        private static MethodInfo load, unload;
        private static object[] asked;          // what it was last asked to put up
        private static bool away, mine;

        public static void Start(Harmony harmony)
        {
            patches = harmony;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;     // it may start after us
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) Look(assembly);
        }

        public static void Stop()
        {
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            load = unload = null;
            Forget();
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs loaded)
        {
            if (loaded.LoadedAssembly.GetName().Name == Mod) Runner.NextFrame(() => Look(loaded.LoadedAssembly));
        }

        private static void Look(Assembly assembly)
        {
            if (assembly.GetName().Name != Mod) return;
            try
            {
                var loader = assembly.GetType(Loader, true);
                var up = AccessTools.Method(loader, "LoadSceneAsync");
                var down = AccessTools.Method(loader, "UnloadSceneAsync", new[] { typeof(Action<bool>) });
                if (up == null || down == null) throw new MissingMethodException(Loader);
                patches.Patch(up, prefix: new HarmonyMethod(typeof(OtherScenery), nameof(Loading)));
                patches.Patch(down, prefix: new HarmonyMethod(typeof(OtherScenery), nameof(Unloading)));
                load = up;
                unload = down;
            }
            catch (Exception e)
            {
                Log.Warn("the Scenery Loader is not one we know, its building may stand in the curling hall: " + e.Message);
            }
        }

        /// <summary>Our hall goes up.</summary>
        /// <param name="done">Called when the game's own arena is back, if there was another.</param>
        public static void PutAway(Level level, Action done)
        {
            if (away) return;
            away = true;
            if (asked == null) return;
            Ask(unload, (Action<bool>)(_ =>
            {
                SeatCrowd(level);
                done();
            }));
        }

        /// <summary>
        /// The loader takes the crowd's places out of the arena and doesn't put them back with the rest. Without them
        /// the stands would stay empty. When its building comes back, it takes these out again.
        /// </summary>
        private static void SeatCrowd(Level level)
        {
            if (!level) return;
            foreach (Transform booth in level.transform)
            {
                if (!booth.name.StartsWith("Spectator Booth", StringComparison.Ordinal)) continue;
                var places = booth.Find("Positions");
                if (!places) continue;
                foreach (Transform place in places)
                    if (!place.GetComponent<CrowdPosition>()) place.gameObject.AddComponent<CrowdPosition>();
            }
        }

        /// <summary>Our hall is gone and the arena stays.</summary>
        public static void BringBack()
        {
            if (!away) return;
            away = false;
            if (asked != null) Ask(load, asked);
        }

        /// <summary>The arena is gone as well. The loader starts anew with the next.</summary>
        public static void Forget()
        {
            away = false;
            asked = null;
        }

        private static void Ask(MethodInfo what, params object[] with)
        {
            if (what == null) return;
            mine = true;
            try { what.Invoke(null, with); }
            catch (Exception e) { Log.Warn("the Scenery Loader did not do what it was asked: " + e.GetBaseException().Message); }
            finally { mine = false; }
        }

        // ---- somebody else asks the loader: the server, its settings, the player ----

        private static bool Loading(object[] __args)
        {
            if (mine) return true;
            asked = __args;
            return !away;       // later, when our hall is gone
        }

        private static void Unloading()
        {
            if (!mine) asked = null;
        }
    }
}
