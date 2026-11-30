using UnityEngine;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class MikoRigBuilder : MonoBehaviour
    {
        public Transform Body, Hand, Tip;
        readonly Transform[] limbs=new Transform[4];
        Transform ribbon, paper;
        Renderer[] surfaces;
        MaterialPropertyBlock flash;
        float flashLeft;
        float phase, gait, lag, previousYaw;
        public void Build()
        {
            Body=Group(transform,"Dancer",Vector3.zero);
            Part(Body,"Kosode",PrimitiveType.Capsule,new Vector3(0,1.17f,0),new Vector3(.54f,.37f,.4f),Palette.KosodeIvory);
            Part(Body,"Hakama",PrimitiveType.Cylinder,new Vector3(0,.66f,0),new Vector3(.72f,.34f,.52f),Palette.ToriiVermilion);
            Part(Body,"Face",PrimitiveType.Sphere,new Vector3(0,1.75f,0),Vector3.one*.44f,Palette.KosodeIvory);
            Part(Body,"Hair",PrimitiveType.Sphere,new Vector3(0,1.84f,-.05f),new Vector3(.47f,.39f,.46f),Palette.MoonShadow);
            ribbon=Part(Body,"Hair ribbon",PrimitiveType.Cube,new Vector3(0,1.55f,-.24f),new Vector3(.18f,.55f,.09f),Palette.ToriiVermilion);
            for(int i=0;i<4;i++)
            {
                bool arm=i<2;
                limbs[i]=Group(Body,arm?"Sleeve pivot":"Foot pivot",new Vector3((i%2==0?-1:1)*(arm?.34f:.2f),arm?1.38f:.52f,0));
                Part(limbs[i],arm?"Bell sleeve":"Tabi",PrimitiveType.Cube,new Vector3(0,-.24f,0),
                    arm?new Vector3(.34f,.62f,.38f):new Vector3(.2f,.47f,.24f),Palette.KosodeIvory);
            }
            Hand=Group(limbs[1],"Gohei base",new Vector3(0,-.4f,.08f));
            Part(Hand,"Gohei",PrimitiveType.Cylinder,new Vector3(0,0,.62f),new Vector3(.055f,.65f,.055f),Palette.SacredTimber).localRotation=Quaternion.Euler(90,0,0);
            Tip=Group(Hand,"Gohei tip",Vector3.forward*1.35f);
            paper=Group(Tip,"Shide",Vector3.zero);
            for(int i=0;i<4;i++) Part(paper,"Fold",PrimitiveType.Cube,new Vector3(.09f*(i%2),-.12f*i,0),new Vector3(.22f,.18f,.04f),Palette.KosodeIvory);
        }
        public void HitFlash()
        {
            if(surfaces==null){surfaces=Body.GetComponentsInChildren<Renderer>();flash=new MaterialPropertyBlock();}
            flash.SetColor("_EmissionColor",Palette.KosodeIvory*2.5f);
            foreach(var surface in surfaces)surface.SetPropertyBlock(flash);
            flashLeft=.07f;
        }
        public void Animate(float dt,float speed,CombatSimulation sim)
        {
            if(flashLeft>0 && (flashLeft-=Time.unscaledDeltaTime)<=0)foreach(var surface in surfaces)surface.SetPropertyBlock(null);
            phase+=dt; gait=Mathf.MoveTowards(gait,speed,dt*4);
            float step=Mathf.Sin(phase*2*Mathf.PI*2.5f);
            float breath=Mathf.Sin(phase*2*Mathf.PI*.6f);
            Body.localScale=new Vector3(1,1+.02f*breath,1);
            Body.localPosition=Vector3.up*(.06f*Mathf.Abs(step)*gait);
            float yaw=transform.eulerAngles.y;
            Body.localRotation=Quaternion.Euler(gait*8,0,Mathf.Clamp(Mathf.DeltaAngle(previousYaw,yaw),-5,5));
            previousYaw=yaw;
            float swing=sim.Action==Move.Light ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(sim.Age/(sim.Data.Startup+sim.Data.Active))) : 0;
            for(int i=0;i<4;i++) limbs[i].localRotation=Quaternion.Euler((i==0||i==3?1:-1)*step*32*gait,i==1?swing*130-55*swing*swing:0,i==1?-50*swing:0);
            lag=Mathf.Lerp(lag,step*gait*20+swing*45,1-Mathf.Exp(-dt/.08f));
            ribbon.localRotation=paper.localRotation=Quaternion.Euler(lag+3*breath,0,0);
        }
    }
}
