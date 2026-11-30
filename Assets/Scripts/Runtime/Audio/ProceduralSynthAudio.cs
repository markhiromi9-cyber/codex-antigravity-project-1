using UnityEngine;
using System;

namespace CrimsonKagura
{
    public enum Cue { Swing, Hit, Bell, Insight, Danger, Paper, Thunder }
    public sealed class ProceduralSynthAudio : MonoBehaviour
    {
        AudioSource music, effects;
        AudioClip[] clips, notes;
        public float MusicVol=.36f,SFXVol=.7f;
        int beat;
        float until;
        void Awake()
        {
            effects=gameObject.AddComponent<AudioSource>(); music=gameObject.AddComponent<AudioSource>();
            clips=new AudioClip[7];
            for(int i=0;i<clips.Length;i++) clips[i]=Make(((Cue)i).ToString(),i==1?.09f:i==2?.28f:.42f,(Cue)i,0);
            float[] scale={293.66f,311.13f,392,440,466.16f}; notes=new AudioClip[5];
            for(int i=0;i<5;i++) notes[i]=Make("Silk string",.85f,Cue.Bell,scale[i]);
        }
        static AudioClip Make(string name,float seconds,Cue cue,float note)
        {
            const int hz=44100;
            var data=new float[(int)(hz*seconds)]; var noise=new System.Random(17);
            double filtered=0, phase=0;
            for(int i=0;i<data.Length;i++)
            {
                double t=(double)i/hz, u=t/seconds, a=2*Math.PI*t;
                double white=noise.NextDouble()*2-1, previous=filtered;
                filtered+=(white-filtered)*(.15+.52*(1-u));
                double sample;
                if(note>0) sample=(Math.Sin(a*note)+.38*Math.Sin(a*note*2)+.14*Math.Sin(a*note*3))*.55;
                else switch(cue)
                {
                    case Cue.Bell: sample=(Math.Sin(a*880)+Math.Sin(a*1320)*.65+Math.Sin(a*1760)*.4)*.45; break;
                    case Cue.Hit: phase+=2*Math.PI*(145-103*u)/hz; sample=Math.Sin(phase)*.83+white*.25*Math.Exp(-80*t); break;
                    case Cue.Insight: sample=.55*Math.Sin(a*(240-100*u))+.24*Math.Sin(a*1046); break;
                    case Cue.Danger: sample=.6*Math.Sin(a*92)+.28*Math.Sin(a*111); break;
                    case Cue.Thunder: sample=filtered*.9+.5*Math.Sin(a*(95-45*u)); break;
                    default: sample=(filtered-previous)*1.8*(.7+.3*Math.Cos(a*(cue==Cue.Paper?70:38))); break;
                }
                data[i]=(float)(sample*Math.Exp(-3*u)*Math.Min(1,Math.Min(t,seconds-t)/.005));
            }
            var clip=AudioClip.Create(name,data.Length,1,hz,false); clip.SetData(data,0); return clip;
        }
        public void Play(Cue cue){effects.pitch=cue==Cue.Swing?UnityEngine.Random.Range(.92f,1.08f):1; effects.PlayOneShot(clips[(int)cue],SFXVol);}
        public void Tick(float dt,bool battle,bool frenzy,bool paused)
        {
            music.volume=MusicVol*(paused?.501f:1);
            if((until-=dt)>0) return;
            until=frenzy?.22f:battle?.44f:.72f;
            music.PlayOneShot(notes[new[]{0,2,1,3,0,4,2,1}[beat%8]],.6f);
            if(battle && beat%2==0) music.PlayOneShot(clips[(int)Cue.Hit],.55f); beat++;
        }
        void OnDestroy(){foreach(var clip in clips) Destroy(clip); foreach(var clip in notes) Destroy(clip);}
    }
}
