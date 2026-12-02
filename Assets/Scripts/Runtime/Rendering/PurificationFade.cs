using UnityEngine;

namespace CrimsonKagura
{
    public sealed class PurificationFade : MonoBehaviour
    {
        const float Lifetime=.72f;
        static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        static readonly int BurnColor=Shader.PropertyToID("_BurnColor");
        MaterialPropertyBlock pigment;
        MeshRenderer[] parts;
        Color flame;
        float age;

        public void Begin(Yokai kind)
        {
            parts=GetComponentsInChildren<MeshRenderer>();
            pigment=new MaterialPropertyBlock();
            flame=Color.Lerp(Palette.KaguraGold,kind==Yokai.Wisp?Palette.SpiritCyan:Palette.DangerCrimson,
                kind==Yokai.Wisp?.82f:.26f)*2.7f;
            SetProgress(0);
        }

        public void SetProgress(float t)
        {
            foreach(var part in parts)
            {
                if(!part.sharedMaterial.HasProperty(Dissolve))continue;
                part.GetPropertyBlock(pigment);
                pigment.SetColor("_EmissionColor",Color.black);
                pigment.SetFloat(Dissolve,Mathf.Clamp01(t));
                pigment.SetColor(BurnColor,flame);
                part.SetPropertyBlock(pigment);
            }
        }

        void Update()
        {
            age+=Time.unscaledDeltaTime;
            SetProgress(age/Lifetime);
            if(age>=Lifetime)Destroy(gameObject);
        }
    }
}
