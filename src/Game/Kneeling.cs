using System.Collections.Generic;
using HarmonyLib;
using Unity.Netcode;

namespace Curling
{
    /// <summary>Server: throwers are down on the ice the way the game has them slide, whatever keys they press.</summary>
    [HarmonyPatch(typeof(PlayerBody), "ApplyInputs")]
    internal static class Kneeling
    {
        private static readonly AccessTools.FieldRef<PlayerBody, NetworkVariable<bool>> IsSliding =
            AccessTools.FieldRefAccess<PlayerBody, NetworkVariable<bool>>("isSliding");
        private static readonly AccessTools.FieldRef<PlayerBody, NetworkVariable<bool>> IsSprinting =
            AccessTools.FieldRefAccess<PlayerBody, NetworkVariable<bool>>("isSprinting");
        private static readonly AccessTools.FieldRef<PlayerBody, NetworkVariable<bool>> IsExtendedLeft =
            AccessTools.FieldRefAccess<PlayerBody, NetworkVariable<bool>>("isExtendedLeft");
        private static readonly AccessTools.FieldRef<PlayerBody, NetworkVariable<bool>> IsExtendedRight =
            AccessTools.FieldRefAccess<PlayerBody, NetworkVariable<bool>>("isExtendedRight");

        private static readonly HashSet<PlayerBody> down = new HashSet<PlayerBody>();

        public static void Down(PlayerBody body)
        {
            down.RemoveWhere(b => !b);
            down.Add(body);
        }

        public static void Up(PlayerBody body) => down.Remove(body);

        private static void Postfix(PlayerBody __instance)
        {
            if (down.Count == 0 || !down.Contains(__instance)) return;
            IsSliding(__instance).Value = true;
            IsSprinting(__instance).Value = false;
            IsExtendedLeft(__instance).Value = false;
            IsExtendedRight(__instance).Value = false;
        }
    }
}
