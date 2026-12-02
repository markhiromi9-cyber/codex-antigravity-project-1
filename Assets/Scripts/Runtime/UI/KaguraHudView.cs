using UnityEngine;
using Text = TMPro.TextMeshProUGUI;
using UnityEngine.UI;
using static CrimsonKagura.Palette;

namespace CrimsonKagura
{
    public sealed class KaguraHudView : MonoBehaviour
    {
        GameShellUI ui;
        RectTransform root;
        Image hp,trail,stamina,spirit,bossHp,posture;
        Text objective,style,nameplate,reticle,hint,warning;
        Text charms;
        readonly Text[] numbers=new Text[12];
        readonly Vector3[] impacts=new Vector3[12];
        readonly float[] remaining=new float[12];
        int nextNumber,previous;
        float trailWait;
        Image Bar(Vector2 anchor,Vector2 pos,Vector2 size,Color color)
        {
            var back=ui.Box(root,"Track",anchor,pos,size);
            ui.Panel(back,ShrineStone);
            var fill=ui.Box(back,"Value",Vector2.one*.5f,Vector2.zero,size);
            var image=ui.Panel(fill,color);image.type=Image.Type.Filled;image.fillMethod=Image.FillMethod.Horizontal;return image;
        }
        public void Build(GameShellUI shell)
        {
            ui=shell;root=ui.Box(ui.Screen,"Combat HUD",Vector2.zero,Vector2.zero,Vector2.zero);
            root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            Vector2 left=Vector2.up,top=new Vector2(.5f,1);
            trail=Bar(left,new Vector2(170,-48),new Vector2(264,16),KosodeIvory);
            var layer=ui.Box(trail.transform.parent,"Health",Vector2.one*.5f,Vector2.zero,new Vector2(264,16));
            hp=ui.Panel(layer,ToriiVermilion);hp.type=Image.Type.Filled;hp.fillMethod=Image.FillMethod.Horizontal;
            spirit=Bar(left,new Vector2(154,-71),new Vector2(232,9),SpiritCyan);
            stamina=Bar(left,new Vector2(138,-87),new Vector2(200,6),KosodeIvory);
            hint=ui.Label(root,"",left,new Vector2(168,-114),new Vector2(285,44),16,KaguraGold);
            objective=ui.Label(root,"",new Vector2(.5f,0),new Vector2(0,42),new Vector2(550,55),20,KosodeIvory);
            style=ui.Label(root,"",new Vector2(1,.55f),new Vector2(-100,0),new Vector2(170,70),28,KaguraGold);
            nameplate=ui.Label(root,"",top,new Vector2(0,-30),new Vector2(430,40),20,KaguraGold);
            bossHp=Bar(top,new Vector2(0,-54),new Vector2(390,12),DangerCrimson);
            posture=Bar(top,new Vector2(0,-69),new Vector2(390,6),KaguraGold);
            reticle=ui.Label(root,"",Vector2.one*.5f,Vector2.zero,new Vector2(120,70),26,SpiritCyan);
            charms=ui.Label(root,"",left,new Vector2(155,-143),new Vector2(260,28),15,KaguraGold);
            for(int i=0;i<numbers.Length;i++)numbers[i]=ui.Label(root,"",Vector2.one*.5f,Vector2.zero,new Vector2(96,40),21,KosodeIvory);
            ui.Game.DamageShown+=(point,value)=>{int i=nextNumber++%numbers.Length; impacts[i]=point; remaining[i]=.55f; numbers[i].text=Mathf.RoundToInt(value).ToString();};
            warning=ui.Label(root,"",Vector2.one*.5f,Vector2.zero,new Vector2(100,70),36,DangerCrimson);
        }
        public void Visible(bool show)=>root.gameObject.SetActive(show);
        void Mark(Text label,Vector3 world)
        {
            var screen=ui.Game.Director.Output.WorldToScreenPoint(world);
            if(label==warning){
                float margin=ui.Screen.GetComponent<Canvas>().scaleFactor;
                screen.x=Mathf.Clamp(screen.x,28*margin,Screen.width-28*margin);
                screen.y=Mathf.Clamp(screen.y,30*margin,Screen.height-Mathf.Max(95,100*margin));
            }
            label.enabled=screen.z>0;label.transform.position=screen;
        }
        void LateUpdate()
        {
            if(!root||!root.gameObject.activeSelf)return;
            var game=ui.Game;var sim=game.Sim;float dt=Time.unscaledDeltaTime;
            hp.fillAmount=sim.Hp/sim.MaxHp;
            if(previous>(int)sim.Hp)trailWait=.3f;previous=(int)sim.Hp;
            if((trailWait-=dt)<=0)trail.fillAmount=Mathf.Lerp(trail.fillAmount,hp.fillAmount,1-Mathf.Exp(-dt*4));
            hp.color=hp.fillAmount<.25f?Color.Lerp(ToriiVermilion,DangerCrimson,.5f+.5f*Mathf.Sin(Time.unscaledTime*9)):ToriiVermilion;
            stamina.fillAmount=sim.Stamina/100;spirit.fillAmount=sim.Spirit/100;
            hint.text=sim.Spirit>=100?"[ R ]  绯月神乐祓":sim.Witch>0?"净眼见切":"";
            style.text=sim.Score.Chain>0?$"{sim.Score.Style}   × {sim.Score.Chain}":"";
            objective.text=game.Objective;
            string owned="";
            for(int i=0;i<6;i++)if(sim.Charms.Has((Charm)i))owned+="「"+"稻雷镜月岚花"[i]+"」";
            charms.text=owned;
            for(int i=0;i<numbers.Length;i++)
            {
                remaining[i]-=dt; numbers[i].enabled=remaining[i]>0;
                if(numbers[i].enabled)Mark(numbers[i],impacts[i]+Vector3.up*(.55f-remaining[i])*1.8f);
            }
            var boss=game.Boss;bossHp.transform.parent.gameObject.SetActive(boss);posture.transform.parent.gameObject.SetActive(boss);
            nameplate.text=boss?"祟神 · 八岐绯怨   "+(boss.Brain.Enraged?"Ⅱ":"Ⅰ"):"";
            if(boss){bossHp.fillAmount=boss.Brain.Hp/boss.Brain.MaxHp;posture.fillAmount=boss.Brain.Posture/boss.Brain.Limit;}
            var target=game.Locked;reticle.text=target?(target.Brain.Broken>0?"祓 [E]":"☯"):"·";
            if(target)Mark(reticle,target.transform.position+Vector3.up*1.5f);else {reticle.enabled=true;reticle.rectTransform.anchoredPosition=Vector2.zero;}
            var danger=game.DangerTarget;warning.text=danger?"危":"";
            if(danger)Mark(warning,danger.Warning.position);
        }
    }
}
