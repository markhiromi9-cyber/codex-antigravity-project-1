using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using static CrimsonKagura.Palette;

namespace CrimsonKagura
{
    public sealed class GameShellUI : MonoBehaviour
    {
        public ShrineGameRunner Game;
        TMP_FontAsset lettering;
        public Sprite Pixel;
        public RectTransform Screen;
        RectTransform menu;
        CanvasGroup fade;
        KaguraHudView hud;
        float age;
        public void Build(ShrineGameRunner game)
        {
            Game=game;
            foreach (var family in new[]{"Microsoft YaHei","PingFang SC","Noto Sans CJK SC","SimHei"})
            {
                lettering=TMP_FontAsset.CreateFontAsset(family,"Regular",64);
                if(lettering)break;
            }
            if(!lettering)lettering=TMP_Settings.defaultFontAsset;
            Pixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f);
            var canvas=new GameObject("Shrine interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            Screen=(RectTransform)canvas.transform;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            if(!EventSystem.current)new GameObject("Shrine input",typeof(EventSystem),typeof(InputSystemUIInputModule)).transform.SetParent(transform);
            hud=gameObject.AddComponent<KaguraHudView>();hud.Build(this);
        }
        public RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size)
        {
            var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=anchor; rect.sizeDelta=size;rect.anchoredPosition=pos;return rect;
        }
        public Image Panel(RectTransform rect,Color color)
        {
            var image=rect.gameObject.AddComponent<Image>();image.sprite=Pixel;image.color=color;return image;
        }
        public TextMeshProUGUI Label(Transform parent,string value,Vector2 anchor,Vector2 pos,Vector2 size,int pts,Color color)
        {
            var rect=Box(parent,"Ink",anchor,pos,size);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font=lettering;text.fontSize=pts;text.text=value;text.color=color;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;
            text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;
            text.outlineWidth=.08f;text.outlineColor=MoonShadow;
            return text;
        }
        Button Button(string label,float y,Action click)
        {
            var r=Box(menu,label,Vector2.one*.5f,new Vector2(0,y),new Vector2(430,44));
            var image=Panel(r,ToriiVermilion);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
            Label(r,label,Vector2.one*.5f,Vector2.zero,r.sizeDelta,20,KosodeIvory);
            b.onClick.AddListener(()=>click());return b;
        }
        void VolumeSlider(string label,float y,float value,UnityEngine.Events.UnityAction<float> change)
        {
            Label(menu,label,Vector2.one*.5f,new Vector2(-145,y),new Vector2(120,30),16,KosodeIvory);
            var r=Box(menu,label,Vector2.one*.5f,new Vector2(65,y),new Vector2(220,24));Panel(r,ShrineStone);
            var fill=Box(r,"Level",Vector2.zero,Vector2.zero,Vector2.zero); fill.anchorMax=Vector2.one;
            Panel(fill,KaguraGold);var slider=r.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.value=value;slider.onValueChanged.AddListener(change);
        }
        public void Refresh()
        {
            if(!hud)return;
            if(menu){menu.gameObject.SetActive(false);Destroy(menu.gameObject);menu=null;}
            bool playing=Game.State==Shell.Playing && Game.Choices==null;
            hud.Visible(playing);if(playing)return;
            menu=Box(Screen,"Washi panel",Vector2.one*.5f,Vector2.zero,new Vector2(640,450));
            if(Game.State==Shell.Title){menu.anchorMin=menu.anchorMax=new Vector2(.25f,.5f);menu.sizeDelta=new Vector2(470,356);}
            var c=MoonShadow;c.a=Game.State==Shell.Title?.78f:.94f;Panel(menu,c);
            fade=menu.gameObject.AddComponent<CanvasGroup>();fade.alpha=0;age=0;
            string title,sub;Button first;
            if(Game.Choices!=null)
            {
                title="神明御守";sub="择一祈愿 · 本局生效";
                string[] names={"稻荷之绯羽 · 延长见切与追符","建御雷之鸣神 · 雷爆连锁","天照之八咫镜 · 延长弹反与震波","月读之满盈 · 灵力增益","素盏鸣之荒魂 · 强化重斩","木花开耶之祝祷 · 增益生命"};
                first=null;
                for(int i=0;i<Game.Choices.Length;i++){int index=i;var b=Button(names[(int)Game.Choices[i]],15-56*i,()=>Game.Choose(index));if(i==0)first=b;}
            }
            else if(Game.State==Shell.Title)
            {
                title="绯月神乐";sub="祓 魔 录    /    CRIMSON KAGURA";
                first=Button("踏入参道   ·   Begin",0,Game.Begin);
            }
            else if(Game.State==Shell.Paused)
            {
                title="神乐暂歇";sub="WASD 移动 · Tab 锁定 · Q/E 切换 · 左键连舞 · 右键灵符（长按蓄力）\nShift 闪避 · F 神镜 · E 处决 · R 奥义";
                VolumeSlider("音乐",10,Game.Audio.MusicVol,v=>Game.Audio.MusicVol=v);
                VolumeSlider("音效",-23,Game.Audio.SFXVol,v=>Game.Audio.SFXVol=v);
                first=Button("继续神乐",-70,()=>Game.Change(Shell.Playing));
                Button("重新挑战",-120,Game.Begin);
                Button("返回标题",-170,()=>Game.Change(Shell.Title));
            }
            else
            {
                bool won=Game.Sim.Hp>0;var score=Game.Sim.Score;
                title=won?"神乐天晴   "+score.Rank:"灵灯将熄";
                sub=$"用时 {score.Seconds:F0}s    精准 {score.Precise}    处决 {score.Finishes}    最高连击 {score.Best}\n受击 {score.Wounds}    总分 {score.Points}";
                first=Button("重新挑战",-45,Game.Begin);
            }
            Label(menu,title,Vector2.one*.5f,new Vector2(0,142),new Vector2(600,70),48,KaguraGold);
            Label(menu,sub,Vector2.one*.5f,new Vector2(0,76),new Vector2(600,68),17,KosodeIvory);
            if(first)EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
        void Update(){if(menu && fade){age+=Time.unscaledDeltaTime;fade.alpha=Ease.OutCubic(age/.3f);menu.localScale=Vector3.one*(.96f+.04f*Ease.OutBack(age/.3f));}}
    }
}
