using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wirenook.World.Editor
{
    /// <summary>
    /// Draws Textures/sky/clouds.png, the clouds all round the world, with the editor's GPU
    /// (Editor/Shaders/WirenookCloudBake.shader). Run again only when the clouds are to change:
    ///
    ///     scripts/unity-batch.sh Wirenook.World.Editor.WorldClouds.Draw
    /// </summary>
    public static class WorldClouds
    {
        private const int Width = 4096, Height = 2048, Strips = 64;
        internal const string Picture = WorldArt.Root + "/Textures/sky/clouds.png";

        public static string Draw()
        {
            var draw = new Material(Shader.Find("Hidden/Wirenook/CloudBake"));
            // Towards the sun: the day's (WorldBuild.SkyAndSun).
            draw.SetVector("_SunDir", -(Quaternion.Euler(WorldBuild.DaySun) * Vector3.forward));
            var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true);
            var strip = new RenderTexture(Width, Height / Strips, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            for (int i = 0; i < Strips; i++)
            {
                // In strips, so that no one draw takes the GPU long enough for Windows to reset it.
                draw.SetVector("_Window", new Vector4(0f, i / (float)Strips, 1f, 1f / Strips));
                Graphics.Blit(null, strip, draw);
                RenderTexture.active = strip;
                picture.ReadPixels(new Rect(0, 0, Width, Height / Strips), 0, i * (Height / Strips));
            }
            RenderTexture.active = null;
            picture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Picture));
            File.WriteAllBytes(Picture, picture.EncodeToPNG());
            AssetDatabase.ImportAsset(Picture, ImportAssetOptions.ForceSynchronousImport);
            Import();
            return $"clouds: drew {Picture}, {new FileInfo(Picture).Length / 1048576f:0.0} MB";
        }

        /// <summary>The picture, imported as the sky shaders want it.</summary>
        internal static Texture2D Import()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Picture);
            if (importer == null) throw new FileNotFoundException("no clouds: run WorldClouds.Draw", Picture);
            if (importer.maxTextureSize != Width || importer.sRGBTexture || importer.mipmapEnabled || importer.alphaIsTransparency || importer.wrapModeV != TextureWrapMode.Clamp)
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = Width;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                var phone = importer.GetPlatformTextureSettings("Android");
                phone.overridden = true;
                phone.maxTextureSize = 2048;
                phone.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(phone);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Picture);
        }
    }
}
