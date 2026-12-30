using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// A broom's head lies flat on the ice. The wheel turns a hockey blade about its shaft, and with Competitive
    /// Adjustments all the way round: on its edge or its toe it would hold the broom up off the ice, and nobody
    /// could sweep. Here the wheel only turns the head to the side, which is all <see cref="BroomView"/> shows of it.
    /// </summary>
    [HarmonyPatch(typeof(Stick), "FixedUpdate")]
    internal static class FlatBlade
    {
        private static readonly AccessTools.FieldRef<Stick, GameObject> Turned = AccessTools.FieldRefAccess<Stick, GameObject>("rotationContainer");

        // After the game has turned it, and before the physics see it.
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Stick __instance)
        {
            if (!Wire.State.Active || !__instance.Player || __instance.Player.IsReplay) return;
            Turned(__instance).transform.localRotation = Quaternion.identity;
        }
    }

    /// <summary>
    /// And the stick is held where the game says. Competitive Adjustments can raise it by as much as a turned blade
    /// would reach into the ice, and pull it back by as much as another mod's blade is longer.
    /// </summary>
    internal static class BladeOnIce
    {
        private const string Aims = "ShootRaycast";
        private static Vector3 placed;

        [HarmonyPatch(typeof(StickPositioner), Aims)]
        private static class First
        {
            [HarmonyPriority(Priority.First)]
            private static void Postfix(GameObject ___bladeTarget) => placed = ___bladeTarget.transform.position;
        }

        [HarmonyPatch(typeof(StickPositioner), Aims)]
        private static class Last
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(StickPositioner __instance, GameObject ___bladeTarget)
            {
                if (!Wire.State.Active || !__instance.Player || __instance.Player.IsReplay) return;
                if (___bladeTarget.transform.position != placed) ___bladeTarget.transform.position = placed;
            }
        }
    }
}
