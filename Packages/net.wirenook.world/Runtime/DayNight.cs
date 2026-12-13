using System;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// The sky, the sun and the ambient light, for each person on their own. Under the site's own
    /// sky it is day or night, as the website's night mode is: it starts as the clock where they
    /// are says (night from seven in the evening to seven in the morning) and any
    /// <see cref="NightSwitch"/> turns it over. A room may have a sky of its own, and then that is
    /// what there is while they are in it (<see cref="Under"/>, from <see cref="Islands"/>).
    ///
    /// Each look is a row of the arrays: 0 the site's day, 1 its night, 1 + s the sky numbered s.
    /// The colours go to the shaders as globals (Shaders/WirenookSky.cginc), so the sky, what
    /// reflects it and the fog all agree; _UdonNight goes from 0 to 1 with them.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DayNight : UdonSharpBehaviour
    {
        /// <summary>The colours of a look, in this order, in <see cref="colours"/>.</summary>
        public const int Zenith = 0, Middle = 1, Horizon = 2, Deep = 3, CloudTop = 4, CloudShade = 5, Ambient = 6, Sun = 7, Colours = 8;

        public Light sun;
        /// <summary>Look after look, <see cref="Colours"/> each. The sky's are linear; the ambient's and the sun's are not.</summary>
        public Color[] colours;
        public Vector3[] sunAngles;
        public float[] sunIntensity;
        /// <summary>How much of a night each look is (stars, lit lamps), and how much of its sky is cloud.</summary>
        public float[] nightness, cloudiness;

        /// <summary>Shown by day only, and by night only.</summary>
        public GameObject[] dayOnly;
        public GameObject[] nightOnly;

        /// <summary>Seconds for the sky to turn over.</summary>
        public float turn = 1.6f;

        /// <summary>Hours of the local clock that start night and end it.</summary>
        public int nightFrom = 19;
        public int nightUntil = 7;

        private bool _night_wanted, _ready;
        private int _sky;
        private float _t = 1f;
        private Color[] _was, _now;
        private Quaternion _wasTurn, _nowTurn;
        private float _wasSun, _nowSun, _wasNight, _nowNight, _wasClouds, _nowClouds;
        private int[] _ids;
        private int _idNight, _idClouds;

        private void Start()
        {
            int hour = DateTime.Now.Hour;
            _night_wanted = hour >= nightFrom || hour < nightUntil;
            Pose(Look());
            Swap();
        }

        /// <summary>Turns day to night or night to day, for whoever asked.</summary>
        public void Toggle()
        {
            _night_wanted = !_night_wanted;
            Swap();
            Turn();
        }

        public bool IsNight()
        {
            return _night_wanted;
        }

        /// <summary>The visitor is under another room's sky now.</summary>
        public void Under(int sky)
        {
            if (sky == _sky) return;
            _sky = sky;
            Turn();
        }

        private int Look()
        {
            return _sky == 0 ? (_night_wanted ? 1 : 0) : _sky + 1;
        }

        private void Ready()
        {
            if (_ready) return;
            _ready = true;
            _was = new Color[Colours];
            _now = new Color[Colours];
            _ids = new int[6];
            _ids[Zenith] = VRCShader.PropertyToID("_UdonSkyZenith");
            _ids[Middle] = VRCShader.PropertyToID("_UdonSkyMiddle");
            _ids[Horizon] = VRCShader.PropertyToID("_UdonSkyHorizon");
            _ids[Deep] = VRCShader.PropertyToID("_UdonSkyDeep");
            _ids[CloudTop] = VRCShader.PropertyToID("_UdonCloudTop");
            _ids[CloudShade] = VRCShader.PropertyToID("_UdonCloudShade");
            _idNight = VRCShader.PropertyToID("_UdonNight");
            _idClouds = VRCShader.PropertyToID("_UdonClouds");
        }

        /// <summary>That look, at once. The editor's stills use it too.</summary>
        public void Pose(int look)
        {
            Ready();
            _t = 1f;
            for (int i = 0; i < Colours; i++) _now[i] = colours[look * Colours + i];
            _nowTurn = Quaternion.Euler(sunAngles[look]);
            _nowSun = sunIntensity[look];
            _nowNight = nightness[look];
            _nowClouds = cloudiness[look];
            Apply();
        }

        private void Turn()
        {
            // From wherever it had got to.
            Ready();
            _t = 0f;
            for (int i = 0; i < Colours; i++) _was[i] = _now[i];
            _wasTurn = _nowTurn;
            _wasSun = _nowSun;
            _wasNight = _nowNight;
            _wasClouds = _nowClouds;
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.MoveTowards(_t, 1f, Time.deltaTime / Mathf.Max(0.01f, turn));
            // Eased, so the turn starts and ends gently.
            float t = _t * _t * (3f - 2f * _t);
            int look = Look();
            for (int i = 0; i < Colours; i++) _now[i] = Color.Lerp(_was[i], colours[look * Colours + i], t);
            _nowTurn = Quaternion.Slerp(_wasTurn, Quaternion.Euler(sunAngles[look]), t);
            _nowSun = Mathf.Lerp(_wasSun, sunIntensity[look], t);
            _nowNight = Mathf.Lerp(_wasNight, nightness[look], t);
            _nowClouds = Mathf.Lerp(_wasClouds, cloudiness[look], t);
            Apply();
        }

        private void Apply()
        {
            for (int i = 0; i < _ids.Length; i++)
            {
                Color c = _now[i];
                VRCShader.SetGlobalVector(_ids[i], new Vector4(c.r, c.g, c.b, 1f));
            }
            VRCShader.SetGlobalFloat(_idNight, _nowNight);
            VRCShader.SetGlobalFloat(_idClouds, _nowClouds);
            if (sun != null)
            {
                sun.color = _now[Sun];
                sun.intensity = _nowSun;
                sun.transform.rotation = _nowTurn;
            }
            RenderSettings.ambientLight = _now[Ambient];
        }

        private void Swap()
        {
            if (dayOnly != null)
                for (int i = 0; i < dayOnly.Length; i++)
                    if (dayOnly[i] != null) dayOnly[i].SetActive(!_night_wanted);
            if (nightOnly != null)
                for (int i = 0; i < nightOnly.Length; i++)
                    if (nightOnly[i] != null) nightOnly[i].SetActive(_night_wanted);
        }
    }
}
