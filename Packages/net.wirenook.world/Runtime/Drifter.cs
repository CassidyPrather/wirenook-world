using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Something that floats by now and then: every <see cref="period"/> seconds it crosses the sky
    /// from <see cref="from"/> to <see cref="to"/> in <see cref="crossing"/> seconds, bobbing and
    /// turning, and is not there the rest of the time. The time comes from the server's clock, so
    /// everyone in the instance sees the same thing in the same place without anything being sent.
    /// The places are its parent's: the sky's own things are round whoever is looking.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Drifter : UdonSharpBehaviour
    {
        /// <summary>What is shown and moved; not this object, which keeps running while it is hidden.</summary>
        public Transform body;
        public Vector3 from;
        public Vector3 to;
        public float period = 300f;
        public float crossing = 120f;

        /// <summary>Seconds into the period it sets off, so that drifters do not all set off together.</summary>
        public float offset;

        public float bob = 0.6f;
        public Vector3 spin = new Vector3(0f, 6f, 0f);

        private bool _out = true;

        private void Update()
        {
            double now = Networking.GetServerTimeInSeconds() + offset;
            float into = (float)(now % period);
            bool out_ = into < crossing;
            if (out_ != _out)
            {
                _out = out_;
                body.gameObject.SetActive(out_);
            }
            if (!out_) return;
            float t = into / crossing;
            body.localPosition = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(into * 0.7f) * bob;
            body.localRotation = Quaternion.Euler(spin * into);
        }
    }
}
