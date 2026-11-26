using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Tests.EditMode.Art
{
    // Guards the sprite atlases: they must exist, hold every sprite of their folder, and ship in the build compressed
    // for Android. Sprites outside an atlas break UI batches and waste texture memory (R5.7).
    public sealed class SpriteAtlasTests
    {
        private const string GemAtlas = "Assets/_Project/Art/Atlases/SPR_Atlas_Gems.spriteatlasv2";
        private const string GemFolder = "Assets/_Project/Art/Gems";
        private const string UiAtlas = "Assets/_Project/Art/Atlases/SPR_Atlas_UI.spriteatlasv2";
        private const string UiFolder = "Assets/_Project/UI";

        [Test]
        public void SpritePackerMode_IsNotDisabled()
        {
            // Disabled is the default: atlases would still import and look fine but never pack.
            Assert.That(EditorSettings.spritePackerMode, Is.Not.EqualTo(SpritePackerMode.Disabled));
        }

        [TestCase(GemAtlas, GemFolder)]
        [TestCase(UiAtlas, UiFolder)]
        public void Atlas_HoldsEverySpriteOfItsFolder(string atlasPath, string folder)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            Assert.That(atlas, Is.Not.Null, $"{atlasPath} is missing: build once so the generator creates it");

            var packed = atlas.GetPackables();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.That(packed.Contains(sprite), Is.True, $"{path} is not in {atlasPath}");
            }
        }

        [TestCase(GemAtlas)]
        [TestCase(UiAtlas)]
        public void Atlas_ShipsInTheBuildWithAstcOnAndroid(string atlasPath)
        {
            var importer = AssetImporter.GetAtPath(atlasPath) as SpriteAtlasImporter;
            Assert.That(importer, Is.Not.Null, atlasPath);
            Assert.That(importer.includeInBuild, Is.True, "the atlas must be included in the build");

            var android = importer.GetPlatformSettings("Android");
            Assert.That(android.overridden, Is.True);
            Assert.That(android.format.ToString(), Does.StartWith("ASTC"), "Android atlases use ASTC compression (R5.7)");
        }

        [Test]
        public void UiAtlas_HoldsTheButtonTheStarAndTheSolidFill()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAtlas);
            var names = atlas.GetPackables().Select(p => p.name).ToArray();

            Assert.That(names, Does.Contain("SPR_UI_Button"));
            Assert.That(names, Does.Contain("SPR_UI_Star"));

            // Images with no sprite use Unity's default white texture, a different texture from the atlas, which
            // splits the batch. A solid sprite in the atlas keeps backgrounds and dims in the same batch.
            Assert.That(names, Does.Contain("SPR_UI_Solid"));
        }

        [Test]
        public void ButtonSprite_HasANineSliceBorder()
        {
            // Without a border the button would stretch its corners instead of keeping them round.
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/SPR_UI_Button.png");

            Assert.That(sprite.border, Is.Not.EqualTo(Vector4.zero));
        }
    }
}
