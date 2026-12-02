using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrimsonKagura.Tests
{
    public class FestivalRenderingTests
    {
        [TestCase("Characters/StarSilk")]
        [TestCase("Characters/YokaiLacquer")]
        [TestCase("PaintedShrine/ShrinePigment")]
        [TestCase("PaintedShrine/CanopyInk")]
        public void ForwardMaterialsSupplyUrpNormals(string path)
        {
            var shader=Resources.Load<Shader>(path);
            Assert.IsNotNull(shader,path);Assert.IsTrue(shader.isSupported,path);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader),path);
            var tag=new ShaderTagId("LightMode");
            var passes=Enumerable.Range(0,shader.passCount).Select(i=>shader.FindPassTagValue(i,tag).name).ToArray();
            Assert.That(passes,Does.Contain("DepthNormalsOnly").Or.Contain("DepthNormals"));
            if(path.StartsWith("Characters/"))Assert.That(passes,Does.Contain("KaguraOutline"));
            Assert.IsTrue(passes.Contains("ShadowCaster",System.StringComparer.OrdinalIgnoreCase),shader.name);
        }

        [TestCase("Characters/StarNormal",true)]
        [TestCase("Characters/StarILM",false)]
        [TestCase("Characters/MaidenFaceSDF",false)]
        [TestCase("Characters/YokaiNormal",true)]
        [TestCase("Characters/YokaiFinish",false)]
        public void ReliefAndPackingRetainLinearChannels(string path,bool normal)
        {
            var image=Resources.Load<Texture2D>(path);
            Assert.IsNotNull(image,path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image));
            Assert.AreEqual(normal?TextureImporterType.NormalMap:TextureImporterType.Default,importer.textureType,path);
            Assert.IsFalse(importer.sRGBTexture,path);
        }

        [Test] public void PcRendererSchedulesOcclusionAndInkAndUsesTheFestivalGrade()
        {
            var pc=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            var ao=pc.rendererFeatures.Single(f=>f.name=="ScreenSpaceAmbientOcclusion");
            Assert.IsTrue(ao.isActive);
            var settings=new SerializedObject(ao);
            Assert.AreEqual(1,settings.FindProperty("m_Settings.Source").intValue);
            Assert.IsFalse(settings.FindProperty("m_Settings.AfterOpaque").boolValue);
            var outlines=pc.rendererFeatures.OfType<RenderObjects>().Single(f=>f.settings.filterSettings.PassNames.Contains("KaguraOutline"));
            Assert.IsTrue(outlines.isActive);
            Assert.AreEqual(RenderPassEvent.AfterRenderingOpaques,outlines.settings.Event);
            var profile=Resources.Load<FestivalLook>("FestivalLook").Profile;
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset"),profile);
            Assert.IsTrue(profile.TryGet<Tonemapping>(out var tone));
            Assert.AreEqual(TonemappingMode.ACES,tone.mode.value);
            Assert.IsTrue(profile.TryGet<SplitToning>(out _));
        }

        [Test] public void PurificationReleasesTheActorAndDrivesEveryLacqueredPart()
        {
            var root=new GameObject("Purification fixture");
            try
            {
                var actor=MaterialLibrary.Group(root.transform,"Guardian",Vector3.zero).gameObject.AddComponent<YokaiRigBuilder>();
                actor.Build(Yokai.Avatar);
                actor.ShowWarning(true);
                Assert.AreEqual("CrimsonKagura/FestivalSigil",actor.Warning.GetComponent<Renderer>().sharedMaterial.shader.name);
                var fade=actor.Purify();
                Assert.AreSame(root.transform,fade.transform.parent);
                Assert.IsFalse(actor.Warning.gameObject.activeSelf);
                fade.SetProgress(.48f);
                var block=new MaterialPropertyBlock();int count=0;
                foreach(var part in fade.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!part.sharedMaterial.HasProperty("_Dissolve"))continue;
                    part.GetPropertyBlock(block);Assert.That(block.GetFloat("_Dissolve"),Is.EqualTo(.48f).Within(.001f));
                    count++;
                }
                Assert.Greater(count,1);
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
