using UnityEngine;
using System.Collections.Generic;

namespace CrimsonKagura
{
    public sealed class SlashRibbonRenderer : MonoBehaviour
    {
        readonly List<Vector3> vertices=new List<Vector3>(32);
        readonly List<int> indices=new List<int>(90);
        readonly List<Color> colors=new List<Color>(32);
        readonly List<Vector2> inkUV=new List<Vector2>(32);
        Mesh mesh;
        public void Build()
        {
            mesh=new Mesh {name="Gohei ribbon"}; mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("SpiritRibbon"));
        }
        public void Sample(Vector3 root,Vector3 tip,bool active)
        {
            if(!active && vertices.Count==0) return;
            if(vertices.Count>=24 || !active) vertices.RemoveRange(0,2);
            if(active){ vertices.Add(transform.InverseTransformPoint(root)); vertices.Add(transform.InverseTransformPoint(tip)); }
            indices.Clear(); colors.Clear(); inkUV.Clear();
            for(int i=0;i<vertices.Count;i++)
            {
                Color c=Palette.SpiritCyan*2; c.a=(i/2+1f)/(vertices.Count/2)*.8f; colors.Add(c);
                inkUV.Add(new Vector2((float)(i/2)/Mathf.Max(1,vertices.Count/2-1),i%2));
                if(i>=2){indices.Add(i-2);indices.Add(i%2==0?i-1:i);indices.Add(i%2==0?i:i-1);}
            }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0,inkUV); mesh.SetTriangles(indices,0);
        }
        void OnDestroy(){if(mesh) Destroy(mesh);}
    }
}
