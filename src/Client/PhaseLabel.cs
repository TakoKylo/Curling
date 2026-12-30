using HarmonyLib;

namespace Curling
{
    /// <summary>The scoreboard's words for what is going on: ends, not periods.</summary>
    [HarmonyPatch(typeof(GameplayUtils), nameof(GameplayUtils.GetHumanizedGamePhase))]
    internal static class PhaseLabel
    {
        private static void Postfix(GamePhase phase, int period, bool isOvertime, ref string __result)
        {
            if (!Wire.State.Active) return;
            switch (phase)
            {
                case GamePhase.Warmup:
                    __result = "OPEN ICE";
                    break;
                case GamePhase.PreGame:
                    __result = "LAST STONES";
                    break;
                case GamePhase.FaceOff:
                    __result = "GET READY";
                    break;
                case GamePhase.Play:
                    __result = isOvertime ? "EXTRA END" : "END " + period;
                    break;
                case GamePhase.BlueScore:
                case GamePhase.RedScore:
                    __result = "END WON";
                    break;
                case GamePhase.Intermission:
                    __result = "BLANK END";
                    break;
            }
        }
    }
}
