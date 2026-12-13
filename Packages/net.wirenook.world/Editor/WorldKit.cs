using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.Dynamics;
using VRC.SDK3.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.Udon;
using Wirenook.SkillChecks;
using Wirenook.SkillChecks.Editor;
using Object = UnityEngine.Object;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// The generator's hands. Everything it puts in the scene goes through here, and everything
    /// here finds before it makes: an object by its name under its parent, a component by its
    /// type. What a run did not ask for is removed at the end (<see cref="Sweep"/>): objects, and
    /// components on the objects that stayed. So the scene is edited in place, objects keep their
    /// ids from run to run, and the code is the whole truth about what is in it.
    /// </summary>
    internal sealed class WorldKit
    {
        public readonly Scene Scene;
        private readonly Dictionary<GameObject, HashSet<Type>> _kept = new Dictionary<GameObject, HashSet<Type>>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private Font _font;
        private Material _text;

        public WorldKit(Scene scene)
        {
            Scene = scene;
        }

        public int Count => _kept.Count;

        // ---- lifts ----
        //
        // Two faces in one plane flicker through each other, and a gap between them only moves
        // the distance at which they start. What lies on a surface is drawn with a lift instead:
        // its shader pulls it towards the eye by so many steps of the depth buffer (ShaderLab's
        // Offset), which holds at every distance. Less lies over more. WorldSurfaces checks that
        // every pair of faces within two centimetres is told apart by one.

        /// <summary>Paving and floors, in the order they lie over each other where they overlap.</summary>
        public const float LiftRim = -1f, LiftGrass = -2f, LiftPaving = -3f, LiftFloor = -4f, LiftRaised = -5f;

        /// <summary>What lies on a floor or a wall: a carpet, a mark, a sign's face.</summary>
        public const float LiftLaid = -6f;

        /// <summary>A picture, on a sign's face or a floor.</summary>
        public const float LiftPicture = -8f;

        /// <summary>A glow painted on a surface, over whatever else lies there.</summary>
        public const float LiftGlow = -9f;

        /// <summary>Words, over all of it. The text shader has this number in it.</summary>
        public const float LiftWords = -10f;

        private static void SetLift(Material material, float lift)
        {
            material.SetFloat("_Lift", lift);
            material.SetFloat("_LiftSlope", lift < 0f ? -1f : 0f);
        }

        // ---- objects ----

        /// <summary>The child of that name, made if it is not there, at that local place. A null parent means a root object.</summary>
        public GameObject Node(GameObject parent, string name, Vector3 position = default, Vector3 angles = default, Vector3? scale = null)
        {
            GameObject found = null;
            if (parent == null)
            {
                found = Scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
            }
            else
            {
                Transform child = parent.transform.Find(name);
                if (child != null) found = child.gameObject;
            }

            if (found == null)
            {
                found = new GameObject(name);
                if (parent != null) found.transform.SetParent(parent.transform, false);
                else SceneManager.MoveGameObjectToScene(found, Scene);
            }

            if (_kept.ContainsKey(found)) throw new InvalidOperationException($"two objects are both called {Path(found)}");
            _kept[found] = new HashSet<Type> { typeof(Transform) };
            found.SetActive(true);
            found.layer = 0;
            found.tag = "Untagged";
            found.transform.localPosition = position;
            found.transform.localRotation = Quaternion.Euler(angles);
            found.transform.localScale = scale ?? Vector3.one;
            return found;
        }

        /// <summary>
        /// A prefab from another package (the theater's video player), placed as it comes: the
        /// instance is found again on the next run, and everything in it, with all it carries, stays.
        /// </summary>
        public GameObject Instance(GameObject parent, string name, string prefabPath, Vector3 position = default, Vector3 angles = default)
        {
            Transform child = parent.transform.Find(name);
            GameObject found = child != null && PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject) ? child.gameObject : null;
            if (child != null && found == null) Object.DestroyImmediate(child.gameObject);
            if (found == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) throw new InvalidOperationException("no prefab at " + prefabPath);
                found = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                found.name = name;
            }

            found.transform.localPosition = position;
            found.transform.localRotation = Quaternion.Euler(angles);
            found.transform.localScale = Vector3.one;
            foreach (Transform part in found.GetComponentsInChildren<Transform>(true))
            {
                if (_kept.ContainsKey(part.gameObject)) throw new InvalidOperationException($"two objects are both called {Path(part.gameObject)}");
                _kept[part.gameObject] = new HashSet<Type>(part.GetComponents<Component>().Where(component => component != null).Select(component => component.GetType()));
            }
            return found;
        }

        /// <summary>A component of that type on the object: found, or added.</summary>
        public T Get<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            if (component == null) component = target.AddComponent<T>();
            _kept[target].Add(typeof(T));
            return component;
        }

        /// <summary>An UdonSharp behaviour on the object, with its UdonBehaviour. Set fields, then <see cref="Done"/>.</summary>
        public T Udon<T>(GameObject target) where T : UdonSharpBehaviour
        {
            T behaviour = UdonPrograms.Behaviour<T>(target);
            _kept[target].Add(typeof(T));
            _kept[target].Add(typeof(UdonBehaviour));
            return behaviour;
        }

        /// <summary>
        /// A component something else put on one of this run's objects (a builder from another
        /// package, handed the objects): it stays. The object itself must have come from <see cref="Node"/>.
        /// </summary>
        public void Keep(Component component)
        {
            if (!_kept.TryGetValue(component.gameObject, out HashSet<Type> types))
                throw new InvalidOperationException($"{Path(component.gameObject)} was not made by this run, so nothing on it can be kept");
            types.Add(component.GetType());
        }

        public void Done(UdonSharpBehaviour behaviour, string interactionText = null)
        {
            UdonPrograms.Apply(behaviour, interactionText);
        }

        /// <summary>A check on the object, from its description. See SkillCheckBuilder.</summary>
        public SkillCheck Check(GameObject target, CheckSpec spec, float radius, params SkillCheck[] signals)
        {
            SkillCheck check = SkillCheckBuilder.Check(target, spec, signals);
            _kept[target].Add(typeof(SkillCheck));
            _kept[target].Add(typeof(UdonBehaviour));
            // One receiver, or two when the check hears some tags from the world's own senders only.
            foreach (VRCContactReceiver receiver in SkillCheckBuilder.Receivers(check))
            {
                _kept[target].Add(typeof(VRCContactReceiver));
                receiver.shapeType = ContactBase.ShapeType.Sphere;
                receiver.radius = radius;
                receiver.position = Vector3.zero;
                EditorUtility.SetDirty(receiver);
            }
            return check;
        }

        /// <summary>Whether this run asked for that component's object, and for the component. What it did not goes in the <see cref="Sweep"/>.</summary>
        public bool Keeps(Component component)
        {
            return _kept.TryGetValue(component.gameObject, out HashSet<Type> kept) && kept.Any(type => type.IsInstanceOfType(component));
        }

        /// <summary>Removes what this run did not ask for. Returns how many objects went.</summary>
        public int Sweep()
        {
            var doomed = new List<GameObject>();
            foreach (GameObject root in Scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!_kept.ContainsKey(transform.gameObject)) doomed.Add(transform.gameObject);
                }
            }

            int removed = 0;
            foreach (GameObject target in doomed)
            {
                if (target == null) continue; // went with its parent
                Object.DestroyImmediate(target);
                removed++;
            }

            foreach (KeyValuePair<GameObject, HashSet<Type>> kept in _kept)
            {
                foreach (UdonSharpBehaviour proxy in kept.Key.GetComponents<UdonSharpBehaviour>())
                {
                    if (!kept.Value.Contains(proxy.GetType())) UdonSharpEditorUtility.DestroyImmediate(proxy);
                }

                foreach (Component component in kept.Key.GetComponents<Component>())
                {
                    if (component == null || component is UdonSharpBehaviour) continue;
                    if (kept.Value.Any(type => type.IsInstanceOfType(component))) continue;
                    // What a kept component brought with it (a pickup's Rigidbody) stays.
                    bool needed = kept.Value.Any(type => type.GetCustomAttributes(typeof(RequireComponent), true)
                        .Cast<RequireComponent>()
                        .Any(require => Is(require.m_Type0, component) || Is(require.m_Type1, component) || Is(require.m_Type2, component)));
                    if (!needed) Object.DestroyImmediate(component);
                }
            }
            return removed;
        }

        private static bool Is(Type type, Component component)
        {
            return type != null && type.IsInstanceOfType(component);
        }

        public static string Path(GameObject target)
        {
            return target.transform.parent == null ? target.name : Path(target.transform.parent.gameObject) + "/" + target.name;
        }

        // ---- materials ----

        /// <summary>
        /// A material by name. A palette colour gives a matte lit surface; a "glow-" colour one
        /// that emits. Other names are made on first use with <see cref="Lit"/> and <see cref="Pane"/>.
        /// </summary>
        public Material Mat(string name)
        {
            if (_materials.TryGetValue(name, out Material known)) return known;
            return Lit(name, WorldArt.Colour(name), null, name.StartsWith("glow-", StringComparison.Ordinal) ? 1.4f : 0f);
        }

        public Material Lit(string name, Color colour, string texture = null, float emission = 0f, Vector2? tiling = null)
        {
            Material material = Asset(name, Shader.Find("Standard"));
            material.color = colour;
            material.SetFloat("_Glossiness", 0.08f);
            material.SetFloat("_Metallic", 0f);
            material.mainTexture = texture == null ? null : WorldArt.Load(texture);
            material.mainTextureScale = tiling ?? Vector2.one;
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor", colour * emission);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                material.SetColor("_EmissionColor", Color.black);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A material on a shader from another package, by the shader's name; the caller sets it up.</summary>
        public Material Shaded(string name, string shader)
        {
            return Asset(name, Shader.Find(shader));
        }

        /// <summary>An unlit surface with its blending spelled out. See the Pane shader.</summary>
        public Material Pane(string name, Color colour, string texture, int queue, BlendMode source, BlendMode destination, bool zWrite,
            float cutoff = 0f, bool bothSides = false, Vector2? tiling = null, Vector2? scroll = null, float lift = 0f)
        {
            Material material = Asset(name, Shader.Find("Wirenook/World/Pane"));
            material.color = colour;
            material.mainTexture = texture == null ? null : WorldArt.Load(texture);
            material.mainTextureScale = tiling ?? Vector2.one;
            material.SetFloat("_SrcBlend", (float)source);
            material.SetFloat("_DstBlend", (float)destination);
            material.SetFloat("_ZWrite", zWrite ? 1f : 0f);
            material.SetFloat("_Cutoff", cutoff);
            material.SetFloat("_Cull", bothSides ? 0f : 2f);
            material.SetVector("_Scroll", scroll ?? Vector2.zero);
            SetLift(material, lift);
            material.renderQueue = queue;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A wall or a floor in a pixel texture laid by where it is in the world (the Stone shader):
        /// so many tiles per metre, whatever the size of the thing. For what stands still.
        /// </summary>
        public Material Stone(string name, string texture, float perMetre, string tint = null, float lift = 0f)
        {
            Material material = Asset(name, Shader.Find("Wirenook/World/Stone"));
            material.color = tint == null ? Color.white : WorldArt.Colour(tint);
            material.mainTexture = WorldArt.Load(texture);
            material.mainTextureScale = Vector2.one;
            material.SetFloat("_Density", perMetre);
            SetLift(material, lift);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// A real material (scripts/import-surfaces.py) laid by where the surface is in the world, as
        /// <see cref="Stone"/> is: so many of the picture per metre. Returns its name, to hand to
        /// <see cref="Box"/> and the rest. <paramref name="sky"/> is how much of the sky it can see, to
        /// reflect: all of it out of doors, a little of it in a hall; <paramref name="lamps"/> is the colour of the hall's lamps.
        /// </summary>
        public string Surface(string texture, string tint = null, float sky = 1f, float lift = 0f, string lamps = null, float bright = 0.8f)
        {
            string name = "surface-" + texture + (tint != null ? "-" + tint : "") + (sky < 1f ? "-in" : "") + (lamps != null ? "-" + lamps + (bright > 1f ? "-bright" : "") : "") + (lift < 0f ? "-over" + (int)-lift : "");
            if (_materials.ContainsKey(name)) return name;
            // Pictures per metre, gloss, metal, relief, and whether it can be shuffled about to hide
            // that it repeats (a stone can; a pattern with lines in it cannot).
            (float density, float gloss, float metal, float relief, bool loose) = texture switch
            {
                "terrazzo" => (0.5f, 1.1f, 0f, 1f, true),
                "terrazzo-night" => (0.5f, 1.1f, 0f, 1f, true),
                "checker" => (0.5f, 0.9f, 0f, 1f, false),
                "mosaic" => (0.5f, 1.2f, 0f, 1.4f, false),
                "tactile" => (1f, 0.8f, 0f, 1.2f, false),
                "plate" => (1f, 1f, 0.85f, 1.3f, false),
                "carpet" => (1f, 0.2f, 0f, 1f, true),
                "teddy" => (1.6f, 0.12f, 0f, 1.3f, false),
                "parquet" => (0.5f, 0.9f, 0f, 1f, false),
                "plaster" => (0.5f, 0.5f, 0f, 1f, true),
                "concrete" => (0.25f, 0.5f, 0f, 1.2f, false),
                "asphalt" => (0.5f, 0.5f, 0f, 1f, true),
                _ => (0.25f, 1.15f, 0f, 1f, true), // the marbles and the onyx
            };
            Material material = Asset(name, Shader.Find("Wirenook/World/Surface"));
            material.color = tint == null ? Color.white : WorldArt.Colour(tint);
            material.mainTexture = WorldArt.Surface(texture, false);
            material.SetTexture("_Map", WorldArt.Surface(texture, true));
            material.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
            material.SetFloat("_Density", density);
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_Metal", metal);
            material.SetFloat("_Bump", relief);
            material.SetFloat("_Loose", loose ? 1f : 0f);
            material.SetFloat("_Sky", sky);
            material.SetColor("_Lamp", lamps == null ? Color.clear : WorldArt.Colour(lamps) * bright);
            SetLift(material, lift);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return name;
        }

        /// <summary>A material like another but for what is changed on it after.</summary>
        public Material Copy(string of, string name)
        {
            Material from = Mat(of), copy = Asset(name, from.shader);
            copy.CopyPropertiesFromMaterial(from);
            copy.enableInstancing = true;
            EditorUtility.SetDirty(copy);
            return copy;
        }

        /// <summary>
        /// A palette colour with the props' pixel grain in it, for a surface that stands still.
        /// Returns the material's name, to hand to <see cref="Box"/> and the rest. With a lift it
        /// is a material of its own, for a thing that lies on another.
        /// </summary>
        public string Grain(string colour, float lift = 0f)
        {
            string name = "grain-" + colour + (lift < 0f ? "-over" + (int)-lift : "");
            if (!_materials.ContainsKey(name)) Stone(name, "grain", 2f, colour, lift);
            return name;
        }

        /// <summary>
        /// A glow on a surface where a light would fall if the world had one to spare: a dithered
        /// round patch, added to what is behind it. Faces -Z like a card; lay it on a floor with
        /// angles (90, 0, 0). Costs one quad and no light.
        /// </summary>
        public GameObject Halo(GameObject parent, string name, string colour, Vector3 position, float size, Vector3 angles = default, float strength = 0.5f)
        {
            return Card(parent, name, Glow(colour, strength), position, new Vector2(size, size), angles);
        }

        /// <summary>The material a halo of that colour is drawn with: the dithered glow, added. The first to ask sets how strong.</summary>
        public Material Glow(string colour, float strength = 0.5f)
        {
            string material = "halo-" + colour;
            if (_materials.TryGetValue(material, out Material glow)) return glow;
            Color tint = WorldArt.Colour(colour) * strength;
            tint.a = 1f;
            return Pane(material, tint, "halo", (int)RenderQueue.Transparent, BlendMode.One, BlendMode.One, false, 0f, true, null, null, LiftGlow);
        }

        /// <summary>
        /// Small lights adrift: sparks off a fire (a cone, <paramref name="extent"/> its angle and
        /// radius) or fireflies over a stretch of ground (a box of that size). Each is one of the
        /// dithered glows, so they are pixels like everything else that shines here.
        /// </summary>
        public ParticleSystem Motes(GameObject parent, string name, string colour, Vector3 position, bool cone, Vector3 extent,
            float lifetime, float speed, float size, int most, float rate, float drift)
        {
            GameObject holder = Node(parent, name, position, cone ? new Vector3(-90f, 0f, 0f) : default);
            var particles = Get<ParticleSystem>(holder);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = Color.white;
            main.maxParticles = most;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = cone ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Box;
            if (cone)
            {
                shape.angle = extent.x;
                shape.radius = extent.y;
            }
            else
            {
                shape.scale = extent;
            }

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = drift > 0f;
            noise.strength = drift;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.2f;

            var drawn = Get<ParticleSystemRenderer>(holder);
            drawn.sharedMaterial = Glow(colour);
            drawn.renderMode = ParticleSystemRenderMode.Billboard;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            return particles;
        }

        /// <summary>The one material every prop is drawn with: colours from the mesh, a pixel grain over them.</summary>
        internal Material PropMaterial()
        {
            if (_materials.TryGetValue("prop", out Material known)) return known;
            Material material = Asset("prop", Shader.Find("Wirenook/World/Prop"));
            material.mainTexture = WorldArt.Load("grain");
            material.SetFloat("_Density", 2f);
            material.SetFloat("_Glow", 1.4f);
            material.SetTexture("_CloudNoise", WorldArt.Load("cloud-noise"));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A low-poly prop (WorldProps) by name. Solid gives it a box to bump into, the size of the whole mesh.</summary>
        public GameObject Prop(GameObject parent, string name, string prop, Vector3 position, Vector3 angles = default, float scale = 1f, bool solid = false)
        {
            return Prop(parent, name, prop, position, angles, Vector3.one * scale, solid);
        }

        public GameObject Prop(GameObject parent, string name, string prop, Vector3 position, Vector3 angles, Vector3 scale, bool solid = false)
        {
            GameObject shown = Node(parent, name, position, angles, scale);
            Mesh mesh = WorldProps.Get(prop);
            Get<MeshFilter>(shown).sharedMesh = mesh;
            MeshRenderer renderer = Get<MeshRenderer>(shown);
            renderer.sharedMaterial = PropMaterial();
            // Lit by the moon and the sky's one colour, like everything outdoors; no probe is near most of them.
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (solid)
            {
                var box = Get<BoxCollider>(shown);
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
            }
            return shown;
        }

        /// <summary>A palette colour that takes no light: the same wherever it stands. With a lift, for a face that lies on another.</summary>
        public Material Flat(string colour, float lift = 0f)
        {
            string name = "flat-" + colour + (lift < 0f ? "-over" + (int)-lift : "");
            if (_materials.TryGetValue(name, out Material known)) return known;
            return Pane(name, WorldArt.Colour(colour), null, (int)RenderQueue.Geometry, BlendMode.One, BlendMode.Zero, true, 0f, false, null, null, lift);
        }

        /// <summary>A cut-out picture (the rabbit, a target) with nothing where the picture is clear. It lies on whatever it is put on.</summary>
        public Material Picture(string texture)
        {
            string name = "picture-" + texture.Replace('/', '-');
            if (_materials.TryGetValue(name, out Material known)) return known;
            return Pane(name, Color.white, texture, (int)RenderQueue.AlphaTest, BlendMode.One, BlendMode.Zero, true, 0.5f, true, null, null, LiftPicture);
        }

        private Material Asset(string name, Shader shader)
        {
            if (shader == null) throw new InvalidOperationException("a shader the world needs is missing");
            string path = $"{WorldArt.Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            _materials[name] = material;
            return material;
        }

        // ---- shapes ----

        public GameObject Box(GameObject parent, string name, string material, Vector3 position, Vector3 size, Vector3 angles = default, bool solid = true)
        {
            return Shape(parent, name, "Cube.fbx", material, position, size, angles, solid ? 1 : 0);
        }

        /// <summary>
        /// An upright cylinder: <paramref name="size"/> is its radius one way, its height, and its
        /// radius the other. (The cylinder Unity hands out here is two units across, not one.)
        /// </summary>
        public GameObject Tube(GameObject parent, string name, string material, Vector3 position, Vector3 size, Vector3 angles = default, bool solid = false)
        {
            return Shape(parent, name, "Cylinder.fbx", material, position, new Vector3(size.x, size.y * 0.5f, size.z), angles, solid ? 2 : 0);
        }

        public GameObject Ball(GameObject parent, string name, string material, Vector3 position, Vector3 size, bool solid = false)
        {
            return Shape(parent, name, "Sphere.fbx", material, position, size, default, solid ? 3 : 0);
        }

        /// <summary>A flat picture facing -Z (towards a viewer standing south of it, before any turning).</summary>
        public GameObject Card(GameObject parent, string name, Material material, Vector3 position, Vector2 size, Vector3 angles = default)
        {
            GameObject card = Node(parent, name, position, angles, new Vector3(size.x, size.y, 1f));
            Get<MeshFilter>(card).sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Renderer shown = Get<MeshRenderer>(card);
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            return card;
        }

        /// <summary>A faceted ball (the low-poly look), stretched to that size.</summary>
        public GameObject Facet(GameObject parent, string name, string material, Vector3 position, Vector3 size, Vector3 angles = default)
        {
            GameObject facet = Node(parent, name, position, angles, size);
            Get<MeshFilter>(facet).sharedMesh = WorldArt.Facets();
            Get<MeshRenderer>(facet).sharedMaterial = Mat(material);
            return facet;
        }

        private GameObject Shape(GameObject parent, string name, string mesh, string material, Vector3 position, Vector3 size, Vector3 angles, int collider)
        {
            GameObject shape = Node(parent, name, position, angles, size);
            Get<MeshFilter>(shape).sharedMesh = Resources.GetBuiltinResource<Mesh>(mesh);
            Get<MeshRenderer>(shape).sharedMaterial = Mat(material);
            if (collider == 1) Get<BoxCollider>(shape);
            else if (collider == 2) Get<CapsuleCollider>(shape);
            else if (collider == 3) Get<SphereCollider>(shape);
            return shape;
        }

        // ---- words ----

        /// <summary>
        /// Words in the world, readable from the -Z side of where they stand (turn them with
        /// <paramref name="angles"/>). <paramref name="height"/> is the height of one line in metres.
        /// </summary>
        public GameObject Words(GameObject parent, string name, string text, Vector3 position, float height, string colour = "ink",
            Vector3 angles = default, TextAnchor anchor = TextAnchor.MiddleCenter, int wrap = 0)
        {
            GameObject words = Written(parent, name, text, position, height, colour, angles, anchor, wrap);
            string other = Otherwise?.Invoke(text);
            if (other != null) Swaps(words, Written(parent, name + " Jbo", other, position, height, colour, angles, anchor, wrap));
            return words;
        }

        /// <summary>What some words are while nothing is translated, or null if they stay as they are; and what is told of each pair.</summary>
        public Func<string, string> Otherwise;
        public Action<GameObject, GameObject> Swaps;

        private GameObject Written(GameObject parent, string name, string text, Vector3 position, float height, string colour, Vector3 angles, TextAnchor anchor, int wrap)
        {
            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _text = Asset("text", Shader.Find("Wirenook/World/Text"));
                _text.mainTexture = _font.material.mainTexture;
                EditorUtility.SetDirty(_text);
            }

            string shown = wrap > 0 ? Wrap(text, wrap) : text;

            // On a sign, the words are made no bigger than fits 92% of its face from where they
            // stand: measured with the font's own advances, not counted in characters.
            Transform face = parent != null ? parent.transform.Find("Face") : null;
            // A long line the caller did not break is broken into two or three if that lets it be bigger.
            if (face != null)
            {
                Vector2 room = Room(face, position, anchor) * 0.92f;
                float Fitted(string candidate)
                {
                    Vector2 size = Measure(candidate, height);
                    return height * Mathf.Min(1f, room.x / Mathf.Max(size.x, 1e-4f), room.y / Mathf.Max(size.y, 1e-4f));
                }

                float best = Fitted(shown);
                if (wrap == 0 && !text.Contains("\n") && best < height * 0.75f)
                {
                    for (int lines = 2; lines <= 3; lines++)
                    {
                        string broken = Wrap(text, Mathf.CeilToInt(text.Length / (float)lines) + 2);
                        float fitted = Fitted(broken);
                        if (fitted > best * 1.1f)
                        {
                            best = fitted;
                            shown = broken;
                        }
                    }
                }

                height = best;
            }

            GameObject words = Node(parent, name, position, angles);
            var mesh = Get<TextMesh>(words);
            mesh.font = _font;
            mesh.fontSize = FontSize;
            mesh.characterSize = height * 10f / FontSize;
            mesh.text = shown;
            mesh.anchor = anchor;
            mesh.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft
                ? TextAlignment.Left
                : TextAlignment.Center;
            mesh.color = WorldArt.Colour(colour);
            mesh.richText = false;
            MeshRenderer renderer = Get<MeshRenderer>(words);
            renderer.sharedMaterial = _text;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return words;
        }

        /// <summary>
        /// One line of words that the world can change as it runs: a canvas, in a box of that size,
        /// the letters as big as fit. Udon can set a UI Text's words and not a TextMesh's.
        /// </summary>
        public UnityEngine.UI.Text Label(GameObject parent, string name, string text, Vector3 position, Vector2 size, string colour = "ink", Vector3 angles = default)
        {
            const float unit = 0.005f; // metres to a canvas unit
            GameObject label = Node(parent, name, position, angles, Vector3.one * unit);
            var canvas = Get<Canvas>(label);
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)label.transform;
            rect.sizeDelta = size / unit;
            rect.localPosition = position;
            var words = Get<UnityEngine.UI.Text>(label);
            words.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            words.text = text;
            words.color = WorldArt.Colour(colour);
            words.alignment = TextAnchor.MiddleCenter;
            words.resizeTextForBestFit = true;
            words.resizeTextMinSize = 8;
            words.resizeTextMaxSize = Mathf.RoundToInt(size.y / unit * 0.75f);
            words.supportRichText = false;
            words.raycastTarget = false;
            return words;
        }

        /// <summary>The size words are drawn at, in the font's pixels; a line of them is <c>height</c> metres.</summary>
        internal const int FontSize = 80;

        /// <summary>How wide and how tall words come out at a line height, in metres, from the font's own advances.</summary>
        internal static Vector2 Measure(string text, float height)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            font.RequestCharactersInTexture(text.Replace("\n", ""), FontSize, FontStyle.Normal);
            float widest = 0f;
            string[] lines = text.Split('\n');
            foreach (string line in lines)
            {
                float across = 0f;
                foreach (char c in line)
                    if (font.GetCharacterInfo(c, out CharacterInfo info, FontSize, FontStyle.Normal)) across += info.advance;
                widest = Mathf.Max(widest, across);
            }

            float perPixel = height / FontSize;
            float lineHeight = font.lineHeight * ((float)FontSize / Mathf.Max(1, font.fontSize));
            return new Vector2(widest * perPixel, lines.Length * lineHeight * perPixel);
        }

        /// <summary>The room words have on a sign's face from where they stand, by how they are anchored.</summary>
        internal static Vector2 Room(Transform face, Vector3 position, TextAnchor anchor)
        {
            float halfWidth = face.localScale.x * 0.5f, halfHeight = face.localScale.y * 0.5f;
            float x = position.x - face.localPosition.x, y = position.y - face.localPosition.y;
            bool left = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft;
            float across = left ? halfWidth - x : 2f * (halfWidth - Mathf.Abs(x));
            float up = 2f * (halfHeight - Mathf.Abs(y));
            return new Vector2(Mathf.Max(0f, across), Mathf.Max(0f, up));
        }

        public static string Wrap(string text, int width)
        {
            var lines = new StringBuilder();
            foreach (string paragraph in text.Split('\n'))
            {
                int column = 0;
                foreach (string word in paragraph.Split(' '))
                {
                    if (column > 0 && column + 1 + word.Length > width)
                    {
                        lines.Append('\n');
                        column = 0;
                    }
                    else if (column > 0)
                    {
                        lines.Append(' ');
                        column++;
                    }
                    lines.Append(word);
                    column += word.Length;
                }
                lines.Append('\n');
            }
            return lines.ToString().TrimEnd('\n');
        }

        /// <summary>
        /// A sign in the site's sticker treatment: a pale face with an ink edge and a hard violet
        /// shadow down and to the right. Returns the object to put words on; they go at z = -0.03.
        /// The sign is one closed ink slab, its edge on every side and its whole back, with the face
        /// laid on its front; the shadow is a card just behind the slab that faces the front only,
        /// so from behind or from the side there is the slab and nothing else.
        /// </summary>
        public GameObject Sign(GameObject parent, string name, Vector3 position, Vector2 size, Vector3 angles = default, string face = "ice")
        {
            GameObject sign = Node(parent, name, position, angles);
            Box(sign, "Edge", "ink", new Vector3(0f, 0f, 0.013f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.056f), default, false);
            // The face is unlit: a sign is read from whichever side the moon is not on, too.
            // It stands a centimetre proud of its edge, which is not far: it is lifted over it as well.
            GameObject front = Box(sign, "Face", face, new Vector3(0f, 0f, -0.005f), new Vector3(size.x, size.y, 0.04f), default, false);
            front.GetComponent<MeshRenderer>().sharedMaterial = Flat(face, LiftLaid);
            // Lifted the least there is: a sign hung on a wall has its shadow a few millimetres off the
            // wall, and nothing it could win against wrongly is nearer than the slab, five centimetres off.
            Card(sign, "Shadow", Flat("violet", LiftRim), new Vector3(0.09f, -0.09f, 0.0425f), new Vector2(size.x + 0.08f, size.y + 0.08f));
            return sign;
        }

        /// <summary>A mesh of the world's own (WorldProps) drawn with a material of its own, not the props'.</summary>
        public GameObject Drawn(GameObject parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 angles = default, Vector3? scale = null)
        {
            GameObject drawn = Node(parent, name, position, angles, scale);
            Get<MeshFilter>(drawn).sharedMesh = mesh;
            MeshRenderer renderer = Get<MeshRenderer>(drawn);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return drawn;
        }

        /// <summary>
        /// The same thing at two levels of detail: level 0 close to, level 1 once it is less than
        /// <paramref name="share"/> of the view's height. <paramref name="draw"/> builds each and returns what draws it.
        /// </summary>
        public void Levels(GameObject target, float share, Func<int, Renderer[]> draw)
        {
            Renderer[] near = draw(0), far = draw(1);
            var group = Get<LODGroup>(target);
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(share, near), new LOD(0f, far) });
            group.RecalculateBounds();
            EditorUtility.SetDirty(group);
        }

        /// <summary>Whether this is a thing's far self, which is never drawn while the near one is.</summary>
        public static bool IsFar(Renderer renderer)
        {
            LODGroup group = renderer.GetComponentInParent<LODGroup>(true);
            return group != null && group.GetLODs().Skip(1).Any(level => level.renderers.Contains(renderer));
        }

        // ---- sound that is simply there ----

        /// <summary>
        /// A loop that plays from the moment the world loads: full within <paramref name="near"/>
        /// metres, gone at <paramref name="far"/>, falling in a straight line between. Placed, it
        /// comes from where it stands (a fire); not placed, it is the air of everywhere within
        /// reach of it (a room's tone). VRChat gives an audio source it finds bare ten decibels
        /// and forty metres, hence the VRC Spatial Audio Source that says otherwise.
        /// </summary>
        public AudioSource Ambience(GameObject parent, string name, AudioClip clip, Vector3 position, float volume, float near, float far, bool placed = true)
        {
            GameObject holder = Node(parent, name, position);
            var source = Get<AudioSource>(holder);
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            source.spread = placed ? 40f : 180f;
            source.dopplerLevel = 0f;
            EditorUtility.SetDirty(source);

            Heard(source, placed);
            return source;
        }

        /// <summary>
        /// Says how VRChat is to treat an audio source: as the source itself says (its volume, its
        /// curve, its far distance) and no louder. Every audio source in the world goes through
        /// here; one that did not would be given ten decibels and forty metres.
        /// </summary>
        public void Heard(AudioSource source, bool placed = true)
        {
            var spatial = Get<VRCSpatialAudioSource>(source.gameObject);
            spatial.Gain = 0f;
            spatial.Near = 0f;
            spatial.Far = source.maxDistance;
            spatial.VolumetricRadius = 0f;
            spatial.EnableSpatialization = placed;
            spatial.UseAudioSourceVolumeCurve = true;
            EditorUtility.SetDirty(spatial);
        }

        // ---- contacts and things to hold ----

        public VRCContactSender Sender(GameObject target, float radius, params string[] tags)
        {
            var sender = Get<VRCContactSender>(target);
            sender.shapeType = ContactBase.ShapeType.Sphere;
            sender.radius = radius;
            sender.position = Vector3.zero;
            sender.collisionTags = new List<string>(tags);
            sender.contentTypes = DynamicsUsageFlags.Everything;
            sender.localOnly = false;
            EditorUtility.SetDirty(sender);
            return sender;
        }

        public VRCContactReceiver Receiver(GameObject target, float radius, params string[] tags)
        {
            var receiver = Get<VRCContactReceiver>(target);
            receiver.shapeType = ContactBase.ShapeType.Sphere;
            receiver.radius = radius;
            receiver.position = Vector3.zero;
            receiver.collisionTags = new List<string>(tags);
            receiver.contentTypes = DynamicsUsageFlags.Everything;
            receiver.allowSelf = true;
            receiver.allowOthers = true;
            receiver.localOnly = false;
            receiver.receiverType = ContactReceiver.ReceiverType.Constant;
            EditorUtility.SetDirty(receiver);
            return receiver;
        }

        /// <summary>Makes an object something to pick up and carry, in the same place for everyone. It needs a collider.</summary>
        public void Pickup(GameObject target, string text)
        {
            var body = Get<Rigidbody>(target);
            body.useGravity = false;
            body.isKinematic = true;
            var pickup = Get<VRCPickup>(target);
            pickup.InteractionText = text;
            pickup.AutoHold = VRC.SDKBase.VRC_Pickup.AutoHoldMode.Yes;
            Get<VRCObjectSync>(target);
            EditorUtility.SetDirty(pickup);
        }
    }
}
