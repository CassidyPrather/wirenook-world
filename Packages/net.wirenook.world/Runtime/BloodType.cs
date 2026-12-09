using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// /lazuli-aether/'s button: a blood type drawn at random, each as likely as the page's
    /// weights make it, for the person who presses it and nobody else. Each type's answer is
    /// already written, and hidden; the one drawn is shown.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class BloodType : UdonSharpBehaviour
    {
        /// <summary>The answers, in the order of <see cref="weights"/>.</summary>
        public GameObject[] results;
        public int[] weights;

        public override void Interact()
        {
            if (results == null || weights == null || weights.Length == 0) return;
            int total = 0;
            for (int i = 0; i < weights.Length; i++) total += weights[i];
            float pick = Random.Range(0f, (float)total);
            int chosen = weights.Length - 1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (pick < weights[i])
                {
                    chosen = i;
                    break;
                }
                pick -= weights[i];
            }
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i] != null) results[i].SetActive(i == chosen);
            }
        }
    }
}
