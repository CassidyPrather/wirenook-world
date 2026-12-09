using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// One station of the range, played over and over by a ghost hand: how the contact tester is
    /// used, shown and not told (docs/RANGE.md). Each visitor sees it on their own clock.
    ///
    /// 1. Take it out: the menu's path lights in turn, then the tool and its pouch pop in.
    /// 2. A fist fires, a finger gun does not.
    /// 3. Open the hand to fire again: three closes, three shots; a held fist, none.
    /// 4. Reload: empty, then six dips into the pouch, a pip for each.
    /// 5. The three shots: a dart to the board, a floater drifting, a lob to the ring.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class RangeLesson : UdonSharpBehaviour
    {
        public int lesson = 1;
        public float period = 7f;

        /// <summary>The hand, which moves; its fingers' pivots (index, middle, ring, little) and the thumb's; curled is about +X.</summary>
        public Transform hand;
        public Transform[] fingers;
        public Transform thumb;

        public Transform tool;
        public Transform pouch;
        public Renderer[] pips;

        /// <summary>What is fired, and where each kind lands: the board, the floater's end, the ring on the floor.</summary>
        public Transform shot;
        public Transform board;
        public Transform floaterEnd;
        public Transform ring;

        /// <summary>The icons to light in turn (lesson 1: the menu's path; lesson 5: the three shots).</summary>
        public Transform[] icons;

        private Vector3 _handHome;
        private Quaternion _handTurn;
        private Vector3 _pouchScale;
        private Vector3 _toolScale;

        private void Start()
        {
            _handHome = hand.localPosition;
            _handTurn = hand.localRotation;
            _toolScale = tool != null ? tool.localScale : Vector3.one;
            _pouchScale = pouch != null ? pouch.localScale : Vector3.one;
        }

        private void Update()
        {
            float t = Time.time % period;
            hand.localPosition = _handHome;
            hand.localRotation = _handTurn;
            Light(-1);
            Shot(false, Vector3.zero, Vector3.zero, 0f, 0f);

            if (lesson == 1) TakeOut(t);
            else if (lesson == 2) FistNotGun(t);
            else if (lesson == 3) Release(t);
            else if (lesson == 4) Reload(t);
            else Kinds(t);
        }

        // ---- the lessons ----

        private void TakeOut(float t)
        {
            Pose(0f, 0f);
            // The menu's three steps, a second each, then the tool pops in.
            if (t < 3f) Light((int)t);
            float pop = Mathf.Clamp01((t - 3.2f) / 0.28f);
            Carry(pop, pop);
            Pips(6);
        }

        private void FistNotGun(float t)
        {
            Carry(1f, 1f);
            Pips(6);
            if (t < period * 0.5f)
            {
                // A finger gun: index and thumb out, the rest curled. Nothing happens.
                bool cocked = t > 1f;
                Gun(cocked ? 1f : 0.3f);
                return;
            }
            float u = t - period * 0.5f;
            Pose(u > 0.6f ? 1f : u / 0.6f, 1f);
            if (u > 0.6f) Dart(u - 0.6f);
        }

        private void Release(float t)
        {
            Carry(1f, 1f);
            // Close, open, close, open, close: a shot at each close. Then a held fist: none.
            float[] closes = { 0.4f, 1.6f, 2.8f };
            float fist = 0f;
            int fired = 0;
            for (int i = 0; i < closes.Length; i++)
            {
                float since = t - closes[i];
                if (since >= 0f && since < 0.7f)
                {
                    fist = Mathf.Clamp01(since / 0.15f);
                    Dart(since);
                }
                if (since >= 0f) fired = i + 1;
            }
            if (t > 4.2f) fist = Mathf.Clamp01((t - 4.2f) / 0.15f);
            Pose(fist, fist);
            Pips(6 - fired);
        }

        private void Reload(float t)
        {
            Carry(1f, 1f);
            Pose(0.3f, 0.3f);
            // Six dips into the pouch, a second apart; a pip lights at the bottom of each.
            float start = 0.5f, each = (period - 1f) / 6f;
            int filled = Mathf.Clamp((int)((t - start) / each + 0.5f), 0, 6);
            float into = Mathf.Repeat(t - start, each) / each;
            if (t > start && t < start + each * 6f)
            {
                float dip = Mathf.Sin(into * Mathf.PI);
                Vector3 pouchAt = pouch != null ? hand.parent.InverseTransformPoint(pouch.position) : _handHome + Vector3.down * 0.5f;
                hand.localPosition = Vector3.Lerp(_handHome, pouchAt + Vector3.up * 0.12f, dip);
            }
            Pips(filled);
        }

        private void Kinds(float t)
        {
            Carry(1f, 1f);
            Pips(6);
            float third = period / 3f;
            int kind = Mathf.Min(2, (int)(t / third));
            float u = t - kind * third;
            Light(kind);
            Pose(u > 0.3f && u < 0.9f ? 1f : 0f, u > 0.3f && u < 0.9f ? 1f : 0f);
            if (u < 0.3f) return;
            float s = u - 0.3f;
            Vector3 from = Muzzle();
            if (kind == 0) Dart(s);
            else if (kind == 1 && floaterEnd != null)
            {
                float flight = Vector3.Distance(from, floaterEnd.position) / 2f;
                if (s < flight) Shot(true, from, floaterEnd.position, s / flight, 0f);
            }
            else if (kind == 2 && ring != null)
            {
                if (s < 1.4f) Shot(true, from, ring.position, s / 1.4f, 2.2f);
            }
        }

        // ---- pieces ----

        private Vector3 Muzzle()
        {
            return tool != null ? tool.position + tool.forward * 0.12f : hand.position + hand.forward * 0.2f;
        }

        /// <summary>A dart to the board, eighteen metres a second, stuck there a moment.</summary>
        private void Dart(float since)
        {
            if (board == null) return;
            Vector3 from = Muzzle();
            float flight = Vector3.Distance(from, board.position) / 18f;
            if (since < flight) Shot(true, from, board.position, since / flight, 0f);
            else if (since < flight + 0.5f) Shot(true, from, board.position, 1f, 0f);
        }

        private void Shot(bool shown, Vector3 from, Vector3 to, float along, float arc)
        {
            if (shot == null) return;
            if (shot.gameObject.activeSelf != shown) shot.gameObject.SetActive(shown);
            if (!shown) return;
            Vector3 at = Vector3.Lerp(from, to, along) + Vector3.up * (arc * 4f * along * (1f - along));
            shot.position = at;
            if (to != from) shot.rotation = Quaternion.LookRotation(to - from);
        }

        /// <summary>Fingers curled by <paramref name="curl"/>, the thumb by <paramref name="thumbCurl"/>; 1 is a fist.</summary>
        private void Pose(float curl, float thumbCurl)
        {
            for (int i = 0; i < fingers.Length; i++)
                if (fingers[i] != null) fingers[i].localRotation = Quaternion.Euler(curl * 95f, 0f, 0f);
            if (thumb != null) thumb.localRotation = Quaternion.Euler(thumbCurl * 60f, 0f, thumbCurl * -40f);
        }

        /// <summary>A finger gun: the index out, the others curled, the thumb up and then down like a hammer.</summary>
        private void Gun(float hammer)
        {
            for (int i = 0; i < fingers.Length; i++)
                if (fingers[i] != null) fingers[i].localRotation = Quaternion.Euler(i == 0 ? 0f : 95f, 0f, 0f);
            if (thumb != null) thumb.localRotation = Quaternion.Euler(hammer * 50f, 0f, 0f);
        }

        private void Carry(float toolShown, float pouchShown)
        {
            if (tool != null)
            {
                tool.localScale = _toolScale * toolShown;
                bool on = toolShown > 0.001f;
                if (tool.gameObject.activeSelf != on) tool.gameObject.SetActive(on);
            }
            if (pouch != null)
            {
                pouch.localScale = _pouchScale * pouchShown;
                bool on = pouchShown > 0.001f;
                if (pouch.gameObject.activeSelf != on) pouch.gameObject.SetActive(on);
            }
        }

        private void Pips(int full)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
            {
                bool on = i < full;
                if (pips[i] != null && pips[i].enabled != on) pips[i].enabled = on;
            }
        }

        /// <summary>The icon at that place a little larger than the rest; none for -1.</summary>
        private void Light(int which)
        {
            if (icons == null) return;
            for (int i = 0; i < icons.Length; i++)
                if (icons[i] != null) icons[i].localScale = Vector3.one * (i == which ? 1.25f : 1f);
        }
    }
}
