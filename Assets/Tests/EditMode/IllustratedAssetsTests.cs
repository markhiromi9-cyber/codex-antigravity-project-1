using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura.Tests
{
    public class IllustratedAssetsTests
    {
        GameObject root;

        [SetUp] public void CreateRoot() => root = new GameObject("Illustration test");
        [TearDown] public void CleanUp() => Object.DestroyImmediate(root);

        [Test] public void BattleRigFindsThePaintedPiecesInTheImportedModel()
        {
            var rig = root.AddComponent<MikoRigBuilder>();
            rig.Build();
            Assert.That(rig.Tip.IsChildOf(rig.Hand), Is.True);
            Assert.That(root.GetComponentsInChildren<Collider>(), Is.Empty);
            bool hasFabric = false, hasFace = false;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var material = filter.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader), material.name);
                if (material.HasProperty("_Pattern"))
                {
                    Assert.IsTrue(filter.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0), filter.name);
                    Assert.AreSame(Resources.Load<Texture2D>("Characters/StarPattern"), material.GetTexture("_Pattern"));
                    hasFabric = true;
                }
                if (filter.name == "Face")
                {
                    Assert.AreSame(Resources.Load<Texture2D>("Characters/MaidenFace"), material.GetTexture("_FaceMap"));
                    hasFace = true;
                }
            }
            Assert.IsTrue(hasFabric && hasFace);
        }

        [TestCase("Gate")]
        [TestCase("Honden")]
        [TestCase("FloweringCherry")]
        public void ShrineModelsLoadThroughTheirRuntimePlacementPath(string asset)
        {
            var instance = ShrineArt.Place(root.transform, asset, Vector3.zero);
            var renderers = instance.GetComponentsInChildren<MeshRenderer>();
            Assert.IsNotEmpty(renderers);
            var opaquePaint = Resources.Load<Shader>("PaintedShrine/ShrinePigment");
            var cutoutPaint = Resources.Load<Shader>("PaintedShrine/CanopyInk");
            foreach (var renderer in renderers)
            {
                var material = renderer.sharedMaterial;
                Assert.IsTrue(material.shader == opaquePaint || material.shader == cutoutPaint, renderer.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader), material.shader.name);
                Assert.IsTrue(renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0);
            }
        }

        [TestCase(Yokai.Wisp)]
        [TestCase(Yokai.Soldier)]
        [TestCase(Yokai.Ronin)]
        [TestCase(Yokai.Avatar)]
        public void EnemyBodyUsesItsOwnPaintedMask(Yokai species)
        {
            var model = CharacterModel.Load(species.ToString());
            var body = model.Attach(root.transform, "Trunk", Vector3.zero);
            var material = body.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual(Resources.Load<Shader>("Characters/YokaiLacquer"), material.shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader), material.shader.name);
            Assert.AreEqual((int)species, material.GetFloat("_Kind"));
            Assert.AreSame(Resources.Load<Texture2D>("Characters/YokaiInk"), material.GetTexture("_Ink"));
        }
    }
}
