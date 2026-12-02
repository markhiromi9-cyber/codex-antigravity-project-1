using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    public static class OfudaPaper
    {
        static Mesh paper;
        static Material ink;

        // One folded sheet is shared by the wards and all pooled paper projectiles.
        public static Transform Hang(Transform parent, Vector3 position)
        {
            if (!paper)
            {
                var vertices = new Vector3[10];
                var uv = new Vector2[10];
                var triangles = new int[24];
                for (int row = 0; row < 5; row++)
                {
                    float t = row / 4f;
                    float bend = Mathf.Sin(t * Mathf.PI * 1.4f) * .045f;
                    float skew = t * t * .05f;
                    vertices[2*row] = new Vector3(-.25f + skew, .5f-t, bend);
                    vertices[2*row+1] = new Vector3(.25f + skew, .5f-t, bend + .012f*t);
                    uv[2*row] = new Vector2(0, 1-t);
                    uv[2*row+1] = new Vector2(1, 1-t);
                    if (row == 4) continue;
                    int a = 2*row, i = 6*row;
                    triangles[i] = a; triangles[i+1] = a+1; triangles[i+2] = a+2;
                    triangles[i+3] = a+1; triangles[i+4] = a+3; triangles[i+5] = a+2;
                }
                paper = new Mesh {name="Folded ofuda", vertices=vertices, uv=uv, triangles=triangles};
                paper.RecalculateNormals();
                ink = new Material(Resources.Load<Shader>("OfudaInk")) {name="Ink on mulberry paper"};
                ink.mainTexture = Resources.Load<Texture2D>("KaguraOfuda");
            }
            var card = MaterialLibrary.Group(parent, "Ofuda", position);
            card.gameObject.AddComponent<MeshFilter>().sharedMesh = paper;
            var renderer = card.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return card;
        }
    }
}
