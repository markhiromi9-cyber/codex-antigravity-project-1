using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CrimsonKagura
{
    // The COLLADA carries the raised-arm fitting and its artist normals alongside
    // the bind pose. Convert those authoring channels to native GPU blend shapes
    // before the outline importer consumes the spare UV channel.
    sealed class MaidenShoulderFitting : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => -100;
        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (assetPath != "Assets/Resources/Characters/StarMaiden.dae") return;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.name != "Anatomy") continue;
                var mesh=skin.sharedMesh;
                var xy=new List<Vector2>(mesh.vertexCount);
                var z=new List<Vector2>(mesh.vertexCount);
                var fittedNormals=new List<Vector2>(mesh.vertexCount);
                mesh.GetUVs(1,xy);
                mesh.GetUVs(2,z);
                mesh.GetUVs(3,fittedNormals);
                if (xy.Count!=mesh.vertexCount || z.Count!=mesh.vertexCount || fittedNormals.Count!=mesh.vertexCount)
                    throw new System.InvalidOperationException("The shoulder fitting channels are missing from StarMaiden/Anatomy.");
                var vertices=mesh.vertices;
                var normals=mesh.normals;
                for (int side=-1;side<=1;side+=2)
                {
                    var offsets=new Vector3[vertices.Length];
                    var normalOffsets=new Vector3[vertices.Length];
                    for (int i=0;i<vertices.Length;i++)
                    {
                        var p=vertices[i];
                        if (p.x*side<.045f || p.y<1.24f || p.y>1.49f) continue;
                        offsets[i]=new Vector3(xy[i].x-.5f,xy[i].y-.5f,z[i].x-.5f);
                        normalOffsets[i]=DecodeNormal(fittedNormals[i])-normals[i];
                    }
                    mesh.AddBlendShapeFrame(side<0?"LiftL":"LiftR",100,offsets,normalOffsets,null);
                }
                xy.Clear();
                for(int channel=1;channel<=3;channel++)mesh.SetUVs(channel,xy);
            }
        }

        static Vector3 DecodeNormal(Vector2 uv)
        {
            float x=uv.x*2-1, y=uv.y*2-1;
            var n=new Vector3(x,y,1-Mathf.Abs(x)-Mathf.Abs(y));
            float fold=Mathf.Clamp01(-n.z);
            n.x+=n.x>=0?-fold:fold;
            n.y+=n.y>=0?-fold:fold;
            return n.normalized;
        }
    }
}
