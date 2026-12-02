using UnityEngine;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class YokaiRigBuilder : MonoBehaviour
    {
        public EnemyBrain Brain;
        public Transform Model, Warning, Ornaments;
        public Renderer Chest;
        MeshRenderer engravedWarning;
        Transform sword;
        TrailRenderer bladeTrail;
        float swingLeft;
        public void Swing(){swingLeft=.18f;if(bladeTrail){bladeTrail.Clear();bladeTrail.emitting=true;}}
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
            var sculpture = CharacterModel.Load(kind.ToString());
            Chest = sculpture.Attach(Model, "Trunk", Vector3.zero).GetComponent<Renderer>();
            if (!wisp)
            {
                sculpture.Attach(Model, "Mantling", Vector3.zero);
                sword = sculpture.Attach(Model, "Sword", new Vector3(.413f, .93f, .12f));
                var edge=Group(sword,"Lacquer trail",Vector3.forward*1.12f);
                bladeTrail=edge.gameObject.AddComponent<TrailRenderer>();
                bladeTrail.sharedMaterial=Resources.Load<Material>("SpiritParticles");
                bladeTrail.time=.16f;bladeTrail.startWidth=.16f;bladeTrail.endWidth=.012f;
                bladeTrail.startColor=Palette.KaguraGold;bladeTrail.endColor=new Color(1,.6f,.25f,0);bladeTrail.emitting=false;
                legs[0] = sculpture.Attach(Model, "ShinL", new Vector3(-.176f, .60f, 0));
                legs[1] = sculpture.Attach(Model, "ShinR", new Vector3(.176f, .60f, 0));
            }
            Ornaments=Group(Model,"Orbit",Vector3.up*(boss?1.13f:1.4f));
            if(wisp || boss) sculpture.Attach(Ornaments, "Charms", Vector3.zero);
            for(int i=0;i<seals.Length;i++)
            {
                var rotation=Quaternion.Euler(0,i*72,0);
                seals[i]=OfudaPaper.Hang(Ornaments,rotation*Vector3.forward*.71f+Vector3.down*.39f);
                seals[i].localRotation=rotation*Quaternion.Euler(-11,0,9);
                seals[i].localScale=new Vector3(.43f,.35f,1);
            }
            if (!boss)
            {
                float height = wisp ? 1.66f : 2.1f*scale;
                var bars = Group(transform,"Yokai condition",Vector3.up*height);
                bars.gameObject.AddComponent<YokaiVitals>().Bind(Brain);
            }
            Warning=Group(transform,"Telegraph",Vector3.up*(boss ? 2.7f : 2.24f*scale));
            engravedWarning=YokaiSigil.Build(Warning);
            Warning.gameObject.SetActive(false);
        }
        public void ShowWarning(bool danger)
        {
            engravedWarning.sharedMaterial=YokaiSigil.Pigment(danger);
            Warning.gameObject.SetActive(true);
        }

        public PurificationFade Purify()
        {
            foreach(var seal in seals)seal.gameObject.SetActive(false);
            if(bladeTrail){bladeTrail.emitting=false;bladeTrail.Clear();}
            Warning.gameObject.SetActive(false);
            Model.SetParent(transform.parent,true);
            var fade=Model.gameObject.AddComponent<PurificationFade>();fade.Begin(Brain.Kind);
            return fade;
        }
        MaterialPropertyBlock block;
        float phase;
        public void Animate(float dt,float raw,float windup)
        {
            float speed=dt>0?Mathf.Clamp01((transform.position-lastPosition).magnitude/(4*dt)):0;
            lastPosition=transform.position;gait=Mathf.MoveTowards(gait,speed,4*dt);
            for(int i=0;i<legs.Length;i++)if(legs[i])legs[i].localRotation=Quaternion.Euler(Mathf.Sin(phase*15.7f+i*Mathf.PI)*gait*28,0,0);
            swingLeft=Mathf.Max(0,swingLeft-dt);
            if(sword)
            {
                float followThrough=Mathf.Sin(Mathf.PI*swingLeft/.18f);
                sword.localRotation=Quaternion.Euler(-75*windup,55*windup-95*followThrough,0);
                bladeTrail.emitting=swingLeft>0;
            }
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
