using UdonSharp;

namespace Wirenook.World
{
    /// <summary>A button of the press kit's bench (<see cref="StyleBench"/>).</summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StylePress : UdonSharpBehaviour
    {
        public StyleBench bench;
        public int knob, value, step;

        public override void Interact()
        {
            bench.Press(knob, value, step);
        }
    }
}
