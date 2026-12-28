using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Encodes the DemoDirector frame sequence (Docs/demo_frames) into the demo MP4 with Unity's
    /// MediaEncoder. Same proven 1280x720 H.264 settings as the introduction video.
    /// </summary>
    public static class DemoVideoEncode
    {
        private const int Width = 1280;
        private const int Height = 720;
        private const int Fps = 30;

        public static string FramesDir
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/demo_frames")); }
        }

        public static string OutputPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/SortItRight_DemoVideo.mp4")); }
        }

        /// <summary>Batch entry: -executeMethod SortItRight.EditorTools.DemoVideoEncode.Encode</summary>
        public static void Encode()
        {
            bool ok = EncodeInternal();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool EncodeInternal()
        {
            string framesDir = FramesDir;
            string output = OutputPath;
            if (!Directory.Exists(framesDir))
            {
                Debug.LogError("[DemoVideoEncode] No frames folder: " + framesDir);
                return false;
            }

            string[] files = Directory.GetFiles(framesDir, "frame_*.png").OrderBy(f => f).ToArray();
            if (files.Length == 0)
            {
                Debug.LogError("[DemoVideoEncode] No frames found in " + framesDir);
                return false;
            }

            if (File.Exists(output)) File.Delete(output);

            VideoTrackAttributes attrs = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps, 1),
                width = (uint)Width,
                height = (uint)Height,
                includeAlpha = false
            };

            try
            {
                int failures = 0;
                using (MediaEncoder encoder = new MediaEncoder(output, attrs))
                {
                    Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                    for (int i = 0; i < files.Length; i++)
                    {
                        if (!texture.LoadImage(File.ReadAllBytes(files[i]))) continue;
                        if (texture.width != Width || texture.height != Height || texture.format != TextureFormat.RGBA32)
                        {
                            Texture2D copy = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                            copy.SetPixels32(texture.GetPixels32());
                            copy.Apply();
                            UnityEngine.Object.DestroyImmediate(texture);
                            texture = copy;
                        }
                        if (!encoder.AddFrame(texture)) failures++;
                        if (i % 120 == 0) Debug.Log("[DemoVideoEncode] frame " + i + " / " + files.Length);
                    }
                    UnityEngine.Object.DestroyImmediate(texture);
                }
                long size = File.Exists(output) ? new FileInfo(output).Length : 0;
                Debug.Log("[DemoVideoEncode] frames=" + files.Length + " failures=" + failures +
                          " size=" + (size / 1024) + " KB -> " + output);
                return size > 1024;
            }
            catch (Exception e)
            {
                Debug.LogError("[DemoVideoEncode] failed: " + e);
                return false;
            }
        }
    }
}
