using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    public static class FestivalAtmosphere
    {
        // Two shared draws for the whole shrine. Vertices mark the centre of each ribbon,
        // the shader expands the width toward the camera and fades intersections against scene depth.
        public static void Build(Transform shrine)
        {
            var shafts = new List<Vector3>();
            var spans = new List<Vector4>();
            for (int i = 0; i < 7; i++)
            {
                float z = 3 + i * 6.4f + Mathf.Sin(2.2f*i)*1.7f;
                float x = i % 2 == 0 ? -3.2f : -1.5f;
                Add(shafts, spans, new Vector3(x, 7.9f, z), new Vector3(x+3.7f, -.15f, z+2.4f), .28f+.12f*Mathf.Cos(i), 1.02f+.39f*Mathf.Sin(i*1.7f), i);
            }
            for (int i = 0; i < 5; i++)
            {
                var top = new Vector3(-14+i*1.44f+.84f*Mathf.Sin(i*2), 10.8f-i*.4f, 119+i*1.93f);
                Add(shafts, spans, top, top+new Vector3(4.9f,-10.5f,3.3f), .36f+.20f*Mathf.Sin(i*2.7f), 1.65f+.48f*Mathf.Cos(i*2.3f), i+9);
            }
            Submit(shrine, "Moon through the pines", shafts, spans, false);
            shafts.Clear(); spans.Clear();
            foreach (var light in shrine.GetComponentsInChildren<Light>())
            {
                if (light.type != LightType.Point || light.name != "Candle") continue;
                var p = shrine.InverseTransformPoint(light.transform.position);
                Add(shafts, spans, p, p, .83f, .83f, shafts.Count / 4);
            }
            Submit(shrine, "Lantern aureoles", shafts, spans, true);
        }

        static void Add(List<Vector3> points, List<Vector4> spans, Vector3 top, Vector3 bottom, float topWidth, float bottomWidth, int seed)
        {
            points.Add(top); points.Add(top); points.Add(bottom); points.Add(bottom);
            spans.Add(new Vector4(-1,1,topWidth,seed)); spans.Add(new Vector4(1,1,topWidth,seed));
            spans.Add(new Vector4(-1,0,bottomWidth,seed)); spans.Add(new Vector4(1,0,bottomWidth,seed));
        }

        static void Submit(Transform parent, string name, List<Vector3> points, List<Vector4> spans, bool halo)
        {
            if (points.Count == 0) return;
            var triangles = new int[points.Count / 4 * 6];
            for (int i=0,j=0;i<points.Count;i+=4,j+=6)
            {
                triangles[j]=i; triangles[j+1]=i+1; triangles[j+2]=i+2;
                triangles[j+3]=i+2; triangles[j+4]=i+1; triangles[j+5]=i+3;
            }
            var mesh = new Mesh { name=name };
            mesh.SetVertices(points); mesh.SetUVs(0,spans); mesh.SetTriangles(triangles,0);
            var bounds=mesh.bounds; bounds.Expand(6); mesh.bounds=bounds;
            var material = new Material(Resources.Load<Shader>("FestivalAir")) { name=name };
            material.SetFloat("_Halo",halo?1:0);
            material.SetColor("_Tint",halo?Palette.LanternFlame:Palette.MoonShaft);
            var node=MaterialLibrary.Group(parent,name,Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
        }
    }
}
