using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CrimsonKagura.Tests
{
    public class FestivalCampaignTests
    {
        [UnityTest]
        public IEnumerator ThreeActsKeepTheirTriggersWhileDefeatedActorsFade()
        {
            GameBootstrapper.Launch();
            var game=Object.FindAnyObjectByType<ShrineGameRunner>();
            game.Begin();
            var controller=game.Hero.GetComponent<CharacterController>();
            for(int encounter=0;encounter<6;encounter++)
            {
                var point=encounter<2 ? Vector3.forward*(encounter==0?12:27)
                    : encounter<5 ? ShrineEnvironmentBuilder.Stone(encounter-2)+Vector3.right*3 : Vector3.forward*100;
                Relocate(controller,point);
                yield return null;yield return null;
                var enemies=Object.FindObjectsByType<YokaiRigBuilder>(FindObjectsSortMode.None);
                Assert.IsNotEmpty(enemies,"Encounter "+encounter);
                if(encounter==0)
                {
                    var target=enemies[0];
                    Relocate(controller,target.transform.position-Vector3.forward*1.6f);
                    game.Hero.forward=Vector3.forward;
                    game.Sim.Press(Move.Light);
                    for(int frame=0;frame<240 && target.Brain.Hp==target.Brain.MaxHp;frame++)yield return null;
                    Assert.Less(target.Brain.Hp,target.Brain.MaxHp,"A live melee attack must connect");
                    game.Change(Shell.Paused);
                    Assert.AreEqual(Shell.Paused,game.State);
                    game.Change(Shell.Playing);
                }
                // The remaining HP is cleared by the fixture so every gate and reward can be checked.
                foreach(var enemy in enemies)enemy.Brain.Hurt(2000,0);
                yield return null;yield return null;
                if(encounter==0)
                    Assert.IsNotEmpty(Object.FindObjectsByType<PurificationFade>(FindObjectsSortMode.None));
                if(game.Choices!=null)game.Choose(0);
            }
            Assert.AreEqual(Stage.Cleared,game.Stage.Area);
            Assert.AreEqual(Shell.Ended,game.State);
            game.Begin();
            Assert.AreEqual(Stage.Path,game.Stage.Area);
            game.Change(Shell.Title);
        }

        static void Relocate(CharacterController actor,Vector3 position)
        {
            actor.enabled=false;actor.transform.position=position;actor.enabled=true;
        }
    }
}
