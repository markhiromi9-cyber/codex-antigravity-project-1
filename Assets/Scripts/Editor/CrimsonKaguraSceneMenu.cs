using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    public static class CrimsonKaguraSceneMenu
    {
        [MenuItem("CrimsonKagura/Setup Project & Bake Shrine Scene")]
        public static void Bake()
        {
            const string scenePath="Assets/Scenes/MainShrine.unity";
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(scenePath) && !Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild shrine","Replace the generated MainShrine scene?","Rebuild","Cancel"))return;
            if(!Resources.Load<TMP_Settings>("TMP Settings"))TMP_PackageResourceImporter.ImportResources(true,false,false);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var shrine=GameBootstrapper.BuildShrine();
            const string folder="Assets/Scenes/ShrineAssets";
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            foreach(var r in shrine.GetComponentsInChildren<Renderer>())
            {
                var m=r.sharedMaterial;
                if(AssetDatabase.Contains(m))continue;
                var path=folder+"/"+m.name+"-"+m.GetColor("_EmissionColor").maxColorComponent.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+".mat";
                var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(saved)r.sharedMaterial=saved;else AssetDatabase.CreateAsset(m,path);
            }
            var sky=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Dusk.mat");
            if(sky)RenderSettings.skybox=sky;
            else AssetDatabase.CreateAsset(RenderSettings.skybox,folder+"/Dusk.mat");
            var vol=shrine.GetComponentInChildren<Volume>();
            var profile=vol.sharedProfile;
            string profilePath=folder+"/Moonlit.asset";
            var existing=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(existing)vol.sharedProfile=existing;
            else
            {
                AssetDatabase.CreateAsset(profile,profilePath);
                foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            }
            var surface=ShrineEnvironmentBuilder.Bake(shrine.transform);
            if(surface.navMeshData)
            {
                var path=folder+"/ShrineNavMesh.asset";
                var saved=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(path);
                if(saved){EditorUtility.CopySerialized(surface.navMeshData,saved);surface.navMeshData=saved;}
                else AssetDatabase.CreateAsset(surface.navMeshData,path);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,scenePath);Check();
        }
        [MenuItem("CrimsonKagura/Check Shrine Assets")]
        public static void Check()
        {
            var shader=Shader.Find("CrimsonKagura/Toon");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new System.InvalidOperationException("Toon shader import failed");
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(!r.sharedMaterial||r.sharedMaterial.name=="Default-Material")Debug.LogWarning("Missing shrine pigment",r);
            Debug.Log("Shrine asset scan complete.");
        }
    }
}
