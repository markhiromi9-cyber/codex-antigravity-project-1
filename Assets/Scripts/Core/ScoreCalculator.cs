using UnityEngine;

namespace CrimsonKagura
{
    public sealed class ScoreCalculator
    {
        public int Chain, Best, Precise, Finishes, Wounds;
        public float Seconds;
        float grace;
        public void Tick(float dt) { Seconds += dt; if ((grace -= dt) <= 0) Chain = 0; }
        public void Hit() { grace = 3; Best = Mathf.Max(Best, ++Chain); }
        public void Hurt() { Chain = 0; Wounds++; }
        public string Style => Chain >= 36 ? "SS" : Chain >= 24 ? "S" : Chain >= 16 ? "A" : Chain >= 9 ? "B" : Chain >= 4 ? "C" : "D";
        public int Points => Mathf.Max(0, 1200 - (int)Mathf.Max(0, Seconds-360)*3) + Precise*150 + Finishes*200 + Best*18 - Wounds*65;
        public string Rank => Points >= 2200 ? "S" : Points >= 1550 ? "A" : Points >= 950 ? "B" : "C";
    }
}
