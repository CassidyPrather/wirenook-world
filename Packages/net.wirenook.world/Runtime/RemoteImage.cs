using UdonSharp;
using UnityEngine;
using VRC.SDK3.Image;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace Wirenook.World
{
    /// <summary>
    /// Shows a picture fetched when the world loads, for pictures the world may not carry itself
    /// (other people's 88x31 buttons): until it arrives, or if it never does, the material's own
    /// picture stands in.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class RemoteImage : UdonSharpBehaviour
    {
        public VRCUrl url;
        public Renderer shown;

        /// <summary>Seconds to wait before asking, so that pictures asked for by several of these do not queue behind one another at load.</summary>
        public float delay;

        private VRCImageDownloader _downloader;

        private void Start()
        {
            SendCustomEventDelayedSeconds(nameof(Fetch), 1f + delay);
        }

        public void Fetch()
        {
            if (url == null || shown == null) return;
            _downloader = new VRCImageDownloader();
            var info = new TextureInfo();
            info.FilterMode = FilterMode.Point;
            info.WrapModeU = TextureWrapMode.Clamp;
            info.WrapModeV = TextureWrapMode.Clamp;
            info.GenerateMipMaps = false;
            _downloader.DownloadImage(url, shown.material, (IUdonEventReceiver)this, info);
        }

        public override void OnImageLoadSuccess(IVRCImageDownload result)
        {
        }

        public override void OnImageLoadError(IVRCImageDownload result)
        {
        }

        private void OnDestroy()
        {
            if (_downloader != null) _downloader.Dispose();
        }
    }
}
