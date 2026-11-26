using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace Wirenook.World
{
    /// <summary>
    /// Interact with it and <see cref="target"/> is shown or hidden for everyone. The example of a
    /// manually synced behaviour: take ownership, change the synced field, ask for serialisation,
    /// and apply the field wherever it arrives.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class ToggleCube : UdonSharpBehaviour
    {
        public GameObject target;

        [UdonSynced] public bool shown;

        private void Start()
        {
            Apply();
        }

        public override void Interact()
        {
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
            shown = !shown;
            RequestSerialization();
            Apply();
        }

        public override void OnDeserialization()
        {
            Apply();
        }

        private void Apply()
        {
            if (target != null) target.SetActive(shown);
        }
    }
}
