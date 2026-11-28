using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// How fast whoever arrives walks, runs and strafes, and how high they jump. A world that
    /// says nothing gets VRChat's speeds and no jump at all: jumping is something a world gives
    /// each player as they join. The numbers here are the ones VRChat's own example world gives.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Walking : UdonSharpBehaviour
    {
        public float jump = 3f;
        public float walk = 2f;
        public float run = 4f;
        public float strafe = 2f;

        private void Start()
        {
            Give(Networking.LocalPlayer);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            Give(player);
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            Give(player);
        }

        private void Give(VRCPlayerApi player)
        {
            if (player == null || !player.IsValid() || !player.isLocal) return;
            player.SetJumpImpulse(jump);
            player.SetWalkSpeed(walk);
            player.SetRunSpeed(run);
            player.SetStrafeSpeed(strafe);
        }
    }
}
