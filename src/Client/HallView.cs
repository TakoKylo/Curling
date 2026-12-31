using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Curling
{
    /// <summary>
    /// The curling hall in place of the hockey arena while curling is on, and the arena back as it was after.
    /// Nothing of the arena is taken out for that, only hidden. Its spectators and its Christmas lights stay. Its Christmas snow does not: here it snows all year.
    /// </summary>
    internal static class HallView
    {
        /// <summary>Parts of the level that the hall has its own of.</summary>
        private static readonly string[] Replaced = new[]
        {
            "Rink/rink", "Rink/Decals", "Hangar/hangar", "Hangar/Christmas Snow", "Banners", "Scoreboard Blue", "Scoreboard Red", "Goal Blue", "Goal Red",
            "Speaker Red Inner", "Speaker Red Outer", "Speaker Blue Inner", "Speaker Blue Outer",
        }.Concat(Enumerable.Range(1, 10).Select(i => $"Spectator Booth {i}/spectator_booth")).ToArray();

        /// <summary>
        /// What Competitive Adjustments adds to an arena it has resized: lamps for the light it lost, and an object that
        /// draws the larger goals and glass itself, whether we have hidden the game's or not. Those must stay active: it
        /// leaves out what isn't when it resizes something, and they would have the wrong size in hockey after.
        /// </summary>
        private static readonly string[] Others = { "CompAdjustRevivedArenaLights", "CompAdjustProxyDrawer" };
        private const float LookEvery = 1f;

        private static readonly List<Renderer> hidden = new List<Renderer>();
        private static readonly List<GameObject> putAway = new List<GameObject>();
        private static float nextLook;
        private static GameObject hall;
        private static Transform things, places;
        private static Coroutine raising;
        private static Level level;

        /// <summary>The hands of the clocks on the wall, which way each has to turn, and how far in an hour of the day.</summary>
        private static readonly List<(Transform hand, float way, Func<DateTime, float> turned)> hands = new List<(Transform, float, Func<DateTime, float>)>();
        private static int second = -1;
        private static float detailFor = -1f;

        public static bool IsUp => hall;
        public static Transform Root => hall ? hall.transform : null;

        /// <summary>It is there, and stones and brooms can be made.</summary>
        public static event Action Raised;

        /// <summary>One of the hall's things to make more of, or null.</summary>
        public static Transform Piece(string name) => things ? things.Find(name) : null;

        /// <summary>A place in the hall, with its size as its scale.</summary>
        public static Transform Place(string name) => places ? places.Find(name) : null;

        public static void Show(Level now)
        {
            if (level == now && (hall || raising != null)) return;
            Hide();
            level = now;
            Hall.Use(typeof(HallView), now);
            OtherScenery.PutAway(now, LookAgain);
            raising = Runner.Run(Raise());
        }

        private static IEnumerator Raise()
        {
            var watch = Stopwatch.StartNew();
            yield return Bundle.Load();
            raising = null;
            if (!level) yield break;
            if (!Bundle.Hall)
            {
                Chat("The curling hall's file is missing or damaged, so you see the rink and pucks. Subscribing to the mod again gets it back.");
                yield break;
            }
            long loaded = watch.ElapsedMilliseconds;
            // Not a part of the level: another mod makes that larger or smaller, and our sheets stay as they are.
            hall = Object.Instantiate(Bundle.Hall);
            hall.name = "Curling Hall View";
            SceneManager.MoveGameObjectToScene(hall, level.gameObject.scene);
            things = hall.transform.Find("Things");
            places = hall.transform.Find("Places");
            HideArena(true);
            PutAwayOthers();
            SetDetail();
            FindClocks();
            nextLook = Time.unscaledTime + LookEvery;
            Log.Info($"the hall is up after {watch.ElapsedMilliseconds} ms, {loaded} of them to load it, and {hidden.Count + putAway.Count} parts of the arena are hidden");
            Raised?.Invoke();
        }

        /// <summary>The arena has just come back whole, before anybody saw it.</summary>
        private static void LookAgain()
        {
            nextLook = 0f;
            Tick();
        }

        /// <summary>Now and then: others may show parts of the arena again, or add some.</summary>
        public static void Tick()
        {
            if (!hall || !level) return;
            SetClocks();
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + LookEvery;
            HideArena(false);
            PutAwayOthers();
            SetDetail();
        }

        private static void PutAwayOthers()
        {
            foreach (string name in Others)
            {
                var other = GameObject.Find(name);
                if (!other) continue;
                other.SetActive(false);
                putAway.Add(other);
            }
        }

        /// <summary>
        /// What stands around in the hall is there twice, in full and rough, and the game draws one or the other by how
        /// large it looks. The graphics settings bend that a lot, so here it is set in metres.
        /// </summary>
        private static void SetDetail()
        {
            float bias = QualitySettings.lodBias;
            if (Mathf.Approximately(bias, detailFor)) return;
            detailFor = bias;
            float near = bias < 0.5f ? 9f : bias < 1f ? 16f : 24f;
            foreach (var group in hall.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                if (levels.Length < 2) continue;
                levels[0].screenRelativeTransitionHeight = Mathf.Clamp(group.size * bias / (2f * near + group.size), 0.01f, 0.95f);
                group.SetLODs(levels);
            }
        }

        private static void FindClocks()
        {
            hands.Clear();
            second = -1;
            foreach (string side in new[] { "east", "west" })
            {
                void Add(string name, Func<DateTime, float> turned)
                {
                    var hand = hall.transform.Find($"Hall/Hand {name} {side}");
                    // They point up to twelve, and hang on walls that face each other
                    if (hand) hands.Add((hand, -Mathf.Sign(hand.position.z), turned));
                }
                Add("hour", now => (float)now.TimeOfDay.TotalHours % 12f * 30f);
                Add("minute", now => (now.Minute + now.Second / 60f) * 6f);
                Add("second", now => now.Second * 6f);
            }
        }

        /// <summary>The clocks on the wall show the time it is where the player sits.</summary>
        private static void SetClocks()
        {
            var now = DateTime.Now;
            if (now.Second == second) return;
            second = now.Second;
            foreach (var (hand, way, turned) in hands)
                if (hand) hand.localRotation = Quaternion.AngleAxis(way * turned(now), Vector3.forward);
        }

        private static void HideArena(bool first)
        {
            foreach (var path in Replaced)
            {
                var part = level.transform.Find(path);
                if (!part)
                {
                    if (first) Log.Warn($"the arena has no \"{path}\" to hide");
                    continue;
                }
                foreach (var renderer in part.GetComponentsInChildren<Renderer>(first))
                {
                    if (renderer.forceRenderingOff) continue;
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }
        }

        public static void Hide()
        {
            if (level is null) return;
            Runner.Stop(raising);
            raising = null;
            level = null;
            things = places = null;
            if (hall)
            {
                hall.SetActive(false);      // it is only gone at the end of the frame
                Object.Destroy(hall);
            }
            hall = null;
            hands.Clear();
            detailFor = -1f;
            foreach (var renderer in hidden)
                if (renderer) renderer.forceRenderingOff = false;
            hidden.Clear();
            foreach (var part in putAway)
                if (part) part.SetActive(true);
            putAway.Clear();
            Hall.Leave(typeof(HallView));
            Bundle.Unload();
        }

        /// <summary>A line in the chat that only this player sees.</summary>
        private static void Chat(string text)
        {
            Log.Warn(text);
            if (Managers.Chat) Managers.Chat.AddChatMessage(ChatMessage.CreateSystem(text));
        }
    }
}
