using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public static class ShrineEnvironmentBuilder
    {
        public static Vector3 Stone(int i) => new Vector3(i == 1 ? 12 : -10, 0, 53 + 12*i);

        public static void Build(Transform parent)
        {
            var env = Group(parent, "Shrine grounds", Vector3.zero);
            Ground(env, "Pilgrim road", new Vector3(0,-.35f,20), new Vector3(24,.7f,52), "Forest floor");
            Ground(env, "Lantern court", new Vector3(0,-.35f,69), new Vector3(48,.7f,48), "Court slate");
            var altar = Part(env,"Ritual dais",PrimitiveType.Cylinder,new Vector3(0,-.35f,112),
                new Vector3(44,.35f,44),Palette.ShrineStone,0,true);
            altar.GetComponent<Renderer>().sharedMaterial = ShrineArt.Surface("Altar stone");

            Ground(env,"Processional pavement",new Vector3(0,.012f,20),new Vector3(6,.035f,51.6f),"Pilgrim flagstones",false);
            Ground(env,"Approach terrace",new Vector3(0,-.41f,95),new Vector3(48,.8f,8),"Court slate");
            Ground(env,"Upper terrace",new Vector3(0,-.42f,101),new Vector3(42,.8f,6),"Court slate");
            ShrineArt.Place(env, "AstralInlay", new Vector3(0,0,112));
            // Beyond the navigable court, recess the ground and plant its border to frame the route.
            Ground(env,"Woodland hollow",new Vector3(0,-1.25f,62),new Vector3(530,.46f,550),"Forest floor",false);
            BuildApproach(env);
            BuildCourtyard(env);
            BuildSanctuary(env);
            ShrineArt.Place(env,"ForestBanks",Vector3.zero,castShadows:false);
            BuildGrove(env);

            Part(env,"Crimson moon",PrimitiveType.Sphere,new Vector3(4,30,165),
                Vector3.one*17,Palette.DangerCrimson,1.4f);
        }

        static void BuildApproach(Transform env)
        {
            for (int row=0;row<9;row++)
            {
                int z = row*5;
                ShrineArt.Place(env,"Gate",new Vector3(0,0,z));
                for (int side=-1;side<=1;side+=2)
                {
                    Solid(env,"Vermilion pillar",new Vector3(side*4,2.5f,z),new Vector3(.65f,5,.68f));
                    if (row%2==0) Lantern(env,side*6,z+2);
                    ShrineArt.Place(env,"Meadow",new Vector3(side*(5.3f+row%3),0,z-1),row*72+side*33,.85f);
                }
            }
        }

        static void BuildCourtyard(Transform env)
        {
            for (int i=0;i<3;i++)
            {
                Vector3 stone = Stone(i);
                var crystal = Part(env,"Seal "+(i+1),PrimitiveType.Cylinder,stone+Vector3.up,new Vector3(2,1,2),Palette.MiasmaViolet,0,true);
                // Keep the cylinder mesh on its original MeshCollider; only the visible geometry changes.
                crystal.GetComponent<MeshFilter>().sharedMesh = ShrineArt.MeshFrom("SealCrystal");
                crystal.GetComponent<Renderer>().sharedMaterial = ShrineArt.Surface("Dormant crystal");
                ShrineArt.Place(env,"SealPlinth",stone);
                Lantern(env,stone.x+3,stone.z);
            }
            Solid(env,"Purification basin",new Vector3(-17,.8f,72),new Vector3(4,1.6f,2));
            ShrineArt.Place(env,"Chozuya",new Vector3(-17,0,72));
            Part(env,"Water",PrimitiveType.Cube,new Vector3(-17,1.265f,72),new Vector3(3.51f,.025f,1.53f),Palette.SpiritCyan,.22f);
            ShrineArt.Place(env,"EmaStand",new Vector3(18,0,74));
            for (int side=-1;side<=1;side+=2)
            {
                // Traversal geometry follows the original square-to-round transition.
                Ground(env,"Court parapet",new Vector3(side*23.7f,.55f,95),new Vector3(.55f,1.1f,8),"Rail lacquer");
                Ground(env,"Outer balustrade",new Vector3(side*20.7f,.55f,101),new Vector3(.6f,1.1f,6),"Rail lacquer");
                Ground(env,"Corner rail",new Vector3(side*22.5f,.55f,98.8f),new Vector3(3.1f,1.1f,.5f),"Rail lacquer");
                Ground(env,"Altar rail",new Vector3(side*20.2f,.55f,104),new Vector3(1.8f,1.1f,.5f),"Rail lacquer");
                Lantern(env,side*14,101); Lantern(env,side*17,115); Lantern(env,side*10,126);
            }
        }

        static void BuildSanctuary(Transform env)
        {
            Solid(env,"Inner sanctuary",new Vector3(0,3,132),new Vector3(14,6,8));
            ShrineArt.Place(env,"Honden",new Vector3(0,0,132));
            var cherry = ShrineArt.Place(env,"FloweringCherry",new Vector3(-12,0,120),18,1.22f);
            cherry.name = "Ancient cherry";
            ShrineArt.Place(env,"FloweringCherry",new Vector3(18,0,122),136,.81f);
        }

        static void BuildGrove(Transform env)
        {
            // Duplicate imported meshes by reference. Geometry stays deterministic for local and baked scenes.
            for (int side=-1;side<=1;side+=2)
            {
                for (int i=0;i<20;i++)
                {
                    float z=-6+i*7.7f;
                    float edge=z<44 ? 13 : 25;
                    float x=side*(edge+1.6f*Mathf.Sin(i*2.37f));
                    ShrineArt.Place(env,"Cedar",new Vector3(x,-1,z),i*71+side*17,.72f+.09f*(i%5));
                    if (i%2==0)
                        ShrineArt.Place(env,"Cedar",new Vector3(x+side*(7+i%4),-.18f,z+3),i*35+21,.87f+.055f*(i%5));
                    if (i%3==0)
                        ShrineArt.Place(env,"OrchardCherry",new Vector3(x+side*1.3f,-1,z+3),i*39,.61f+.12f*(i%2));
                }
            }
        }

        static void Solid(Transform parent,string name,Vector3 center,Vector3 size)
        {
            var bounds=Group(parent,name,center).gameObject.AddComponent<BoxCollider>();
            bounds.size=size;
        }

        static void Ground(Transform parent,string name,Vector3 center,Vector3 size,string finish,bool solid=true)
        {
            var piece=Part(parent,name,PrimitiveType.Cube,center,size,Palette.ShrineStone,0,solid);
            piece.GetComponent<MeshRenderer>().sharedMaterial=ShrineArt.Surface(finish);
        }

        static void Lantern(Transform env,float x,float z)
        {
            ShrineArt.Place(env,"Kasuga",new Vector3(x,0,z));
            var lamp=Group(env,"Candle",new Vector3(x,1.68f,z)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point; lamp.color=Color.Lerp(Palette.KaguraGold,Palette.ToriiVermilion,.17f);
            lamp.range=9.5f; lamp.intensity=7.2f;
        }

        public static NavMeshSurface Bake(Transform env)
        {
            var surface=env.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.Children;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            return surface;
        }
    }
}
