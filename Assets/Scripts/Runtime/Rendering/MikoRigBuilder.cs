using UnityEngine;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class MikoRigBuilder : MonoBehaviour
    {
        public Transform Body, Hand, Tip;
        readonly Transform[] limbs=new Transform[4];
        Transform mantle, tail;
        Renderer[] surfaces;
        MaterialPropertyBlock flash;
        float flashLeft;
        float phase, gait, lag, previousYaw;
        public void Build()
        {
            Body=Group(transform,"Dancer",Vector3.zero);
            var model = CharacterModel.Load("StarMaiden");
            model.Attach(Body, "Bodice", Vector3.zero);
            model.Attach(Body, "Face", Vector3.zero);
            model.Attach(Body, "Portrait", Vector3.zero);
            mantle = model.Attach(Body, "Mantle", Vector3.zero);
            tail = model.Attach(Body, "Tail", Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                bool arm = i < 2;
                float side = i % 2 == 0 ? -1 : 1;
                var origin = new Vector3(side * (arm ? .236f : .126f), arm ? 1.12f : .485f, 0);
                string piece = (arm ? "Sleeve" : "Boot") + (side < 0 ? "L" : "R");
                limbs[i] = model.Attach(Body, piece, origin);
            }
            Hand = model.Attach(limbs[1], "Wand", new Vector3(.048f, -.366f, .041f));
            Hand.localRotation = Quaternion.Euler(-18, 38, -8);
            Tip = Group(Hand, "Paper tip", new Vector3(0, -.12f, 1.13f));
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
            float fraction = sim.Action == Move.Light ? Mathf.Clamp01(sim.Age/(sim.Data.Startup+sim.Data.Active)) : 0;
            switch (sim.Combo)
            {
                case 1: limbs[1].Rotate(0, -145*swing, -12*swing); break;
                case 2: Body.Rotate(0, 360*fraction, 0); break;
                case 3:
                    Body.localPosition += Vector3.up * .16f*swing;
                    limbs[1].Rotate(-115*swing, -42*swing, 0);
                    break;
            }
            mantle.localRotation = Quaternion.Euler(lag*.07f, Mathf.Sin(phase*3)*2, 0);
            tail.localRotation = Quaternion.Euler(0, Mathf.Sin(phase*3.3f)*9+lag*.16f, 0);
        }
    }
}
