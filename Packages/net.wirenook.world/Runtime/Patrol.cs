using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Moves a transform back and forth between two local positions, and can spin it. Where it is
    /// is a function of the instance's server time, so everyone sees it in the same place without
    /// anything being sent.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Patrol : UdonSharpBehaviour
    {
        public Vector3 from;
        public Vector3 to;

        /// <summary>Seconds for one trip there and back. 0: it does not travel.</summary>
        public float period = 4f;

        /// <summary>Degrees per second about the local Y axis.</summary>
        public float spin;

        private void Update()
        {
            double now = Networking.GetServerTimeInSeconds();
            if (period > 0f)
            {
                float phase = (float)(now % period) / period;
                float there = phase < 0.5f ? phase * 2f : 2f - phase * 2f;
                transform.localPosition = Vector3.Lerp(from, to, there);
            }

            if (spin != 0f) transform.localRotation = Quaternion.Euler(0f, (float)(now * spin % 360d), 0f);
        }
    }
}
