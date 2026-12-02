using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CrimsonKagura
{
    // Store weld normals in tangent space so Unity skinning rotates the ink with each bone.
    // The fourth component suppresses extrusion on coincident, opposite-facing cloth linings.
    public sealed class CharacterOutlineNormals : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Characters/";

        public override uint GetVersion() => 2;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal)) return;
            var visited = new HashSet<Mesh>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh && visited.Add(filter.sharedMesh)) Bake(filter.sharedMesh);
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (skin.sharedMesh && visited.Add(skin.sharedMesh)) Bake(skin.sharedMesh);
        }

        struct Weld
        {
            public Vector3 sum;
            public Vector3 first;
            public bool lining;
        }

        static void Bake(Mesh mesh)
        {
            var positions = mesh.vertices;
            var normals = mesh.normals;
            if (normals.Length != positions.Length) return;
            var tangents = mesh.tangents;
            var keys = new Vector3Int[positions.Length];
            var welds = new Dictionary<Vector3Int, Weld>(positions.Length);
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = Vector3Int.RoundToInt(positions[i] * 50000f);
                if (!welds.TryGetValue(keys[i], out var weld)) weld.first = normals[i];
                weld.sum += normals[i];
                weld.lining |= Vector3.Dot(weld.first, normals[i]) < -.62f;
                welds[keys[i]] = weld;
            }
            var baked = new List<Vector4>(positions.Length);
            for (int i = 0; i < keys.Length; i++)
            {
                var weld = welds[keys[i]];
                var normal = weld.sum.sqrMagnitude > .0001f ? weld.sum.normalized : normals[i];
                var value = new Vector4(normal.x, normal.y, normal.z, 2);
                if (tangents.Length == keys.Length)
                {
                    Vector3 t = tangents[i];
                    if (t.sqrMagnitude > .5f)
                    {
                        var b = Vector3.Cross(normals[i], t) * tangents[i].w;
                        value = new Vector4(Vector3.Dot(t, normal), Vector3.Dot(b, normal),
                            Vector3.Dot(normals[i], normal), 1);
                    }
                }
                if (weld.lining) value.w = -1;
                baked.Add(value);
            }
            mesh.SetUVs(1, baked);
        }
    }
}