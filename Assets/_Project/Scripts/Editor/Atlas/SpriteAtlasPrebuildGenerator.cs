// [UNITY-SKILL:SPRITEATLAS]
// [TYPE:PREBUILD]
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Editor.Atlas
{
    /// <summary>
    /// Rebuilds the game's sprite atlases before every build, so each always matches the sprites in its folder:
    /// one for the gems, one for the UI and one for effects. All ship inside the build (they are needed on every screen).
    /// </summary>
    public sealed class SpriteAtlasPrebuildGenerator : IPreprocessBuildWithReport
    {
        // One atlas per job. Each is scoped to one folder, so package or built-in sprites can never end up in it.
        private readonly struct AtlasJob
        {
            public string Folder { get; }
            public string AtlasPath { get; }
            public TextureImporterFormat AndroidFormat { get; }
            public TextureImporterFormat IosFormat { get; }

            public AtlasJob(string folder, string atlasPath, TextureImporterFormat androidFormat, TextureImporterFormat iosFormat)
            {
                Folder = folder;
                AtlasPath = atlasPath;
                AndroidFormat = androidFormat;
                IosFormat = iosFormat;
            }
        }

        public const string GemAtlasPath = "Assets/_Project/Art/Atlases/SPR_Atlas_Gems.spriteatlasv2";
        public const string UiAtlasPath = "Assets/_Project/Art/Atlases/SPR_Atlas_UI.spriteatlasv2";
        public const string VfxAtlasPath = "Assets/_Project/Art/Atlases/SPR_Atlas_Vfx.spriteatlasv2";

        // Gems are big and detailed (ASTC 6x6 is smaller); UI is small and crisp, so it gets the sharper ASTC 4x4.
        private static readonly AtlasJob[] Jobs =
        {
            new AtlasJob("Assets/_Project/Art/Gems", GemAtlasPath, TextureImporterFormat.ASTC_6x6, TextureImporterFormat.ASTC_4x4),
            new AtlasJob("Assets/_Project/UI", UiAtlasPath, TextureImporterFormat.ASTC_4x4, TextureImporterFormat.ASTC_4x4),
            // Effect sprites are drawn additively, so they sit in their own atlas and batch together.
            new AtlasJob("Assets/_Project/Art/Vfx", VfxAtlasPath, TextureImporterFormat.ASTC_4x4, TextureImporterFormat.ASTC_4x4)
        };

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            Generate();
        }

        public static void Generate()
        {
            // Packing is Disabled by default: an atlas would still import and look fine, but never pack.
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

            foreach (var job in Jobs)
                Generate(job);
        }

        private static void Generate(AtlasJob job)
        {
            var guids = AssetDatabase.FindAssets("t:Sprite", new[] { job.Folder });
            var sprites = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(sprite => sprite != null)
                .Cast<UnityEngine.Object>()
                .ToArray();

            if (sprites.Length == 0)
            {
                Debug.LogWarning($"[SpriteAtlas] No sprites found in {job.Folder}");
                return;
            }

            SpriteAtlasAsset atlasAsset;
            if (File.Exists(job.AtlasPath))
            {
                atlasAsset = SpriteAtlasAsset.Load(job.AtlasPath);
                var existing = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(job.AtlasPath);
                atlasAsset.Remove(existing.GetPackables());
            }
            else
            {
                atlasAsset = new SpriteAtlasAsset();
                Directory.CreateDirectory(Path.GetDirectoryName(job.AtlasPath));
            }

            atlasAsset.Add(sprites);
            SpriteAtlasAsset.Save(atlasAsset, job.AtlasPath);
            AssetDatabase.ImportAsset(job.AtlasPath);

            ConfigureImporter(job);
            Debug.Log($"[SpriteAtlas] {job.AtlasPath} now holds {sprites.Length} sprites");
        }

        private static void ConfigureImporter(AtlasJob job)
        {
            var importer = AssetImporter.GetAtPath(job.AtlasPath) as SpriteAtlasImporter;
            if (importer == null) return;

            var textureSettings = importer.textureSettings;
            textureSettings.filterMode = FilterMode.Bilinear;
            textureSettings.generateMipMaps = false;
            importer.textureSettings = textureSettings;

            // Padding and alpha dilation stop neighbouring sprites bleeding colour into each other. Tight packing stays
            // off so 9-slice sprites keep their full rectangle.
            var packingSettings = importer.packingSettings;
            packingSettings.padding = 4;
            packingSettings.enableAlphaDilation = true;
            packingSettings.enableRotation = false;
            packingSettings.enableTightPacking = false;
            importer.packingSettings = packingSettings;

            SetPlatformFormat(importer, "Android", job.AndroidFormat);
            SetPlatformFormat(importer, "iPhone", job.IosFormat);

            // The atlases are needed on every screen, so they ship inside the build.
            importer.includeInBuild = true;
            importer.SaveAndReimport();
        }

        private static void SetPlatformFormat(SpriteAtlasImporter importer, string platformName, TextureImporterFormat format)
        {
            var settings = new TextureImporterPlatformSettings
            {
                name = platformName,
                overridden = true,
                maxTextureSize = 2048,
                format = format
            };
            importer.SetPlatformSettings(settings);
        }
    }
}
