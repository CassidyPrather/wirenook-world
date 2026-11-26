using UdonSharp;
using UnityEngine;
using VRC.Dynamics;

namespace Wirenook.World
{
    /// <summary>
    /// A board that shows which contact tags are touching it: one lamp per tag, lit while any
    /// contact carrying that tag is inside the receiver on this object. Nothing is synced and
    /// nothing needs to be: every client sees the same contacts and lights the same lamps.
    /// A receiver carries at most sixteen tags, so a board for more is two of these.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class TagLamps : UdonSharpBehaviour
    {
        /// <summary>The receiver's collision tags, in the order of the lamps.</summary>
        public string[] tags;

        /// <summary>Lamp i is shown while tag i touches.</summary>
        public GameObject[] lamps;

        private int[] _touching;

        private void Start()
        {
            Ready();
            for (int i = 0; i < lamps.Length; i++)
            {
                if (lamps[i] != null) lamps[i].SetActive(_touching[i] > 0);
            }
        }

        private void Ready()
        {
            if (_touching == null) _touching = new int[tags.Length];
        }

        public override void OnContactEnter(ContactEnterInfo contactInfo)
        {
            Count(contactInfo.matchingTags, 1);
        }

        public override void OnContactExit(ContactExitInfo contactInfo)
        {
            Count(contactInfo.matchingTags, -1);
        }

        private void Count(string[] matching, int change)
        {
            Ready();
            if (matching == null) return;
            for (int m = 0; m < matching.Length; m++)
            {
                for (int i = 0; i < tags.Length; i++)
                {
                    if (tags[i] != matching[m]) continue;
                    _touching[i] += change;
                    if (_touching[i] < 0) _touching[i] = 0;
                    if (i < lamps.Length && lamps[i] != null) lamps[i].SetActive(_touching[i] > 0);
                }
            }
        }

        /// <summary>How many contacts carrying the tag at that index are inside, as this client sees it.</summary>
        public int Touching(int index)
        {
            Ready();
            return index >= 0 && index < _touching.Length ? _touching[index] : 0;
        }
    }
}
