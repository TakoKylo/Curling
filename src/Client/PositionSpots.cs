using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace Curling
{
    /// <summary>The names curling has for the positions, in the order they throw. There are no goalies.</summary>
    internal static class PositionSpots
    {
        /// <summary>Where you pick one.</summary>
        [HarmonyPatch(typeof(UIPositionSelect), "UpdatePosition")]
        private static class Picking
        {
            private static void Postfix(PlayerPosition playerPosition, VisualElement visualElement)
            {
                if (!Wire.State.Active) return;
                if (playerPosition.Role == PlayerRole.Goalie) UIUtils.SetShown(visualElement, false);
                else if (visualElement.Q<Button>() is Button button) button.text = ShortNameOf(playerPosition.Name);
            }
        }

        /// <summary>Yours, in the corner of the screen.</summary>
        [HarmonyPatch(typeof(UIHUD), "Render")]
        private static class Corner
        {
            private static void Postfix(Label ___teamIndicatorPosition)
            {
                if (Wire.State.Active && ___teamIndicatorPosition != null) ___teamIndicatorPosition.text = NameOf(___teamIndicatorPosition.text);
            }
        }

        /// <summary>Everybody's, in the list of players.</summary>
        [HarmonyPatch(typeof(UIScoreboard), "GetPositionText")]
        private static class Listed
        {
            private static void Postfix(ref string __result)
            {
                if (Wire.State.Active) __result = NameOf(__result);
            }
        }

        public static string NameOf(string position)
        {
            switch (position)
            {
                case "C": return "LEAD";
                case "LW": return "SECOND";
                case "RW": return "THIRD";
                case "LD": return "SKIP";
                case "RD": return "FIFTH";
                default: return position;
            }
        }

        /// <summary>For the rings you pick one from, which have room for four letters.</summary>
        private static string ShortNameOf(string position)
        {
            switch (NameOf(position))
            {
                case "SECOND": return "2ND";
                case "THIRD": return "3RD";
                case "FIFTH": return "5TH";
                default: return NameOf(position);
            }
        }

        /// <summary>The game only looks again when something it knows of changes, and the mode isn't.</summary>
        public static void Redraw()
        {
            var again = AccessTools.Method(typeof(UIView), "MarkDirty");
            foreach (var screen in new UIView[] { Object.FindAnyObjectByType<UIPositionSelect>(), Object.FindAnyObjectByType<UIHUD>(), Object.FindAnyObjectByType<UIScoreboard>() })
                if (screen) again.Invoke(screen, null);
        }
    }
}
