using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SortItRight.EditorTools
{
    /// <summary>
    /// Imports and configures every art/audio asset, creates the TextMeshPro font assets, the
    /// item-sprite library and the render texture used by the video player.
    /// Everything here is idempotent: running it twice does not duplicate assets.
    /// </summary>
    public static class AssetSetup
    {
        private static readonly Dictionary<string, int> SliceBorders = new Dictionary<string, int>
        {
            { "ui_card_9s", 36 },
            { "ui_card_green_9s", 36 },
            { "btn_primary_9s", 46 },
            { "btn_primary_dim_9s", 46 },
            { "btn_secondary_9s", 46 },
            { "btn_ghost_9s", 46 },
            { "ui_badge_9s", 44 },
            { "ui_chip_9s", 34 },
            { "slider_bg_9s", 18 },
            { "slider_fill_9s", 18 },
        };

        public static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Art", "Assets/Art/Backgrounds", "Assets/Art/Items", "Assets/Art/Bins",
                "Assets/Art/Icons", "Assets/Art/UI", "Assets/Audio", "Assets/Audio/Music",
                "Assets/Audio/SFX", "Assets/Prefabs", "Assets/Resources", "Assets/Scenes",
                "Assets/Scripts", "Assets/StreamingAssets", "Assets/Video", "Assets/Fonts"
            };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                    string leaf = Path.GetFileName(folder);
                    if (AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        // --------------------------------------------------------- textures ----
        public static void ConfigureTextures()
        {
            AssetDatabase.Refresh();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { BuildKit.ArtRoot });
            int configured = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path);
                bool isBackground = path.Contains("/Backgrounds/");

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = isBackground ? 2048 : 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.npotScale = TextureImporterNPOTScale.None;

                int border;
                if (SliceBorders.TryGetValue(fileName, out border))
                {
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteBorder = new Vector4(border, border, border, border);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                }

                importer.SaveAndReimport();
                configured++;
            }
            Debug.Log("[AssetSetup] Configured " + configured + " textures as sprites.");
        }

        // ------------------------------------------------------------ audio ---
        public static void ConfigureAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { BuildKit.AudioRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool isMusic = path.Contains("/Music/");
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = isMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isMusic ? 0.6f : 0.8f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;
                importer.loadInBackground = isMusic;
                importer.SaveAndReimport();
            }
            Debug.Log("[AssetSetup] Configured " + guids.Length + " audio clips.");
        }

        // ------------------------------------------------------------ fonts ---
        public static TMP_FontAsset CreateFontAsset(string ttfPath, string outPath, string assetName)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
            if (existing != null) return existing;

            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError("[AssetSetup] Font file not found: " + ttfPath);
                return null;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
            if (fontAsset == null)
            {
                Debug.LogError("[AssetSetup] Could not create TMP font asset from " + ttfPath);
                return null;
            }

            fontAsset.name = assetName;
            AssetDatabase.CreateAsset(fontAsset, outPath);

            if (fontAsset.atlasTexture != null && !AssetDatabase.Contains(fontAsset.atlasTexture))
            {
                fontAsset.atlasTexture.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null && !AssetDatabase.Contains(fontAsset.material))
            {
                fontAsset.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[AssetSetup] Created font asset " + outPath);
            return fontAsset;
        }

        public static void CreateFonts()
        {
            CreateFontAsset("Assets/Fonts/Inter-SemiBold.ttf", BuildKit.FontPathBold, "Inter SemiBold SDF");
            CreateFontAsset("Assets/Fonts/Inter-Regular.ttf", BuildKit.FontPathRegular, "Inter Regular SDF");
        }

        // ---------------------------------------------------------- library ---
        public static void CreateSpriteLibrary()
        {
            SpriteLibrary library = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(BuildKit.SpriteLibraryPath);
            bool isNew = library == null;
            if (isNew)
            {
                library = ScriptableObject.CreateInstance<SpriteLibrary>();
                library.name = "ItemSpriteLibrary";
            }

            library.entries.Clear();
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { BuildKit.ArtRoot + "/Items" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                library.entries.Add(new SpriteLibrary.Entry
                {
                    key = Path.GetFileNameWithoutExtension(path),
                    sprite = sprite
                });
            }
            library.entries.Sort((a, b) => string.Compare(a.key, b.key, System.StringComparison.Ordinal));

            EditorUtility.SetDirty(library);
            if (isNew) AssetDatabase.CreateAsset(library, BuildKit.SpriteLibraryPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[AssetSetup] Sprite library holds " + library.entries.Count + " item sprites.");
        }

        public static void CreateRenderTexture()
        {
            if (AssetDatabase.LoadAssetAtPath<RenderTexture>(BuildKit.RenderTexturePath) != null) return;
            RenderTexture rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            rt.name = "VideoRenderTexture";
            rt.Create();
            AssetDatabase.CreateAsset(rt, BuildKit.RenderTexturePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[AssetSetup] Created video render texture.");
        }
    }
}
