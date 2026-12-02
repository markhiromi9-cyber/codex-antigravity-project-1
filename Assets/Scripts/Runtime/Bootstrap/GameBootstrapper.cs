using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrimsonKagura
{
    public static class GameBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Launch()
        {
            if(Object.FindAnyObjectByType<ShrineGameRunner>()) return;
            var shrine=GameObject.Find("Crimson Kagura Shrine");
            if(!shrine) shrine=BuildShrine();
            if(!shrine.GetComponent<Unity.AI.Navigation.NavMeshSurface>()) ShrineEnvironmentBuilder.Bake(shrine.transform);
            var session=new GameObject("Kagura session"); session.AddComponent<ShrineGameRunner>().Build();
        }
        public static GameObject BuildShrine()
        {
            var root=new GameObject("Crimson Kagura Shrine"); ShrineEnvironmentBuilder.Build(root.transform);
            var moon=root.transform.Find("Shrine grounds/Crimson moon").GetComponent<Renderer>();
            moon.sharedMaterial=new Material(Resources.Load<Shader>("KaguraMoon")) { name="Moon glaze" };
            moon.shadowCastingMode=ShadowCastingMode.Off;
            var sky=new Material(Resources.Load<Shader>("ShrineDusk"));
            sky.SetTexture("_Panorama",Resources.Load<Texture2D>("KaguraHighlands"));
            sky.SetColor("_Zenith",Palette.Sky); sky.SetColor("_Horizon",Palette.Equator); sky.SetColor("_Nadir",Palette.Ground);
            RenderSettings.skybox=sky; RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.007f; RenderSettings.fogColor=Palette.MountainMist;
            RenderSettings.ambientMode=AmbientMode.Trilight; RenderSettings.ambientSkyColor=Palette.Sky;
            RenderSettings.ambientEquatorColor=Palette.Equator; RenderSettings.ambientGroundColor=Palette.Ground;
            var key=RenderSettings.sun;
            if(!key)
            {
                foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if(light.type==LightType.Directional){key=light;break;}
                if(!key) key=MaterialLibrary.Group(root.transform,"Moonlight",Vector3.zero).gameObject.AddComponent<Light>();
            }
            key.type=LightType.Directional; key.transform.rotation=Quaternion.Euler(42,-32,0); key.intensity=1.15f;
            key.color=Palette.Moonlight; key.shadows=LightShadows.Soft; RenderSettings.sun=key;
            var volume=MaterialLibrary.Group(root.transform,"Moonlit atmosphere",Vector3.zero).gameObject.AddComponent<Volume>();
            volume.isGlobal=true; volume.priority=10; var profile=ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile=profile;
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom=profile.Add<Bloom>(); bloom.threshold.Override(1.1f); bloom.intensity.Override(.35f);
            var vignette=profile.Add<Vignette>(); vignette.intensity.Override(.22f); vignette.color.Override(Palette.MoonShadow);
            var colors=profile.Add<ColorAdjustments>(); colors.saturation.Override(8); colors.contrast.Override(6);
            return root;
        }
    }
}
