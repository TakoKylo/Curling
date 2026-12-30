using System.Linq;
using UnityEngine;

namespace Curling
{
    /// <summary>What <see cref="AgentTestHooks"/> does to a running game.</summary>
    public sealed partial class CurlingGameMode
    {
        internal void DebugPut(PlayerTeam team, float across, float along) =>
            stones.Add(team, 1, null, matchSheet, from, new Vector3(Plan.Centre(matchSheet) + across * -from, 0f, -from * (Plan.Tee + along)), 0f);

        internal void DebugLaunch(float speed, float aim, int handle, PlayerTeam team)
        {
            var disc = ShotFinder.Launch(new Shot { Speed = speed, Aim = aim, Handle = handle }, matchSheet, from);
            var stone = stones.Add(team, 1, null, matchSheet, from, new Vector3((float)disc.X, 0f, (float)disc.Z), 0f);
            (stone.Disc.SpeedX, stone.Disc.SpeedZ, stone.Disc.Spin) = (disc.SpeedX, disc.SpeedZ, disc.Spin);
        }

        internal void DebugKneel(Player player, int sheet, int side)
        {
            var (position, rotation) = Delivery.BodyBehind(Delivery.Start(sheet, side), Vector3.back * side, player.Handedness);
            player.Server_SpawnCharacter(position, rotation, player.Role);
            TakeStone(player, sheet, side);
        }

        internal void DebugFinishEnd()
        {
            if (GameManager.Phase != GamePhase.Play) return;
            StopDeliveries();
            if (current != null && stones.All.Contains(current) && current.Disc.Z * from > Plan.Hog) stones.Remove(current);
            used[PlayerTeam.Blue] = used[PlayerTeam.Red] = PerTeam;
            RestFor(0.1f);
        }
    }
}
