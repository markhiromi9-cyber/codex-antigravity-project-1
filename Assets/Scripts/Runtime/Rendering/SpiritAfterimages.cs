using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    // Capture the posed mesh transforms into a fixed ring. No new objects on a dodge.
    public sealed class SpiritAfterimages : MonoBehaviour
    {
        const int Frames=4;
        struct EchoPose
        {
            public Transform source, copy;
        }
        readonly EchoPose[][] poses = new EchoPose[Frames][];
        SkinnedMeshRenderer[] sources;
        SkinnedMeshRenderer[,] skinCopies;
        readonly GameObject[] ghosts=new GameObject[Frames];
        readonly float[] life=new float[Frames];
        int next;
        float interval;
        public void Build(Transform dancer)
        {
            var source=dancer.GetComponentsInChildren<MeshFilter>();
            sources=dancer.GetComponentsInChildren<SkinnedMeshRenderer>();
            skinCopies=new SkinnedMeshRenderer[Frames,sources.Length];
            for(int frame=0;frame<Frames;frame++)
            {
                ghosts[frame]=MaterialLibrary.Group(transform,"Afterimage",Vector3.zero).gameObject;
                var transforms=new Dictionary<Transform,Transform>();
                Transform CopyPose(Transform original)
                {
                    if(transforms.TryGetValue(original,out var existing))return existing;
                    var copy=MaterialLibrary.Group(ghosts[frame].transform,original.name,Vector3.zero);
                    transforms.Add(original,copy);
                    return copy;
                }
                var tint=MaterialLibrary.Toon(frame%2==0?Palette.SpiritCyan:Palette.DangerCrimson,.85f);
                for(int i=0;i<source.Length;i++)
                {
                    var t=CopyPose(source[i].transform);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=source[i].sharedMesh;
                    var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=tint;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
                // Each afterimage keeps a frozen set of joint transforms. The GPU
                // reuses the imported weights and mesh without baking on the combat thread.
                for(int index=0;index<sources.Length;index++)
                {
                    var skin=sources[index];
                    var echo=CopyPose(skin.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                    skinCopies[frame,index]=echo;
                    var bones=skin.bones;
                    for(int b=0;b<bones.Length;b++)bones[b]=CopyPose(bones[b]);
                    echo.sharedMesh=skin.sharedMesh;
                    echo.bones=bones;
                    echo.rootBone=CopyPose(skin.rootBone);
                    echo.localBounds=skin.localBounds;
                    echo.quality=skin.quality;
                    echo.shadowCastingMode=ShadowCastingMode.Off;
                    echo.sharedMaterial=tint;
                }
                var pose=new List<EchoPose>(transforms.Count);
                foreach(var pair in transforms)pose.Add(new EchoPose{source=pair.Key,copy=pair.Value});
                poses[frame]=pose.ToArray();
                ghosts[frame].SetActive(false);
            }
        }
        public void Tick(float dt,bool emit)
        {
            for(int i=0;i<Frames;i++)if(ghosts[i].activeSelf && (life[i]-=dt)<=0)ghosts[i].SetActive(false);
            interval-=dt;
            if(!emit || interval>0)return;
            interval=.09f;int frame=next++%Frames;
            ghosts[frame].SetActive(true);life[frame]=.19f;
            foreach(var pose in poses[frame])
            {
                pose.copy.SetPositionAndRotation(pose.source.position,pose.source.rotation);
                pose.copy.localScale=pose.source.lossyScale;
            }
            for(int i=0;i<sources.Length;i++)
                for(int b=0;b<sources[i].sharedMesh.blendShapeCount;b++)
                    skinCopies[frame,i].SetBlendShapeWeight(b,sources[i].GetBlendShapeWeight(b));
        }
    }
}
