using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Curling
{
    /// <summary>
    /// What curling adds to the screen: the stones each team has left and who has the hammer, under the scoreboard;
    /// the far house from above, at the right; and one small card with your keys, or whose stone it is, or what has
    /// just happened. All of it is on the glass of the game's own toasts.
    /// </summary>
    internal static class Hud
    {
        private const float NewsSeconds = 3.5f, WelcomeSeconds = 9f;
        private const int TitleSize = 15, DetailSize = 12, KeySize = 11;
        private const int LongestName = 16;
        private const float DotSize = 10f, DotGap = 2f;
        private const float Margin = 24f;
        /// <summary>How close to a stone you are for the card to be about sweeping.</summary>
        private const float SweepNear = 7f;
        /// <summary>Somebody who has swept this many seconds knows how it is done.</summary>
        private const float Learned = 2.5f;

        private static readonly Color Amber = new Color(1f, 0.80f, 0.28f), Quiet = new Color(0.93f, 0.94f, 0.96f);

        private static VisualElement root, stones, blueDots, redDots, blueHammer, redHammer, houseSpot, houseGlass, card, cardGlass, keys, meter, meterFill;
        private static HouseCard house;
        private static Label weight, title, detail;
        private static string stonesShown, cardShown;
        private static float nextDraw, houseRight, houseTop;

        private static string news, newsDetail;
        private static Color newsColor;
        private static float newsUntil, welcomeUntil, sweptFor;
        private static PlayerBody welcomed;

        public static void Tick()
        {
            var screen = Managers.UI ? Managers.UI.RootVisualElement : null;
            if (screen == null || !Glass.Ready) return;
            // The game rebuilds its interface now and then.
            if (root == null || root.parent != screen)
            {
                Remove();
                Build();
                screen.Insert(0, root);     // under the game's own menus
            }
            bool on = Wire.State.Active && GlobalStateManager.UIPhase == UIPhase.Playing && SettingsManager.ShowGameUserInterface;
            Show(root, on);
            if (!on) return;
            ShowStones();
            ShowHouse();
            ShowCard();
        }

        public static void Remove()
        {
            root?.RemoveFromHierarchy();
            root = null;
            stonesShown = cardShown = null;
            newsUntil = 0f;
        }

        // ---- news ----

        public static void Report(GameEvent happening)
        {
            string team = happening.Team == PlayerTeam.Red ? "RED" : "BLUE", name = NameOf(Find(happening.Subject), happening.Team);
            switch (happening.What)
            {
                case Happening.HogLine:
                    Tell("HOG LINE", $"{name} let go too late. The stone is out.", Amber);
                    break;
                case Happening.TooShort:
                    Tell("TOO SHORT", "It has to get over the far hog line. The stone is out.", Amber);
                    break;
                case Happening.TimeUp:
                    Tell("TIME'S UP", $"{name} loses the stone.", Amber);
                    break;
                case Happening.GuardPutBack:
                    Tell("PUT BACK", $"No guard may be knocked out before stone {(int)happening.Amount + 1}.", Amber);
                    break;
                case Happening.EndScored:
                    Tell($"{team} SCORES {(int)happening.Amount}", null, Ink(happening.Team));
                    break;
                case Happening.BlankEnd:
                    Tell("BLANK END", $"Nobody scores. {Inked(team, happening.Team)} keeps the hammer.", Color.white);
                    break;
                case Happening.ExtraEnd:
                    Tell("EXTRA END", $"It is a draw. {Inked(team, happening.Team)} has the hammer.", Color.white);
                    break;
                case Happening.HammerDrawn:
                    Tell($"{team} HAS THE HAMMER", "They throw the last stone of this end.", Ink(happening.Team));
                    break;
            }
        }

        private static void Tell(string text, string more, Color color)
        {
            news = text;
            newsDetail = more;
            newsColor = color;
            newsUntil = Time.unscaledTime + NewsSeconds;
        }

        // ---- the stones that are left ----

        private static void ShowStones()
        {
            var state = Wire.State;
            Show(stones, state.Match);
            if (!state.Match) return;
            var inHand = state.Throws.Length > 0 && state.TryGetStone(state.Throws[0].Stone, out var held) ? held.Team : PlayerTeam.None;
            string now = $"{state.PerTeam} {state.BlueUsed} {state.RedUsed} {inHand} {state.Hammer}";
            if (now == stonesShown) return;
            stonesShown = now;
            Fill(blueDots, PlayerTeam.Blue, state.PerTeam, state.BlueUsed, inHand == PlayerTeam.Blue, true);
            Fill(redDots, PlayerTeam.Red, state.PerTeam, state.RedUsed, inHand == PlayerTeam.Red, false);
            blueHammer.style.visibility = state.Hammer == PlayerTeam.Blue ? Visibility.Visible : Visibility.Hidden;
            redHammer.style.visibility = state.Hammer == PlayerTeam.Red ? Visibility.Visible : Visibility.Hidden;
        }

        /// <summary>The first to go are the ones furthest from the middle. The one in somebody's hand has a bright rim.</summary>
        private static void Fill(VisualElement row, PlayerTeam team, int all, int used, bool inHand, bool fromTheRight)
        {
            row.Clear();
            for (int i = 0; i < all; i++)
            {
                int fromMiddle = fromTheRight ? all - 1 - i : i, left = all - used;
                bool held = inHand && fromMiddle == left;
                var color = PlayerUtils.GetTeamColor(team);
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.style.width = dot.style.height = DotSize;
                dot.style.marginLeft = dot.style.marginRight = DotGap;
                Round(dot, DotSize / 2f);
                dot.style.backgroundColor = fromMiddle < left || held ? color : new Color(0f, 0f, 0f, 0.45f);
                Border(dot, held ? 2f : 1f, held ? Color.white : fromMiddle < left ? new Color(1f, 1f, 1f, 0.55f) : new Color(color.r, color.g, color.b, 0.6f));
                row.Add(dot);
            }
        }

        private static void DrawHammer(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            painter.strokeColor = Amber;
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(3f, 12f));
            painter.LineTo(new Vector2(9f, 6f));
            painter.Stroke();
            painter.lineCap = LineCap.Butt;
            painter.lineWidth = 5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(6f, 2.5f));
            painter.LineTo(new Vector2(12.5f, 9f));
            painter.Stroke();
        }

        // ---- the house ----

        private static void ShowHouse()
        {
            bool on = Wire.State.Match || Turn.Stone;
            Show(houseSpot, on);
            if (!on) return;
            if (Time.unscaledTime >= nextDraw)
            {
                nextDraw = Time.unscaledTime + 0.03f;
                house.MarkDirtyRepaint();
            }
            string words = "";
            bool isShort = false;
            if (Turn.Throw is ThrowInfo now && now.Stage == DeliveryStage.InHack) words = now.Handle > 0 ? "CURLS RIGHT" : "CURLS LEFT";
            // What somebody else is still pushing isn't anything yet.
            else if (Turn.Stone && (Turn.IsMine || Turn.Runs) && Forecast.IsOn && Wire.State.Guide) words = WeightOf(Forecast.AtHogLine, out isShort);
            else if (Wire.State.Match && Scoring.Points > 0) words = $"{(Scoring.Team == PlayerTeam.Blue ? "BLUE" : "RED")} LIES {Scoring.Points}";
            if (weight.text != words) weight.text = words;
            weight.style.color = isShort ? Amber : !Turn.Stone && Scoring.Points > 0 ? Ink(Scoring.Team) : Color.white;

            // At the right in the middle, unless the minimap is there.
            float height = root.layout.height, high = Mathf.Max(1f, houseSpot.layout.height), wide = Mathf.Max(1f, houseSpot.layout.width);
            float right = Margin, top = (height - high) * 0.5f;
            if (SheetMap.OnScreen is Rect there)
            {
                var map = root.WorldToLocal(there);
                if (map.xMax > root.layout.width - Margin - wide && map.yMin < top + high + 12f && map.yMax > top - 12f)
                {
                    if (map.yMax + 12f + high < height - Margin) top = map.yMax + 12f;
                    else if (map.yMin - 12f - high > Margin) top = map.yMin - 12f - high;
                    else right = root.layout.width - map.xMin + 12f;
                }
            }
            if (float.IsNaN(top) || Mathf.Abs(right - houseRight) + Mathf.Abs(top - houseTop) < 0.5f) return;
            houseSpot.style.right = houseRight = right;
            houseSpot.style.top = houseTop = top;
        }

        /// <summary>What curlers call how hard a stone is thrown, by where it would stop.</summary>
        private static string WeightOf(double speed, out bool isShort)
        {
            double along = Ice.Reach(speed) - Plan.Hog - Plan.Tee;
            isShort = Rules.IsShort(along);
            if (isShort) return "TOO SHORT";
            if (along < -Plan.TwelveFoot - Plan.StoneRadius) return "GUARD";
            if (along <= Plan.TwelveFoot + Plan.StoneRadius) return "DRAW";
            if (along < Plan.End - Plan.Tee) return "BACK WEIGHT";
            return speed < 8 ? "TAKEOUT" : "PEEL";
        }

        // ---- the card ----

        private static void ShowCard()
        {
            var me = PlayerRegistry.LocalPlayer;
            var state = Wire.State;
            var body = me && PlayerUtils.IsPlayingTeam(me.Team) ? me.PlayerBody : null;
            bool sweeps = body && Turn.Runs && Turn.IsOurs && !Turn.Stone.Info.Out && Turn.Stone.Speed > 0.1f
                && (body.transform.position - Turn.Stone.Position).sqrMagnitude < SweepNear * SweepNear;
            float swept = Turn.Runs ? Wire.SweptOf(Turn.Stone.Info.Id) : 0f;
            if (sweeps && swept > 0.3f) sweptFor += Time.deltaTime;
            bool metered = Turn.Runs && Turn.IsOurs && (sweeps || swept > 0f);
            Show(meter, metered);
            if (metered) meterFill.style.width = Length.Percent(100f * swept);

            if (body && body != welcomed)
            {
                welcomed = body;
                if (welcomeUntil == 0f) welcomeUntil = Time.unscaledTime + WelcomeSeconds;
            }

            if (Turn.IsMine) MyThrow(Turn.Throw.Value);
            else if (Time.unscaledTime < newsUntil) Fill("news " + news + newsDetail, newsColor, news, newsDetail ?? $"{GlobalStateManager.GameState.BlueScore} - {GlobalStateManager.GameState.RedScore}");
            else if (sweeps && sweptFor < Learned) Fill("learn", Color.white, "SWEEP", "It goes further, and straighter.", ("MOUSE", "back and forth, fast, in front of the stone"));
            else if (metered) Fill("sweeping", Color.white, "SWEEPING", null);
            else if (state.Match && Turn.Throw is ThrowInfo other && Turn.Stone) Theirs(other);
            else if (body && !state.Match && Time.unscaledTime < welcomeUntil && !AtHack(body)) Fill("welcome", Color.white, "OPEN ICE", "Go to a hack to throw a stone, or sweep somebody else's.");
            else if (body && !state.Match && !Turn.Stone && AtHack(body)) Fill("hack", Color.white, "HACK", null, (KeyOf(InputManager.SlideAction), "take a stone"));
            else Show(card, false);
        }

        private static bool AtHack(PlayerBody body) => CurlingGameMode.TryGetHack(body.transform.position, out _, out _);

        private static void MyThrow(ThrowInfo now)
        {
            string number = Wire.State.Match && Wire.State.TryGetStone(now.Stone, out var stone) ? $"YOUR STONE, {stone.Number} OF {Wire.State.PerTeam}" : "YOUR STONE";
            string forward = KeyOf(InputManager.MoveForwardAction), back = KeyOf(InputManager.MoveBackwardAction);
            if (now.Stage == DeliveryStage.InHack)
            {
                var all = new List<(string, string)>
                {
                    ("MOUSE", "aim"), (KeyOf(InputManager.TurnLeftAction) + " / " + KeyOf(InputManager.TurnRightAction), "curl"),
                    (forward, "push off"), (KeyOf(InputManager.SprintAction) + " + " + forward, "hard"),
                };
                if (!Wire.State.Match) all.Add((KeyOf(InputManager.SlideAction), "put it back"));
                Fill("hack " + number, Color.white, number, null, all.ToArray());
            }
            else Fill("slide", Color.white, "SLIDE", "It lets go by itself at the hog line.", (forward, "faster"), (back, "slower"), (KeyOf(InputManager.JumpAction), "let go"));
        }

        private static void Theirs(ThrowInfo now)
        {
            var info = Turn.Stone.Info;
            bool last = Wire.State.BlueUsed + Wire.State.RedUsed == 2 * Wire.State.PerTeam;
            string name = NameOf(Find(now.Player), info.Team), which = last ? "The last stone of the end." : $"Stone {info.Number} of {Wire.State.PerTeam}.";
            Fill($"theirs {now.Stone} {name}", Color.white, name + " THROWS", which);
        }

        private static void Fill(string what, Color color, string head, string body, params (string Key, string Does)[] hints)
        {
            Show(card, true);
            if (what == cardShown) return;
            cardShown = what;
            title.text = head;
            title.style.color = color;
            Show(detail, body != null);
            if (body != null) detail.text = body;
            Show(keys, hints.Length > 0);
            keys.Clear();
            for (int i = 0; i < hints.Length; i++)
            {
                var key = Text(keys, KeySize, hints[i].Key);
                key.style.paddingLeft = key.style.paddingRight = 5;
                key.style.paddingTop = key.style.paddingBottom = 1;
                key.style.backgroundColor = new Color(1f, 1f, 1f, 0.14f);
                Border(key, 1f, new Color(1f, 1f, 1f, 0.35f));
                Round(key, 3f);
                if (i > 0) key.style.marginLeft = 12;
                var does = Text(keys, DetailSize, hints[i].Does);
                does.style.color = Quiet;
                does.style.marginLeft = 5;
            }
        }

        private static string KeyOf(InputAction action) => InputManager.GetKeyBindDisplayString(action);

        // ---- names ----

        private static Player Find(ulong id) => id == 0 ? null : PlayerRegistry.GetPlayers().FirstOrDefault(p => p && p.NetworkObjectId == id);

        /// <summary>Without the number, unless the name is hidden and that is all there is to tell them apart.</summary>
        private static string NameOf(Player player, PlayerTeam team)
        {
            if (!player) return "SOMEONE";
            string name = PlayerUtils.IsIdentityHidden(player.SteamId) ? PlayerUtils.GetDisplayName(player) : player.Username;
            if (name.Length > LongestName) name = name.Substring(0, char.IsHighSurrogate(name[LongestName - 3]) ? LongestName - 4 : LongestName - 2).TrimEnd() + "..";
            return Inked(name.ToUpper(), PlayerUtils.IsPlayingTeam(player.Team) ? player.Team : team);
        }

        /// <summary>The team's colour, but lighter: it has to be readable on thin glass over ice.</summary>
        private static Color Ink(PlayerTeam team)
        {
            Color.RGBToHSV(PlayerUtils.GetTeamColor(team), out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, saturation * 0.7f, 1f);
        }

        private static string Inked(string text, PlayerTeam team) => StringUtils.WrapInColor(text, "#" + ColorUtility.ToHtmlStringRGB(Ink(team)));

        // ---- building it ----

        private static void Build()
        {
            root = new VisualElement { name = "Curling" };
            root.style.position = Position.Absolute;
            root.style.left = root.style.right = root.style.top = root.style.bottom = 0;

            stones = Centred(root);
            stones.style.top = 118;
            var glass = Glass.Panel(out var outer, 4, 6);
            glass.style.borderLeftWidth = 0;    // a stripe on one side only would push the rest over
            glass.style.flexDirection = FlexDirection.Row;
            glass.style.alignItems = Align.Center;
            blueHammer = Hammer();
            redHammer = Hammer();
            blueDots = Row();
            redDots = Row();
            blueDots.style.marginLeft = blueDots.style.marginRight = redDots.style.marginLeft = redDots.style.marginRight = 5;
            foreach (var part in new[] { blueHammer, blueDots, redDots, redHammer }) glass.Add(part);
            stones.Add(outer);

            houseSpot = new VisualElement();
            houseSpot.style.position = Position.Absolute;
            houseSpot.style.right = houseRight = Margin;
            houseSpot.style.top = houseTop = 300f;
            houseGlass = Glass.Panel(out outer, 5, 5);
            houseGlass.style.borderLeftWidth = 0;
            houseGlass.style.flexDirection = FlexDirection.Column;
            houseGlass.style.alignItems = Align.Center;
            house = new HouseCard();
            houseGlass.Add(house);
            weight = Text(houseGlass, DetailSize, "");
            weight.style.marginTop = 4;
            weight.style.minHeight = 15;
            houseSpot.Add(outer);
            root.Add(houseSpot);

            card = Centred(root);
            card.style.bottom = Length.Percent(15);
            cardGlass = Glass.Panel(out outer, 5, 12);
            cardGlass.style.borderLeftWidth = 0;
            cardGlass.style.flexDirection = FlexDirection.Column;
            cardGlass.style.alignItems = Align.Center;
            title = Text(cardGlass, TitleSize, "");
            detail = Text(cardGlass, DetailSize, "");
            detail.style.color = Quiet;
            keys = Row();
            keys.style.marginTop = 4;
            cardGlass.Add(keys);
            meter = new VisualElement();
            meter.style.width = 150;
            meter.style.height = 5;
            meter.style.marginTop = 4;
            meter.style.backgroundColor = new Color(0f, 0f, 0f, 0.4f);
            Round(meter, 2.5f);
            meterFill = new VisualElement();
            meterFill.style.height = 5;
            meterFill.style.backgroundColor = Amber;
            Round(meterFill, 2.5f);
            meter.Add(meterFill);
            cardGlass.Add(meter);
            card.Add(outer);

            root.pickingMode = PickingMode.Ignore;
            foreach (var element in root.Query<VisualElement>().ToList()) element.pickingMode = PickingMode.Ignore;
        }

        private static VisualElement Hammer()
        {
            var made = new VisualElement { generateVisualContent = DrawHammer };
            made.style.width = made.style.height = 15;
            return made;
        }

        /// <summary>A row across the whole screen with its content in the middle.</summary>
        private static VisualElement Centred(VisualElement parent)
        {
            var row = Row();
            row.style.position = Position.Absolute;
            row.style.left = row.style.right = 0;
            row.style.justifyContent = Justify.Center;
            parent.Add(row);
            return row;
        }

        private static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        private static VisualElement Row()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            return row;
        }

        private static Label Text(VisualElement to, int size, string text)
        {
            var label = Glass.Label(cardGlass ?? houseGlass, text, size);
            to.Add(label);
            return label;
        }

        private static void Round(VisualElement element, float radius) =>
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;

        private static void Border(VisualElement element, float width, Color color)
        {
            var style = element.style;
            style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = width;
            style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = color;
        }
    }
}
