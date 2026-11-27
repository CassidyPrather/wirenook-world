using UdonSharp;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Somewhere to sit: using it puts whoever did in the VRC Station on the same object. The
    /// station does the rest, and standing up is VRChat's own (move, or jump).
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Seat : UdonSharpBehaviour
    {
        public override void Interact()
        {
            Networking.LocalPlayer.UseAttachedStation();
        }
    }
}
