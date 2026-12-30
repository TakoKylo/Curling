using HarmonyLib;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// Your own throw as you see it. You are down on one knee, with your stone in the picture in front of you. In the
    /// hack you look straight down the sheet, and closer at the far house. Once the stone runs, the key that follows
    /// the puck follows that stone.
    /// </summary>
    internal static class ThrowView
    {
        /// <summary>How far down somebody looks from the hack, in degrees. With the game's 30 there would be nothing but ice.</summary>
        private const float LooksDown = 7f;
        /// <summary>How much of the picture is left when looking at the far house, and how quickly that changes, in shares a second.</summary>
        private const float Closer = 0.58f, ZoomSpeed = 1.5f;
        /// <summary>How much lower the eyes are, in metres, and how quickly they get there, in shares a second. The game's own slide only takes the body down by a hand.</summary>
        private const float Lower = 0.62f, KneelSpeed = 2.8f;

        private static Player aiming;
        private static PlayerBody body;
        private static ulong stone;
        private static float looked;        // the angle of the game's own setting, while ours is there
        private static float zoom = 1f;
        private static PlayerCamera lowered;
        private static Vector3 stands;      // where the game has that camera
        private static float kneels;

        public static void Tick()
        {
            var me = PlayerRegistry.LocalPlayer;
            Kneel(Turn.IsMine);
            if (!Turn.IsMine || !me || !me.PlayerInput)
            {
                Stop();
                Zoom(1f);
                return;
            }
            var now = Turn.Throw.Value;
            var input = me.PlayerInput;
            if (aiming != me)
            {
                Stop();
                aiming = me;
                looked = input.InitialLookAngle;
            }
            // Another one if the player set it while throwing.
            if (input.InitialLookAngle != LooksDown)
            {
                looked = input.InitialLookAngle;
                input.InitialLookAngle = LooksDown;
            }
            // The stick starts out far to one side, and the aim with it. A new body starts there again.
            if (now.Stage == DeliveryStage.InHack && me.PlayerBody && (body != me.PlayerBody || stone != now.Stone))
            {
                body = me.PlayerBody;
                stone = now.Stone;
                var stick = input.StickRaycastOriginAngleInput;
                stick.ClientValue = new Vector2(stick.ClientValue.x, 0f);
                // What the server has may be the start of the new body, and not what was sent last: say it in any case.
                stick.LastSentValue = new Vector2(1000f, 1000f);
                input.LookAngleInput.ClientValue = new Vector2(LooksDown, 0f);
            }
            Zoom(now.Stage == DeliveryStage.InHack && !input.LookInput.ClientValue ? Closer : 1f);
        }

        /// <summary>Gives back what the game had.</summary>
        public static void Stop()
        {
            if (aiming && aiming.PlayerInput) aiming.PlayerInput.InitialLookAngle = looked;
            aiming = null;
            body = null;
            stone = 0;
        }

        public static void Clear()
        {
            Stop();
            Stand();
            zoom = 1f;
            var camera = Mine();
            if (camera) camera.SetFieldOfView(SettingsManager.Fov);
        }

        private static void Kneel(bool down)
        {
            var camera = Mine();
            if (lowered != camera) Stand();         // a new body has a new one, where the game wants it
            if (!camera || !down && kneels == 0f) return;
            if (!lowered)
            {
                lowered = camera;
                stands = camera.transform.localPosition;
            }
            kneels = Mathf.MoveTowards(kneels, down ? 1f : 0f, KneelSpeed * Time.deltaTime);
            camera.transform.localPosition = stands + Vector3.down * (Lower * Mathf.SmoothStep(0f, 1f, kneels));
            if (kneels == 0f) lowered = null;
        }

        private static void Stand()
        {
            if (lowered) lowered.transform.localPosition = stands;
            lowered = null;
            kneels = 0f;
        }

        private static PlayerCamera Mine()
        {
            var me = PlayerRegistry.LocalPlayer;
            return me && me.PlayerCamera && me.PlayerCamera.UnityCamera ? me.PlayerCamera : null;
        }

        private static void Zoom(float wanted)
        {
            if (zoom == wanted && wanted == 1f) return;
            zoom = Mathf.MoveTowards(zoom, wanted, ZoomSpeed * Time.deltaTime);
            var camera = Mine();
            if (!camera) return;
            float eased = Mathf.Lerp(Closer, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Closer, 1f, zoom)));
            camera.SetFieldOfView(2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(SettingsManager.Fov * 0.5f * Mathf.Deg2Rad) * eased));
        }

        // ---- the key that follows the puck ----

        private static bool looking;

        [HarmonyPatch(typeof(PlayerInput), nameof(PlayerInput.UpdateLookAngle))]
        private static class Looking
        {
            private static void Prefix(PlayerInput __instance) => looking = Wire.State.Active && Turn.Stone && __instance.Player && __instance.Player.IsLocalPlayer;
            private static void Finalizer() => looking = false;
        }

        /// <summary>Otherwise it is the last one this player touched, and with several on the ice any of them.</summary>
        [HarmonyPatch(typeof(PuckRegistry), nameof(PuckRegistry.GetPlayerPuck))]
        private static class Followed
        {
            private static bool Prefix(ref Puck __result)
            {
                if (!looking) return true;
                __result = Turn.Stone.Puck;
                return false;
            }
        }
    }
}
