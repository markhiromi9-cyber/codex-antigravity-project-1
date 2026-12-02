using System.Collections.Generic;
using UnityEngine;

namespace CrimsonKagura
{
    // Imported meshes share a vertex-painted pigment. Each named piece attaches to a motion pivot.
    public sealed class CharacterModel
    {
        static readonly Dictionary<string, CharacterModel> library = new Dictionary<string, CharacterModel>();
        static Material pigment, facePaint;
        readonly Dictionary<string, Mesh> pieces = new Dictionary<string, Mesh>();

        public static CharacterModel Load(string name)
        {
            if (library.TryGetValue(name, out var model)) return model;
            model = new CharacterModel();
            var asset = Resources.Load<GameObject>("Characters/" + name);
            foreach (var part in asset.GetComponentsInChildren<MeshFilter>(true))
                model.pieces.Add(part.name, part.sharedMesh);
            library.Add(name, model);
            return model;
        }

        public Transform Attach(Transform pivot, string name, Vector3 position)
        {
            if (!pigment)
            {
                pigment = new Material(Resources.Load<Material>("ToonPigment")) { name = "Painted silk and lacquer" };
                pigment.SetFloat("_Painted", 1);
                pigment.SetFloat("_OutlineWidth", .58f);
                pigment.SetColor("_ShadowTint", Palette.MoonShadow);
                pigment.SetColor("_OutlineColor", Palette.MoonShadow);
            }
            var joint = MaterialLibrary.Group(pivot, name, position);
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = pieces[name];
            if (name == "Face" && !facePaint)
            {
                facePaint = new Material(pigment) { name = "Shrine maiden face" };
                facePaint.SetTexture("_FaceMap", Resources.Load<Texture2D>("Characters/MaidenFace"));
                facePaint.SetFloat("_FacePaint", 1);
            }
            joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = name == "Face" ? facePaint : pigment;
            return joint;
        }
    }
}
