using UdonSharp;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// What makes an avatar pedestal something to click: using the object this is on changes
    /// whoever used it into the pedestal's avatar. A VRC Avatar Pedestal in an Udon world shows
    /// its avatar and nothing more; this is the SDK's own sample program, as UdonSharp. The
    /// object needs a collider for the interaction to land on.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PedestalUse : UdonSharpBehaviour
    {
        public VRCAvatarPedestal pedestal;

        public override void Interact()
        {
            if (pedestal != null) pedestal.SetAvatarUse(Networking.LocalPlayer);
        }
    }
}
