using System.Collections.Generic;
using UnityEngine;

namespace CrimsonKagura
{
    public static class MaterialLibrary
    {
        static readonly Dictionary<(Color,float),Material> cache = new Dictionary<(Color,float),Material>();
        public static Material Toon(Color color, float glow = 0)
        {
            if (cache.TryGetValue((color,glow),out var m) && m) return m;
            var pigment=Resources.Load<Material>("ToonPigment");
            m = new Material(pigment) { name = "Pigment " + ColorUtility.ToHtmlStringRGB(color) };
            m.SetColor("_BaseColor",color); m.SetColor("_ShadowTint",Palette.MoonShadow);
            m.SetColor("_OutlineColor",Palette.MoonShadow*.65f); m.SetColor("_EmissionColor",color*glow);
            return cache[(color,glow)] = m;
        }
        public static Transform Part(Transform parent,string name, PrimitiveType shape, Vector3 position, Vector3 size,Color color,float glow=0,bool solid=false)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name=name; go.transform.SetParent(parent,false);
            go.transform.localPosition=position; go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=Toon(color,glow);
            if (!solid)
            {
                var collider=go.GetComponent<Collider>(); collider.enabled=false;
                if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            }
            else if(shape==PrimitiveType.Cylinder)
            {
                // Unity's cylinder primitive carries a capsule collider. A flattened dais needs its actual flat top.
                var capsule=go.GetComponent<Collider>(); capsule.enabled=false;
                if(Application.isPlaying) Object.Destroy(capsule); else Object.DestroyImmediate(capsule);
                go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
            }
            return go.transform;
        }
        public static Transform Group(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=position; return t;
        }
    }
}
