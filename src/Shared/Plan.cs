using System;
using System.Collections.Generic;

namespace Curling
{
    /// <summary>
    /// Every measurement of the curling hall. The mod plays by it and tools/arena builds the hall from it, so
    /// there is no Unity in here.
    ///
    /// Metres. x goes across the sheets, z along them, and 0,0 is the middle of the hall. The ice is at y 0.
    /// The sheets are real ones at 1.75 times their size, about as much as Puck's rink is bigger than a real
    /// one, and the hall around them is the game's own.
    /// </summary>
    internal static class Plan
    {
        // ---- along a sheet, from the middle; both halves are the same ----

        /// <summary>The tee line, through the middle of the house.</summary>
        public const float Tee = 30.4f;
        public const float Hog = Tee - 11.2f;
        public const float Back = Tee + 3.2f;
        /// <summary>Where the foot is when a thrower pushes off.</summary>
        public const float Hack = Tee + 6.4f;
        /// <summary>The ice stops here, at a foam bumper.</summary>
        public const float End = 40f;

        // ---- across ----

        public const int Sheets = 4;
        public const float SheetWidth = 8.3f;
        public const float HalfSheet = SheetWidth / 2f;
        /// <summary>Carpet between two sheets.</summary>
        public const float Gap = 2.2f;
        public const float Pitch = SheetWidth + Gap;

        public static float Centre(int sheet) => (sheet - (Sheets - 1) / 2f) * Pitch;

        public static char Letter(int sheet) => (char)('A' + sheet);

        /// <summary>The sheet something is on, or the nearest one.</summary>
        public static int SheetAt(double x) => Math.Max(0, Math.Min(Sheets - 1, (int)Math.Round(x / Pitch + (Sheets - 1) / 2.0)));

        // ---- the house: how far out each ring goes ----

        public const float TwelveFoot = 3.2f;
        public const float EightFoot = 2.13f;
        public const float FourFoot = 1.07f;
        public const float Button = 0.27f;

        // ---- a stone ----

        public const float StoneRadius = 0.255f;
        public const float StoneHeight = 0.205f;
        /// <summary>The top of its handle.</summary>
        public const float HandleHeight = 0.335f;

        /// <summary>How far in front of the hack the stone waits for a delivery.</summary>
        public const float StoneFromHack = 1.05f;

        /// <summary>
        /// Where the stones wait that have not been thrown, in the corners behind a hack: the first team's to the left
        /// of whoever throws there, the other's to the right, the next one to go closest to the middle.
        /// </summary>
        /// <param name="end">1 is the end at +z.</param>
        /// <param name="side">-1 for the left, 1 for the right.</param>
        /// <param name="number">From 0; four in a row.</param>
        public static (float X, float Z) Waiting(int sheet, int end, int side, int number) =>
            (Centre(sheet) - end * side * (HalfSheet - StoneRadius - 0.1f - (3 - number % 4) * 0.56f), end * (End - StoneRadius - 0.1f - number / 4 * 0.56f));

        // ---- the hall ----

        /// <summary>
        /// The walls players stop at. The game sends positions within 25 m to the sides and 50 m along, and
        /// further out everything would stick to that edge.
        /// </summary>
        public const float WallX = 24.3f;
        public const float WallZ = 48.9f;
        /// <summary>How high those walls are to look at. What is in the way goes on up to the roof.</summary>
        public const float WallHeight = 1.05f;

        /// <summary>The game's hangar: half its width and length, and its roof at the sides and in the middle.</summary>
        public const float HangarX = 33.75f, HangarZ = 52.5f, Eaves = 7.188f, Ridge = 13.188f;

        public enum Kind { Floor, Wall }

        /// <summary>A box, or a post when Round, by its middle and its size.</summary>
        public readonly struct Solid
        {
            public readonly Kind Kind;
            public readonly float X, Y, Z, SizeX, SizeY, SizeZ;
            public readonly bool Round;

            public Solid(Kind kind, float x, float y, float z, float sizeX, float sizeY, float sizeZ, bool round = false)
            {
                Kind = kind;
                X = x; Y = y; Z = z;
                SizeX = sizeX; SizeY = sizeY; SizeZ = sizeZ;
                Round = round;
            }
        }

        /// <summary>What players can't go through.</summary>
        public static IEnumerable<Solid> Solids()
        {
            const float thick = 2f, high = 24f, over = 6f;
            yield return new Solid(Kind.Floor, 0f, -thick / 2f, 0f, 2f * (WallX + over), thick, 2f * (WallZ + over));
            foreach (int side in new[] { -1, 1 })
            {
                yield return new Solid(Kind.Wall, side * (WallX + thick / 2f), high / 2f, 0f, thick, high, 2f * (WallZ + over));
                yield return new Solid(Kind.Wall, 0f, high / 2f, side * (WallZ + thick / 2f), 2f * (WallX + over), high, thick);
            }
            foreach (var table in Tables())
                yield return new Solid(Kind.Wall, table.X, table.Height / 2f, table.Z, table.SizeX, table.Height, table.SizeZ);
        }

        /// <summary>The covered tables behind the sheets, for the press and the timers.</summary>
        public readonly struct Table
        {
            public readonly float X, Z, SizeX, SizeZ, Height;

            public Table(float x, float z, float sizeX, float sizeZ, float height)
            {
                X = x; Z = z; SizeX = sizeX; SizeZ = sizeZ; Height = height;
            }
        }

        public static IEnumerable<Table> Tables()
        {
            foreach (int end in new[] { -1, 1 })
                foreach (int side in new[] { -1, 1 })
                    yield return new Table(side * Pitch, end * 45.3f, 7.6f, 1.15f, 1.15f);
        }
    }
}
