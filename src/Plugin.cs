using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    public class Plugin : IPuckPlugin
    {
        public const string Id = "amiki.curling";

        public static readonly Version Version = typeof(Plugin).Assembly.GetName().Version;

        private Harmony harmony;

        /// <summary>For patches on things that may not be there.</summary>
        internal static Harmony Patches { get; private set; }

        /// <summary>A file that came with the mod.</summary>
        public static string File(string folder, string name) =>
            Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? "", folder, name);

        public bool OnEnable()
        {
            try
            {
                OneCopy.TurnOffOthers();
                // With the version, so that another copy that goes off takes only its own patches with it.
                Patches = harmony = new Harmony(Id + " " + Version);
                harmony.PatchAll(typeof(Plugin).Assembly);
                People.Patch(harmony);
                Runner.Create();
                Runner.Ticked += OneCopy.Tick;
                Runner.Ticked += Wire.Tick;
                Runner.Ticked += People.Tick;
                if (!ApplicationManager.IsDedicatedGameServer) ClientSide.Start();
                GameModes.Register(CurlingGameMode.ModeName, new CurlingGameMode());
                Log.Info("enabled, version " + Version);
                return true;
            }
            catch (Exception e)
            {
                Log.Error("could not start: " + e);
                OnDisable();
                return false;
            }
        }

        public bool OnDisable()
        {
            GameModes.Unregister(CurlingGameMode.ModeName);
            ClientSide.Stop();
            Wire.Shutdown();
            Runner.Remove();
            harmony?.UnpatchSelf();
            Patches = harmony = null;
            SkatingPause.Forget();
            Log.Info("disabled");
            return true;
        }
    }

    internal static class Log
    {
        public static void Info(string message) => Debug.Log("[Curling] " + message);
        public static void Warn(string message) => Debug.LogWarning("[Curling] " + message);
        public static void Error(string message) => Debug.LogError("[Curling] " + message);
    }
}
