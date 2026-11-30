namespace CrimsonKagura
{
    public enum Move { Idle, Light, Ofuda, Charged, Dodge, Parry, Finish, Ultimate }
    public readonly struct Strike
    {
        public readonly float Startup, Active, Recovery, Freeze, Radius, Angle;
        public readonly int Damage, Posture, Spirit, Hits;
        public Strike(int start, int active, int recover, int damage, int posture, int freeze, int spirit, float radius, float angle, int hits = 1)
        {
            Startup = start / 1000f; Active = active / 1000f; Recovery = recover / 1000f;
            Damage = damage; Posture = posture; Freeze = freeze / 1000f; Spirit = spirit;
            Radius = radius; Angle = angle; Hits = hits;
        }
    }
    public static class CombatConfig
    {
        public static readonly Strike[] Light = {
            new Strike(100,90,220,14,12,40,6,2.6f,110), new Strike(90,90,230,16,14,45,7,2.7f,125),
            new Strike(110,140,260,12,10,45,10,3,360,2), new Strike(170,110,340,34,32,85,14,3.2f,360)
        };
        public static Strike For(Move move, int combo)
        {
            switch (move)
            {
                case Move.Light: return Light[combo];
                case Move.Ofuda: return new Strike(80,1,160,9,8,20,-8,20,360);
                // The input adapter has already measured the 450 ms charge.
                case Move.Charged: return new Strike(0,1,220,11,10,35,-20,20,360);
                case Move.Dodge: return new Strike(0,200,140,0,0,0,0,0,0);
                case Move.Parry: return new Strike(0,160,200,15,48,110,25,4.5f,360);
                case Move.Finish: return new Strike(120,380,200,95,0,150,15,4,360);
                case Move.Ultimate: return new Strike(280,1200,300,28,25,120,-100,8.5f,360,6);
                default: return default;
            }
        }
    }
}
