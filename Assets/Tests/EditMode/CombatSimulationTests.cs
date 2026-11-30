using NUnit.Framework;
using UnityEngine;
namespace CrimsonKagura.Tests
{
    public class CombatSimulationTests
    {
        [Test] public void BufferExpiresAfter180Milliseconds()
        {
            var b=new InputBuffer();b.Press(Move.Light,0);b.Press(Move.Parry,.1);
            Assert.AreEqual(Move.Parry,b.Peek(.28));Assert.AreEqual(Move.Idle,b.Peek(.281));
        }
        [Test] public void FourSwingsEmitOneOneTwoOneContacts()
        {
            var sim=new CombatSimulation();int hits=0;sim.Pulse+=(m,i)=>hits++;
            for(int n=0;n<4;n++){sim.Press(Move.Light);for(int f=0;f<65;f++)sim.Tick(.01f,false);Assert.AreEqual(n,sim.Combo);}
            Assert.AreEqual(5,hits);
        }
        [TestCase(.159f,Defense.Mirror)][TestCase(.161f,Defense.Hit)]
        public void MirrorTiming(float age,Defense expected)
        {
            var sim=new CombatSimulation();sim.Press(Move.Parry);sim.Tick(age,false);
            Assert.AreEqual(expected,sim.Incoming(20,false,false));
        }
        [TestCase(.179f,Defense.Insight)][TestCase(.181f,Defense.Evade)]
        public void DodgeTiming(float age,Defense expected)
        {
            var sim=new CombatSimulation();sim.Press(Move.Dodge);sim.Tick(.001f,false);sim.Tick(age-.001f,false);
            Assert.AreEqual(expected,sim.Incoming(20,true,false));
            if(expected==Defense.Insight){sim.Tick(.16f,false);Assert.AreEqual(.1f,sim.PlayerDt,.0001);Assert.AreEqual(.03f,sim.WorldDt,.0001);}
        }
        [Test] public void BufferedDefenseCancelsRecovery()
        {
            var sim=new CombatSimulation();sim.Press(Move.Light);sim.Tick(.1f,false);sim.Press(Move.Dodge);
            sim.Tick(.1f,false);sim.Tick(.01f,false);Assert.AreEqual(Move.Dodge,sim.Action);
        }
        [Test] public void SealBurstConsumesFiveOrHeavyOnThree()
        {
            var e=new EnemyBrain(Yokai.Avatar);
            for(int i=0;i<4;i++)Assert.False(e.Hurt(9,8,true));
            Assert.True(e.Hurt(9,8,true));Assert.AreEqual(810,e.Hp);Assert.AreEqual(80,e.Posture);
            for(int i=0;i<3;i++)e.Hurt(1,1,true);
            Assert.True(e.Hurt(34,32,false,true));Assert.Zero(e.Seals);
        }
        [Test] public void ArcRejectsBackAndOutOfRange()
        {
            Assert.False(CombatSimulation.InArc(Vector3.forward,Vector3.back,3,110));
            Assert.False(CombatSimulation.InArc(Vector3.forward,Vector3.forward*4,3,360));
        }
    }
}
