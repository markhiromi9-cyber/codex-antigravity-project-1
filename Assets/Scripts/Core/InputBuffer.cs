namespace CrimsonKagura
{
    public sealed class InputBuffer
    {
        Move latest;
        double expires;
        public void Press(Move move, double now) { latest = move; expires = now + .180; }
        public Move Peek(double now) => now <= expires ? latest : Move.Idle;
        public void Clear() => latest = Move.Idle;
    }
}
