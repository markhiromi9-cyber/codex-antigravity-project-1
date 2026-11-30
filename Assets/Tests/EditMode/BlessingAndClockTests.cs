using NUnit.Framework;
namespace CrimsonKagura.Tests
{
    public class BlessingAndClockTests
    {
        [Test] public void MirrorBlessingAcceptsLateGoldButNeverCrimson()
        {
            var s=new CombatSimulation();s.Bless(Charm.Mirror);s.Press(Move.Parry);
            s.Tick(.1f,false);s.Tick(.115f,false);
            Assert.AreEqual(Defense.Mirror,s.Incoming(16,false,true));
            Assert.AreEqual(Defense.Hit,s.Incoming(16,true,true));
        }
        [Test] public void InariSlowsOnlyWorldAndStopsAtExpiry()
        {
            var s=new CombatSimulation();s.Bless(Charm.Inari);s.Press(Move.Dodge);s.Tick(.05f,false);
            Assert.AreEqual(Defense.Insight,s.Incoming(22,true,false));
            s.Tick(.06f,false);Assert.Zero(s.WorldDt);Assert.Zero(s.PlayerDt);
            s.Tick(2.7f,false);Assert.AreEqual(.88f,s.WorldDt,.001f);Assert.Zero(s.Witch);
        }
        [Test] public void UltimateRequiresFullMeterAndMoonRefundsOnce()
        {
            var s=new CombatSimulation();s.Bless(Charm.Moon);s.Press(Move.Ultimate);s.Tick(.01f,false);
            Assert.AreEqual(Move.Idle,s.Action);
            int hits=0;s.Pulse+=(move,index)=>hits++;s.Spirit=100;s.Press(Move.Ultimate);
            for(int i=0;i<190;i++)s.Tick(.01f,false);
            Assert.AreEqual(6,hits);Assert.AreEqual(30,s.Spirit);
        }
        [Test] public void SealsExpireOnWorldTime()
        {
            var b=new EnemyBrain(Yokai.Ronin);b.Hurt(1,1,true);b.Tick(7.9f);Assert.AreEqual(1,b.Seals);
            b.Tick(.11f);Assert.AreEqual(0,b.Seals);
        }
    }
}
