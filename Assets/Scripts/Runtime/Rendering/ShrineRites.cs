using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class ShrineRites : MonoBehaviour
    {
        Transform veil,moon;
        MaterialPropertyBlock moonPhase;
        Transform[] stones=new Transform[3];
        GameObject ward;
        LineRenderer sigil;
        float life;
        Vignette vignette;
        float vision;
        public void Build()
        {
            var volume=GameObject.Find("Moonlit atmosphere").GetComponent<Volume>();
            volume.profile.TryGet(out vignette);
            ward=GameObject.Find("Shrine grounds");moon=ward.transform.Find("Crimson moon");
            moonPhase=new MaterialPropertyBlock();
            for(int i=0;i<3;i++)stones[i]=ward.transform.Find("Seal "+(i+1));
            veil=Group(transform,"Torii seal",new Vector3(0,0,44));
            for(int side=-1;side<=1;side+=2)
            {
                Part(veil,"Ward pillar",PrimitiveType.Cylinder,new Vector3(side*11.65f,1.65f,0),new Vector3(.32f,1.65f,.32f),Palette.SacredTimber);
                Part(veil,"Gilt ferrule",PrimitiveType.Cylinder,new Vector3(side*11.65f,3.2f,0),new Vector3(.36f,.10f,.36f),Palette.KaguraGold);
            }
            for(int strand=0;strand<3;strand++)
            {
                var cord=Group(veil,"Braided shimenawa",Vector3.zero).gameObject.AddComponent<LineRenderer>();
                cord.useWorldSpace=false;cord.positionCount=193;cord.widthMultiplier=.063f;
                cord.sharedMaterial=Resources.Load<Material>("SpiritParticles");
                cord.startColor=cord.endColor=Color.Lerp(Palette.SacredTimber,Palette.KaguraGold,.36f+.16f*strand);
                for(int i=0;i<cord.positionCount;i++)
                {
                    float x=Mathf.Lerp(-11.65f,11.65f,i/192f);
                    float angle=x*7+strand*2*Mathf.PI/3;
                    cord.SetPosition(i,new Vector3(x,CordHeight(x)+.042f*Mathf.Sin(angle),.042f*Mathf.Cos(angle)));
                }
            }
            for(int i=-10;i<=10;i++)
            {
                float x=i*1.05f;
                var charm=OfudaPaper.Hang(veil,new Vector3(x,CordHeight(x)-.34f,0));
                charm.localScale=new Vector3(1,.68f,1);
                charm.localRotation=Quaternion.Euler(5,11*Mathf.Sin(i*2),7*Mathf.Sin(i*1.2f));
            }
            var barrier=veil.gameObject.AddComponent<BoxCollider>();barrier.center=Vector3.up*2;barrier.size=new Vector3(24,4,.4f);
            sigil=Group(transform,"Ritual field",Vector3.zero).gameObject.AddComponent<LineRenderer>();
            sigil.sharedMaterial=Resources.Load<Material>("SpiritParticles");sigil.useWorldSpace=false;sigil.loop=true;
            sigil.widthMultiplier=.12f;sigil.enabled=false;
        }
        static float CordHeight(float x) => 2.3f+.0065f*x*x;
        public void ResetGrounds()
        {
            veil.gameObject.SetActive(true);SetMoonPhase(0);
            foreach(var s in stones)s.GetComponent<Renderer>().sharedMaterial=ShrineArt.Surface("Dormant crystal");
            sigil.enabled=false;
        }
        public void Purify(int index)
        {
            if(index<0)veil.gameObject.SetActive(false);
            else stones[index].GetComponent<Renderer>().sharedMaterial=ShrineArt.Surface("Awakened crystal");
        }
        public void Eclipse() => SetMoonPhase(1);
        public void Dawn() => SetMoonPhase(2);
        void SetMoonPhase(int phase)
        {
            moonPhase.SetFloat("_Phase",phase);
            moon.GetComponent<Renderer>().SetPropertyBlock(moonPhase);
        }
        public void Field(Vector3 center,float radius,float duration,bool holy)
        {
            sigil.enabled=true;life=duration;sigil.transform.position=center+Vector3.up*.09f;
            sigil.startColor=sigil.endColor=holy?Palette.KaguraGold:Palette.DangerCrimson;
            int n=holy?8:72;sigil.positionCount=n;
            for(int i=0;i<n;i++)sigil.SetPosition(i,Quaternion.Euler(0,i*(holy?135:5),0)*Vector3.forward*radius);
        }
        public void Vision(float raw,bool witch)
        {
            vision=Mathf.MoveTowards(vision,witch?1:0,raw*5);
            if(vignette){vignette.color.Override(Color.Lerp(Palette.MoonShadow,Palette.SpiritCyan,vision*.7f));vignette.intensity.Override(.22f+.13f*vision);}
        }
        public void ClearField() => sigil.enabled=false;
        public void Tick(float dt)
        {
            if(!sigil.enabled)return;
            sigil.transform.Rotate(0,35*dt,0);if((life-=dt)<=0)sigil.enabled=false;
        }
    }
}
