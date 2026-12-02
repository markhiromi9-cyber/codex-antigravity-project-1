using System.IO;
using System.Collections.Generic;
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
            var assets=new Dictionary<Object,Object>();
            var filenames=new HashSet<string>();
            foreach(var renderer in shrine.GetComponentsInChildren<Renderer>())
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                    materials[i]=Persist(materials[i],folder,".mat",assets,filenames);
                renderer.sharedMaterials=materials;
            }
            foreach(var filter in shrine.GetComponentsInChildren<MeshFilter>())
                filter.sharedMesh=Persist(filter.sharedMesh,folder,".asset",assets,filenames);
            foreach(var collider in shrine.GetComponentsInChildren<MeshCollider>())
                collider.sharedMesh=Persist(collider.sharedMesh,folder,".asset",assets,filenames);
            var sky=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Dusk.mat");
            if(sky){EditorUtility.CopySerialized(RenderSettings.skybox,sky);RenderSettings.skybox=sky;}
            else AssetDatabase.CreateAsset(RenderSettings.skybox,folder+"/Dusk.mat");
            var vol=shrine.GetComponentInChildren<Volume>();
            var profile=vol.sharedProfile;
            string profilePath=folder+"/Moonlit.asset";
            var existing=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(!AssetDatabase.Contains(profile) && existing)vol.sharedProfile=existing;
            else if(!AssetDatabase.Contains(profile))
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
        static T Persist<T>(T generated,string folder,string suffix,Dictionary<Object,Object> cache,HashSet<string> filenames) where T : Object
        {
            if(!generated || AssetDatabase.Contains(generated)) return generated;
            if(cache.TryGetValue(generated,out var cached)) return (T)cached;
            string name=string.Concat(generated.name.Split(Path.GetInvalidFileNameChars()));
            string stem=folder+"/"+name;
            string path=stem+suffix;
            for(int index=2;!filenames.Add(path);index++) path=stem+"-"+index+suffix;
            var saved=AssetDatabase.LoadAssetAtPath<T>(path);
            if(saved) EditorUtility.CopySerialized(generated,saved);
            else { AssetDatabase.CreateAsset(generated,path);saved=generated; }
            cache.Add(generated,saved);
            return saved;
        }
        [MenuItem("CrimsonKagura/Check Shrine Assets")]
        public static void Check()
        {
            foreach(string guid in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/Resources","Assets/Shaders"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);
                if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new System.InvalidOperationException("Unsupported or failed shader at "+path);
            }
            foreach(var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if(renderer is not MeshRenderer && renderer is not SkinnedMeshRenderer)continue;
                foreach(var material in renderer.sharedMaterials)
                    if(!material || !material.shader || material.shader.name=="Hidden/InternalErrorShader" || material.name=="Default-Material")
                        throw new System.InvalidOperationException("Missing shrine material on "+renderer.name);
            }
            Debug.Log("Shrine asset scan complete.");
        }
    }
}
