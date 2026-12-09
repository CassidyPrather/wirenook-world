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
            bool drawn = shown != null && shown.isVisible && shown.gameObject.activeInHierarchy;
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
