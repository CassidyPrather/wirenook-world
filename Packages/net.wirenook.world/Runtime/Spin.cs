using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>Turns its object for ever, at <see cref="degrees"/> a second about each axis, and bobs it.</summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Spin : UdonSharpBehaviour
    {
        public Vector3 degrees = new Vector3(0f, 20f, 0f);
        public float bob;
        public float bobRate = 0.8f;

        private Vector3 _home;

        private void Start()
        {
            _home = transform.localPosition;
        }

        private void Update()
        {
            transform.Rotate(degrees * Time.deltaTime, Space.Self);
            if (bob > 0f) transform.localPosition = _home + Vector3.up * Mathf.Sin(Time.time * bobRate) * bob;
        }
    }
}
