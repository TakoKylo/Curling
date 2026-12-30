using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// The hall's scoreboards. The large sides of the one in the middle have the score the way curling clubs put it
    /// up, end by end, the narrow ones the total, and the long ones over the doors the total, the time and the name
    /// of whoever has the stone.
    /// </summary>
    internal static class Scoreboards
    {
        private const float LookEvery = 0.2f;
        private const int MostEnds = 10;

        private static readonly Color White = new Color(0.93f, 0.94f, 0.96f), Quiet = new Color(0.52f, 0.56f, 0.62f), Amber = new Color(1f, 0.70f, 0.16f), Faint = new Color(0.16f, 0.18f, 0.21f);
        private static readonly Color Blue = new Color(0.36f, 0.58f, 1f), Red = new Color(1f, 0.30f, 0.30f);

        private static readonly List<LetterBoard> sides = new List<LetterBoard>(), ends = new List<LetterBoard>(), walls = new List<LetterBoard>();
        private static string shown;
        private static float nextLook;

        public static void Start()
        {
            Stop();
            foreach (int i in new[] { 0, 1 }) Add(sides, "board " + i);
            foreach (int i in new[] { 2, 3 }) Add(ends, "board " + i);
            foreach (int i in new[] { 0, 1 }) Add(walls, "wall board " + i);
        }

        private static void Add(List<LetterBoard> to, string name)
        {
            var board = LetterBoard.At(name);
            if (board != null) to.Add(board);
        }

        public static void Stop()
        {
            foreach (var board in sides.Concat(ends).Concat(walls)) board.Remove();
            sides.Clear();
            ends.Clear();
            walls.Clear();
            LetterBoard.Forget();
            shown = null;
            nextLook = 0f;
        }

        public static void Tick()
        {
            if (sides.Count + ends.Count + walls.Count == 0 || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + LookEvery;
            var state = Wire.State;
            var game = GlobalStateManager.GameState;
            string clock = $"{game.Tick / 60}:{game.Tick % 60:00}", line = Line(state, game), who = Who(state);
            string now = string.Join("|", state.Match, string.Join(",", state.Score), game.BlueScore, game.RedScore, game.Period, game.Phase, clock, line, who, state.Hammer, state.Stage, state.Ends);
            if (now == shown) return;
            shown = now;
            foreach (var board in sides)
            {
                if (IsOver(game) || state.Match) EndByEnd(board, state, game, line);
                else Practice(board, clock);
                board.Show();
            }
            foreach (var board in ends)
            {
                Total(board, state, game, clock);
                board.Show();
            }
            foreach (var board in walls)
            {
                Wall(board, state, game, clock, who);
                board.Show();
            }
        }

        private static bool IsOver(GameState game) => game.Phase == GamePhase.GameOver || game.Phase == GamePhase.PostGame;

        private static Color Ink(PlayerTeam team) => team == PlayerTeam.Blue ? Blue : team == PlayerTeam.Red ? Red : White;

        // ---- the large sides ----

        private static void EndByEnd(LetterBoard board, SharedState state, GameState game, string line)
        {
            float half = board.Width / 2f, top = board.Height / 2f;
            const float name = 1.42f, total = 0.72f;
            int played = Mathf.Max(state.Score.Length, state.Match ? game.Period : 0), count = Mathf.Clamp(Mathf.Max(state.Ends, played), 1, MostEnds), first = Mathf.Max(0, Mathf.Max(state.Ends, played) - MostEnds);
            float from = -half + name, step = (board.Width - name - total) / count;
            float headY = top - 0.32f, blueY = top - 0.86f, redY = top - 1.40f, lineY = -top + 0.10f;
            for (int i = 0; i < count; i++)
            {
                int end = first + i;
                float x = from + step * (i + 0.5f);
                bool now = state.Match && end == game.Period - 1 && end >= state.Score.Length;
                board.Write((end + 1).ToString(), x, headY, 0.20f, now ? Amber : Quiet);
                if (now) board.Box(x, headY - 0.075f, step * 0.62f, 0.028f, Amber, 0.9f);
                if (end >= state.Score.Length) continue;
                int points = state.Score[end];
                board.Write(Mathf.Max(points, 0).ToString(), x, blueY, 0.36f, points > 0 ? Blue : Quiet);
                board.Write(Mathf.Max(-points, 0).ToString(), x, redY, 0.36f, points < 0 ? Red : Quiet);
            }
            board.Box(0f, headY - 0.11f, board.Width - 0.1f, 0.012f, Faint);
            board.Box(0f, blueY - 0.09f, board.Width - 0.1f, 0.012f, Faint);
            board.Box(0f, redY - 0.09f, board.Width - 0.1f, 0.012f, Faint);
            foreach (var (team, y, score) in new[] { (PlayerTeam.Blue, blueY, game.BlueScore), (PlayerTeam.Red, redY, game.RedScore) })
            {
                board.Write(team.ToString().ToUpperInvariant(), -half + 0.08f, y + 0.03f, 0.30f, Ink(team), 0f);
                if (state.Hammer == team && !IsOver(game)) board.Hammer(-half + 1.18f, y + 0.18f, 0.30f, Amber);
                board.Write(score.ToString(), half - total / 2f, y - 0.01f, 0.42f, White, 0.5f, total);
            }
            board.Write("T", half - total / 2f, headY, 0.20f, Quiet);
            board.Write(line, 0f, lineY, 0.23f, Amber, 0.5f, board.Width - 0.2f);
        }

        private static void Practice(LetterBoard board, string clock)
        {
            float top = board.Height / 2f;
            board.Write("PUCK BONSPIEL", 0f, top - 0.66f, 0.46f, White, 0.5f, board.Width - 0.4f);
            board.Box(0f, top - 0.84f, 2.6f, 0.02f, Amber, 0.9f);
            board.Write("OPEN ICE", 0f, top - 1.22f, 0.28f, Amber);
            board.Write("FOUR SHEETS, NO WAITING", 0f, -top + 0.42f, 0.20f, Quiet);
            board.Write(clock, 0f, -top + 0.10f, 0.23f, White);
        }

        // ---- the narrow sides ----

        private static void Total(LetterBoard board, SharedState state, GameState game, string clock)
        {
            float half = board.Width / 2f, top = board.Height / 2f;
            foreach (var (team, side, score) in new[] { (PlayerTeam.Blue, -1f, game.BlueScore), (PlayerTeam.Red, 1f, game.RedScore) })
            {
                float x = side * half * 0.56f;
                board.Write(team.ToString().ToUpperInvariant(), x, top - 0.36f, 0.24f, Ink(team));
                board.Write(score.ToString(), x, top - 1.42f, 0.96f, White, 0.5f, half * 0.8f);
            }
            board.Box(0f, top - 0.92f, 0.12f, 0.05f, Quiet, 0.8f);
            board.Write(End(state, game), -half + 0.12f, -top + 0.14f, 0.24f, Amber, 0f, board.Width * 0.62f);
            board.Write(clock, half - 0.12f, -top + 0.14f, 0.24f, White, 1f);
        }

        // ---- over the doors ----

        private static void Wall(LetterBoard board, SharedState state, GameState game, string clock, string who)
        {
            float half = board.Width / 2f, top = board.Height / 2f;
            foreach (var (team, side, score) in new[] { (PlayerTeam.Blue, -1f, game.BlueScore), (PlayerTeam.Red, 1f, game.RedScore) })
            {
                board.Write(team.ToString().ToUpperInvariant(), side * (half - 0.15f), top - 0.42f, 0.27f, Ink(team), side < 0f ? 0f : 1f);
                board.Write(score.ToString(), side * (half - 0.75f), -top + 0.16f, 0.86f, White, 0.5f, 1.3f);
                if (state.Match && state.Hammer == team) board.Hammer(side * (half - 1.62f), top - 0.28f, 0.27f, Amber);
            }
            board.Write(End(state, game), 0f, top - 0.40f, 0.26f, Amber);
            if (who == null)
            {
                board.Write(clock, 0f, -top + 0.22f, 0.70f, White);
                return;
            }
            board.Write(clock, 0f, -top + 0.66f, 0.50f, White);
            board.Write(who, 0f, -top + 0.16f, 0.30f, state.Throws.Length > 0 && state.TryGetStone(state.Throws[0].Stone, out var stone) ? Ink(stone.Team) : White, 0.5f, 4.6f);
        }

        // ---- the words ----

        private static string End(SharedState state, GameState game)
        {
            if (IsOver(game)) return "FINAL";
            if (!state.Match) return "OPEN ICE";
            return game.IsOvertime ? "EXTRA END" : $"END {game.Period} OF {state.Ends}";
        }

        private static string Line(SharedState state, GameState game)
        {
            if (IsOver(game)) return game.BlueScore == game.RedScore ? "FINAL" : (game.BlueScore > game.RedScore ? "BLUE" : "RED") + " WINS THE GAME";
            int thrown = state.BlueUsed + state.RedUsed, all = 2 * state.PerTeam;
            if (state.Stage == Stage.Counted && state.Score.Length > 0)
            {
                int points = state.Score[state.Score.Length - 1];
                return points == 0 ? "BLANK END" : $"{(points > 0 ? "BLUE" : "RED")} SCORES {Mathf.Abs(points)}";
            }
            if (thrown == 0) return game.IsOvertime ? "EXTRA END" : $"END {game.Period} OF {state.Ends}";
            string whose = (state.BlueUsed + state.RedUsed) % 2 == 0 == (state.Hammer == PlayerTeam.Blue) ? "BLUE" : "RED";
            return thrown == all ? $"LAST STONE - {whose}" : $"STONE {thrown} OF {all} - {whose}";
        }

        /// <summary>Who has a stone in their hand, in a match.</summary>
        private static string Who(SharedState state)
        {
            if (!state.Match || state.Throws.Length == 0) return null;
            var player = PlayerRegistry.GetPlayers().FirstOrDefault(p => p && p.NetworkObjectId == state.Throws[0].Player);
            string name = player ? Letters(PlayerUtils.GetDisplayName(player)) : "";
            return name.Length < 2 ? null : name;
        }

        /// <summary>In the letters there are: capitals without accents, and a gap for what the board doesn't have.</summary>
        private static string Letters(string text)
        {
            var made = new StringBuilder();
            foreach (char c in Regex.Replace(text ?? "", "<[^>]*>", "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                char letter = char.ToUpperInvariant(c);
                if (letter == '_') letter = '-';
                if (letter == '\u00DF') made.Append("SS");
                else if (letter == '\u00C6') made.Append("AE");
                else if (letter == '\u00D8') made.Append('O');
                else made.Append(LetterBoard.Has(letter) ? letter : ' ');
            }
            string name = Regex.Replace(made.ToString(), @"\s+", " ").Trim();
            return name.Length > 22 ? name.Substring(0, 22).TrimEnd() : name;
        }
    }
}
