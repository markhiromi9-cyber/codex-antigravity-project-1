using System;
using UnityEngine;

namespace CrimsonKagura
{
    public enum Defense { Hit, Guard, Mirror, Evade, Insight }
    public sealed class CombatSimulation
    {
        public readonly BlessingCatalog Charms = new BlessingCatalog();
        public readonly ScoreCalculator Score = new ScoreCalculator();
        public readonly InputBuffer Buffer = new InputBuffer();
        public float Hp = 100, Spirit = 30, Stamina = 100;
        public float MaxHp => Charms.Has(Charm.Blossom) ? 140 : 100;
        public float Witch, Freeze, Age, PlayerDt, WorldDt;
        public Move Action { get; private set; }
        public int Combo { get; private set; }
        public Strike Data => CombatConfig.For(Action, Combo);
        public bool Active => Action != Move.Idle && Age >= Data.Startup && Age < Data.Startup + Data.Active;
        public event Action<Move> Started;
        public event Action<Move,int> Pulse;
        double now, lastLight = -10;
        float rest, hitProtection, ofudaCooldown;
        public bool FreeOfuda { get; private set; }
        int pulses;
        public void Press(Move move) => Buffer.Press(move, now);
        public void Gain(float amount) => Spirit = Mathf.Clamp(Spirit + amount * (Charms.Has(Charm.Moon) ? 1.4f : 1),0,100);
        public void Bless(Charm charm) { if (Charms.Add(charm) && charm == Charm.Blossom) Hp += 40; }
        public void Tick(float raw, bool canFinish)
        {
            now += raw;
            float stopped = Mathf.Min(raw, Freeze);
            Freeze -= stopped;
            PlayerDt = raw - stopped;
            float slow = Mathf.Min(PlayerDt, Witch);
            WorldDt = PlayerDt - .7f * slow;
            Witch -= slow;
            if (PlayerDt <= 0) return;
            Score.Tick(PlayerDt);
            rest -= PlayerDt;
            hitProtection -= PlayerDt;
            ofudaCooldown -= PlayerDt;
            if (rest <= 0) Stamina = Mathf.Min(100, Stamina+38*PlayerDt);
            Move input = Buffer.Peek(now);
            bool defensiveCancel = Action == Move.Light && (input == Move.Dodge || input == Move.Parry);
            if (input != Move.Idle && (Action == Move.Idle || defensiveCancel || Age >= Data.Startup+Data.Active))
            {
                Buffer.Clear();
                var next = CombatConfig.For(input,0);
                bool freeOfuda = input == Move.Ofuda && Spirit < -next.Spirit && ofudaCooldown <= 0;
                if ((freeOfuda || Spirit >= -next.Spirit) && (input != Move.Dodge || Stamina >= 22) && (input != Move.Finish || canFinish))
                {
                    if (input == Move.Light) { Combo = now-lastLight < .85 ? (Combo+1)%4 : 0; lastLight = now; }
                    FreeOfuda = freeOfuda;
                    if (freeOfuda) ofudaCooldown = 1.2f;
                    else if (next.Spirit < 0) Spirit += next.Spirit;
                    if (input == Move.Dodge) { Stamina -= 22; rest = .55f; }
                    if (input == Move.Ultimate && Charms.Has(Charm.Moon)) Spirit += 30;
                    Action = input; Age = 0; pulses = 0; Started?.Invoke(input);
                }
            }
            if (Action == Move.Idle) return;
            Age += PlayerDt;
            var data = Data;
            while (pulses < data.Hits && Age >= data.Startup + data.Active*pulses/data.Hits)
                { int index = pulses++; Pulse?.Invoke(Action, index); }
            if (Age >= data.Startup + data.Active + data.Recovery) Action = Move.Idle;
        }
        public Defense Incoming(int damage, bool danger, bool guard)
        {
            if (Action == Move.Finish || Action == Move.Ultimate) return Defense.Evade;
            if (Action == Move.Dodge && Age <= .2f)
            {
                if (Age > .18f || Witch > 0) return Defense.Evade;
                Witch = Charms.Has(Charm.Inari) ? 2.6f : 1.8f;
                Freeze = .06f; Gain(20); RewardDefense();
                return Defense.Insight;
            }
            if (!danger && Action == Move.Parry && Age <= (Charms.Has(Charm.Mirror) ? .22f : .16f))
            {
                Gain(25); Freeze = .11f; RewardDefense(); return Defense.Mirror;
            }
            if (hitProtection > 0) return Defense.Evade;
            if (!danger && guard && Stamina >= 10)
            { Hp = Mathf.Max(0, Hp-damage*.3f); Stamina -= 10; rest = .55f; return Defense.Guard; }
            hitProtection = .25f; Hp = Mathf.Max(0, Hp-damage); Score.Hurt(); return Defense.Hit;
        }
        void RewardDefense() { Stamina = Mathf.Min(100, Stamina+30); Score.Precise++; }
        public static bool InArc(Vector3 forward, Vector3 delta, float radius, float angle)
        {
            delta.y = 0;
            return delta.sqrMagnitude <= radius*radius && Vector3.Angle(forward,delta) <= angle*.5f;
        }
    }
}
