using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Curling
{
    /// <summary>
    /// Everything you see and hear: the hall, the stones and brooms, the sounds and what is on the screen. All of
    /// it follows the state the server sends, so it comes and goes with the mode and leaves hockey as it was.
    /// </summary>
    internal static class ClientSide
    {
        private static EventListener listener;
        private static Level level;

        public static Level Level => level;

        private static bool on;

        public static void Start()
        {
            listener = new EventListener();
            listener.Subscribe<LevelSpawned>(message => { level = message.Level; Refresh(); });
            listener.Subscribe<LevelDespawned>(message => { level = null; Refresh(); OtherScenery.Forget(); });
            listener.Subscribe<PuckSpawned>(message => { if (HallView.IsUp) StoneView.Refresh(); });
            listener.Subscribe<StickSpawned>(message => { if (HallView.IsUp) BroomView.Refresh(); });
            Wire.StateChanged += Refresh;
            Wire.Happened += OnHappened;
            HallView.Raised += Dress;
            Runner.Ticked += Tick;
            Runner.LateTicked += LateTick;
            HockeyPlaces.Start();
            OtherScenery.Start(Plugin.Patches);
            level = Object.FindAnyObjectByType<Level>();
        }

        public static void Stop()
        {
            if (listener == null) return;
            listener.Dispose();
            listener = null;
            Wire.StateChanged -= Refresh;
            Wire.Happened -= OnHappened;
            HallView.Raised -= Dress;
            Undress();
            level = null;
            HockeyPlaces.Stop();
            OtherScenery.Stop();
        }

        private static void Refresh()
        {
            if (!Wire.State.Active || !level)
            {
                if (on) Undress();
                return;
            }
            if (!on) PositionSpots.Redraw();
            on = true;
            SkatingPause.Look();
            HallView.Show(level);
            if (HallView.IsUp) DressPlayers();
            SheetMap.Refresh();
        }

        /// <summary>The hall is up.</summary>
        private static void Dress()
        {
            Scoreboards.Start();
            DressPlayers();
        }

        private static void DressPlayers()
        {
            StoneView.Refresh();
            BroomView.Refresh();
        }

        private static void Undress()
        {
            // Another mode may have its own places by now, if curling wasn't on.
            if (on) HockeyPlaces.BringBack();
            on = false;
            Hud.Remove();
            SheetMap.Restore();
            PositionSpots.Redraw();
            Marks.Remove();
            Rack.Clear();
            StoneView.RemoveAll();
            BroomView.RemoveAll();
            Scoreboards.Stop();
            Steps.Clear();
            Knocks.Clear();
            Forecast.Clear();
            Turn.Clear();
            ThrowView.Clear();
            Sounds.Clean();
            Things.Clean();
            HallView.Hide();
            if (level) OtherScenery.BringBack();
        }

        private static void Tick()
        {
            if (Wire.State.Active)
            {
                Hud.Tick();
                SheetMap.Tick();
            }
            if (!HallView.IsUp) return;
            HallView.Tick();
            Turn.Tick();
            ThrowView.Tick();
            Sounds.Tick();
            Scoring.Tick();
            Scoreboards.Tick();
            Rack.Tick();
        }

        // Once everything is where it is in this picture.
        private static void LateTick()
        {
            if (!HallView.IsUp) return;
            Things.Tick();
            Forecast.Tick();
            Marks.Tick();
            Knocks.Tick();
            Steps.Tick();
        }

        private static void OnHappened(GameEvent happening)
        {
            Hud.Report(happening);
            if (!HallView.IsUp) return;
            switch (happening.What)
            {
                case Happening.LetGo:
                    Turn.OnLetGo(happening);
                    break;
                case Happening.Knock:
                case Happening.Bump:
                    Knocks.Report(happening);
                    break;
            }
        }
    }
}
