using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// The press kit's bench: one thing on a plinth, and what it is made of and shaped like for
    /// whoever is there to choose, the same for everybody. The surfaces are the world's (what
    /// scripts/import-surfaces.py brought in), the colours are the palette's, and two of the shapes
    /// are worked out here from two numbers, so that there are more of them than anybody modelled.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class StyleBench : UdonSharpBehaviour
    {
        public const int Shape = 0, Surface = 1, Tint = 2, Lobes = 3, Round = 4, Gloss = 5, Relief = 6, Scale = 7, Metal = 8, Knobs = 9;
        /// <summary>How many steps each of the numbers has.</summary>
        public const int Levels = 9;

        public MeshFilter shown;
        public Renderer skin;
        /// <summary>The shapes that are not worked out. They come after the two that are.</summary>
        public Mesh[] models;
        public float[] modelScale;
        public float[] modelFoot;
        public Texture[] pictures, maps;
        public float[] densities;
        public bool[] loose;
        public Color[] tints;
        /// <summary>For each knob, what moves to show how far up it is, or nothing.</summary>
        public Transform[] marks;
        public Vector3 markLow, markHigh;

        [UdonSynced] public int[] set;

        private Mesh _made;
        private int _madeAs = -1;
        private Material _own;

        private void Start()
        {
            Apply();
        }

        public override void OnDeserialization()
        {
            Apply();
        }

        /// <summary>A button: a knob to a value, or by a step (<paramref name="step"/>) round its range.</summary>
        public void Press(int knob, int value, int step)
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
            int count = Count(knob);
            int next = step == 0 ? value : set[knob] + step;
            if (knob == Shape || knob == Surface || knob == Tint) next = (next + count) % count;
            set[knob] = Mathf.Clamp(next, 0, count - 1);
            RequestSerialization();
            Apply();
        }

        private int Count(int knob)
        {
            if (knob == Shape) return models.Length + 2;
            if (knob == Surface) return pictures.Length;
            if (knob == Tint) return tints.Length;
            return Levels;
        }

        private void Apply()
        {
            if (set == null || set.Length < Knobs) return;
            if (_own == null) _own = skin.material;
            float level = 1f / (Levels - 1);
            int surface = set[Surface];
            _own.SetTexture("_MainTex", pictures[surface]);
            _own.SetTexture("_Map", maps[surface]);
            _own.SetFloat("_Loose", loose[surface] ? 1f : 0f);
            _own.SetColor("_Color", tints[set[Tint]]);
            _own.SetFloat("_Density", densities[surface] * Mathf.Pow(2f, set[Scale] - Levels / 2));
            _own.SetFloat("_Gloss", set[Gloss] * level * 1.4f);
            _own.SetFloat("_Bump", set[Relief] * level * 3f);
            _own.SetFloat("_Metal", set[Metal] * level);

            int shape = set[Shape];
            if (shape >= 2)
            {
                shown.sharedMesh = models[shape - 2];
                shown.transform.localScale = Vector3.one * modelScale[shape - 2];
                shown.transform.localPosition = Vector3.up * modelFoot[shape - 2];
            }
            else
            {
                int key = shape * 1000 + set[Lobes] * 20 + set[Round];
                if (_madeAs != key)
                {
                    _madeAs = key;
                    if (_made == null) _made = new Mesh();
                    Make(_made, shape, set[Lobes], set[Round]);
                }
                shown.sharedMesh = _made;
                shown.transform.localScale = Vector3.one;
                shown.transform.localPosition = Vector3.up * 1.15f;
            }

            for (int i = 0; i < marks.Length; i++)
                if (marks[i] != null) marks[i].localPosition = Vector3.Lerp(markLow, markHigh, set[i] * level);
        }

        /// <summary>Works a shape out into a mesh: 0 a supershape, 1 a knot. The builder uses it too, for the small ones.</summary>
        public void Make(Mesh mesh, int kind, int lobes, int round)
        {
            int around = kind == 0 ? 48 : 120, up = kind == 0 ? 24 : 10;
            int row = around + 1;
            Vector3[] points = new Vector3[row * (up + 1)];
            if (kind == 0)
            {
                // A supershape: Gielis's formula round, and again from pole to pole.
                float m = lobes + 1, n = Mathf.Pow(2f, round * 0.75f - 2f);
                float[] across = new float[row];
                for (int i = 0; i < row; i++) across[i] = Gielis(m, n, i * Mathf.PI * 2f / around);
                for (int j = 0; j <= up; j++)
                {
                    float b = (j / (float)up - 0.5f) * Mathf.PI;
                    float r = Gielis(m, n, b), flat = r * Mathf.Cos(b), y = r * Mathf.Sin(b);
                    for (int i = 0; i < row; i++)
                    {
                        float a = i * Mathf.PI * 2f / around;
                        points[j * row + i] = new Vector3(across[i] * Mathf.Cos(a) * flat, y, across[i] * Mathf.Sin(a) * flat);
                    }
                }
            }
            else
            {
                // A knot on a torus: round it twice (or three times) while going through it so many.
                int q = lobes + 1, p = q % 2 == 0 ? 3 : 2;
                float thick = 0.08f + round * 0.035f;
                for (int i = 0; i < row; i++)
                {
                    float t = i * Mathf.PI * 2f / around;
                    Vector3 here = Knot(p, q, t), along = (Knot(p, q, t + 0.01f) - here).normalized;
                    Vector3 side = Vector3.Cross(along, Vector3.up + along * 0.01f).normalized, over = Vector3.Cross(side, along);
                    for (int j = 0; j <= up; j++)
                    {
                        float a = j * Mathf.PI * 2f / up;
                        points[j * row + i] = here + (side * Mathf.Cos(a) + over * Mathf.Sin(a)) * thick;
                    }
                }
            }

            // Whatever the numbers, it is as big as the plinth has room for.
            float most = 0.01f;
            for (int i = 0; i < points.Length; i++) most = Mathf.Max(most, points[i].magnitude);
            most = 0.95f / most;
            for (int i = 0; i < points.Length; i++) points[i] *= most;

            int[] triangles = new int[around * up * 6];
            int at = 0;
            for (int j = 0; j < up; j++)
            {
                for (int i = 0; i < around; i++)
                {
                    int a = j * row + i;
                    triangles[at++] = a;
                    triangles[at++] = a + row;
                    triangles[at++] = a + 1;
                    triangles[at++] = a + 1;
                    triangles[at++] = a + row;
                    triangles[at++] = a + row + 1;
                }
            }
            mesh.Clear();
            mesh.vertices = points;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            // Where the surface meets itself, both edges face the one way, so that no seam shows.
            Vector3[] normals = mesh.normals;
            for (int j = 0; j <= up; j++)
            {
                Vector3 both = (normals[j * row] + normals[j * row + around]).normalized;
                normals[j * row] = both;
                normals[j * row + around] = both;
            }
            if (kind == 1)
            {
                for (int i = 0; i < row; i++)
                {
                    Vector3 both = (normals[i] + normals[up * row + i]).normalized;
                    normals[i] = both;
                    normals[up * row + i] = both;
                }
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        private float Gielis(float m, float n, float angle)
        {
            float t = m * angle * 0.25f;
            float r = Mathf.Pow(Mathf.Abs(Mathf.Cos(t)), n) + Mathf.Pow(Mathf.Abs(Mathf.Sin(t)), n);
            return Mathf.Min(3f, Mathf.Pow(Mathf.Max(r, 0.0001f), -1f / n));
        }

        private Vector3 Knot(int p, int q, float t)
        {
            float r = 1f + 0.42f * Mathf.Cos(q * t);
            return new Vector3(r * Mathf.Cos(p * t), 0.5f * Mathf.Sin(q * t), r * Mathf.Sin(p * t));
        }
    }
}
