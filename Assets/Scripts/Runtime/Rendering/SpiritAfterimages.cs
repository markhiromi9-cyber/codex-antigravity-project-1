using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    // Capture the posed mesh transforms into a fixed ring. No new objects on a dodge.
    public sealed class SpiritAfterimages : MonoBehaviour
    {
        const int Frames=4;
        MeshFilter[] source;
        Transform[,] parts;
        readonly GameObject[] ghosts=new GameObject[Frames];
        readonly float[] life=new float[Frames];
        int next;
        float interval;
        public void Build(Transform dancer)
        {
            source=dancer.GetComponentsInChildren<MeshFilter>();parts=new Transform[Frames,source.Length];
            for(int frame=0;frame<Frames;frame++)
            {
                ghosts[frame]=MaterialLibrary.Group(transform,"Afterimage",Vector3.zero).gameObject;
                var tint=MaterialLibrary.Toon(frame%2==0?Palette.SpiritCyan:Palette.DangerCrimson,.85f);
                for(int i=0;i<source.Length;i++)
                {
                    var t=MaterialLibrary.Group(ghosts[frame].transform,"Echo",Vector3.zero);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=source[i].sharedMesh;
                    var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=tint;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;parts[frame,i]=t;
                }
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
            for(int i=0;i<source.Length;i++)
            {
                var origin=source[i].transform;var echo=parts[frame,i];
                echo.SetPositionAndRotation(origin.position,origin.rotation);echo.localScale=origin.lossyScale*.97f;
            }
        }
    }
}
