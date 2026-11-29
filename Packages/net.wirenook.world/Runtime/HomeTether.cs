using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using Wirenook.SkillChecks;

namespace Wirenook.World
{
    /// <summary>
    /// Sends a tool home when it has been left lying about: dropped away from where it lives and
    /// held by nobody for <see cref="wait"/> seconds, its owner respawns it (VRC Object Sync puts it
    /// back where it stood as the world loaded), so the next group finds it where it belongs. The
    /// checks named in <see cref="resets"/> are put back as well: a torch that comes home goes out.
    /// Only the owner acts; everyone sees the move through the object's sync.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class HomeTether : UdonSharpBehaviour
    {
        public VRCPickup pickup;
        public VRCObjectSync sync;

        /// <summary>Seconds left alone away from home before it goes back.</summary>
        public float wait = 120f;

        /// <summary>How far from where it started still counts as at home.</summary>
        public float slack = 1.5f;

        /// <summary>Checks that start over when the tool goes home.</summary>
        public SkillCheck[] resets;

        private Vector3 _home;
        private float _alone;

        private void Start()
        {
            _home = transform.position;
        }

        private void Update()
        {
            if (!Networking.IsOwner(gameObject)) return;
            bool away = (transform.position - _home).sqrMagnitude > slack * slack;
            if (!away || (pickup != null && pickup.IsHeld))
            {
                _alone = 0f;
                return;
            }

            _alone += Time.deltaTime;
            if (_alone < wait) return;
            _alone = 0f;
            GoHome();
        }

        /// <summary>Back where it lives, now. The owner does it.</summary>
        public void GoHome()
        {
            if (!Networking.IsOwner(gameObject)) return;
            if (sync != null) sync.Respawn();
            if (resets == null) return;
            for (int i = 0; i < resets.Length; i++)
            {
                if (resets[i] != null) resets[i].ResetCheck();
            }
        }
    }
}
