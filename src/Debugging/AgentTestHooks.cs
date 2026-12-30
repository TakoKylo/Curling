using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace Curling
{
    /// <summary>Debug tools for the Agent-TestKit server bridge. Found by name; nothing here runs in normal play.</summary>
    public static class AgentTestHooks
    {
        public static string Build() => typeof(AgentTestHooks).Assembly.GetName().Version.ToString();

        public static string Mode() => GameModes.Current;

        public static bool IsAdmin(Player player) => PlayerUtils.HasPermission(player, PlayerPermission.Moderator);

        /// <summary>Test server only: staff until it restarts.</summary>
        public static void GrantAdmin(Player player) =>
            ((NetworkVariable<bool>)AccessTools.Field(typeof(Player), "isServerAdmin").GetValue(player)).Value = true;

        public static object DebugActions() => new Dictionary<string, string>
        {
            ["curl"] = "phase, stage, score, every player, delivery and stone",
            ["stones"] = "every stone and where it is, from its button",
            ["put"] = "team(blue|red) across along [and more of them]: stones on the match's sheet, measured from the button",
            ["launch"] = "speed aim handle [blue|red]: a stone from the hack of the match's sheet as if somebody had thrown it",
            ["kneel"] = "the player is put at a hack in practice and takes a stone: sheet(0-3) end(1|-1)",
            ["key"] = "name value: holds one of the player's keys: forward (1, 0, -1), turn (1, 0, -1), sprint, slide, blade (steps of the wheel), or stick x,y",
            ["jump"] = "the player presses jump",
            ["throw"] = "speed aim handle: the player throws the stone in their hand with those keys, as a bot does",
            ["swing"] = "pitch degrees hertz: the player brushes to and fro for two seconds, and what the broom's head does by that",
            ["sweeps"] = "seconds: how well everybody sweeps, ten times a second",
            ["follow"] = "seconds: where the stones are twice a second",
            ["layers"] = "the stick's and body's colliders",
            ["numbers"] = "every number the game keeps in the player's body and stick",
            ["solids"] = "every collider that is on, besides those of players, sticks and pucks",
            ["leave"] = "the player goes to watch",
            ["end"] = "gives all remaining stones of the end away, so that it is counted",
        };

        private static int lines;

        /// <summary>The game drops log lines that repeat within a second.</summary>
        private static void Say(string text) => Log.Info(text + " #" + ++lines);

        private static CurlingGameMode Running => GameModes.Selected is CurlingGameMode mode && mode.IsInitialized ? mode : null;

        public static void RunDebug(Player player, string name, string[] args)
        {
            // These say something about hockey too, after curling has been on.
            switch (name)
            {
                case "key": Key(player, args); return;
                case "jump": EventManager.Trigger(new PlayerJumpInput(player)); return;
                case "swing": Runner.Run(Swing(player, Number(args[0]), Number(args[1]), Number(args[2]))); return;
                case "layers": DumpColliders(player); return;
                case "numbers": DumpNumbers(player); return;
                case "solids": DumpSolids(); return;
                case "leave": player.Server_SetGameState(PlayerPhase.Spectate, PlayerTeam.Spectator); return;
            }
            var mode = Running;
            if (mode == null)
            {
                Say("curling is not on");
                return;
            }
            switch (name)
            {
                case "curl": Dump(mode); break;
                case "stones": DumpStones(mode); break;
                case "put":
                    for (int i = 0; i + 2 < args.Length; i += 3) mode.DebugPut(TeamOf(args[i]), Number(args[i + 1]), Number(args[i + 2]));
                    break;
                case "launch": mode.DebugLaunch(Number(args[0]), Number(args[1]), (int)Number(args[2]), args.Length > 3 ? TeamOf(args[3]) : PlayerTeam.Blue); break;
                case "kneel": mode.DebugKneel(player, (int)Number(args[0]), (int)Number(args[1])); break;
                case "throw": Runner.Run(Throw(mode, player, Number(args[0]), Number(args[1]), (int)Number(args[2]))); break;
                case "sweeps": Runner.Run(WatchSweeps(mode, Number(args[0]))); break;
                case "follow": Runner.Run(Follow(mode, Number(args[0]))); break;
                case "end": mode.DebugFinishEnd(); break;
                default: Log.Warn("unknown debug action " + name); break;
            }
        }

        private static PlayerTeam TeamOf(string name) => name.StartsWith("r") ? PlayerTeam.Red : PlayerTeam.Blue;
        private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        private static void Dump(CurlingGameMode mode)
        {
            var game = Managers.Game;
            var state = Wire.State;
            Say($"phase={game.Phase} tick={game.Tick} ticking={game.IsTicking} end={game.Period} score={game.BlueScore}-{game.RedScore} overtime={game.IsOvertime} stage={state.Stage} match={state.Match} sheet={Plan.Letter(state.Sheet)} from={state.From} hammer={state.Hammer} used={state.BlueUsed}-{state.RedUsed}/{state.PerTeam} ends=[{string.Join(",", state.Score)}] pucks={PuckRegistry.GetPucks().Count}");
            foreach (var p in PlayerRegistry.GetPlayers())
            {
                var body = p.PlayerBody;
                Say($"player {p.OwnerClientId} {p.Username} {p.Team} {(p.PlayerPosition ? p.PlayerPosition.Name : "-")} {p.Phase} counted={p.Goals} thrown={p.Assists}" + (!body ? " (no body)" :
                    $" at={body.transform.position} yaw={body.transform.eulerAngles.y:F0} speed={body.Rigidbody.linearVelocity.magnitude:F1} up={body.Upwardness:F2} fallen={body.HasFallen} sliding={body.IsSliding} kinematic={body.Rigidbody.isKinematic}" +
                    (p.Stick ? $" broom={p.Stick.BladeHandlePosition.ToString("F2")} angle={p.PlayerInput.StickRaycastOriginAngleInput.ServerValue.ToString("F1")}" : "")));
            }
            foreach (var d in mode.Deliveries)
                Say($"delivery by {d.Player.OwnerClientId} {d.Stage} aim={d.Aim:F2} handle={d.Handle} slid={d.Slid:F2} speed={d.Speed:F2} stone z={d.Stone.Disc.Z:F2}");
            DumpStones(mode);
        }

        private static void DumpStones(CurlingGameMode mode)
        {
            foreach (var s in mode.OnIce.All)
                Say($"stone {s.Id} {s.Team} {s.Number} sheet {Plan.Letter(s.Sheet)} across={s.Across:F2} along={s.Along:F2} speed={s.Disc.Speed:F2} spin={s.Disc.Spin:F2} swept={s.Disc.Swept:F2} out={s.Disc.Out} held={s.Disc.Held} hit={s.Disc.HasHit} puck={(s.Puck ? s.Puck.transform.position.ToString("F2") : "gone")}");
        }

        private static void Key(Player player, string[] args)
        {
            var input = player.PlayerInput;
            var move = input.MoveInput.ServerValue;
            switch (args[0])
            {
                case "forward": input.MoveInput.ServerValue = new Vector2(move.x, Number(args[1])); break;
                case "turn": input.MoveInput.ServerValue = new Vector2(Number(args[1]), move.y); break;
                case "sprint": input.SprintInput.ServerValue = args[1] != "0"; break;
                case "slide": input.SlideInput.ServerValue = args[1] != "0"; break;
                case "blade": input.BladeAngleInput.ServerValue = (sbyte)Number(args[1]); break;
                case "stick": input.StickRaycastOriginAngleInput.ServerValue = new Vector2(Number(args[1]), Number(args[2])); break;
            }
        }

        private static IEnumerator Throw(CurlingGameMode mode, Player player, float speed, float aim, int handle)
        {
            var delivery = mode.Deliveries.FirstOrDefault(d => d.Player == player);
            if (delivery == null)
            {
                Say("that player has no stone");
                yield break;
            }
            var input = player.PlayerInput;
            for (float until = Time.time + 20f; Time.time < until && mode.Deliveries.Contains(delivery);)
            {
                input.StickRaycastOriginAngleInput.ServerValue = new Vector2(40f, aim / Delivery.WidestAim * Delivery.WidestAngle);
                float toHog = Mathf.Max(0f, delivery.From * (float)delivery.Stone.Disc.Z - Plan.Hog), right = (float)Ice.SpeedFor(Ice.Reach(speed) + toHog);
                float push = delivery.Stage == DeliveryStage.InHack ? (Mathf.Abs(delivery.Aim - aim) < 0.05f && delivery.Handle == handle ? 1f : 0f)
                    : delivery.Slid < 3.2f && delivery.Speed < right || delivery.Speed < right - 0.015f ? 1f : delivery.Speed > right + 0.03f ? -1f : 0f;
                input.MoveInput.ServerValue = new Vector2(handle, push);
                input.SprintInput.ServerValue = speed > 6.6f;
                yield return new WaitForFixedUpdate();
            }
            input.MoveInput.ServerValue = Vector2.zero;
            input.SprintInput.ServerValue = false;
            Say($"let go at z={delivery.Stone.Disc.Z:F2} with {delivery.Speed:F2} m/s, wanted {speed:F2}");
        }

        private static IEnumerator Swing(Player player, float pitch, float degrees, float hertz)
        {
            var input = player.PlayerInput;
            var stick = player.Stick;
            var body = player.PlayerBody;
            float low = 99f, high = -99f, left = 99f, right = -99f, near = 99f, far = -99f, sum = 0f, most = 0f, start = Time.time;
            int counted = 0;
            while (Time.time < start + 2.5f)
            {
                float t = Time.time - start;
                input.StickRaycastOriginAngleInput.ServerValue = new Vector2(pitch, degrees * Mathf.Sin(t * hertz * 2f * Mathf.PI));
                yield return new WaitForFixedUpdate();
                if (!stick || !body) yield break;
                if (t < 0.5f) continue;
                var head = body.transform.InverseTransformPoint(stick.BladeHandlePosition);
                float stroke = (stick.Rigidbody.GetPointVelocity(stick.BladeHandlePosition) - body.Rigidbody.linearVelocity).magnitude;
                low = Mathf.Min(low, stick.BladeHandlePosition.y); high = Mathf.Max(high, stick.BladeHandlePosition.y);
                left = Mathf.Min(left, head.x); right = Mathf.Max(right, head.x);
                near = Mathf.Min(near, head.z); far = Mathf.Max(far, head.z);
                sum += stroke; most = Mathf.Max(most, stroke); counted++;
            }
            Say($"swing: head at height {low:F2}..{high:F2}, across {left:F2}..{right:F2}, ahead {near:F2}..{far:F2}, stroke {sum / counted:F1} on average, {most:F1} at most");
        }

        private static IEnumerator WatchSweeps(CurlingGameMode mode, float seconds)
        {
            for (float until = Time.time + seconds; Time.time < until;)
            {
                foreach (var s in mode.OnIce.All.Where(s => s.Disc.IsMoving && !s.Disc.Held))
                    Say($"stone {s.Id} along={s.Along:F2} speed={s.Disc.Speed:F2} swept={s.Disc.Swept:F2} by " + string.Join(", ", PlayerRegistry.GetPlayers().Where(p => p && p.PlayerBody && p.Stick).Select(p =>
                    {
                        var way = new Vector3((float)s.Disc.SpeedX, 0f, (float)s.Disc.SpeedZ).normalized;
                        var right = new Vector3(way.z, 0f, -way.x);
                        Vector3 at = p.PlayerBody.transform.position - s.Position, broom = p.Stick.BladeHandlePosition - s.Position;
                        var stroke = p.Stick.Rigidbody.GetPointVelocity(p.Stick.BladeHandlePosition) - p.PlayerBody.Rigidbody.linearVelocity;
                        return $"{p.OwnerClientId % 1000}:{mode.Sweeps.EffortOf(p, s):F2} body({Vector3.Dot(at, right):F1},{Vector3.Dot(at, way):F1}) broom({Vector3.Dot(broom, right):F2},{Vector3.Dot(broom, way):F2},y{p.Stick.BladeHandlePosition.y:F2}) stroke {stroke.magnitude:F1}";
                    })));
                yield return new WaitForSeconds(0.1f);
            }
        }

        private static IEnumerator Follow(CurlingGameMode mode, float seconds)
        {
            for (float until = Time.time + seconds; Time.time < until;)
            {
                foreach (var s in mode.OnIce.All.Where(s => s.Disc.IsMoving))
                    Say($"t={Time.time:F1} stone {s.Id} across={s.Across:F2} along={s.Along:F2} speed={s.Disc.Speed:F2} spin={s.Disc.Spin:F2} swept={s.Disc.Swept:F2} held={s.Disc.Held}");
                yield return new WaitForSeconds(0.5f);
            }
        }

        private static void DumpNumbers(Player player)
        {
            foreach (var part in new Component[] { player.PlayerBody, player.StickPositioner, player.Stick })
            {
                if (!part) continue;
                foreach (var script in part.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var type = script.GetType();
                    if (type.Assembly != typeof(Player).Assembly) continue;
                    var numbers = AccessTools.GetDeclaredFields(type).Where(f => !f.IsStatic && System.Attribute.IsDefined(f, typeof(SerializeField)))
                        .Where(f => f.FieldType == typeof(float) || f.FieldType == typeof(int) || f.FieldType == typeof(bool) || f.FieldType == typeof(Vector3))
                        .Select(f => f.Name + "=" + System.Convert.ToString(f.GetValue(script), CultureInfo.InvariantCulture)).ToList();
                    if (numbers.Count > 0) Say($"{script.name}/{type.Name}: {string.Join(" ", numbers)}");
                }
                if (part.TryGetComponent<Rigidbody>(out var rigid))
                    Say($"{part.name}/Rigidbody: mass={rigid.mass} linearDamping={rigid.linearDamping} angularDamping={rigid.angularDamping} maxAngular={rigid.maxAngularVelocity} maxLinear={rigid.maxLinearVelocity} gravity={rigid.useGravity} inertia={rigid.inertiaTensor} exclude={rigid.excludeLayers.value} scale={part.transform.lossyScale}");
            }
        }

        private static void DumpSolids()
        {
            foreach (var c in Object.FindObjectsByType<Collider>())
                if (c.enabled && !c.GetComponentInParent<Player>() && !c.GetComponentInParent<PlayerBody>() && !c.GetComponentInParent<Stick>() && !c.GetComponentInParent<Puck>())
                    Say($"{(c.transform.parent ? c.transform.parent.name + "/" : "")}{c.name} {c.GetType().Name} trigger={c.isTrigger} layer={LayerMask.LayerToName(c.gameObject.layer)} size={c.bounds.size} centre={c.bounds.center}");
        }

        private static void DumpColliders(Player player)
        {
            foreach (var part in new Component[] { player.PlayerBody, player.Stick })
                if (part)
                    foreach (var c in part.GetComponentsInChildren<Collider>(true))
                        Say($"{part.name}/{c.name} {c.GetType().Name} layer={LayerMask.LayerToName(c.gameObject.layer)} exclude={c.excludeLayers.value} size={c.bounds.size} centre={c.bounds.center}");
        }
    }
}
