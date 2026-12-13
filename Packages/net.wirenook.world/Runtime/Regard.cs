using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>A head that turns to whoever is near, on their own client: it regards everybody at once.</summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Regard : UdonSharpBehaviour
    {
        /// <summary>Turned about its own place; forward is where it looks.</summary>
        public Transform head;
        public float within = 9f;
        /// <summary>The furthest it turns from where it faces at rest, in degrees.</summary>
        public float most = 80f;

        private Quaternion _rest;

        private void Start()
        {
            _rest = head.localRotation;
        }

        private void Update()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            Vector3 eyes = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position - head.position;
            Quaternion want = _rest;
            if (eyes.magnitude < within)
                want = Quaternion.RotateTowards(_rest, Quaternion.Inverse(head.parent.rotation) * Quaternion.LookRotation(eyes), most);
            head.localRotation = Quaternion.Slerp(head.localRotation, want, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }
    }
}
