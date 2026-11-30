using NUnit.Framework;
namespace CrimsonKagura.Tests
{
    public class ProgressionAndScoreTests
    {
        [Test] public void CampaignRequiresTwoWavesThenThreeStonesThenBoss()
        {
            var s=new StageProgression();s.ClearWave();s.ClearWave();Assert.AreEqual(Stage.PathBlessing,s.Area);
            s.Choose();s.ClearWave();s.ClearWave();Assert.AreEqual(Stage.Court,s.Area);s.ClearWave();
            Assert.AreEqual(Stage.CourtBlessing,s.Area);s.Choose();Assert.AreEqual(Stage.Altar,s.Area);
            s.ClearWave();Assert.AreEqual(Stage.Cleared,s.Area);
        }
        [Test] public void BlessingsExcludeOwnedAndApplyOnce()
        {
            var sim=new CombatSimulation();sim.Bless(Charm.Blossom);sim.Bless(Charm.Blossom);
            Assert.AreEqual(140,sim.Hp);sim.Bless(Charm.Moon);sim.Gain(10);Assert.AreEqual(44,sim.Spirit);
            var offer=sim.Charms.Draw(new System.Random(1));CollectionAssert.AllItemsAreUnique(offer);Assert.AreEqual(3,offer.Length);
            CollectionAssert.DoesNotContain(offer,Charm.Blossom);
        }
        [Test] public void FastPreciseClearEarnsS()
        {
            var s=new ScoreCalculator{Seconds=355,Precise=6,Finishes=1};
            for(int i=0;i<10;i++)s.Hit();Assert.AreEqual("S",s.Rank);s.Hurt();Assert.Zero(s.Chain);Assert.AreEqual(10,s.Best);
        }
    }
}
