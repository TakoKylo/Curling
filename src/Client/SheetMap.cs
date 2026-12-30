using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Curling
{
    /// <summary>
    /// The game's minimap with the four sheets on it instead of the hockey rink, and stones for pucks. In a match the
    /// sheet it is played on stands out. Its settings are still the game's, but the players are left out. Who has no
    /// background on it would see the stones float over the ice, so they get none of it.
    /// </summary>
    internal static class SheetMap
    {
        private static readonly Color Carpet = new Color(0.09f, 0.15f, 0.40f), Ice = new Color(0.86f, 0.90f, 0.94f), Line = new Color(0.12f, 0.16f, 0.24f, 0.75f);
        private static readonly Color Green = new Color32(0x00, 0x6B, 0x3A, 255), White = new Color(0.97f, 0.98f, 0.99f), Lime = new Color32(0x8D, 0xC6, 0x3F, 255);
        private static readonly Color Granite = new Color(0.16f, 0.17f, 0.19f);

        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Minimap = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("minimap");
        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Background = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("background");
        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Foreground = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("foreground");
        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Content = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("content");
        private static readonly AccessTools.FieldRef<UIMinimap, KeyedElementList<Puck>> Pucks = AccessTools.FieldRefAccess<UIMinimap, KeyedElementList<Puck>>("puckRows");

        private static UIMinimap map;
        private static float nextLook;
        private static VisualElement host, floor;
        private static VisualElement[] replaced;
        private static Action<MeshGenerationContext> puckPaint;     // the game's, or that of a mod with colours for the puck

        /// <summary>What part of the arena the map shows. Competitive Adjustments makes that larger or smaller with the arena, and the hall stays as it is.</summary>
        private static Bounds? theirs;

        // What it shows now.
        private static Bounds bounds;
        private static bool blue;
        private static int sheet;

        /// <summary>Where it is on the screen, when it is.</summary>
        public static Rect? OnScreen => host != null && map && map.IsVisible && HasBackground && host.worldBound.width > 0f ? host.worldBound : (Rect?)null;

        private static bool HasBackground => SettingsManager.MinimapBackgroundOpacity > 0.05f;

        public static void Tick()
        {
            if (!map)
            {
                if (Time.unscaledTime < nextLook) return;
                nextLook = Time.unscaledTime + 1f;
                map = Object.FindAnyObjectByType<UIMinimap>(FindObjectsInactive.Include);
                if (!map) return;
            }
            // The game rebuilds its interface now and then.
            var now = Minimap(map);
            if (now == null) return;
            if (now != host)
            {
                Restore();
                Build(now);
            }
            if (ClientSide.Level && map.Bounds != ClientSide.Level.Bounds)
            {
                theirs = map.Bounds;
                map.Bounds = ClientSide.Level.Bounds;
            }
            if (!map.IsVisible) return;
            bool isBlue = PlayerRegistry.LocalPlayer && PlayerRegistry.LocalPlayer.Team == PlayerTeam.Blue;
            int playing = Wire.State.Match ? Wire.State.Sheet : -1;
            if (map.Bounds != bounds || isBlue != blue || playing != sheet)
            {
                bounds = map.Bounds;
                blue = isBlue;
                sheet = playing;
                floor.MarkDirtyRepaint();
            }
            floor.style.opacity = SettingsManager.MinimapBackgroundOpacity;
        }

        /// <summary>Gives the rink back.</summary>
        public static void Restore()
        {
            if (theirs is Bounds before && map) map.Bounds = before;
            theirs = null;
            if (host == null) return;
            floor.RemoveFromHierarchy();
            foreach (var part in replaced)
                if (part != null) part.style.display = StyleKeyword.Null;
            host = null;
            if (!map) return;
            Content(map).style.visibility = StyleKeyword.Null;
            ShowPlayers(StyleKeyword.Null);
            Stones().ForEach(stone => Paint(stone, puckPaint));
        }

        private static void Build(VisualElement minimap)
        {
            host = minimap;
            replaced = new[] { Background(map), Foreground(map) };
            foreach (var part in replaced)
                if (part != null) part.style.display = DisplayStyle.None;
            floor = new VisualElement { name = "Curling Sheets", pickingMode = PickingMode.Ignore, generateVisualContent = Draw };
            floor.style.position = Position.Absolute;
            floor.style.left = floor.style.right = floor.style.top = floor.style.bottom = 0;
            // Under everything that moves.
            host.Insert(0, floor);
            bounds = default;
            Refresh();
        }

        /// <summary>The game puts everybody and everything that is new on its map here.</summary>
        [HarmonyPatch(typeof(UIMinimap), "Render")]
        private static class NewOnIt
        {
            private static void Postfix(UIMinimap __instance)
            {
                if (__instance == map) Refresh();
            }
        }

        /// <summary>Stones in the colours of their teams and no players, whatever the game and other mods have put on it since.</summary>
        public static void Refresh()
        {
            if (host == null || !map) return;
            Content(map).style.visibility = HasBackground ? StyleKeyword.Null : Visibility.Hidden;
            ShowPlayers(DisplayStyle.None);
            Stones().ForEach(stone =>
            {
                if (stone.generateVisualContent != DrawStone) puckPaint = stone.generateVisualContent;
                Paint(stone, DrawStone);
            });
        }

        /// <summary>And their sticks.</summary>
        private static void ShowPlayers(StyleEnum<DisplayStyle> how)
        {
            Content(map).Query<VisualElement>("Player").ForEach(player => player.style.display = how);
            Content(map).Query<VisualElement>(null, "minimapStick").ForEach(stick => stick.style.display = how);
        }

        // ---- drawing ----

        /// <summary>The way the game places players on it: your own half is at the bottom.</summary>
        private static Vector2 On(Rect rect, float x, float z)
        {
            float turn = blue ? 1f : -1f;
            return rect.center + new Vector2(-(turn * x + bounds.center.x) / bounds.size.x * rect.width, (turn * z + bounds.center.z) / bounds.size.z * rect.height);
        }

        private static void Draw(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            if (!map || !(bounds.size.x > 0f) || !(bounds.size.z > 0f) || !(rect.width > 0f)) return;
            var painter = context.painter2D;
            float metre = rect.width / bounds.size.x;
            const float edge = 1.4f;
            float wide = 1.5f * Plan.Pitch + Plan.HalfSheet + edge, longest = Plan.End + edge;
            Fill(painter, rect, -wide, -longest, wide, longest, Carpet);
            for (int i = 0; i < Plan.Sheets; i++)
            {
                float x = Plan.Centre(i), quiet = sheet < 0 || sheet == i ? 1f : 0.45f;
                Fill(painter, rect, x - Plan.HalfSheet, -Plan.End, x + Plan.HalfSheet, Plan.End, Quiet(Ice, quiet));
                foreach (int end in new[] { -1, 1 })
                {
                    var tee = On(rect, x, end * Plan.Tee);
                    UIUtils.FillCircle(painter, tee, Plan.TwelveFoot * metre, Quiet(Green, quiet));
                    UIUtils.FillCircle(painter, tee, Plan.EightFoot * metre, Quiet(White, quiet));
                    UIUtils.FillCircle(painter, tee, Plan.FourFoot * metre, Quiet(Lime, quiet));
                    Stroke(painter, rect, x - Plan.HalfSheet, end * Plan.Hog, x + Plan.HalfSheet, end * Plan.Hog, 1.5f, Quiet(Line, quiet));
                    Stroke(painter, rect, x - 0.5f, end * Plan.Hack, x + 0.5f, end * Plan.Hack, 1.5f, Quiet(Line, quiet));
                }
            }
        }

        private static Color Quiet(Color color, float share) => new Color(color.r, color.g, color.b, color.a * share);

        private static void Fill(Painter2D painter, Rect rect, float x0, float z0, float x1, float z1, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(On(rect, x0, z0));
            painter.LineTo(On(rect, x1, z0));
            painter.LineTo(On(rect, x1, z1));
            painter.LineTo(On(rect, x0, z1));
            painter.ClosePath();
            painter.Fill();
        }

        private static void Stroke(Painter2D painter, Rect rect, float x0, float z0, float x1, float z1, float width, Color color)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(On(rect, x0, z0));
            painter.LineTo(On(rect, x1, z1));
            painter.Stroke();
        }

        // ---- the stones ----

        private static UQueryBuilder<VisualElement> Stones() => Content(map).Query<VisualElement>(null, "minimapPuck");

        private static void Paint(VisualElement stone, Action<MeshGenerationContext> how)
        {
            stone.generateVisualContent = how;
            stone.MarkDirtyRepaint();
        }

        private static Puck PuckOf(VisualElement dot)
        {
            var rows = map ? Pucks(map) : null;
            if (rows == null) return null;
            foreach (KeyValuePair<Puck, VisualElement> row in rows)
                if (row.Value == dot || row.Value.Contains(dot)) return row.Key;
            return null;
        }

        private static void DrawStone(MeshGenerationContext context)
        {
            var puck = PuckOf(context.visualElement);
            if (!puck || !Wire.State.TryGetStone(puck.NetworkObjectId, out var stone))
            {
                puckPaint?.Invoke(context);
                return;
            }
            var rect = context.visualElement.contentRect;
            float radius = Mathf.Min(rect.width, rect.height) / 2f;
            if (!(radius > 0f)) return;
            UIUtils.FillCircle(context.painter2D, rect.center, radius, Granite);
            UIUtils.FillCircle(context.painter2D, rect.center, radius * 0.66f, PlayerUtils.GetTeamColor(stone.Team));
        }
    }
}
