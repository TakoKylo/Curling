using UnityEngine;

namespace Curling
{
    /// <summary>
    /// What is on the ice to help you play: the broom to throw at, the way of the stone and where it will stop, and the
    /// ice in front of it that wants to be swept. Your opponents' throws only have the broom.
    /// </summary>
    internal static class Marks
    {
        /// <summary>Above the ice by so little that nobody sees it.</summary>
        private const float Height = 0.004f;
        private const float Dash = 0.5f;
        /// <summary>The same as on the server: a broom helps this far ahead of a stone, and this far beside its way.</summary>
        private const float SweepAhead = 2.1f, SweepBeside = 0.755f;
        /// <summary>How close to a stone you are when the ice to sweep is shown.</summary>
        private const float Near = 9f;
        private const float FadeSpeed = 4f;

        private static readonly Color Zone = new Color(1f, 0.66f, 0.12f);

        private static Strokes way, zone;
        private static Transform head, shaft;
        private static PlayerTeam team;
        private static float seen, near, effort;
        private static Vector3 end, swept, target;
        private static StoneView of;

        public static void Tick()
        {
            if (!Bundle.Mark) return;
            way = way ?? new Strokes("Curling Way");
            zone = zone ?? new Strokes("Curling Zone");
            ShowBroom();
            ShowWay();
            ShowZone();
        }

        public static void Remove()
        {
            way?.Remove();
            zone?.Remove();
            way = zone = null;
            PutBroomAway();
            of = null;
            seen = near = effort = 0f;
        }

        private static Vector3 OnIce(Vector3 at) => new Vector3(at.x, Height, at.z);

        private static Color Clear(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // ---- the broom to throw at ----

        /// <summary>The skip holds it there: straight up on the far tee line.</summary>
        private static void ShowBroom()
        {
            if (!(Turn.Throw is ThrowInfo now) || !Turn.Stone)
            {
                PutBroomAway();
                return;
            }
            var wanted = new Vector3(Plan.Centre(now.Sheet) - now.From * Turn.Aim, 0f, -now.From * Plan.Tee);
            if (!head || team != Turn.Stone.Info.Team)
            {
                PutBroomAway();
                team = Turn.Stone.Info.Team;
                head = Things.Make("Broom head", HallView.Root, team);
                shaft = Things.Make("Broom shaft", HallView.Root, team);
                target = wanted;
            }
            target = Vector3.Lerp(target, wanted, 1f - Mathf.Exp(-Time.deltaTime * 20f));
            // On the end of its head, a little towards whoever throws at it.
            var facing = Quaternion.LookRotation(Vector3.forward * now.From);
            head.SetPositionAndRotation(target, facing);
            shaft.SetPositionAndRotation(target + Vector3.up * 0.078f, facing * Quaternion.Euler(4f, 0f, 0f));
            shaft.localScale = new Vector3(1f, 1.3f, 1f);
        }

        private static void PutBroomAway()
        {
            if (head) Object.Destroy(head.gameObject);
            if (shaft) Object.Destroy(shaft.gameObject);
            head = shaft = null;
        }

        // ---- where the stone goes ----

        private static void ShowWay()
        {
            bool on = Forecast.IsOn && Turn.IsOurs && Wire.State.Guide && (Turn.Throw != null || Turn.Stone.Speed > 0.25f);
            seen = Mathf.MoveTowards(seen, on ? 1f : 0f, Time.deltaTime * FadeSpeed);
            if (of != Turn.Stone && Turn.Stone)
            {
                of = Turn.Stone;
                end = Forecast.End;
                swept = Forecast.SweptEnd;
            }
            way.Begin();
            if (seen > 0f && Forecast.IsOn && Turn.Stone)
            {
                float quick = 1f - Mathf.Exp(-Time.deltaTime * 14f);
                end = Vector3.Lerp(end, Forecast.End, quick);
                swept = Vector3.Lerp(swept, Forecast.SweptEnd, quick);
                var color = Things.ColorOf(Turn.Stone.Info.Team).linear;
                if (Turn.Throw is ThrowInfo now)
                {
                    way.Line(OnIce(Turn.Stone.Position), OnIce(target), 0.035f, Clear(color, 0.22f * seen));
                    if (Turn.IsMine) way.Post(OnIce(target) + Vector3.forward * (now.From * 0.05f), 2.3f, 0.07f, Clear(color, 0.55f * seen));
                }
                Dashes(color);
                var ghost = OnIce(end);
                way.Disc(ghost, Plan.StoneRadius, Clear(color, 0.16f * seen));
                way.Ring(ghost, Plan.StoneRadius, 0.05f, Clear(color, 0.75f * seen));
                // How much further it can be swept.
                if (Turn.Throw?.Stage != DeliveryStage.InHack && !Forecast.Hits && (swept - end).sqrMagnitude > 0.2f)
                {
                    way.Line(OnIce(end), OnIce(swept), 0.05f, Clear(Zone.linear, 0.4f * seen), false);
                    way.Ring(OnIce(swept), Plan.StoneRadius, 0.04f, Clear(Zone.linear, 0.6f * seen));
                }
            }
            way.End();
        }

        /// <summary>Every other piece of the way. They lie still on the ice while the stone goes over them, so they are counted from its end.</summary>
        private static void Dashes(Color color)
        {
            var points = Forecast.Way;
            float gone = 0f;
            for (int i = points.Count - 1; i > 0; i--)
            {
                Vector3 a = points[i], b = points[i - 1];
                float length = (b - a).magnitude;
                if (length < 0.001f) continue;
                for (float at = 0f; at < length;)
                {
                    float into = (gone + at) % (2f * Dash);
                    bool drawn = into < Dash;
                    float until = Mathf.Min(length, at + (drawn ? Dash : 2f * Dash) - into + 0.0001f);
                    if (drawn) way.Line(OnIce(Vector3.Lerp(a, b, at / length)), OnIce(Vector3.Lerp(a, b, until / length)), 0.06f, Clear(color, 0.5f * seen));
                    at = until;
                }
                gone += length;
            }
        }

        // ---- where to sweep ----

        private static void ShowZone()
        {
            var me = PlayerRegistry.LocalPlayer;
            bool on = Turn.Runs && Turn.IsOurs && !Turn.Stone.Info.Out && Turn.Stone.Speed > 0.15f && me && me.PlayerBody
                && (me.PlayerBody.transform.position - Turn.Stone.Position).sqrMagnitude < Near * Near;
            near = Mathf.MoveTowards(near, on ? 1f : 0f, Time.deltaTime * FadeSpeed);
            zone.Begin();
            if (near > 0f && Turn.Runs)
            {
                effort = Mathf.Lerp(effort, Wire.SweptOf(Turn.Stone.Info.Id), 1f - Mathf.Exp(-Time.deltaTime * 10f));
                var ahead = Turn.Stone.Velocity;
                ahead.y = 0f;
                if (ahead.sqrMagnitude > 0.01f)
                {
                    ahead.Normalize();
                    var from = OnIce(Turn.Stone.Position) + ahead * (Plan.StoneRadius + 0.05f);
                    zone.Patch(from, from + ahead * (SweepAhead - Plan.StoneRadius), 2f * SweepBeside, Clear(Zone.linear, (0.18f + 0.4f * effort) * near));
                }
            }
            zone.End();
        }
    }
}
