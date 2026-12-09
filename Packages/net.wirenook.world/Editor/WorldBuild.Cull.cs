using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Components;

namespace Wirenook.World.Editor
{
    public static partial class WorldBuild
    {
        /// <summary>Metres: a cluster this big or smaller is culled on its own; a bigger one is looked into.</summary>
        private const float CullCluster = 16f;

        /// <summary>
        /// The fraction of the screen's height under which a cluster is no longer drawn: about a
        /// metre at sixty metres, a four-metre stall at two hundred and thirty.
        /// </summary>
        private const float CullBelow = 0.015f;

        /// <summary>
        /// The world's top-level things that are never culled by size. Some are sky, seen from
        /// everywhere. Some act on whether they are drawn (the quantum bunny, the cabbages), and a
        /// cull would act for them. Others are not drawn at all.
        /// </summary>
        private static readonly HashSet<string> NeverCulled = new HashSet<string>
        {
            "Drifting", "Winter Cabbages", "Quantum Bunny", "Review", "Flicker", "Light Probes",
            "Light Volume Manager", "Post Processing", "Reference Camera", "Day and Night", "Sun", "Wind",
        };

        /// <summary>
        /// Distance culling, so the islands far off cost nothing for their small things: each
        /// compact cluster on an island (a pedestal, a stall, a sofa, a lane's target) gets an
        /// LOD group with one level, and nothing past it. A cluster with something in it that
        /// must stay drawn while it is seen (a quantum thing, a mirror, the video player) is
        /// left alone. The islands' floors and merged meshes are too big to be clusters, and
        /// the far clip at 600 m is all that culls them.
        /// </summary>
        private static void Cull(WorldKit kit, GameObject world)
        {
            int groups = 0;
            foreach (Transform top in world.transform)
            {
                if (NeverCulled.Contains(top.name)) continue;
                foreach (Transform child in top) groups += CullWithin(kit, child.gameObject);
            }
            Debug.Log($"cull: {groups} clusters stop drawing below {CullBelow:P1} of the screen");
        }

        private static int CullWithin(WorldKit kit, GameObject node)
        {
            if (node.CompareTag("EditorOnly")) return 0;
            if (node.GetComponentsInChildren<Quantum>(true).Length > 0) return 0;
            if (node.GetComponentsInChildren<VRCMirrorReflection>(true).Length > 0) return 0;
            if (node.name == "Video Player" || node.GetComponentInChildren<UnityEngine.Video.VideoPlayer>(true) != null) return 0;

            Renderer[] renderers = node.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            if (renderers.Length == 0) return 0;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (size <= CullCluster)
            {
                var group = kit.Get<LODGroup>(node);
                group.fadeMode = LODFadeMode.None;
                group.SetLODs(new[] { new LOD(CullBelow, renderers) });
                group.RecalculateBounds();
                return 1;
            }

            int made = 0;
            foreach (Transform child in node.transform) made += CullWithin(kit, child.gameObject);
            return made;
        }
    }
}
