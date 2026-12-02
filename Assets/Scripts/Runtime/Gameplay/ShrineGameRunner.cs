using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public enum Shell { Title, Playing, Paused, Ended }
    public sealed partial class ShrineGameRunner : MonoBehaviour
    {
        public CombatSimulation Sim {get; private set;}
        public StageProgression Stage {get; private set;}
        public Shell State {get; private set;}
        public Charm[] Choices {get; private set;}
        public Transform Hero => mover.transform;
        public YokaiRigBuilder Locked => locked;
        public YokaiRigBuilder Boss => enemies.Find(e=>e.Brain.Kind==Yokai.Avatar);
        public event System.Action<Vector3,float> DamageShown;
        public string Objective {get; private set;}
        public ProceduralSynthAudio Audio {get; private set;}
        public KaguraCameraDirector Director {get; private set;}
        readonly List<YokaiRigBuilder> enemies=new List<YokaiRigBuilder>();
        AttackTokenCoordinator tokens=new AttackTokenCoordinator();
        CharacterController mover;
        MikoRigBuilder rig;
        YokaiRigBuilder locked, finishTarget;
        PooledVfxManager vfx;
        SlashRibbonRenderer trail;
        GameShellUI ui;
        ShrineRites rites;
        SpiritAfterimages echoes;
        Vector3 heading, dodge, homing, dodgeOrigin;
        bool guard, waveLive, switching;
        float held=-1, petals;
        public void Build()
        {
            Director=gameObject.AddComponent<KaguraCameraDirector>(); Director.Build();
            Audio=gameObject.AddComponent<ProceduralSynthAudio>(); vfx=gameObject.AddComponent<PooledVfxManager>();
            var actor=Group(transform,"Kajiro Hine",Vector3.zero).gameObject; actor.layer=2;
            mover=actor.AddComponent<CharacterController>(); mover.center=Vector3.up*.9f; mover.height=1.8f; mover.radius=.32f;
            rig=actor.AddComponent<MikoRigBuilder>(); rig.Build(); echoes=gameObject.AddComponent<SpiritAfterimages>();echoes.Build(rig.Body);
            trail=Group(transform,"Slash",Vector3.zero).gameObject.AddComponent<SlashRibbonRenderer>(); trail.Build();
            rites=gameObject.AddComponent<ShrineRites>(); rites.Build();
            ui=gameObject.AddComponent<GameShellUI>(); ResetRun(); ui.Build(this); Change(Shell.Title);
        }
        void ResetRun()
        {
            foreach(var enemy in enemies) Destroy(enemy.gameObject); enemies.Clear();
            foreach(var remnant in GetComponentsInChildren<PurificationFade>())Destroy(remnant.gameObject);
            ClearShots(); tactics.Clear(); tokens=new AttackTokenCoordinator(); locked=null; finishTarget=null;
            rites.ResetGrounds(); Stage=new StageProgression(); Sim=new CombatSimulation(); Sim.Started+=StartMove; Sim.Pulse+=Strike;
            Choices=null; waveLive=false; held=-1; guard=false; echoes.Tick(1,false);
            Teleport(new Vector3(0,.05f,1)); Hero.rotation=Quaternion.identity; Director.Yaw=0;
            Objective="沿千本鸟居参道前行";
        }
        void Teleport(Vector3 p){mover.enabled=false;Hero.position=p;mover.enabled=true;}
        public void Begin(){ResetRun(); Change(Shell.Playing);}
        public void Change(Shell state)
        {
            if(state==Shell.Title)
            {
                if(State!=Shell.Title)ResetRun();
                Teleport(new Vector3(0,.05f,16));
            }
            rig.Showcase = state == Shell.Title;
            State=state; bool active=state==Shell.Playing && Choices==null;
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None; Cursor.visible=!active; held=-1;
            ui.Refresh();
        }
        public void Choose(int index)
        {
            if(Choices==null || index<0 || index>=Choices.Length) return;
            Sim.Bless(Choices[index]); Choices=null; Stage.Choose();
            Objective=Stage.Area==CrimsonKagura.Stage.Court?"接近第一座镇社石":"穿过庭院，前往本殿祭坛";
            Change(Shell.Playing);
        }
        void Update()
        {
            float raw=Mathf.Min(Time.unscaledDeltaTime,.08f);
            var k=Keyboard.current; var m=Mouse.current; var pad=Gamepad.current;
            if(k?.escapeKey.wasPressedThisFrame==true || k?.hKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true)
            {
                if(State==Shell.Paused) Change(Shell.Playing);
                else if(State==Shell.Playing && Choices==null) Change(Shell.Paused);
            }
            bool play=State==Shell.Playing && Choices==null;
            Vector2 look=play?(m?.delta.ReadValue()??Vector2.zero)*.09f+(pad?.rightStick.ReadValue()??Vector2.zero)*raw*130:Vector2.zero;
            Director.Frame(Hero.position,locked?locked.transform:null,look,State==Shell.Title,raw);
            var boss=Boss;
            Audio.Tick(raw,enemies.Count>0,boss && boss.Brain.Enraged,State==Shell.Paused);
            if(!play){if(State==Shell.Title)rig.Animate(raw,0,Sim);return;}
            ReadControls(k,m,pad,raw);
            finishTarget=Nearest(4,true);
            Sim.Tick(raw,finishTarget);
            float dt=Sim.PlayerDt;
            Vector3 velocity=heading*(locked?5.4f:6.8f);
            if(Sim.Action==Move.Dodge && Sim.Age<=.2f) velocity=dodge*22.5f;
            else if(Sim.Action==Move.Light && Sim.Age<Sim.Data.Startup) velocity=homing;
            else if(Sim.Action!=Move.Idle) velocity*=.3f;
            mover.Move((velocity+Vector3.down*3)*dt);
            if(Hero.position.y < -2) Teleport(new Vector3(0,.05f,Mathf.Clamp(Hero.position.z,0,126)));
            Vector3 face=locked?locked.transform.position-Hero.position:heading;face.y=0;
            if(face.sqrMagnitude>.01f && Sim.Action==Move.Idle) Hero.rotation=Quaternion.RotateTowards(Hero.rotation,Quaternion.LookRotation(face),dt*802);
            rig.Animate(dt,heading.magnitude,Sim);
            echoes.Tick(raw,Sim.Witch>0 && velocity.sqrMagnitude>1);
            if(dt>0) trail.Sample(rig.Hand.position,rig.Tip.position,Sim.Action==Move.Light && Sim.Active);
            rites.Vision(raw,Sim.Witch>0); rites.Tick(Sim.WorldDt); TickFoes(Sim.WorldDt,raw); TickShots(dt,Sim.WorldDt);
            if((petals-=dt)<=0)
            {
                petals=Sim.Witch>0?.09f:.65f;
                if(Sim.Witch>0)vfx.Burst(Hero.position+Vector3.up,Palette.SpiritCyan,4);
                else vfx.ScatterPetals(Hero.position+Vector3.up*3+Hero.forward*3,
                    boss && boss.Brain.Enraged?Palette.KaguraGold:Palette.KosodeIvory,4);
            }
            if(Sim.Hp<=0){Change(Shell.Ended);return;}
            Campaign();
        }
        void ReadControls(Keyboard k,Mouse m,Gamepad p,float dt)
        {
            Vector2 move=p?.leftStick.ReadValue()??Vector2.zero;
            if(k!=null) move+=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            move=Vector2.ClampMagnitude(move,1); heading=Quaternion.Euler(0,Director.Yaw,0)*new Vector3(move.x,0,move.y);
            if(k?.tabKey.wasPressedThisFrame==true||m?.middleButton.wasPressedThisFrame==true||p?.rightStickButton.wasPressedThisFrame==true)
                locked=locked?null:Nearest(20);
            if(locked && Vector3.Distance(locked.transform.position,Hero.position)>20) locked=null;
            bool execute=k?.eKey.wasPressedThisFrame==true || p?.rightShoulder.wasPressedThisFrame==true;
            float stick=p?.rightStick.x.ReadValue()??0;
            if(locked && (k?.qKey.wasPressedThisFrame==true || (execute&&!Nearest(4,true)) || (!switching&&Mathf.Abs(stick)>.8f)))
            {
                var nearby=enemies.FindAll(e=>Vector3.Distance(e.transform.position,Hero.position)<=20);
                if(nearby.Count>0) locked=nearby[(nearby.IndexOf(locked)+(stick<0||k?.qKey.wasPressedThisFrame==true?-1:1)+nearby.Count)%nearby.Count];
            }
            switching=Mathf.Abs(stick)>.8f;
            if(m?.leftButton.wasPressedThisFrame==true||p?.buttonWest.wasPressedThisFrame==true) Sim.Press(Move.Light);
            if(m?.rightButton.wasPressedThisFrame==true||p?.buttonNorth.wasPressedThisFrame==true) held=0;
            if(held>=0)
            {
                held+=dt; bool released=m?.rightButton.wasReleasedThisFrame==true||p?.buttonNorth.wasReleasedThisFrame==true;
                if(held>=.45f || released){Sim.Press(held>=.45f?Move.Charged:Move.Ofuda);held=-1;}
            }
            if(k?.leftShiftKey.wasPressedThisFrame==true||k?.spaceKey.wasPressedThisFrame==true||p?.buttonEast.wasPressedThisFrame==true) Sim.Press(Move.Dodge);
            guard=k?.fKey.isPressed==true||p?.leftShoulder.isPressed==true;
            if(k?.fKey.wasPressedThisFrame==true||p?.leftShoulder.wasPressedThisFrame==true) Sim.Press(Move.Parry);
            if(execute && Nearest(4,true)) Sim.Press(Move.Finish);
            if(k?.rKey.wasPressedThisFrame==true || (p!=null && p.leftTrigger.isPressed && p.rightTrigger.isPressed && (p.leftTrigger.wasPressedThisFrame||p.rightTrigger.wasPressedThisFrame))) Sim.Press(Move.Ultimate);
        }
        YokaiRigBuilder Nearest(float radius,bool broken=false,bool cone=false)
        {
            YokaiRigBuilder best=null; float score=float.PositiveInfinity;
            foreach(var e in enemies)
            {
                Vector3 delta=e.transform.position-Hero.position;float dist=delta.magnitude;
                if(dist>radius || e.Brain.Hp<=0 || (broken && e.Brain.Broken<=0) || (cone && Vector3.Angle(Hero.forward,delta)>45))continue;
                float value=dist+.04f*Vector3.Angle(Director.Output.transform.forward,delta);
                if(value<score){score=value;best=e;}
            }
            return best;
        }
        void StartMove(Move move)
        {
            if(move==Move.Dodge){dodgeOrigin=Hero.position;dodge=heading.sqrMagnitude>.01f?heading.normalized:Hero.forward;}
            if(move==Move.Light)
            {
                var target=locked?locked:Nearest(3.8f,false,true); homing=Vector3.zero;
                if(target)
                {
                    var delta=target.transform.position-Hero.position;delta.y=0;
                    if(delta.sqrMagnitude>.01f) Hero.forward=delta.normalized;
                    if(delta.magnitude<=3.8f) homing=Hero.forward*Mathf.Clamp(delta.magnitude-1.4f,0,Sim.Combo==3?1.8f:1.2f)/Sim.Data.Startup;
                }
            }
            if(move==Move.Parry)vfx.Burst(Hero.position+Vector3.up,Palette.KaguraGold,10);
            if(move==Move.Finish && finishTarget) Teleport(finishTarget.transform.position-finishTarget.transform.forward);
            if(move==Move.Ultimate){ClearShots();rites.Field(Hero.position,8.5f,1.5f,true);}
            Audio.Play(move==Move.Light?Cue.Swing:move==Move.Parry?Cue.Bell:Cue.Paper);
        }
        void Strike(Move move,int pulse)
        {
            var data=Sim.Data;
            if(move==Move.Ofuda||move==Move.Charged){LaunchCards(locked?locked:Nearest(20),move==Move.Charged?5:Sim.FreeOfuda?1:2,data);return;}
            if(move!=Move.Light&&move!=Move.Finish&&move!=Move.Ultimate)return;
            bool heavy=move==Move.Light&&Sim.Combo==3, storm=heavy&&Sim.Charms.Has(Charm.Storm);
            if(move==Move.Ultimate)vfx.Burst(Hero.position+Vector3.up,Palette.KaguraGold,48);
            foreach(var e in enemies)
            {
                if(move==Move.Finish && e!=finishTarget)continue;
                if(!CombatSimulation.InArc(Hero.forward,e.transform.position-Hero.position,data.Radius*(storm?1.35f:1),data.Angle))continue;
                bool crit=storm&&(e.Brain.Broken>0||e.Brain.Seals>0);
                Deal(e,data.Damage*(crit?1.5f:1),data.Posture,move==Move.Ultimate && pulse>0?0:data.Freeze,false,heavy);
                if(heavy) Shift(e,Hero.forward*2.5f);
                if(data.Spirit>0) Sim.Gain((float)data.Spirit/data.Hits);
                if(move==Move.Finish)
                {e.Brain.Posture=e.Brain.Broken=0;Sim.Score.Finishes++;Sim.Hp=Mathf.Min(Sim.MaxHp,Sim.Hp+(Sim.Charms.Has(Charm.Blossom)?35:20));}
            }
        }
        void Deal(YokaiRigBuilder e,float damage,float posture,float freeze,bool seal=false,bool heavy=false)
        {
            if(!e||e.Brain.Hp<=0||e.Brain.Transition>0)return;
            bool burst=e.Brain.Hurt(damage,posture,seal,heavy);
            DamageShown?.Invoke(e.transform.position+Vector3.up*1.8f,damage+(burst?45:0));e.Flash=.07f;Sim.Score.Hit();
            Sim.Freeze=Mathf.Max(Sim.Freeze,freeze);Director.Shake(burst?.85f:freeze*5);
            vfx.Burst(e.transform.position+Vector3.up,burst?Palette.KaguraGold:Palette.SpiritCyan,burst?48:14);Audio.Play(burst?Cue.Thunder:Cue.Hit);
            if(burst)
            {
                Interrupt(e,.7f);
                if(Sim.Charms.Has(Charm.Thunder))foreach(var other in enemies)
                    if(other!=e&&Vector3.Distance(other.transform.position,e.transform.position)<=5)other.Brain.Hurt(27,24);
            }
        }
        void Campaign()
        {
            if(waveLive && enemies.Count==0)
            {
                waveLive=false;
                if(Stage.Area==CrimsonKagura.Stage.Path && Stage.Wave==1)rites.Purify(-1);
                if(Stage.Area==CrimsonKagura.Stage.Court)rites.Purify(Stage.Wave);
                Stage.ClearWave();
                if(Stage.Area==CrimsonKagura.Stage.Cleared){rites.Dawn();vfx.Burst(Hero.position+Vector3.up,Palette.KosodeIvory,100);Change(Shell.Ended);return;}
                if(Stage.Area==CrimsonKagura.Stage.PathBlessing||Stage.Area==CrimsonKagura.Stage.CourtBlessing)
                {
                    bool court=Stage.Area==CrimsonKagura.Stage.CourtBlessing;
                    Sim.Hp=court?Sim.MaxHp:Mathf.Min(Sim.MaxHp,Sim.Hp+.3f*Sim.MaxHp);
                    if(court)Sim.Stamina=Sim.Spirit=100;
                    rites.ClearField(); Choices=Sim.Charms.Draw(new System.Random());Change(Shell.Playing);return;
                }
            }
            if(waveLive)return;
            Vector3 center;
            if(Stage.Area==CrimsonKagura.Stage.Path)
            {
                center=new Vector3(0,0,Stage.Wave==0?21:30);Objective="净化参道   ·   "+(Stage.Wave+1)+" / 2";
                if(Hero.position.z<(Stage.Wave==0 ? 11 : 21))return;
                for(int i=0;i<(Stage.Wave==0?3:4);i++)Spawn(Stage.Wave==1&&i<2?Yokai.Soldier:Yokai.Wisp,center+new Vector3((i-1)*2,0,i%2*2));
            }
            else if(Stage.Area==CrimsonKagura.Stage.Court)
            {
                center=ShrineEnvironmentBuilder.Stone(Stage.Wave); Objective="接近镇社石   ·   "+(Stage.Wave+1)+" / 3";
                if(Vector3.Distance(center,Hero.position)>5)return;
                Spawn(Yokai.Wisp,center+Vector3.right*4);Spawn(Yokai.Soldier,center+Vector3.forward*4);
                Spawn(Stage.Wave==2?Yokai.Ronin:Yokai.Soldier,center-Vector3.right*4);
            }
            else
            {
                if(Hero.position.z<91)return;Spawn(Yokai.Avatar,new Vector3(0,0,113));Objective="祓除祟神 · 八岐绯怨";
            }
            waveLive=true;
        }
    }
}
