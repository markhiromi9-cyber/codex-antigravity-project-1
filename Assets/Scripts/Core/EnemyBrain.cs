using UnityEngine;

namespace CrimsonKagura
{
    public enum Yokai { Wisp, Soldier, Ronin, Avatar }
    public enum Pattern { Fire, Cut, Thrust, Triple, Slam, Volley, Draw, Quake, Dance }
    public sealed class EnemyBrain
    {
        public readonly Yokai Kind;
        public readonly int MaxHp, Limit;
        public float Hp, Posture, Broken, Transition;
        public bool Enraged;
        public int Seals;
        float sealLife;
        int turn;
        public EnemyBrain(Yokai kind)
        {
            Kind = kind;
            MaxHp = new[] {55,120,280,900}[(int)kind];
            Limit = new[] {40,85,150,240}[(int)kind];
            Hp = MaxHp;
        }
        public void Tick(float dt)
        {
            Transition = Mathf.Max(0, Transition-dt);
            if ((sealLife -= dt) <= 0) Seals = 0;
            if (Broken > 0 && (Broken -= dt) <= 0) Posture = 0;
        }
        public bool Hurt(float damage, float posture, bool seal = false, bool heavy = false)
        {
            if (Transition > 0 || Hp <= 0) return false;
            if (seal) { Seals++; sealLife = 8; }
            bool burst = Seals >= 5 || (heavy && Seals >= 3);
            if (burst) { damage += 45; posture += 40; Seals = 0; }
            Hp = Mathf.Max(0, Hp-damage);
            Posture = Mathf.Min(Limit, Posture + posture);
            if (Posture >= Limit && Broken <= 0) Broken = 4;
            if (Kind == Yokai.Avatar && !Enraged && Hp <= MaxHp/2 && Hp > 0)
            { Enraged = true; Transition = 1.5f; Broken = Posture = 0; turn = 3; }
            return burst;
        }
        public Pattern Next()
        {
            int i = turn++;
            switch (Kind)
            {
                case Yokai.Wisp: return Pattern.Fire;
                case Yokai.Soldier: return i%2 == 0 ? Pattern.Cut : Pattern.Thrust;
                case Yokai.Ronin: return i%2 == 0 ? Pattern.Triple : Pattern.Slam;
                default: return new[] {Pattern.Cut, Pattern.Volley, Pattern.Draw, Pattern.Quake, Pattern.Dance}[i%(Enraged ? 5 : 3)];
            }
        }
        public static int Reflect(int damage) => 2 * damage;
    }
}
