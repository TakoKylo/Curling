using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// A broom in place of a hockey stick, held where the stick is: its head lies flat on the ice where the blade
    /// is, and the handle goes up to the hands. Whoever is throwing holds it out to the side as something to lean on.
    /// </summary>
    internal sealed class BroomView : MonoBehaviour
    {
        /// <summary>How high the blade is when the stick rests on the ice, and where the handle is hinged on the head.</summary>
        private const float BladeRests = 0.07f, Hinge = 0.078f;
        /// <summary>How much of the handle sticks out above the hands.</summary>
        private const float AboveHands = 0.14f;
        private const float OnIce = 0.07f;
        private const float SettleSpeed = 5f;

        private static readonly List<BroomView> all = new List<BroomView>();

        private readonly List<AudioSource> silenced = new List<AudioSource>();
        private readonly SweepSound sound = new SweepSound();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private Stick stick;
        private float nextLook;
        private Transform head, shaft;
        private PlayerTeam team;
        private Vector3 lastHead, lastBody;
        private float leaning, speed;

        public static IReadOnlyList<BroomView> All => all;

        public Player Player => stick ? stick.Player : null;

        /// <summary>Where the head is, and whether it touches the ice.</summary>
        public Vector3 Head => head ? head.position : transform.position;
        public bool Touches { get; private set; }

        /// <summary>How fast it goes over the ice, against whoever holds it.</summary>
        public float Speed => speed;

        public static void Refresh()
        {
            foreach (var player in PlayerRegistry.GetPlayers().ToList())
            {
                var stick = player ? player.Stick : null;
                if (!stick || !stick.StickMesh) continue;
                bool has = stick.TryGetComponent<BroomView>(out var view), wants = Wire.State.Active && HallView.IsUp;
                if (wants && !has) stick.gameObject.AddComponent<BroomView>();
                else if (!wants && has) Destroy(view);
            }
        }

        public static void RemoveAll()
        {
            foreach (var view in all.ToList()) DestroyImmediate(view);
        }

        private void Awake()
        {
            all.Add(this);
            stick = GetComponent<Stick>();
            Lift();
        }

        /// <summary>Takes a broom in the team's colour.</summary>
        private void Lift()
        {
            if (head) Destroy(head.gameObject);
            if (shaft) Destroy(shaft.gameObject);
            team = stick.Player ? stick.Player.Team : PlayerTeam.None;
            // By itself in the hall: the stick is a body of the physics, which would only drag them along.
            head = Things.Make("Broom head", HallView.Root, team);
            shaft = Things.Make("Broom shaft", HallView.Root, team);
            LateUpdate();
            lastHead = Head;
        }

        private void LateUpdate()
        {
            HideStick();
            var player = stick.Player;
            if (!player || !head || !shaft) return;
            if (player.Team != team)
            {
                Lift();
                return;
            }
            if (silenced.Count == 0 && player.StickPositioner) Silence(player.StickPositioner);

            var body = player.PlayerBody ? player.PlayerBody.transform : null;
            bool throwing = body && Wire.State.TryGetThrow(player.NetworkObjectId, out _);
            leaning = Mathf.MoveTowards(leaning, throwing ? 1f : 0f, Time.deltaTime * SettleSpeed);

            Vector3 foot = stick.BladeHandlePosition, hands = stick.ShaftHandlePosition;
            foot.y = Mathf.Max(0f, foot.y - BladeRests);
            float turned = stick.BladeAngle;
            if (leaning > 0f && body)
            {
                float side = player.Handedness == PlayerHandedness.Left ? 1f : -1f, share = Mathf.SmoothStep(0f, 1f, leaning);
                var at = body.position;
                at.y = 0f;
                foot = Vector3.Lerp(foot, at + body.rotation * new Vector3(side * 0.95f, 0f, 0.75f), share);
                hands = Vector3.Lerp(hands, at + body.rotation * new Vector3(side * 0.24f, 0.72f, -0.42f), share);
                turned = Mathf.Lerp(turned, side * 25f, share);
            }

            var hinge = foot + Vector3.up * Hinge;
            var along = hands - hinge;
            float length = Mathf.Max(0.4f, along.magnitude);
            along /= length;
            var flat = new Vector3(along.x, 0f, along.z);
            var yaw = flat.sqrMagnitude > 0.0004f ? Quaternion.LookRotation(flat) : Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up) + Vector3.forward * 0.001f);
            head.SetPositionAndRotation(foot, yaw * Quaternion.Euler(0f, turned, 0f));
            shaft.SetPositionAndRotation(hinge, Quaternion.LookRotation(along, yaw * Vector3.back) * Quaternion.Euler(90f, 0f, 0f));
            shaft.localScale = new Vector3(1f, length + AboveHands, 1f);

            Listen(foot, body ? body.position : foot, throwing);
        }

        private void Listen(Vector3 foot, Vector3 body, bool throwing)
        {
            Touches = foot.y < OnIce;
            float now = 0f;
            if (Time.deltaTime > 0f)
            {
                var stroke = (foot - lastHead) - (body - lastBody);
                stroke.y = 0f;
                now = stroke.magnitude / Time.deltaTime;
                if (now > 25f) now = 0f;    // a new place in one go
            }
            lastHead = foot;
            lastBody = body;
            speed = Mathf.Lerp(speed, Touches && !throwing ? now : 0f, 1f - Mathf.Exp(-Time.deltaTime * 40f));
            sound.Tick(foot, speed);
        }

        /// <summary>
        /// The hockey stick. Other mods draw their own over it, for a curved blade or a shaft that bends, or show
        /// it again when they are done, so this looks more than once. They all use forceRenderingOff for that, and
        /// what is not enabled they leave alone.
        /// </summary>
        private void HideStick()
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 0.5f;
                foreach (var part in stick.GetComponentsInChildren<Renderer>(true))
                    if (part.enabled && !hidden.Contains(part)) hidden.Add(part);
            }
            foreach (var part in hidden)
                if (part && part.enabled) part.enabled = false;
        }

        /// <summary>The scraping of a hockey blade.</summary>
        private void Silence(StickPositioner positioner)
        {
            foreach (var source in positioner.GetComponentsInChildren<AudioSource>(true))
            {
                if (source.mute) continue;
                source.mute = true;
                silenced.Add(source);
                if (!Sounds.Mixer) Sounds.Mixer = source.outputAudioMixerGroup;
            }
        }

        private void OnDestroy()
        {
            all.Remove(this);
            sound.Stop();
            foreach (var part in hidden)
                if (part) part.enabled = true;
            foreach (var source in silenced)
                if (source) source.mute = false;
            if (head) Destroy(head.gameObject);
            if (shaft) Destroy(shaft.gameObject);
        }
    }
}
