using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CrimsonKagura.Tests
{
    public class MaidenDeformationTests
    {
        GameObject root;
        MikoRigBuilder rig;

        [SetUp]
        public void BuildCharacter()
        {
            root = new GameObject("Deformation test");
            rig = root.AddComponent<MikoRigBuilder>();
            rig.Build();
        }

        [TearDown]
        public void DestroyCharacter() => Object.DestroyImmediate(root);

        [Test]
        public void ImportedSkinBendsAcrossTheKnee()
        {
            var skin = rig.Body.Find("Anatomy").GetComponent<SkinnedMeshRenderer>();
            Assert.AreEqual(14, skin.bones.Length);
            Assert.GreaterOrEqual(skin.sharedMesh.GetBlendShapeIndex("LiftR"),0);
            Assert.GreaterOrEqual(skin.sharedMesh.GetBlendShapeIndex("LiftL"),0);
            Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length);
            Assert.IsTrue(skin.bones.All(bone => bone == rig.Body || bone.IsChildOf(rig.Body)));
            var knee = skin.bones.Single(bone => bone.name == "BootR");
            var rest = new Mesh();
            var flex = new Mesh();
            try
            {
                skin.BakeMesh(rest);
                knee.localRotation *= Quaternion.Euler(72,0,0);
                skin.BakeMesh(flex);
                var a = rest.vertices;
                var b = flex.vertices;
                var upperLegStill = false;
                var kneeBlends = false;
                var ankleMoves = false;
                for (int i=0;i<a.Length;i++)
                {
                    if (a[i].x < .04f) continue;
                    float move = Vector3.Distance(a[i], b[i]);
                    if (a[i].y > .65f && a[i].y < .7f && move < .001f) upperLegStill = true;
                    if (Mathf.Abs(a[i].y-.515f) < .018f && move > .007f && move < .07f) kneeBlends = true;
                    if (a[i].y < .24f && move > .23f) ankleMoves = true;
                }
                Assert.IsTrue(upperLegStill && kneeBlends && ankleMoves,
                    "Raising the shin should blend around the kneecap while the upper leg stays planted.");
            }
            finally
            {
                Object.DestroyImmediate(rest);
                Object.DestroyImmediate(flex);
            }
        }

        [Test]
        public void SecondaryBonesDeformTheImportedFabricAndFaceEmotes()
        {
            var cloth = rig.Body.Find("WovenTrain").GetComponent<SkinnedMeshRenderer>();
            Assert.AreEqual(18, cloth.bones.Length);
            var simulation = new CombatSimulation();
            var face = rig.Body.Find("Head/Face").GetComponent<Renderer>();
            var paint = new MaterialPropertyBlock();
            float blink = 0;
            var tip = cloth.bones.Single(bone => bone.name == "MantleREnd");
            float movement = 0;
            for (int frame=0;frame<220;frame++)
            {
                rig.Animate(1f/60,1,simulation);
                face.GetPropertyBlock(paint);
                blink = Mathf.Max(blink,paint.GetFloat("_Blink"));
                movement = Mathf.Max(movement,Quaternion.Angle(tip.localRotation,Quaternion.identity));
            }
            Assert.Greater(movement,.8f);
            Assert.Greater(blink,.8f);
            rig.HitFlash();
            rig.Animate(1f/60,0,simulation);
            face.GetPropertyBlock(paint);
            Assert.Less(paint.GetFloat("_Expression"),-.5f);
        }

        [Test]
        public void DodgeAfterimageUsesFrozenBonesAndTheOriginalMesh()
        {
            var echoes = root.AddComponent<SpiritAfterimages>();
            echoes.Build(rig.Body);
            echoes.Tick(.02f,true);
            var body = rig.Body.Find("Anatomy").GetComponent<SkinnedMeshRenderer>();
            var snapshot = root.GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(mesh => mesh != body && mesh.sharedMesh == body.sharedMesh);
            Assert.AreEqual(body.bones.Length, snapshot.bones.Length);
            Assert.AreNotSame(body.bones[1], snapshot.bones[1]);
            var frozen = snapshot.bones[1].rotation;
            body.bones[1].Rotate(0,40,0);
            Assert.Less(Quaternion.Angle(frozen,snapshot.bones[1].rotation),.001f);
        }
    }
}
