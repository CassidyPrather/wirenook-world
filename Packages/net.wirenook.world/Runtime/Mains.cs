using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using Wirenook.SkillChecks;

namespace Wirenook.World
{
    /// <summary>
    /// What the world runs on: power, water, translation, coherence and attention, in that order.
    /// Each has a plant, and each plant has a check that cuts it off when it completes. The checks
    /// are synced and mend themselves; this only follows them, and tells the shaders and whatever
    /// shows only while a thing is cut off, or only while it is not. See docs/GATES.md.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Mains : UdonSharpBehaviour
    {
        public const int Power = 0, Water = 1, Translation = 2, Coherence = 3, Attention = 4, Count = 5;

        /// <summary>The check at each plant that, complete, has broken it.</summary>
        public SkillCheck[] broken;
        /// <summary>What is there only while a main is cut off, and which.</summary>
        public GameObject[] whenCut;
        public int[] whenCutOf;
        /// <summary>What is there only while it is not.</summary>
        public GameObject[] whenWhole;
        public int[] whenWholeOf;
        public Islands islands;
        /// <summary>How much of a main goes in a second, and comes back in one.</summary>
        public float fall = 0.7f, rise = 0.25f;

        /// <summary>How much of each is cut off, from 0 to 1.</summary>
        [System.NonSerialized] public float[] fault;

        private bool[] _cut;
        private int _idFaults, _idIncoherence;
        private float _next;
        private bool _moving;

        private void Start()
        {
            fault = new float[Count];
            _cut = new bool[Count];
            _idFaults = VRCShader.PropertyToID("_UdonFaults");
            _idIncoherence = VRCShader.PropertyToID("_UdonIncoherence");
            for (int i = 0; i < Count; i++) Show(i, false);
            Tell(0f);
        }

        private void Update()
        {
            if (Time.time >= _next)
            {
                _next = Time.time + 0.25f;
                for (int i = 0; i < broken.Length; i++)
                {
                    if (broken[i] == null) continue;
                    bool now = broken[i].IsComplete();
                    if (now == _cut[i]) continue;
                    _cut[i] = now;
                    _moving = true;
                    Show(i, now);
                }
            }
            if (!_moving) return;

            _moving = false;
            for (int i = 0; i < Count; i++)
            {
                float target = _cut[i] ? 1f : 0f;
                fault[i] = Mathf.MoveTowards(fault[i], target, Time.deltaTime * (_cut[i] ? fall : rise));
                if (fault[i] != target) _moving = true;
            }
            // Lamps do not go down evenly, or come back so.
            float power = fault[Power];
            float flicker = power > 0f && power < 1f ? (Mathf.PerlinNoise(Time.time * 14f, 0.5f) - 0.5f) * 1.4f : 0f;
            Tell(flicker);
        }

        private void Tell(float flicker)
        {
            VRCShader.SetGlobalVector(_idFaults, new Vector4(Mathf.Clamp01(fault[Power] + flicker), fault[Water], fault[Translation], fault[Attention]));
            VRCShader.SetGlobalFloat(_idIncoherence, fault[Coherence]);
        }

        /// <summary>What is there with that main cut off and no other, at once (-1: with none). For stills.</summary>
        public void Pose(int which)
        {
            for (int i = 0; i < Count; i++) Show(i, i == which);
        }

        private void Show(int main, bool cut)
        {
            for (int i = 0; i < whenCut.Length; i++)
                if (whenCutOf[i] == main && whenCut[i] != null) whenCut[i].SetActive(cut);
            for (int i = 0; i < whenWhole.Length; i++)
                if (whenWholeOf[i] == main && whenWhole[i] != null) whenWhole[i].SetActive(!cut);
            if (main == Translation && islands != null) islands.Speak(cut);
        }
    }
}
