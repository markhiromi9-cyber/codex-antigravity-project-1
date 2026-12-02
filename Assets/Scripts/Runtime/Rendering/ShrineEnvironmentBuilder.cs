using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public static class ShrineEnvironmentBuilder
    {
        public static Vector3 Stone(int i) => new Vector3(i==1 ? 12 : -10,0,53+12*i);
        public static void Build(Transform parent)
        {
            var env=Group(parent,"Shrine grounds",Vector3.zero);
            Block(env,"Pilgrim road",0,-.35f,20,24,.7f,52,Palette.ShrineStone,true);
            Block(env,"Lantern court",0,-.35f,69,48,.7f,48,Palette.ShrineStone,true);
            Part(env,"Ritual dais",PrimitiveType.Cylinder,new Vector3(0,-.35f,112),new Vector3(44,.35f,44),Palette.ShrineStone,0,true);
            for(int i=0;i<26;i++)
                Block(env,"Pilgrim flagstone",0,.012f,i*1.85f-3,6,.035f,1.75f,Color.Lerp(Palette.ShrineStone,Palette.SacredTimber,i%3*.12f+.12f));
            for(int i=0;i<9;i++)
            {
                var ridge=Part(env,"Distant ridge",PrimitiveType.Sphere,new Vector3((i-4)*28,0,157+8*(i%2)),new Vector3(49,18+i%3*8,23),Palette.Equator);
                ridge.localRotation=Quaternion.Euler(0,0,(i%3-1)*11);
            }
            for(int i=0;i<24;i++)
            {
                var yaw=Quaternion.Euler(0,i*15,0);
                var mark=Part(env,"Altar inlay",PrimitiveType.Cube,new Vector3(0,.026f,112)+yaw*Vector3.forward*16,new Vector3(.16f,.045f,2.7f),Palette.SacredTimber);
                mark.rotation=yaw;
            }
            for(int row=0; row<9; row++)
            {
                int z=row*5;
                foreach(int side in new[]{-1,1})
                {
                    Block(env,"Vermilion pillar",side*4,2.5f,z,.65f,5,.68f,Palette.ToriiVermilion,true);
                    if(row%2==0) Lantern(env,side*6,z+2);
                }
                Block(env,"Nuki",0,4.1f,z,9,.28f,.42f,Palette.ToriiVermilion);
                Block(env,"Kasagi",0,5,z,10,.46f,.8f,Palette.SacredTimber);
            }
            for(int i=0;i<3;i++)
            {
                var stone=Stone(i);
                Part(env,"Seal "+(i+1),PrimitiveType.Cylinder,stone+Vector3.up,new Vector3(2,1,2),Palette.MiasmaViolet,.45f,true);
                Lantern(env,stone.x+3,stone.z);
            }
            // The flanks of the square court meet the round altar via these stone terraces.
            Block(env,"Approach terrace",0,-.41f,95,48,.8f,8,Palette.ShrineStone,true);
            Block(env,"Upper terrace",0,-.42f,101,42,.8f,6,Palette.ShrineStone,true);
            for(int side=-1;side<=1;side+=2){
                Block(env,"Court parapet",side*23.7f,.55f,95,.55f,1.1f,8,Palette.SacredTimber,true);
                Block(env,"Outer balustrade",side*20.7f,.55f,101,.6f,1.1f,6,Palette.SacredTimber,true);
                Block(env,"Corner rail",side*22.5f,.55f,98.8f,3.1f,1.1f,.5f,Palette.SacredTimber,true);
                Block(env,"Altar rail",side*20.2f,.55f,104,1.8f,1.1f,.5f,Palette.SacredTimber,true);
                Lantern(env,side*14,101);Lantern(env,side*17,115);Lantern(env,side*10,126);
            }
            Block(env,"Purification basin",-17,.8f,72,4,1.6f,2,Palette.SacredTimber,true);
            Block(env,"Water",-17,1.63f,72,3.6f,.08f,1.6f,Palette.SpiritCyan);
            Block(env,"Prayer rack",18,2,74,5,.3f,.4f,Palette.SacredTimber);
            for(int i=0;i<7;i++) Block(env,"Ema",16+i*.6f,1.6f,74,.48f,.7f,.13f,Palette.KosodeIvory);
            Block(env,"Inner sanctuary",0,3,132,14,6,8,Palette.ToriiVermilion,true);
            for(int i=0;i<4;i++) Block(env,"Tiered roof",0,6+i*.6f,132,18-i*3,.7f,12-i*2,Palette.MoonShadow);
            var trunk=Block(env,"Ancient cherry",-12,4,120,1.3f,8,1.3f,Palette.SacredTimber);
            for(int i=0;i<7;i++)
            {
                var b=Group(env,"Bough",trunk.position+Vector3.up*(i*.6f));
                b.rotation=Quaternion.Euler(0,i*137,45);
                Part(b,"Branch",PrimitiveType.Cube,Vector3.up*2,new Vector3(.4f,5,.4f),Palette.SacredTimber);
                Part(b,"Blossom canopy",PrimitiveType.Sphere,Vector3.up*4,new Vector3(4,1.7f,3),Color.Lerp(Palette.DangerCrimson,Palette.KosodeIvory,.65f));
            }
            Part(env,"Crimson moon",PrimitiveType.Sphere,new Vector3(4,30,165),Vector3.one*17,Palette.DangerCrimson,1.4f);
        }
        public static NavMeshSurface Bake(Transform env)
        {
            var surface=env.gameObject.AddComponent<NavMeshSurface>(); surface.collectObjects=CollectObjects.Children;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders; surface.BuildNavMesh(); return surface;
        }
        static Transform Block(Transform p,string n,float x,float y,float z,float w,float h,float d,Color c,bool solid=false)
            => Part(p,n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),c,0,solid);
        static void Lantern(Transform env,float x,float z)
        {
            Block(env,"Stone lantern",x,.8f,z,.65f,1.6f,.65f,Palette.SacredTimber);
            Part(env,"Paper light",PrimitiveType.Cube,new Vector3(x,1.8f,z),Vector3.one*.8f,Palette.KaguraGold,2);
            Block(env,"Lantern roof",x,2.3f,z,1.2f,.25f,1.2f,Palette.ShrineStone);
            var lamp=Group(env,"Candle",new Vector3(x,1.85f,z)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point; lamp.color=Palette.KaguraGold; lamp.range=6; lamp.intensity=3;
        }
    }
}
