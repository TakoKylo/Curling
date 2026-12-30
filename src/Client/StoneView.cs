using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Makes a stone of a puck that carries one: granite with a handle in the team's colour, and the rumble of it
    /// on the ice. What the puck itself looks and sounds like is off for as long.
    /// </summary>
    internal sealed class StoneView : MonoBehaviour
    {
        private const string PuckMesh = "puck", OtherBall = "BallMesh";

        /// <summary>How far to look back for how fast it is, in seconds: while it is on its way, and in somebody's hand.</summary>
        private const double LooksBack = 0.3, LooksBackInHand = 0.12;

        private static readonly AccessTools.FieldRef<Puck, PuckElevationIndicator> Marker = AccessTools.FieldRefAccess<Puck, PuckElevationIndicator>("verticalityIndicator");
        private static readonly AccessTools.FieldRef<SynchronizedObject, SynchronizedObjectInterpolator> Received = AccessTools.FieldRefAccess<SynchronizedObject, SynchronizedObjectInterpolator>("clientInterpolator");
        private static readonly AccessTools.FieldRef<SynchronizedObjectInterpolator, SynchronizedObjectSampleRing> Samples = AccessTools.FieldRefAccess<SynchronizedObjectInterpolator, SynchronizedObjectSampleRing>("samples");
        private static readonly List<StoneView> all = new List<StoneView>();
        private static readonly List<(double Time, Motion At)> track = new List<(double, Motion)>();

        private readonly List<AudioSource> silenced = new List<AudioSource>();
        private readonly List<Renderer> marks = new List<Renderer>();
        private Renderer original;
        private Things.StoneShape shape;
        private SlideSound sound;
        private Vector3 last;
        private float moving;

        public static IReadOnlyList<StoneView> All => all;

        public Puck Puck { get; private set; }
        public StoneInfo Info { get; private set; }

        /// <summary>Where it stands on the ice.</summary>
        public Vector3 Position { get; private set; }

        /// <summary>How fast it is seen to move.</summary>
        public float Speed => moving;

        /// <summary>
        /// Where the server has it and how it moves there, which is what a forecast starts from. The speed the game
        /// shows it with is no good for that: it goes down until the next packet comes, and between two of them it is
        /// made from places that are rounded. Nobody sees that on the ice, but a forecast from it jumps all over the sheet.
        /// </summary>
        public Motion Moves()
        {
            var body = Puck ? Puck.SynchronizedObject : null;
            if (!body) return default;
            if (Puck.IsServer)
            {
                var pose = body.GetPose();
                return MotionOf(pose.Position, pose.LinearVelocity, pose.AngularVelocity);
            }
            if (Wire.TryGetMotion(Info.Id, out var said)) return said;

            // A server that doesn't say it, or a stone that lies still.
            var samples = Samples(Received(body));
            if (samples.Count == 0) return MotionOf(transform.position, Vector3.zero, Vector3.zero);
            double back = Scoring.IsHeld(Info.Id) ? LooksBackInHand : LooksBack, newest = samples.Newest.ServerTime;
            track.Clear();
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                if (newest - sample.ServerTime <= back) track.Add((sample.ServerTime, MotionOf(sample.Position, sample.LinearVelocity, sample.AngularVelocity)));
            }
            return Track.Now(track, back, Wire.SweptOf(Info.Id));
        }

        private static Motion MotionOf(Vector3 at, Vector3 moves, Vector3 turns) => new Motion { X = at.x, Z = at.z, SpeedX = moves.x, SpeedZ = moves.z, Spin = turns.y };

        public static StoneView Of(ulong id) => id == 0 ? null : all.Find(s => s.Info.Id == id);

        /// <summary>Every puck that is a stone looks like one, and no other.</summary>
        public static void Refresh()
        {
            foreach (var puck in PuckRegistry.GetPucks().ToList())
            {
                if (!puck) continue;
                bool has = puck.TryGetComponent<StoneView>(out var view);
                if (Wire.State.Active && HallView.IsUp && Wire.State.TryGetStone(puck.NetworkObjectId, out var info))
                {
                    if (!has) view = puck.gameObject.AddComponent<StoneView>();
                    view.Be(info);
                }
                else if (has) Destroy(view);
            }
        }

        public static void RemoveAll()
        {
            foreach (var view in all.ToList()) DestroyImmediate(view);
        }

        private void Awake()
        {
            all.Add(this);
            Puck = GetComponent<Puck>();
            var mine = transform.Find(PuckMesh);
            if (mine) mine.TryGetComponent(out original);
            var marker = Marker(Puck);
            if (marker) marks.AddRange(marker.GetComponentsInChildren<Renderer>(true));
            foreach (var mark in marks) mark.forceRenderingOff = true;
            foreach (var source in GetComponentsInChildren<AudioSource>(true))
            {
                if (source.mute) continue;
                source.mute = true;
                silenced.Add(source);
            }
            last = transform.position;
        }

        private void Be(StoneInfo info)
        {
            if (shape == null || info.Team != Info.Team)
            {
                shape?.Remove();
                shape = new Things.StoneShape(info.Team);
            }
            Info = info;
        }

        // Late, when it is where it will be in this picture, and after what other mods did.
        private void LateUpdate()
        {
            // Baseball shows every puck again when it stops, with forceRenderingOff, so this is the other switch. And
            // Competitive Adjustments can make balls out of them.
            if (original && original.enabled) original.enabled = false;
            var other = transform.Find(OtherBall);
            if (other && other.TryGetComponent<Renderer>(out var its) && its.enabled) its.enabled = false;

            var at = transform.position;
            float now = Time.deltaTime > 0f ? Vector3.ProjectOnPlane(at - last, Vector3.up).magnitude / Time.deltaTime : 0f;
            // From one place to another in one go: taken back to the hack, or put back after a hit.
            if (now > 30f) now = 0f;
            moving = Mathf.Lerp(moving, now, 1f - Mathf.Exp(-Time.deltaTime * 18f));
            if (moving < 0.005f) moving = 0f;
            last = at;
            Position = new Vector3(at.x, 0f, at.z);
            if (shape != null && shape.Root)
            {
                shape.Root.SetPositionAndRotation(Position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
                shape.Shining = Scoring.Shine(this);
                shape.Tick();
            }
            if (sound == null && moving > 0.05f) sound = new SlideSound();
            sound?.Tick(Position, moving, Mathf.Abs(Position.x - Plan.Centre(Plan.SheetAt(Position.x))) <= Plan.HalfSheet);
        }

        private void OnDestroy()
        {
            all.Remove(this);
            sound?.Stop();
            if (Wire.State.Active && HallView.IsUp) shape?.Leave();
            else shape?.Remove();
            if (original) original.enabled = true;
            foreach (var mark in marks)
                if (mark) mark.forceRenderingOff = false;
            foreach (var source in silenced)
                if (source) source.mute = false;
        }
    }
}
