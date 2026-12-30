using System.Collections.Generic;

namespace Curling
{
    /// <summary>
    /// <c>curling_game_mode_config.json</c> next to the server. The game writes the file with these defaults
    /// the first time, and fills in anything missing from it later.
    /// </summary>
    public class CurlingConfig : PublicGameModeConfig
    {
        public CurlingConfig()
        {
            phaseDurationMap = new Dictionary<GamePhase, int>
            {
                { GamePhase.None, 0 },
                { GamePhase.Warmup, 120 },
                { GamePhase.PreGame, 10 },
                { GamePhase.FaceOff, 5 },       // before each end
                { GamePhase.Play, 45 },         // for a delivery; the clock stops while the stone is on its way
                { GamePhase.BlueScore, 7 },     // after an end that blue scored in
                { GamePhase.RedScore, 7 },
                { GamePhase.Replay, 0 },        // not used
                { GamePhase.Intermission, 5 },  // after a blank end
                { GamePhase.GameOver, 15 },
                { GamePhase.PostGame, 10 },
            };
            goalSlowMotion = false;
            goalieCreaseProtection = false;
        }

        public int ends { get; set; } = 4;

        /// <summary>Stones each team throws in an end, up to 8.</summary>
        public int stonesPerTeam { get; set; } = 4;

        /// <summary>The first stones of an end that may not take out a guard of the other team. Real curling has 5 of 16; -1 is the same share.</summary>
        public int guardedStones { get; set; } = -1;

        /// <summary>The sheet matches are played on, A to D.</summary>
        public string sheet { get; set; } = "B";

        /// <summary>Without this a stone let go too late is still good: it lets go by itself at the hog line.</summary>
        public bool strictHogLine { get; set; } = false;

        /// <summary>Stones that stay on each sheet in warmup before the oldest is taken away.</summary>
        public int practiceStones { get; set; } = 8;

        /// <summary>Whether players see on the ice and on their screen where a stone will go. Without it, it is all by eye.</summary>
        public bool guide { get; set; } = true;
    }
}
