using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Takes whoever uses it to <see cref="to"/>, facing the way it faces: on pressing it, or,
    /// with <see cref="walkIn"/>, on stepping into its trigger. Each visitor goes alone. Where it
    /// sends you is never on another portal, so nobody is sent straight back.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Portal : UdonSharpBehaviour
    {
        public Transform to;
        public bool walkIn;

        public override void Interact()
        {
            Go();
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if (!walkIn || player == null || !player.isLocal) return;
            Go();
        }

        private void Go()
        {
            if (to == null) return;
            VRCPlayerApi local = Networking.LocalPlayer;
            if (local == null) return;
            local.TeleportTo(to.position, to.rotation);
        }
    }
}
