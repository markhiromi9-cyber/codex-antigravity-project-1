using System.Collections.Generic;
using UnityEngine;

namespace CrimsonKagura
{
    public static class ShrineArt
    {
        const string Folder = "PaintedShrine/";
        static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();

        // A model has one shared mesh per painted surface. Rigid parts do not need runtime batching or colliders.
        public static Transform Place(Transform parent, string assetName, Vector3 position, float yaw = 0, float scale = 1)
        {
            var source = Resources.Load<GameObject>(Folder + assetName);
            var instance = UnityEngine.Object.Instantiate(source, parent, false);
            instance.name = assetName;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            instance.transform.localScale = Vector3.one * scale;
            foreach (var part in instance.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = Surface(part.name);
            return instance.transform;
        }

        public static Mesh MeshFrom(string assetName)
        {
            return Resources.Load<GameObject>(Folder + assetName).GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        public static Material Surface(string kind)
        {
            if (paints.TryGetValue(kind, out var existing) && existing) return existing;
            var neutral = Color.white;
            switch (kind)
            {
                case "PineSpray":
                case "CherrySpray":
                    var canopy = new Material(Resources.Load<Shader>(Folder + "CanopyInk")) { name = "Painted " + kind, enableInstancing = true };
                    canopy.SetTexture("_Surface", Resources.Load<Texture2D>(Folder + kind));
                    paints[kind] = canopy;
                    return canopy;
                case "Pilgrim flagstones": return Paint(kind, neutral, "Slate", .235f, 1, .98f, vertexPaint: false, laidStone: true);
                case "Court slate": return Paint(kind, neutral, "Slate", .20f, 1, .96f, vertexPaint: false, laidStone: true);
                case "Altar stone": return Paint(kind, Palette.ShrineStone, "Slate", .20f, .96f, .85f, vertexPaint: false, laidStone: true);
                case "Forest floor": return Paint(kind, Color.Lerp(Palette.ShrineStone, Palette.Sky, .54f), "Slate", .48f, .85f, .13f, vertexPaint: false);
                case "Rail lacquer": return Paint(kind, Palette.SacredTimber, "Lacquer", .53f, .60f, .4f, vertexPaint: false);
                case "Stone": return Paint(kind, neutral, "Slate", .48f, .57f, .20f);
                case "Timber": return Paint(kind, neutral, "Lacquer", .55f, .47f, .25f);
                case "Tile": return Paint(kind, neutral, "Kawara", .39f, .87f, .73f);
                case "Brocade": return Paint(kind, neutral, "BrocadeWeave", 1.35f, 1, .98f);
                case "Glow": return Paint(kind, neutral, emission: Palette.KaguraGold * 1.1f);
                case "Dormant crystal": return Paint(kind, Palette.MiasmaViolet, emission: Palette.MiasmaViolet * .28f, vertexPaint: false);
                case "Awakened crystal": return Paint(kind, Palette.KaguraGold, emission: Palette.KaguraGold * .85f, vertexPaint: false);
                default: return Paint(kind, neutral);
            }
        }

        static Material Paint(string name, Color tint, string texture = null, float scale = 1,
            float coverage = 0, float saturation = 0, Color emission = default, bool vertexPaint = true, bool laidStone = false)
        {
            var shader = Resources.Load<Shader>(Folder + "ShrinePigment");
            var material = new Material(shader) { name = "Painted " + name, enableInstancing = true };
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_VertexPaint", vertexPaint ? 1 : 0);
            material.SetColor("_EmissionColor", emission);
            if (texture != null) material.SetTexture("_Surface", Resources.Load<Texture2D>(Folder + texture));
            material.SetFloat("_MapScale", scale);
            material.SetFloat("_MapStrength", coverage);
            material.SetFloat("_Saturation", saturation);
            material.SetFloat("_LaidStone", laidStone ? 1 : 0);
            paints[name] = material;
            return material;
        }
    }
}
