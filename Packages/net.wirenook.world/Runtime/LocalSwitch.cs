using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// A switch for the person who presses it and nobody else: shows or hides objects on their
    /// client only. For what costs frames and is a matter of taste, such as a mirror.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class LocalSwitch : UdonSharpBehaviour
    {
        public GameObject[] targets;

        public override void Interact()
        {
            if (targets == null) return;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] != null) targets[i].SetActive(!targets[i].activeSelf);
            }
        }
    }
}
