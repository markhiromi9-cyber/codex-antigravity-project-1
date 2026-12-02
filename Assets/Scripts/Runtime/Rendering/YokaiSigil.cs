using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    public static class YokaiSigil
    {
        static Mesh glyph;
        static Material gold, vermilion;

        public static MeshRenderer Build(Transform root)
        {
            if(!glyph)glyph=Engrave();
            var filter=root.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=glyph;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Pigment(false);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return renderer;
        }

        public static Material Pigment(bool danger)
        {
            if(!gold || !vermilion)
            {
                var shader=Resources.Load<Shader>("FestivalSigil");
                gold=new Material(shader){name="Parry · gilded seal"};
                vermilion=new Material(shader){name="Danger · vermilion seal"};
                gold.SetColor("_Ink",Palette.KaguraGold*2.6f);
                vermilion.SetColor("_Ink",Palette.DangerCrimson*3f);
            }
            return danger?vermilion:gold;
        }

        static Mesh Engrave()
        {
            var vertices=new List<Vector3>();
            var colors=new List<Color>();
            var faces=new List<int>();
            void Triangle(Vector2 a,Vector2 b,Vector2 c,float light)
            {
                int first=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
                for(int k=0;k<3;k++){faces.Add(first+k);colors.Add(new Color(light,light,light,1));}
            }
            Vector2 Polar(float angle,float radius)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            for(int i=0;i<96;i++)
            {
                float a=i*Mathf.PI/48,b=(i+1)*Mathf.PI/48;
                float radius=i%24<19?.31f:.265f;
                Triangle(Polar(a,radius),Polar(b,radius),Polar(a,radius-.014f),.8f);
                Triangle(Polar(b,radius),Polar(b,radius-.014f),Polar(a,radius-.014f),.8f);
            }
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var tip=Polar(a,i%2==0?.47f:.22f);
                var l=Polar(a-.46f,.097f);var r=Polar(a+.46f,.097f);
                Triangle(Vector2.zero,l,tip,1);Triangle(Vector2.zero,tip,r,.54f);
            }
            var mesh=new Mesh{name="Engraved eight-point warning"};
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(faces,0);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*1.2f);return mesh;
        }
    }
}
