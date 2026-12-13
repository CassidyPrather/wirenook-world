using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// A winter cabbage: a Calabi–Yau manifold that drifts by far out in the sky now and then, as a
    /// <see cref="Drifter"/> does, and is not to be looked at. For each person on their own:
    ///
    /// - looked at straight on (within <see cref="gaze"/> degrees of where the head faces) for
    ///   <see cref="stare"/> seconds, it dithers away over <see cref="fade"/> seconds and is gone;
    /// - once seen, the moment nothing draws it any more (the person looks away, and no mirror or
    ///   camera has it), it is gone at once;
    /// - gone, it stays gone until its next crossing.
    ///
    /// It hums a dial tone (its audio source, heard only within a few metres), and it drifts where
    /// nobody walking can reach. Whatever touches it calls <see cref="touched"/>'s
    /// <see cref="touchedEvent"/>, for something to hang on that later.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class WinterCabbage : UdonSharpBehaviour
    {
        /// <summary>This object: moved by this behaviour, never switched off, so it keeps running.</summary>
        public Transform body;
        public Renderer shown;
        public Collider touch;
        public AudioSource hum;
        public Vector3 from;
        public Vector3 to;
        public float period = 900f;
        public float crossing = 240f;
        public float offset;
        public Vector3 spin = new Vector3(3f, 11f, 0f);

        public float gaze = 7f;
        public float stare = 2.5f;
        public float fade = 1.4f;

        public UdonSharpBehaviour touched;
        public string touchedEvent = "CabbageTouched";

        private int _fadeId;
        private int _crossingSeen = -1;
        private int _crossingGone = -1;
        private bool _seen;
        private float _stared;
        private float _fading = -1f;
        private bool _out;

        private void Start()
        {
            _fadeId = VRCShader.PropertyToID("_Fade");
            Show(false);
        }

        private void Update()
        {
            double now = Networking.GetServerTimeInSeconds() + offset;
            int crossingNumber = (int)(now / period);
            float into = (float)(now % period);
            bool out_ = into < crossing && crossingNumber != _crossingGone;
            if (out_ != _out)
            {
                _out = out_;
                Show(out_);
                if (out_)
                {
                    _seen = false;
                    _stared = 0f;
                    _fading = -1f;
                    _crossingSeen = crossingNumber;
                }
            }
            if (!out_) return;

            float t = into / crossing;
            body.localPosition = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(into * 0.4f) * 1.5f;
            body.localRotation = Quaternion.Euler(spin * into);

            bool drawn = shown.enabled && shown.isVisible;
            if (drawn) _seen = true;
            else if (_seen)
            {
                Gone(crossingNumber);
                return;
            }

            if (_fading >= 0f)
            {
                _fading += Time.deltaTime / Mathf.Max(0.01f, fade);
                shown.material.SetFloat(_fadeId, Mathf.Clamp01(_fading));
                if (_fading >= 1f) Gone(crossingNumber);
                return;
            }

            VRCPlayerApi me = Networking.LocalPlayer;
            if (me == null || !drawn) return;
            VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 toward = body.position - head.position;
            float angle = Vector3.Angle(head.rotation * Vector3.forward, toward);
            if (angle < gaze) _stared += Time.deltaTime;
            else _stared = Mathf.Max(0f, _stared - Time.deltaTime * 2f);
            if (_stared >= stare) _fading = 0f;
        }

        private void Gone(int crossingNumber)
        {
            _crossingGone = crossingNumber;
            _out = false;
            Show(false);
        }

        private void Show(bool on)
        {
            if (on) shown.material.SetFloat(_fadeId, 0f);
            shown.enabled = on;
            if (touch != null) touch.enabled = on;
            if (hum != null)
            {
                if (on && !hum.isPlaying) hum.Play();
                else if (!on && hum.isPlaying) hum.Stop();
            }
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if (player == null || !player.isLocal) return;
            if (touched != null && !string.IsNullOrEmpty(touchedEvent)) touched.SendCustomEvent(touchedEvent);
        }
    }
}
