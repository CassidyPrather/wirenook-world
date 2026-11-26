using UdonSharp;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDKBase;
using Wirenook.World.Core;

namespace Wirenook.World
{
    /// <summary>
    /// Sits beside a VRC Contact Receiver and counts the contacts tagged <see cref="FireTag"/> that
    /// enter it, towards <see cref="goal"/>. The example of a world-side contact: the receiver raises
    /// OnContactEnter on every UdonBehaviour on its own object.
    ///
    /// Every client simulates the contact, so every client gets the event. Only the owner of this
    /// object counts it and the count travels by manual sync; counted everywhere, one touch would
    /// add one per player in the instance.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class FireCounter : UdonSharpBehaviour
    {
        public const string FireTag = "Fire";

        public int goal = 3;

        /// <summary>Optional. Stretched along its local Y from nothing to full as the count rises.</summary>
        public Transform gauge;

        [UdonSynced] public int count;

        /// <summary>From 0 to 1; what the rest of the world should read.</summary>
        [UdonSynced] public float progress;

        /// <summary>How many fire contacts are inside right now, as this client sees it. Not synced.</summary>
        public int touching;

        private void Start()
        {
            Apply();
        }

        public override void OnContactEnter(ContactEnterInfo contactInfo)
        {
            if (!HasFire(contactInfo.matchingTags)) return;

            touching = touching + 1;
            if (!Networking.IsOwner(gameObject)) return;

            count = count + 1;
            progress = FireProgress.Fraction(count, goal);
            RequestSerialization();
            Apply();
        }

        public override void OnContactExit(ContactExitInfo contactInfo)
        {
            if (!HasFire(contactInfo.matchingTags)) return;
            if (touching > 0) touching = touching - 1;
        }

        public override void OnDeserialization()
        {
            Apply();
        }

        private bool HasFire(string[] tags)
        {
            if (tags == null) return false;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == FireTag) return true;
            }
            return false;
        }

        private void Apply()
        {
            if (gauge == null) return;
            Vector3 scale = gauge.localScale;
            scale.y = progress;
            gauge.localScale = scale;
        }
    }
}
