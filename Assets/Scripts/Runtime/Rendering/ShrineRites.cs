using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class ShrineRites : MonoBehaviour
    {
        Transform veil,moon;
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
            for(int i=0;i<3;i++)stones[i]=ward.transform.Find("Seal "+(i+1));
            veil=Group(transform,"Torii seal",new Vector3(0,0,44));
            for(int i=0;i<23;i++)Part(veil,"Ofuda ward",PrimitiveType.Cube,new Vector3(i-11,1.5f,0),new Vector3(.16f,3,.08f),Palette.MiasmaViolet,.6f);
            var barrier=veil.gameObject.AddComponent<BoxCollider>();barrier.center=Vector3.up*2;barrier.size=new Vector3(24,4,.4f);
            sigil=Group(transform,"Ritual field",Vector3.zero).gameObject.AddComponent<LineRenderer>();
            sigil.sharedMaterial=Resources.Load<Material>("SpiritParticles");sigil.useWorldSpace=false;sigil.loop=true;
            sigil.widthMultiplier=.12f;sigil.enabled=false;
        }
        public void ResetGrounds()
        {
            veil.gameObject.SetActive(true);moon.GetComponent<Renderer>().sharedMaterial=Toon(Palette.DangerCrimson,1.4f);
            foreach(var s in stones)s.GetComponent<Renderer>().sharedMaterial=Toon(Palette.MiasmaViolet,.45f);
            sigil.enabled=false;
        }
        public void Purify(int index)
        {
            if(index<0)veil.gameObject.SetActive(false);
            else stones[index].GetComponent<Renderer>().sharedMaterial=Toon(Palette.KaguraGold,1.5f);
        }
        public void Dawn(){moon.GetComponent<Renderer>().sharedMaterial=Toon(Palette.KosodeIvory,1.3f);}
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
