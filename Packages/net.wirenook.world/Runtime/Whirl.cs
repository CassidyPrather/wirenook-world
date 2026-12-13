using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// Things that turn by themselves, and a great deal faster for a while after somebody shoves
    /// them. Each shove adds to the last, for everybody; how far round a thing has got is each
    /// visitor's own, since nothing depends on it. It syncs nothing, but a behaviour whose sync is
    /// None may not send anybody an event.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class Whirl : UdonSharpBehaviour
    {
        public Transform[] turns;
        /// <summary>Degrees a second when left alone, one for each of them.</summary>
        public Vector3[] degrees;
        /// <summary>How many times that a shove adds, and the most there can be.</summary>
        public float shove = 14f, most = 70f;
        /// <summary>Seconds for a shove to fall to a third.</summary>
        public float lasts = 3.5f;
        /// <summary>Thrown out when it can go no faster.</summary>
        public ParticleSystem burst;
        public int thrown = 60;

        [HideInInspector] public float extra;

        public override void Interact()
        {
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(Shoved));
        }

        public void Shoved()
        {
            bool below = extra < most;
            extra = Mathf.Min(extra + shove, most);
            if (below && extra >= most && burst != null) burst.Emit(thrown);
        }

        private void Update()
        {
            extra = extra < 0.01f ? 0f : extra * Mathf.Exp(-Time.deltaTime / lasts);
            float turn = (1f + extra) * Time.deltaTime;
            for (int i = 0; i < turns.Length; i++) turns[i].Rotate(degrees[i] * turn, Space.Self);
        }
    }
}
