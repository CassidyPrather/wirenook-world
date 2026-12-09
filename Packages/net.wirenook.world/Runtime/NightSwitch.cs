using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// The sun-and-moon switch: turns day to night, or back, for the person who presses it. Its
    /// face shows which is next: the moon by day, the sun by night.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class NightSwitch : UdonSharpBehaviour
    {
        public DayNight dayNight;

        /// <summary>What the face shows by day (the moon), and by night (the sun).</summary>
        public GameObject dayFace;
        public GameObject nightFace;

        private void Start()
        {
            SendCustomEventDelayedFrames(nameof(Show), 1);
        }

        public override void Interact()
        {
            if (dayNight == null) return;
            dayNight.Toggle();
            Show();
        }

        public void Show()
        {
            if (dayNight == null) return;
            bool night = dayNight.IsNight();
            if (dayFace != null) dayFace.SetActive(!night);
            if (nightFace != null) nightFace.SetActive(night);
        }
    }
}
