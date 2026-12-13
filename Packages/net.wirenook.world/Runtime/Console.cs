using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using Wirenook.SkillChecks;

namespace Wirenook.World
{
    /// <summary>
    /// What is behind a panel in a gate's pier: a screen to type a URL on. The gate is dialled to it.
    /// The panel is opened by a check (its lock); until then the screen is not there to type on.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Console : UdonSharpBehaviour
    {
        public Islands islands;
        public int gate;
        public SkillCheck opened;
        public InputField entry;

        /// <summary>The screen's own event: somebody has finished typing, or given up.</summary>
        public void Submit()
        {
            if (opened != null && !opened.IsComplete()) return;
            string url = entry.text;
            if (string.IsNullOrEmpty(url) || url.Trim().Length == 0) return;
            entry.text = "";
            islands.Dial(gate, url);
        }
    }
}
