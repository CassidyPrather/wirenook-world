using UdonSharp;
using VRC.SDKBase;
using Wirenook.SkillChecks;

namespace Wirenook.World
{
    /// <summary>
    /// Puts down whatever the local player carries from the contact lab's kiosk: when they leave
    /// the trigger round the lab (<see cref="onLeaving"/>), or when they enter one (the dungeon's
    /// door, for anyone who left the lab some other way). The kiosk's badge is a world object, so
    /// nothing else tells it from a real tool; the lab's gear stays in the lab this way.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class BadgeBounds : UdonSharpBehaviour
    {
        public SkillLoadoutKiosk kiosk;

        /// <summary>True: clears on leaving this trigger. False: clears on entering it.</summary>
        public bool onLeaving = true;

        public override void OnPlayerTriggerExit(VRCPlayerApi player)
        {
            if (onLeaving) PutDown(player);
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if (!onLeaving) PutDown(player);
        }

        private void PutDown(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal || kiosk == null) return;
            kiosk.Press(-1);
        }
    }
}
