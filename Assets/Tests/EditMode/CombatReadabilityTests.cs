using NUnit.Framework;
using UnityEngine;

namespace CrimsonKagura.Tests
{
    public class CombatReadabilityTests
    {
        [TestCase(Move.Dodge)]
        [TestCase(Move.Parry)]
        public void DefenseInterruptsLightStartup(Move move)
        {
            var sim=new CombatSimulation();
            sim.Press(Move.Light);sim.Tick(.055f,false);
            sim.Press(move);sim.Tick(.001f,false);
            Assert.AreEqual(move,sim.Action);
        }

        [Test] public void SimultaneousHitsRespectProtectionWindow()
        {
            var sim=new CombatSimulation();
            Assert.AreEqual(Defense.Hit,sim.Incoming(10,false,false));
            sim.Tick(.249f,false);
            Assert.AreEqual(Defense.Evade,sim.Incoming(24,true,false));
            sim.Tick(.002f,false);
            Assert.AreEqual(Defense.Hit,sim.Incoming(10,false,false));
            Assert.AreEqual(80,sim.Hp);
        }

        [Test] public void LowSpiritCardHasASharedCooldown()
        {
            var sim=new CombatSimulation{Spirit=5};
            sim.Press(Move.Ofuda);sim.Tick(.01f,false);
            Assert.IsTrue(sim.FreeOfuda);Assert.AreEqual(5,sim.Spirit);
            sim.Tick(.4f,false);sim.Press(Move.Ofuda);sim.Tick(.01f,false);
            Assert.AreEqual(Move.Idle,sim.Action);
            sim.Tick(1,false);sim.Press(Move.Ofuda);sim.Tick(.01f,false);
            Assert.AreEqual(Move.Ofuda,sim.Action);Assert.AreEqual(5,sim.Spirit);
        }

        [Test] public void LateDodgeAgainstNormalStrikeAlsoRewardsInsight()
        {
            var sim=new CombatSimulation();
            sim.Press(Move.Dodge);sim.Tick(.14f,false);
            Assert.AreEqual(Defense.Insight,sim.Incoming(13,false,false));
        }
    }
}
