using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace CrimsonKagura
{
    public sealed class PooledVfxManager : MonoBehaviour
    {
        ObjectPool<ParticleSystem> pool;
        readonly List<ParticleSystem> live=new List<ParticleSystem>();
        Material sparks, petals;
        void Awake()
        {
            sparks=new Material(Resources.Load<Shader>("PaintedMotes"));
            petals=new Material(sparks);
            petals.SetFloat("_Petal",1);
            pool=new ObjectPool<ParticleSystem>(Create,p=>p.gameObject.SetActive(true),p=>p.gameObject.SetActive(false),p=>Destroy(p.gameObject));
        }
        ParticleSystem Create()
        {
            var p=MaterialLibrary.Group(transform,"Spirit sparks",Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main; main.loop=false; main.playOnAwake=false; main.startLifetime=.46f; main.startSpeed=3.5f; main.startSize=.12f;
            main.simulationSpace=ParticleSystemSimulationSpace.World; main.useUnscaledTime=true;
            var emission=p.emission; emission.enabled=false;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial=sparks;
            var fade=p.colorOverLifetime; fade.enabled=true;
            var gradient=new Gradient(); gradient.SetKeys(new[]{new GradientColorKey(Palette.KosodeIvory,0),new GradientColorKey(Palette.KosodeIvory,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)}); fade.color=gradient;
            return p;
        }
        public void Burst(Vector3 at,Color color,int count=16)
        {
            Emit(at,color,count,false);
        }
        public void ScatterPetals(Vector3 at,Color color,int count)
        {
            Emit(at,color,count,true);
        }
        void Emit(Vector3 at,Color color,int count,bool drifting)
        {
            var p=pool.Get(); p.transform.position=at;
            p.GetComponent<ParticleSystemRenderer>().sharedMaterial=drifting?petals:sparks;
            var main=p.main; main.startColor=color;
            main.startLifetime=drifting?2.1f:.46f;
            main.startSpeed=drifting?.7f:3.5f;
            main.gravityModifier=drifting?.12f:0;
            main.startSize=drifting?.095f:.14f;
            main.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            var spin=p.rotationOverLifetime;spin.enabled=drifting;
            if(drifting)spin.z=new ParticleSystem.MinMaxCurve(-1.5f,1.5f);
            p.Play(); p.Emit(count); live.Add(p);
        }
        void Update()
        {
            for(int i=live.Count-1;i>=0;i--) if(!live[i].IsAlive()){pool.Release(live[i]); live.RemoveAt(i);}
        }
        void OnDestroy(){pool?.Clear();if(sparks)Destroy(sparks);if(petals)Destroy(petals);}
    }
}
