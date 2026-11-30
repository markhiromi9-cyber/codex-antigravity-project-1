using UnityEngine;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class YokaiRigBuilder : MonoBehaviour
    {
        public EnemyBrain Brain;
        public Transform Model, Warning, Ornaments;
        public Renderer Chest;
        Transform sword;
        readonly Transform[] legs=new Transform[2];
        Vector3 lastPosition;
        float gait;
        public float Flash;
        Transform[] seals=new Transform[5];
        public void Build(Yokai kind)
        {
            block=new MaterialPropertyBlock(); Brain=new EnemyBrain(kind);
            Model=Group(transform,"Apparition",Vector3.zero);
            bool wisp=kind==Yokai.Wisp, boss=kind==Yokai.Avatar;
            float scale=boss?1.85f:kind==Yokai.Ronin?1.3f:1;
            Model.localScale=Vector3.one*scale;
            Chest=Part(Model,"Core",wisp?PrimitiveType.Sphere:PrimitiveType.Capsule,Vector3.up,new Vector3(.8f,wisp?.7f:.75f,.62f),
                wisp||boss?Palette.MiasmaViolet:Palette.ShrineStone,wisp?.65f:0).GetComponent<Renderer>();
            Part(Model,"Mask",PrimitiveType.Sphere,new Vector3(0,wisp?1.1f:1.78f,.18f),Vector3.one*.52f,kind==Yokai.Ronin?Palette.DangerCrimson:Palette.KosodeIvory);
            if(!wisp)
            {
                Part(Model,"Hat",PrimitiveType.Cylinder,new Vector3(0,2,0),new Vector3(.94f,.07f,.94f),Palette.SacredTimber);
                sword=Part(Model,"Blade",PrimitiveType.Cube,new Vector3(.56f,1,.55f),new Vector3(.12f,.16f,1.55f),Palette.MiasmaViolet,.65f);
                Part(Model,"Banner",PrimitiveType.Cube,new Vector3(-.35f,1.8f,-.42f),new Vector3(.45f,1.25f,.06f),Palette.ToriiVermilion);
                for(int i=0;i<2;i++)
                {
                    int side=i==0?-1:1;
                    legs[i]=Group(Model,"Greave pivot",new Vector3(side*.24f,.69f,0));
                    Part(legs[i],"Armoured greave",PrimitiveType.Capsule,Vector3.down*.3f,new Vector3(.27f,.29f,.31f),Palette.MoonShadow);
                    Part(Model,"Sode",PrimitiveType.Cube,new Vector3(side*.48f,1.37f,0),new Vector3(.34f,.27f,.55f),Palette.SacredTimber).localRotation=Quaternion.Euler(0,0,side*20);
                }
                if(kind!=Yokai.Soldier) for(int s=-1;s<=1;s+=2)
                    Part(Model,"Horn",PrimitiveType.Capsule,new Vector3(s*.28f,2.13f,0),new Vector3(.12f,.25f,.13f),Palette.KaguraGold).localRotation=Quaternion.Euler(0,0,-s*23);
            }
            Ornaments=Group(Model,"Orbit",Vector3.up*1.4f);
            if(wisp||boss) for(int i=0;i<(boss?8:3);i++)
                Part(Ornaments,"Magatama",PrimitiveType.Sphere,Quaternion.Euler(0,i*(boss?45:120),0)*Vector3.forward*.83f, new Vector3(.17f,.3f,.16f),Palette.KaguraGold,1);
            for(int i=0;i<5;i++) seals[i]=Part(Ornaments,"Ofuda",PrimitiveType.Cube,Quaternion.Euler(0,i*72,0)*Vector3.forward*.63f,new Vector3(.18f,.34f,.05f),Palette.SpiritCyan,1);
            Warning=Group(transform,"Telegraph",Vector3.up*(2.4f*scale));
            for(int i=0;i<2;i++) Part(Warning,"Star",PrimitiveType.Cube,Vector3.zero,new Vector3(.14f,.85f,.12f),Palette.KaguraGold,2).localRotation=Quaternion.Euler(0,0,90*i);
            Warning.gameObject.SetActive(false);
        }
        MaterialPropertyBlock block;
        float phase;
        public void Animate(float dt,float raw,float windup)
        {
            float speed=dt>0?Mathf.Clamp01((transform.position-lastPosition).magnitude/(4*dt)):0;
            lastPosition=transform.position;gait=Mathf.MoveTowards(gait,speed,4*dt);
            for(int i=0;i<legs.Length;i++)if(legs[i])legs[i].localRotation=Quaternion.Euler(Mathf.Sin(phase*15.7f+i*Mathf.PI)*gait*28,0,0);
            if(sword)sword.localRotation=Quaternion.Euler(-75*windup,55*windup,0);
            phase+=dt; Flash=Mathf.Max(0,Flash-raw);
            Model.localPosition=Vector3.up*(.05f*Mathf.Sin(phase*3.77f)+windup*.32f);
            Model.localRotation=Quaternion.Euler(-20*windup,0,Mathf.Sin(phase*4)*3);
            Ornaments.Rotate(0,90*dt,0);
            for(int i=0;i<5;i++) seals[i].gameObject.SetActive(i<Brain.Seals);
            block.SetColor("_EmissionColor",Flash>0?Palette.KosodeIvory*3:Chest.sharedMaterial.GetColor("_EmissionColor"));
            Chest.SetPropertyBlock(block);
        }
    }
}
