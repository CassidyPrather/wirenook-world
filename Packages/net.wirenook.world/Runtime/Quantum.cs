using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// A thing that is only where it is while somebody sees it. Every client that draws it (an eye,
    /// a mirror, a camera: anything that renders it counts) tells the owner so, twice a second. When
    /// nobody has for <see cref="patience"/> seconds, the owner moves it to another of
    /// <see cref="places"/>, and everyone takes the new place from the sync. Keeping it where it is,
    /// for someone else to use, means watching it.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class Quantum : UdonSharpBehaviour
    {
        public Transform body;
        public Renderer shown;
        public Transform[] places;
        public float patience = 1.2f;
        /// <summary>If set, it is only drawn for those in the same room: the rooms' walls of sky hide things without stopping them being drawn.</summary>
        public Islands islands;

        [UdonSynced] private int _place;
        private int _placed = -1;
        private float _lastSeen;
        private float _lastTold;

        private void Start()
        {
            Place();
        }

        private void Update()
        {
            if (islands != null && shown != null)
            {
                int zone = islands.Zone(body.position);
                shown.enabled = zone >= 0 && zone == islands.here;
            }
            // Its place may have been moved with its room.
            if (_placed >= 0 && (body.position - places[_placed].position).sqrMagnitude > 0.0001f) _placed = -1;
            if (_placed < 0) Place();

            bool drawn = shown != null && shown.enabled && shown.isVisible && shown.gameObject.activeInHierarchy;
            float now = Time.time;
            if (drawn)
            {
                if (Networking.IsOwner(gameObject)) _lastSeen = now;
                else if (now - _lastTold > 0.5f)
                {
                    _lastTold = now;
                    SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.Owner, nameof(Seen));
                }
            }

            if (!Networking.IsOwner(gameObject) || places == null || places.Length < 2) return;
            if (drawn || now - _lastSeen < patience) return;
            _lastSeen = now;
            int next = (_place + 1 + Random.Range(0, places.Length - 1)) % places.Length;
            _place = next;
            RequestSerialization();
            Place();
        }

        public void Seen()
        {
            _lastSeen = Time.time;
        }

        public override void OnDeserialization()
        {
            Place();
        }

        private void Place()
        {
            if (places == null || places.Length == 0 || _place == _placed) return;
            _placed = _place;
            Transform at = places[Mathf.Clamp(_place, 0, places.Length - 1)];
            body.SetPositionAndRotation(at.position, at.rotation);
        }
    }
}
