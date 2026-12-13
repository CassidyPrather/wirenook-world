using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace Wirenook.World
{
    /// <summary>
    /// One gate: its two leaves, the URL over it, and the wall that keeps people off the edge while
    /// it leads nowhere. <see cref="Islands"/> tells it what it is; it only moves.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Gate : UdonSharpBehaviour
    {
        /// <summary>The URL over it. It shrinks itself to fit; a canvas, because Udon cannot change a TextMesh's words.</summary>
        public Text label;
        public Transform leafLeft, leafRight;
        public Vector3 leftShut, leftOpen, rightShut, rightOpen;
        public Collider blocker;
        /// <summary>The length of bridge that reaches out and finds nothing when the gate refuses.</summary>
        public Transform feeler;
        public float reach = 6f;
        public AudioSource voice;
        public AudioClip opening, shutting, refusing;

        private bool _open, _set, _moving;
        private float _at;
        private float _refusal = -1f;

        public void Set(bool open, string url)
        {
            if (label != null) label.text = open ? Shown(url) : "wirenook.net/_";
            if (blocker != null) blocker.enabled = !open;
            bool changed = _set && _open != open;
            _open = open;
            _set = true;
            if (!changed)
            {
                if (_moving) return;
                _at = open ? 1f : 0f;
                Pose();
                return;
            }
            Say(open ? opening : shutting);
            Run();
        }

        /// <summary>A URL as it is written over a gate: without the scheme.</summary>
        public static string Shown(string url)
        {
            int at = url.IndexOf("://");
            return at < 0 ? url : url.Substring(at + 3);
        }

        public void Refuse()
        {
            _refusal = 0f;
            if (feeler != null) feeler.gameObject.SetActive(true);
            Say(refusing);
            Run();
        }

        private void Run()
        {
            if (_moving) return;
            _moving = true;
            SendCustomEventDelayedFrames(nameof(Step), 1);
        }

        public void Step()
        {
            float target = _open ? 1f : 0f;
            _at = Mathf.MoveTowards(_at, target, Time.deltaTime * 0.8f);
            if (_refusal >= 0f) Feel(target);
            Pose();
            if (_refusal < 0f && Mathf.Approximately(_at, target))
            {
                _moving = false;
                return;
            }
            SendCustomEventDelayedFrames(nameof(Step), 1);
        }

        /// <summary>The refusal: the leaves part, a bridge goes out, feels about, finds nothing, and is gone; the leaves slam.</summary>
        private void Feel(float target)
        {
            _refusal += Time.deltaTime / 4.5f;
            float t = _refusal;
            float outward = t < 0.4f ? Mathf.SmoothStep(0f, 1f, t / 0.4f)
                : t < 0.7f ? 1f + Mathf.Sin((t - 0.4f) * 70f) * 0.05f
                : Mathf.Clamp01(1f - (t - 0.7f) / 0.1f);
            bool feeling = t > 0.4f && t < 0.7f;
            if (feeler != null)
            {
                feeler.localPosition = new Vector3(0f, -0.25f * outward * outward, outward * reach - reach);
                feeler.localRotation = Quaternion.Euler(outward * 3f, feeling ? Mathf.Sin((t - 0.4f) * 47f) * 6f : 0f, 0f);
            }
            _at = t < 0.8f ? Mathf.Clamp01(t / 0.15f) * 0.75f : Mathf.Clamp01(0.75f - (t - 0.8f) / 0.04f);
            if (_refusal < 1f) return;
            _refusal = -1f;
            _at = target;
            if (feeler != null) feeler.gameObject.SetActive(false);
        }

        private void Pose()
        {
            float t = Mathf.SmoothStep(0f, 1f, _at);
            if (leafLeft != null) leafLeft.localPosition = Vector3.Lerp(leftShut, leftOpen, t);
            if (leafRight != null) leafRight.localPosition = Vector3.Lerp(rightShut, rightOpen, t);
        }

        private void Say(AudioClip clip)
        {
            if (voice != null && clip != null && Time.timeSinceLevelLoad > 2f) voice.PlayOneShot(clip);
        }
    }
}
