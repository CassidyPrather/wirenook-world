using UdonSharp;
using UnityEngine;

namespace Wirenook.World
{
    /// <summary>
    /// The world, small: a block for each room, where it is now, and a bead for each tile of hall.
    /// It looks at the map every second, so a room that moves slides across the table. A room's
    /// block is coloured by its sky; a room that is nowhere sits in the rack at the side.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MapModel : UdonSharpBehaviour
    {
        public Islands islands;
        /// <summary>The room it stands in.</summary>
        public int room;
        public Transform[] blocks;
        public Transform[] beads;
        /// <summary>Metres to a tile.</summary>
        public float scale = 0.05f;
        /// <summary>Where the rooms that are off the map are kept, and how far apart.</summary>
        public Vector3 rack;
        public float rackGap = 0.2f;
        /// <summary>You are here.</summary>
        public Transform marker;

        private Vector3[] _to;
        private float _next;
        private int _seen = -1;

        private void Start()
        {
            _to = new Vector3[blocks.Length];
            for (int i = 0; i < blocks.Length; i++) _to[i] = blocks[i].localPosition;
        }

        private void Update()
        {
            if (Time.time > _next)
            {
                _next = Time.time + 1f;
                Read();
            }
            float step = 1f - Mathf.Exp(-Time.deltaTime * 2.5f);
            for (int i = 0; i < blocks.Length; i++) blocks[i].localPosition = Vector3.Lerp(blocks[i].localPosition, _to[i], step);
        }

        private void Read()
        {
            int here = islands.here;
            if (marker != null && here >= 0 && here < blocks.Length) marker.localPosition = _to[here] + Vector3.up * 0.16f;
            // Nine thousand tiles to look through: only when they have changed, and only for whoever is here to see.
            if (here != room || islands.changes == _seen) return;
            _seen = islands.changes;
            int off = 0;
            for (int i = 0; i < blocks.Length; i++)
            {
                if (islands.Parked(i)) _to[i] = rack + Vector3.right * (rackGap * off++);
                else _to[i] = Small(islands.RoomAt(i));
            }
            int[] tiles = islands.Tiles();
            int bead = 0;
            for (int i = 0; i < tiles.Length && bead < beads.Length; i++)
            {
                if (tiles[i] < 1000) continue;
                beads[bead].localPosition = new Vector3((i % Islands.Span - Islands.Middle) * scale, 0f, (i / Islands.Span - Islands.Middle) * scale);
                beads[bead].gameObject.SetActive(true);
                bead++;
            }
            for (; bead < beads.Length; bead++) beads[bead].gameObject.SetActive(false);
        }

        private Vector3 Small(Vector3 world)
        {
            return new Vector3(world.x, 0f, world.z) * (scale / Islands.Tile);
        }
    }
}
