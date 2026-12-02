using System.Collections.Generic;
using UnityEngine;

namespace CrimsonKagura
{
    // Imported meshes share a vertex-painted pigment. Each named piece attaches to a motion pivot.
    public sealed class CharacterModel
    {
        static readonly Dictionary<string, CharacterModel> library = new Dictionary<string, CharacterModel>();
        static Material facePaint, starSilk;
        bool isStarMaiden;
        Yokai species;
        readonly Material[] lacquers = new Material[5];
        readonly Dictionary<string, Mesh> pieces = new Dictionary<string, Mesh>();

        public static CharacterModel Load(string name)
        {
            if (library.TryGetValue(name, out var model)) return model;
            model = new CharacterModel { isStarMaiden = name == "StarMaiden" };
            if (!model.isStarMaiden)
                model.species = (Yokai)System.Enum.Parse(typeof(Yokai), name);
            var asset = Resources.Load<GameObject>("Characters/" + name);
            foreach (var part in asset.GetComponentsInChildren<MeshFilter>(true))
                model.pieces.Add(part.name, part.sharedMesh);
            library.Add(name, model);
            return model;
        }

        public Transform Attach(Transform pivot, string name, Vector3 position)
        {
            var joint = MaterialLibrary.Group(pivot, name, position);
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = pieces[name];
            if (isStarMaiden && !starSilk)
            {
                var shader = Resources.Load<Shader>("Characters/StarSilk");
                starSilk = new Material(shader) { name = "Midnight silk, embroidery and hair" };
                starSilk.SetTexture("_Pattern", Resources.Load<Texture2D>("Characters/StarPattern"));
                starSilk.SetTexture("_NormalMap", Resources.Load<Texture2D>("Characters/StarNormal"));
                starSilk.SetTexture("_ILM", Resources.Load<Texture2D>("Characters/StarILM"));
            }
            if (isStarMaiden && name == "Face" && !facePaint)
            {
                facePaint = new Material(starSilk) { name = "Star maiden portrait" };
                facePaint.SetTexture("_FaceMap", Resources.Load<Texture2D>("Characters/MaidenFace"));
                facePaint.SetTexture("_FaceSDF", Resources.Load<Texture2D>("Characters/MaidenFaceSDF"));
                facePaint.SetFloat("_FacePaint", 1);
            }
            var renderer = joint.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = name == "Face" ? facePaint : isStarMaiden ? starSilk : EnemyPigment(name);
            return joint;
        }

        Material EnemyPigment(string meshName)
        {
            int piece = meshName switch
            {
                "Mantling" => 1,
                "ShinL" or "ShinR" => 2,
                "Sword" => 3,
                "Charms" => 4,
                _ => 0
            };
            if (lacquers[piece]) return lacquers[piece];
            var lacquer = new Material(Resources.Load<Shader>("Characters/YokaiLacquer"))
            {
                name = species + " " + meshName + " painted lacquer"
            };
            lacquer.SetFloat("_Kind", (int)species);
            lacquer.SetFloat("_Part", piece);
            lacquer.SetTexture("_Ink", Resources.Load<Texture2D>("Characters/YokaiInk"));
            lacquer.SetTexture("_NormalMap", Resources.Load<Texture2D>("Characters/YokaiNormal"));
            lacquer.SetTexture("_Finish", Resources.Load<Texture2D>("Characters/YokaiFinish"));
            lacquer.SetColor("_BurnColor", species == Yokai.Wisp ? new Color(.19f, 1.4f, 1.72f) : new Color(2.0f, .50f, .085f));
            return lacquers[piece] = lacquer;
        }
    }
}
