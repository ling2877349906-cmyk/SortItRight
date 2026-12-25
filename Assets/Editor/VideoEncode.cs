using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Encodes the rendered PNG frame sequence into a browser friendly H.264 MP4 using Unity's own
    /// MediaEncoder. This machine has no ffmpeg, and Unity's encoder is the only offline option -
    /// it is the same encoder the VideoPlayer is designed to play back.
    /// </summary>
    public static class VideoEncode
    {
        public const int Width = 1280;
        public const int Height = 720;
        public const int Fps = 24;

        public static string VideoOutputPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "StreamingAssets/introduction.mp4")); }
        }

        /// <summary>
        /// The encoder writes to a folder outside Assets first: a file being written inside the
        /// project gets imported by the AssetDatabase halfway through and ends up empty.
        /// </summary>
        public static string TempVideoPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/introduction.mp4")); }
        }

        public static string FramesFolder
        {
            get
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                return Path.GetFullPath(Path.Combine(projectRoot, "..", "_tools", "frames"));
            }
        }

        /// <summary>Returns true when the mp4 was written.</summary>
        /// <summary>Copies the decoded pixels into a guaranteed RGBA32 texture of the exact size.</summary>
        private static Texture2D Refetch(Texture2D source, int width, int height)
        {
            Texture2D target = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = source.GetPixels32();
            if (source.width != width || source.height != height)
            {
                // Frames are generated at exactly this size, so this only happens on a bad file.
                Debug.LogWarning("[VideoEncode] Unexpected frame size " + source.width + "x" + source.height);
                UnityEngine.Object.DestroyImmediate(source);
                return target;
            }
            target.SetPixels32(pixels);
            target.Apply();
            UnityEngine.Object.DestroyImmediate(source);
            return target;
        }

        public static bool EncodeIntroduction()
        {
            string framesDir = FramesFolder;
            string output = VideoOutputPath;

            if (!Directory.Exists(framesDir))
            {
                Debug.LogError("[VideoEncode] Frame folder missing: " + framesDir);
                return false;
            }

            string[] frames = Directory.GetFiles(framesDir, "frame_*.png").OrderBy(f => f).ToArray();
            if (frames.Length == 0)
            {
                Debug.LogError("[VideoEncode] No frames found in " + framesDir);
                return false;
            }

            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            // Write somewhere outside the AssetDatabase, then copy the finished file in.
            string temp = TempVideoPath;
            string tempDir = Path.GetDirectoryName(temp);
            if (!string.IsNullOrEmpty(tempDir) && !Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
            if (File.Exists(temp)) File.Delete(temp);

            Debug.Log("[VideoEncode] Encoding " + frames.Length + " frames -> " + temp);

            VideoTrackAttributes videoAttrs = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps, 1),
                width = (uint)Width,
                height = (uint)Height,
                includeAlpha = false
            };

            try
            {
                // Note: the audio overload must receive an empty array, never null - passing null
                // throws inside MediaEncoder.ValidateAudioAttributes.
                int failures = 0;
                int firstFailure = -1;

                using (MediaEncoder encoder = new MediaEncoder(temp, videoAttrs))
                {
                    // One texture is reused: creating hundreds of 1280x720 textures exhausts memory.
                    // Upgrading to RGBA32 explicitly matters - the media encoder silently rejects
                    // frames whose format it does not recognise (LoadImage keeps the PNG format).
                    Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                    for (int i = 0; i < frames.Length; i++)
                    {
                        if (!texture.LoadImage(File.ReadAllBytes(frames[i])))
                        {
                            Debug.LogError("[VideoEncode] Could not decode " + frames[i]);
                            continue;
                        }
                        if (!Mathf.Approximately(texture.width, Width) || !Mathf.Approximately(texture.height, Height) ||
                            texture.format != TextureFormat.RGBA32)
                        {
                            texture = Refetch(texture, Width, Height);
                        }
                        if (!encoder.AddFrame(texture))
                        {
                            failures++;
                            if (firstFailure < 0) firstFailure = i;
                        }
                        if (i % 96 == 0) Debug.Log("[VideoEncode] frame " + i + " / " + frames.Length);
                    }
                    UnityEngine.Object.DestroyImmediate(texture);
                    Debug.Log("[VideoEncode] frames=" + frames.Length + " failures=" + failures +
                              " firstFailure=" + firstFailure);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[VideoEncode] MediaEncoder failed: " + e);
                return false;
            }

            bool encoded = File.Exists(temp) && new FileInfo(temp).Length > 1024;
            if (!encoded)
            {
                Debug.LogError("[VideoEncode] VIDEO_FAILED - encoder produced no data.");
                return false;
            }

            File.Copy(temp, output, true);
            AssetDatabase.Refresh();
            bool ok = File.Exists(output) && new FileInfo(output).Length > 1024;
            Debug.Log("[VideoEncode] " + (ok ? "VIDEO_OK " : "VIDEO_FAILED ") + output +
                      " (" + (new FileInfo(output).Length / 1024) + " KB)");
            return ok;
        }
    }
}
