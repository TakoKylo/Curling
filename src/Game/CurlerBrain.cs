using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>
    /// A bot that curls, with the same keys and mouse a person has. It throws what <see cref="ShotFinder"/> comes
    /// up with, a little less exactly, goes along with its team's stones and sweeps the ones that would end up
    /// short, and otherwise waits beside the sheet.
    /// </summary>
    internal sealed class CurlerBrain : BotBrain
    {
        private const float ThinkFor = 2.2f;
        private const float SpeedError = 0.012f, AimError = 0.1f;
        private const float StrokesPerSecond = 3.1f, StrokeWidth = 0.42f;
        private const float StickReach = 2.5f;

        private readonly CurlingGameMode mode;
        private readonly bool plays;
        private readonly float seed = Random.value * 10f;

        private Delivery delivery;
        private ShotFinder finder;
        private Shot shot;
        private float throwAt;
        private Stone sweeping;
        private double wanted;

        public CurlerBrain(CurlingGameMode mode, bool plays)
        {
            this.mode = mode;
            this.plays = plays;
        }

        public override void Tick(in BotContext context, BotInputDriver driver)
        {
            var me = driver.Player;
            var body = me.PlayerBody;
            if (!body || !mode.IsInitialized || !plays) return;
            var input = me.PlayerInput;
            input.SlideInput.ServerValue = false;

            var mine = mode.Deliveries.FirstOrDefault(d => d.Player == me);
            if (mine != null)
            {
                Throw(mine, input);
                return;
            }
            delivery = null;

            var stone = mode.OnIce.All.FirstOrDefault(s => s.Disc.IsMoving && !s.Disc.Held && !s.Disc.Out && s.Thrower && s.Thrower.Team == me.Team && s.Number > 0 && s == mode.Current);
            int place = stone == null ? -1 : PlaceBeside(stone, me);
            if (place >= 0)
            {
                Accompany(stone, place, me, body, input);
                return;
            }
            sweeping = null;
            Wait(context, driver, body, input);
        }

        // ---- throwing ----

        private void Throw(Delivery mine, PlayerInput input)
        {
            if (delivery != mine)
            {
                delivery = mine;
                finder = mode.FindShotFor(mine);
                throwAt = Time.time + ThinkFor * Random.Range(0.8f, 1.3f);
            }
            if (finder != null)
            {
                input.MoveInput.ServerValue = Vector2.zero;
                input.SprintInput.ServerValue = false;
                if (!finder.Think(2)) return;
                shot = finder.Best;
                finder = null;
                shot.Speed *= 1f + SpeedError * Bell();
                shot.Aim += AimError * Bell();
                mode.Called(mine, shot);
            }

            input.StickRaycastOriginAngleInput.ServerValue = new Vector2(40f, (float)shot.Aim / Delivery.WidestAim * Delivery.WidestAngle);
            // The speed it has to have here, to have the right one at the hog line.
            float toHog = Mathf.Max(0f, mine.From * (float)mine.Stone.Disc.Z - Plan.Hog);
            float right = (float)Ice.SpeedFor(Ice.Reach(shot.Speed) + toHog);
            float push = 0f;
            if (Time.time >= throwAt)
            {
                if (mine.Stage == DeliveryStage.InHack || mine.Slid < 3.2f && mine.Speed < right) push = 1f;
                else if (mine.Speed < right - 0.015f) push = 1f;
                else if (mine.Speed > right + 0.03f) push = -1f;
            }
            input.SprintInput.ServerValue = shot.Speed > 6.6;
            input.MoveInput.ServerValue = new Vector2(shot.Handle, push);
        }

        private static float Bell() => (Random.value + Random.value + Random.value) * 2f - 3f;

        // ---- going along with a stone ----

        /// <summary>The two nearest teammates sweep, one on each side. The rest stay where they are.</summary>
        private int PlaceBeside(Stone stone, Player me)
        {
            float Far(Player p) => (p.PlayerBody.transform.position - stone.Position).sqrMagnitude;
            var near = PlayerRegistry.GetPlayersByTeam(me.Team).Where(p => p && p.PlayerBody && p != stone.Thrower).OrderBy(Far).ToList();
            // Alone it goes after its own.
            if (stone.Thrower && stone.Thrower.PlayerBody && near.Count < 2) near.Add(stone.Thrower);
            int place = near.IndexOf(me);
            return place < 2 ? place : -1;
        }

        private void Accompany(Stone stone, int place, Player me, PlayerBody body, PlayerInput input)
        {
            if (sweeping != stone)
            {
                sweeping = stone;
                wanted = mode.WantedAlong(stone);
            }
            var way = new Vector3((float)stone.Disc.SpeedX, 0f, (float)stone.Disc.SpeedZ);
            float speed = way.magnitude;
            way /= Mathf.Max(speed, 0.01f);
            var right = new Vector3(way.z, 0f, -way.x);
            float side = Vector3.Dot(body.transform.position - stone.Position, right);
            // Whoever is already on one side stays there; the second one takes the other.
            float beside = place == 0 ? (side >= 0f ? 1f : -1f) : -OtherSide(stone, me, right);
            var spot = stone.Position + way * 0.15f + right * (beside * 1.35f);

            var at = body.transform.position;
            var velocity = body.Rigidbody.linearVelocity;
            float behind = Vector3.Dot(spot - at, way), aside = Vector3.Dot(spot - at, right);
            var heading = way + right * Mathf.Clamp(aside * 0.55f - Vector3.Dot(velocity, right) * 0.12f, -0.9f, 0.9f);
            if (behind > 6f) heading = spot - at;
            float wantedSpeed = speed + Mathf.Clamp(behind * 1.6f, -3f, 3.5f), now = Vector3.Dot(velocity, body.transform.forward);
            input.MoveInput.ServerValue = new Vector2(Turn(body, heading), now < wantedSpeed - 0.1f ? 1f : now > wantedSpeed + 0.4f ? -1f : 0f);
            input.SprintInput.ServerValue = wantedSpeed > 6.2f && now < wantedSpeed;
            input.StopInput.ServerValue = false;

            // Where it goes without help, against where it was meant to go.
            double ends = stone.Along + Ice.Reach(speed);
            bool sweep = ends < wanted - 0.35 && stone.Along < wanted;
            var broom = stone.Position + way * (Plan.StoneRadius + 0.55f);
            if (sweep) broom += right * (Mathf.Sin((Time.time * StrokesPerSecond + seed + place * 0.5f) * 2f * Mathf.PI) * StrokeWidth);
            else broom += right * (beside * 0.7f) + way * 0.4f;
            PutBroom(me, broom + velocity * 0.03f, input);
        }

        private static float OtherSide(Stone stone, Player me, Vector3 right)
        {
            var other = PlayerRegistry.GetPlayersByTeam(me.Team).Where(p => p && p.PlayerBody && p != me && p != stone.Thrower)
                .OrderBy(p => (p.PlayerBody.transform.position - stone.Position).sqrMagnitude).FirstOrDefault();
            return other && Vector3.Dot(other.PlayerBody.transform.position - stone.Position, right) < 0f ? -1f : 1f;
        }

        private static float Turn(PlayerBody body, Vector3 heading)
        {
            float off = Vector3.SignedAngle(body.transform.forward, heading, Vector3.up) - body.Rigidbody.angularVelocity.y * Mathf.Rad2Deg * 0.14f;
            return Mathf.Abs(off) < 2.5f ? 0f : Mathf.Sign(off);
        }

        /// <summary>Points the stick so that its blade comes down there. How far out that is depends on how steep it is held.</summary>
        private static void PutBroom(Player me, Vector3 there, PlayerInput input)
        {
            var positioner = me.StickPositioner;
            if (!positioner) return;
            var way = Quaternion.Inverse(me.PlayerBody.transform.rotation) * (there - positioner.RaycastOriginPosition);
            float far = Mathf.Clamp(new Vector2(way.x, way.z).magnitude, 0.6f, StickReach * 0.93f);
            input.StickRaycastOriginAngleInput.ServerValue = new Vector2(
                Mathf.Clamp(Mathf.Acos(far / StickReach) * Mathf.Rad2Deg, 21f, 76f), Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -92f, 92f));
        }

        // ---- the rest of the time ----

        private void Wait(in BotContext context, BotInputDriver driver, PlayerBody body, PlayerInput input)
        {
            input.SprintInput.ServerValue = false;
            var home = context.HasHomePosition ? context.HomePosition : body.transform.position;
            var way = home - body.transform.position;
            way.y = 0f;
            float speed = Vector3.ProjectOnPlane(body.Rigidbody.linearVelocity, Vector3.up).magnitude;
            if (way.magnitude > 1.2f)
            {
                float off = Vector3.Angle(body.transform.forward, way);
                bool brake = speed * speed / 16f > way.magnitude - 0.8f;
                input.MoveInput.ServerValue = new Vector2(Turn(body, way), brake ? -1f : off < 50f ? 1f : 0f);
                input.StopInput.ServerValue = false;
            }
            else
            {
                driver.HoldFacing(new Vector3(Plan.Centre(mode.MatchSheet), 0f, 0f));
                input.StopInput.ServerValue = speed > 0.1f;
            }
        }
    }
}
