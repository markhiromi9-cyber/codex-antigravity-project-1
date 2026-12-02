using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed partial class ShrineGameRunner
    {
        public YokaiRigBuilder DangerTarget => enemies.Find(e => tactics[e].Casting && Dangerous(tactics[e].Pattern));
        sealed class Tactic
        {
            public NavMeshAgent Agent;
            public Pattern Pattern;
            public int Remaining;
            public bool Casting, Roared;
            public float Delay;
        }
        readonly Dictionary<YokaiRigBuilder,Tactic> tactics=new Dictionary<YokaiRigBuilder,Tactic>();
        void Spawn(Yokai kind,Vector3 where)
        {
            if(NavMesh.SamplePosition(where,out var hit,5,NavMesh.AllAreas))where=hit.position;
            var go=Group(transform,kind.ToString(),where).gameObject; go.layer=2;
            var e=go.AddComponent<YokaiRigBuilder>();e.Build(kind);enemies.Add(e);
            var agent=go.AddComponent<NavMeshAgent>(); agent.updateRotation=false;
            tactics[e]=new Tactic{Agent=agent,Delay=.6f+.18f*enemies.Count};
        }
        void Shift(YokaiRigBuilder e,Vector3 displacement)
        {
            var agent=tactics[e].Agent;
            if(agent.isOnNavMesh)agent.Move(displacement);
        }
        void Interrupt(YokaiRigBuilder e,float recovery)
        {
            var t=tactics[e]; e.Model.gameObject.SetActive(true); t.Casting=false;t.Delay=recovery;
            tokens.Release(e.GetInstanceID());e.Warning.gameObject.SetActive(false);
        }
        static bool Dangerous(Pattern p)=>p==Pattern.Slam||p==Pattern.Draw||p==Pattern.Quake;
        void TickFoes(float dt,float raw)
        {
            for(int i=enemies.Count-1;i>=0;i--)
            {
                var e=enemies[i];var b=e.Brain;var t=tactics[e];
                if(b.Hp<=0)
                {
                    if(locked==e)locked=null;
                    Interrupt(e,0);tactics.Remove(e);enemies.RemoveAt(i);Destroy(e.gameObject);continue;
                }
                if(b.Enraged&&!t.Roared)
                {
                    t.Roared=true;Interrupt(e,1);t.Agent.Warp(new Vector3(0,0,112));
                    var away=Hero.position-e.transform.position;if(away.magnitude<7)mover.Move(away.normalized*3);
                    vfx.Burst(e.transform.position+Vector3.up*2,Palette.DangerCrimson,80); Audio.Play(Cue.Thunder);
                    rites.Eclipse();
                }
                b.Tick(dt);e.Animate(dt,raw,t.Casting?1-Mathf.Clamp01(t.Delay):0);
                if(b.Broken>0||b.Transition>0){Interrupt(e,.65f);continue;}
                if(dt<=0)continue;
                var delta=Hero.position-e.transform.position;delta.y=0;float distance=delta.magnitude;
                if(distance>.1f && (!t.Casting || t.Delay>.2f))e.transform.rotation=Quaternion.RotateTowards(e.transform.rotation,Quaternion.LookRotation(delta),dt*260);
                t.Delay-=dt;
                if(t.Casting)
                {
                    if(t.Pattern==Pattern.Draw)e.Model.gameObject.SetActive(t.Delay<=.23f);
                    if(t.Delay<=0)Resolve(e,t,distance);
                    continue;
                }
                bool ranged=b.Kind==Yokai.Wisp;
                float range=ranged?12:b.Kind==Yokai.Avatar?6:3.2f;
                if(distance>range || (ranged&&distance<8))
                {
                    var goal=ranged?Hero.position-delta.normalized*10:Hero.position;
                    if(t.Agent.isOnNavMesh)
                    {
                        t.Agent.speed=0; // World-clock movement follows a sampled NavMesh path.
                        if(!t.Agent.pathPending && (!t.Agent.hasPath || (t.Agent.destination-goal).sqrMagnitude>1)) t.Agent.SetDestination(goal);
                        var dir=t.Agent.hasPath?(t.Agent.steeringTarget-e.transform.position).normalized:(goal-e.transform.position).normalized;
                        Shift(e,dir*dt*(b.Enraged?5:3.6f));
                    }
                    if(distance>range)continue;
                }
                if(t.Delay>0||(!ranged&&b.Kind!=Yokai.Avatar&&!tokens.Claim(e.GetInstanceID())))
                {Shift(e,e.transform.right*(i%2==0?1:-1)*dt);continue;}
                t.Pattern=b.Next();t.Casting=true;
                t.Remaining=t.Pattern==Pattern.Volley?6:t.Pattern==Pattern.Dance?4:t.Pattern==Pattern.Triple?3:t.Pattern==Pattern.Cut?2:1;
                t.Delay=t.Pattern==Pattern.Quake?.9f:t.Pattern==Pattern.Slam?.8f:ranged?.7f:t.Pattern==Pattern.Draw?.65f:.55f;
                if(t.Pattern==Pattern.Draw && NavMesh.SamplePosition(Hero.position+Hero.right*4,out var hit,2,NavMesh.AllAreas))t.Agent.Warp(hit.position);
                if(t.Pattern==Pattern.Quake || t.Pattern==Pattern.Slam)rites.Field(e.transform.position,t.Pattern==Pattern.Quake?7.5f:4.5f,t.Delay,false);
                Signal(e,t.Pattern);
            }
        }
        void Signal(YokaiRigBuilder e,Pattern pattern)
        {
            bool danger=Dangerous(pattern);
            e.Warning.gameObject.SetActive(true);
            foreach(var r in e.Warning.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=Toon(danger?Palette.DangerCrimson:Palette.KaguraGold,2);
            Audio.Play(danger?Cue.Danger:Cue.Bell);
        }
        void Resolve(YokaiRigBuilder e,Tactic t,float distance)
        {
            Pattern p=t.Pattern;
            if(p==Pattern.Volley||p==Pattern.Fire)Shoot(e,null,e.transform.position+Vector3.up*1.3f,
                Quaternion.Euler(0,p==Pattern.Volley?(t.Remaining-3)*9:0,0)*e.transform.forward, p==Pattern.Fire?10:12,0,.04f);
            else
            {
                float reach=p==Pattern.Quake?7.5f:p==Pattern.Slam?4.5f:p==Pattern.Thrust||p==Pattern.Draw?5:3.6f;
                float arc = p==Pattern.Quake || p==Pattern.Slam ? 360 : p==Pattern.Thrust ? 70 : p==Pattern.Draw ? 115 : 140;
                Vector3 origin=e.transform.position;
                bool contact=CombatSimulation.InArc(e.transform.forward,Hero.position-origin,reach,arc);
                bool justEscaped=Sim.Action==Move.Dodge && Sim.Age<=.18f &&
                    CombatSimulation.InArc(e.transform.forward,dodgeOrigin-origin,reach,arc);
                if(p==Pattern.Thrust||p==Pattern.Draw)Shift(e,e.transform.forward*Mathf.Clamp(distance-1,0,4));
                if(Dangerous(p))vfx.Burst(e.transform.position,Palette.DangerCrimson,60);
                e.Swing();
                if(contact || justEscaped) Receive(e,Dangerous(p)?24:13,Dangerous(p),false);
            }
            if(!t.Casting)return;
            if(--t.Remaining==0){Interrupt(e,e.Brain.Enraged?.65f:1.2f);return;}
            t.Delay=p==Pattern.Volley?.19f:p==Pattern.Dance&&t.Remaining==2?.8f:.36f;
            Signal(e,p);
        }
        Defense Receive(YokaiRigBuilder e,int damage,bool danger,bool projectile)
        {
            var result=Sim.Incoming(damage,danger,guard);
            if(result==Defense.Mirror)
            {
                Audio.Play(Cue.Bell);vfx.Burst(Hero.position+Vector3.up,Palette.KaguraGold,52);
                if(e && !projectile){Deal(e,15,48,.11f);Interrupt(e,tactics[e].Pattern==Pattern.Dance?2:.85f);}
                if(Sim.Charms.Has(Charm.Mirror))foreach(var foe in enemies)
                    if(Vector3.Distance(foe.transform.position,Hero.position)<=4.5f)Deal(foe,35,0,.11f);
            }
            if(result==Defense.Insight)
            {
                Audio.Play(Cue.Insight); vfx.Burst(Hero.position,Palette.SpiritCyan,36);
                if(Sim.Charms.Has(Charm.Inari))LaunchCards(locked?locked:e,3,CombatConfig.For(Move.Ofuda,0));
            }
            if(result==Defense.Hit){rig.HitFlash();Director.Shake(.65f);Audio.Play(Cue.Hit);vfx.Burst(Hero.position+Vector3.up,Palette.DangerCrimson);}
            return result;
        }
        sealed class Shot
        {
            public Transform Visual;
            public Renderer Flame;
            public Transform Paper;
            public YokaiRigBuilder Source,Target;
            public Vector3 Direction;
            public bool Hostile,Seal;
            public float Life,Freeze;
            public int Damage,Posture;
        }
        readonly List<Shot> shots=new List<Shot>();
        readonly Stack<Shot> reserve=new Stack<Shot>();
        void Shoot(YokaiRigBuilder source,YokaiRigBuilder target,Vector3 at,Vector3 direction,int damage,int posture,float freeze)
        {
            var s=reserve.Count>0?reserve.Pop():CreateShot();
            s.Source=source;s.Target=target;s.Direction=direction;s.Damage=damage;s.Posture=posture;s.Freeze=freeze;
            s.Hostile=source;s.Seal=!source;s.Life=3;s.Visual.gameObject.SetActive(true);s.Visual.position=at;
            s.Paper.gameObject.SetActive(!source);
            s.Flame.enabled=source;
            if(source)s.Flame.sharedMaterial=Toon(Palette.MiasmaViolet,1.8f);
            shots.Add(s);
        }
        Shot CreateShot()
        {
            var root=Group(transform,"Spirit projectile",Vector3.zero);
            var paper=OfudaPaper.Hang(root,Vector3.zero);
            paper.localScale=Vector3.one*.46f;
            paper.localRotation=Quaternion.Euler(28,0,12);
            var flame=Part(root,"Foxfire pearl",PrimitiveType.Sphere,Vector3.zero,new Vector3(.27f,.27f,.46f),Palette.MiasmaViolet,1.8f);
            return new Shot{Visual=root,Paper=paper,Flame=flame.GetComponent<Renderer>()};
        }
        void LaunchCards(YokaiRigBuilder target,int count,Strike data)
        {
            for(int i=0;i<count;i++)Shoot(null,target,Hero.position+Vector3.up*1.15f,
                Quaternion.Euler(0,8*(i-(count-1)*.5f),0)*(target?(target.transform.position-Hero.position).normalized:Hero.forward),data.Damage,data.Posture,data.Freeze);
        }
        void Recycle(int i){var s=shots[i];s.Visual.gameObject.SetActive(false);reserve.Push(s);shots.RemoveAt(i);}
        void ClearShots(){for(int i=shots.Count-1;i>=0;i--)Recycle(i);}
        void TickShots(float playerDt,float worldDt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                var s=shots[i];float dt=s.Hostile?worldDt:playerDt;
                if((s.Life-=dt)<=0){Recycle(i);continue;}
                Transform target=s.Hostile?Hero:s.Target?s.Target.transform:null;
                var delta=target?target.position+Vector3.up*1.1f-s.Visual.position:s.Direction*50;
                s.Direction=Vector3.RotateTowards(s.Direction,delta.normalized,dt*(s.Hostile?1.5f:8),0);
                float step=dt*(s.Hostile?9:24);
                if(target && delta.magnitude<=step+.62f && dt>0)
                {
                    if(s.Hostile)
                    {
                        bool bat=Sim.Action==Move.Light&&Sim.Active;
                        if((bat||Receive(s.Source,s.Damage,false,true)==Defense.Mirror)&&s.Source)
                        {
                            s.Hostile=false;s.Seal=false;s.Target=s.Source;s.Direction=-s.Direction;s.Damage=EnemyBrain.Reflect(s.Source.Brain.Kind==Yokai.Wisp?28:s.Damage);
                            s.Flame.sharedMaterial=Toon(Palette.KaguraGold,2);continue;
                        }
                    }
                    else Deal(s.Target,s.Damage,s.Posture,s.Freeze,s.Seal);
                    Recycle(i);continue;
                }
                s.Visual.position+=s.Direction*step;s.Visual.forward=s.Direction;
            }
        }
    }
}
