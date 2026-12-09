using System;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Day or night, for each person on their own, as the website's own night mode is: it starts
    /// as the clock where they are says (night from seven in the evening to seven in the morning)
    /// and any <see cref="NightSwitch"/> turns it over. Over <see cref="turn"/> seconds it moves the
    /// global _UdonNight that the world's shaders read from 0 to 1, colours the sun and the ambient
    /// light, and swaps what only belongs to one of the two (lamps, the night's sounds, the post
    /// processing of each).
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DayNight : UdonSharpBehaviour
    {
        public Light sun;
        public Color daySun = Color.white;
        public Color nightSun = Color.blue;
        public float daySunIntensity = 1.1f;
        public float nightSunIntensity = 0.45f;
        public Vector3 daySunAngles = new Vector3(50f, 30f, 0f);
        public Vector3 nightSunAngles = new Vector3(52f, 200f, 0f);
        public Color dayAmbient = Color.white;
        public Color nightAmbient = Color.blue;

        /// <summary>Shown by day only, and by night only.</summary>
        public GameObject[] dayOnly;
        public GameObject[] nightOnly;

        /// <summary>Seconds for the sky to turn over.</summary>
        public float turn = 1.6f;

        /// <summary>Hours of the local clock that start night and end it.</summary>
        public int nightFrom = 19;
        public int nightUntil = 7;

        private int _night;
        private float _shown;
        private bool _night_wanted;

        private void Start()
        {
            _night = VRCShader.PropertyToID("_UdonNight");
            int hour = DateTime.Now.Hour;
            _night_wanted = hour >= nightFrom || hour < nightUntil;
            _shown = _night_wanted ? 1f : 0f;
            Apply();
            Swap();
        }

        /// <summary>Turns day to night or night to day, for whoever asked.</summary>
        public void Toggle()
        {
            _night_wanted = !_night_wanted;
            Swap();
        }

        public bool IsNight()
        {
            return _night_wanted;
        }

        private void Update()
        {
            float target = _night_wanted ? 1f : 0f;
            if (Mathf.Approximately(_shown, target)) return;
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime / Mathf.Max(0.01f, turn));
            Apply();
        }

        private void Apply()
        {
            // Eased, so the turn starts and ends gently.
            float t = _shown * _shown * (3f - 2f * _shown);
            VRCShader.SetGlobalFloat(_night, t);
            if (sun != null)
            {
                sun.color = Color.Lerp(daySun, nightSun, t);
                sun.intensity = Mathf.Lerp(daySunIntensity, nightSunIntensity, t);
                sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(daySunAngles), Quaternion.Euler(nightSunAngles), t);
            }
            RenderSettings.ambientLight = Color.Lerp(dayAmbient, nightAmbient, t);
        }

        private void Swap()
        {
            if (dayOnly != null)
            {
                for (int i = 0; i < dayOnly.Length; i++)
                {
                    if (dayOnly[i] != null) dayOnly[i].SetActive(!_night_wanted);
                }
            }

            if (nightOnly != null)
            {
                for (int i = 0; i < nightOnly.Length; i++)
                {
                    if (nightOnly[i] != null) nightOnly[i].SetActive(_night_wanted);
                }
            }
        }
    }
}
