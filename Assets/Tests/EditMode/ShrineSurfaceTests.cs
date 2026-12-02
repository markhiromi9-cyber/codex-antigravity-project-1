using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CrimsonKagura.Tests
{
    public class ShrineSurfaceTests
    {
        [TestCase("Pilgrim flagstones", "Slate")]
        [TestCase("Tile", "Kawara")]
        [TestCase("Timber", "Lacquer")]
        [TestCase("Brocade", "BrocadeWeave")]
        [TestCase("Bark", "CherryBark")]
        public void PaintedSurfacesUseMatchingLinearSlopeHeightAndRoughness(string finish, string map)
        {
            var material = ShrineArt.Surface(finish);
            var relief = Resources.Load<Texture2D>("PaintedShrine/" + map + "Relief");
            Assert.IsNotNull(relief, map);
            Assert.AreSame(relief, material.GetTexture("_SurfaceRelief"));
            Assert.AreSame(Resources.Load<Texture2D>("PaintedShrine/" + map), material.GetTexture("_Surface"));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(relief));
            Assert.IsFalse(importer.sRGBTexture);
            Assert.IsFalse(importer.alphaIsTransparency);
            Assert.Greater(relief.mipmapCount, 1);
        }

        [TestCase("Pilgrim flagstones", "RainGate")]
        [TestCase("Court slate", "RainCourt")]
        [TestCase("Altar stone", "RainAltar")]
        public void RainPuddlesUseTheLocalHdrCapture(string finish, string name)
        {
            var material = ShrineArt.Surface(finish);
            var capture = Resources.Load<Texture2D>("PaintedShrine/" + name);
            Assert.IsNotNull(capture, name);
            Assert.AreSame(capture, material.GetTexture("_RainReflection"));
            Assert.That(material.GetFloat("_LaidStone"), Is.EqualTo(1));
            Assert.AreEqual(2 * capture.height, capture.width);
            Assert.Greater(capture.mipmapCount, 1);
            Assert.That(AssetDatabase.GetAssetPath(capture), Does.EndWith(".exr"));
        }
    }
}
