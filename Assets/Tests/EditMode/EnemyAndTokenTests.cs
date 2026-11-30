using NUnit.Framework;
namespace CrimsonKagura.Tests
{
    public class EnemyAndTokenTests
    {
        [Test] public void TwoTokensReclaimAfterRelease()
        {
            var tokens=new AttackTokenCoordinator();Assert.True(tokens.Claim(1));Assert.True(tokens.Claim(1));
            Assert.True(tokens.Claim(2));Assert.False(tokens.Claim(3));tokens.Release(1);Assert.True(tokens.Claim(3));
        }
        [Test] public void ReflectedFireDefeatsWisp()
        {
            var w=new EnemyBrain(Yokai.Wisp);w.Hurt(EnemyBrain.Reflect(28),0);Assert.Zero(w.Hp);
        }
        [Test] public void HalfHealthRoarProtectsThenUnlocksQuakeAndDance()
        {
            var b=new EnemyBrain(Yokai.Avatar);b.Hurt(450,0);Assert.True(b.Enraged);
            b.Hurt(100,100);Assert.AreEqual(450,b.Hp);b.Tick(1.5f);
            Assert.AreEqual(Pattern.Quake,b.Next());Assert.AreEqual(Pattern.Dance,b.Next());
            b.Hurt(10,240);Assert.AreEqual(4,b.Broken);b.Tick(4);Assert.Zero(b.Posture);
        }
    }
}
