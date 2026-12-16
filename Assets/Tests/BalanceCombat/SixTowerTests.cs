using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using SimpleJSON;

namespace FTProject.Tests
{
    public partial class CombatTargetingAndSlowTests
    {
        static JSONNode Rows(string table) => JSON.Parse(File.ReadAllText(Application.dataPath + "/ConfigJson/tb"+table+".json"));
        static void SetConfig(string name, object value) => typeof(Configs).GetProperty(name).GetSetMethod(true).Invoke(null,new[]{value});

        [TestCase(1), TestCase(2), TestCase(3)]
        public void SixTowerCombat(int grade)
        {
            var oldGlobal = Configs.Global;
            var oldBullets = Configs.BulletTable;
            try
            {
                SetConfig("Global",new GlobalConfig(null,null));
                SetConfig("BulletTable",new cfg.TBBulletData(Rows("bulletdata")));
                var rows = new cfg.TBTowerInfo(Rows("towerinfo"));
                BaseTower Build(int type,int level)
                {
                    var tower = Tower(true);
                    tower.Init(new TowerConfig(rows.GetOrDefault(1000+(type-1)*3+level)),null);
                    return tower;
                }
                void Move(BaseEnemy e,Vector2 p)
                {
                    e.transform.position=p;
                    CombatSystem.Instance.Grid.Update(e,p);
                }
                var p = Vector2.right*2;
                foreach(int type in new[]{1,2,3,4,5,6})
                {
                    var grid=CombatSystem.Instance.Grid;
                    grid.Clear();
                    var tower=Build(type,grade);
                    var pos=type==5?Vector2.right:p;
                    var a=Enemy(false,pos);
                    var b=Enemy(true,pos);
                    var c=Enemy(false,pos);
                    if(type==5) tower.TickAttack(.1f); // lock before targets enter the flanks
                    var side=Enemy(false,Vector2.up*(type==5?1:8));
                    var rear=Enemy(false,Vector2.left*(type==5?1:8));
                    tower.TickAttack(tower.Config.CooldownSec-(type==5?.1f:0));
                    float hp=100-tower.Config.Power;
                    Assert.AreEqual(1,tower.FireCount,"type "+type);
                    if(type==1 || type==4)
                    {
                        Assert.AreEqual(200+hp,a.CurrentHp+b.CurrentHp+c.CurrentHp);
                        if(type==1) Assert.AreEqual(hp,b.CurrentHp);
                    }
                    if(type==2 || type==6)
                    {
                        Assert.AreEqual(300,a.CurrentHp+b.CurrentHp+c.CurrentHp);
                        var target=tower.Flight.enemy;
                        var bystander=target==a?b:a;
                        Move(target,Vector2.right*4);
                        tower.TickAttack(0);
                        Assert.IsTrue(tower.Flight.Active);
                        tower.TickAttack(.7f);
                        Assert.IsFalse(tower.Flight.Active);
                        Assert.AreEqual(type==2?hp:100,target.CurrentHp);
                        Assert.AreEqual(type==6?hp:100,bystander.CurrentHp);
                        tower.TickAttack(.01f);
                        Assert.AreEqual(type==6?100+2*hp:200+hp,a.CurrentHp+b.CurrentHp+c.CurrentHp);
                        Assert.AreEqual(1,tower.FireCount);
                    }
                    if(type==3)
                    {
                        Assert.AreEqual(300,a.CurrentHp+b.CurrentHp+c.CurrentHp);
                        Assert.AreEqual(3-tower.Config.EffectValue,Speed(a)+Speed(b)+Speed(c),.001);
                        var locked=Speed(a)<1?a:Speed(b)<1?b:c;
                        var strong=Build(3,3);
                        strong.TickAttack(.25f);
                        Assert.AreEqual(.5f,Speed(locked),.001);
                        strong.MarkDestroyed();
                        Assert.AreEqual(1-tower.Config.EffectValue,Speed(locked),.001);
                        Move(locked,Vector2.right*8);
                        tower.TickAttack(.26f);
                        Assert.AreEqual(1,Speed(locked));
                        tower.MarkDestroyed();
                        Assert.AreEqual(3,Speed(a)+Speed(b)+Speed(c));
                    }
                    if(type==5)
                    {
                        Assert.AreEqual(3*hp,a.CurrentHp+b.CurrentHp+c.CurrentHp);
                        Move(c,Vector2.right*6);
                        tower.TickAttack(tower.Config.CooldownSec);
                        Assert.AreEqual(hp,c.CurrentHp);
                    }
                    Assert.AreEqual(200,side.CurrentHp+rear.CurrentHp);
                    tower.MarkDestroyed();
                }
                foreach(int type in new[]{2,6})
                {
                    CombatSystem.Instance.Grid.Clear();
                    var tower=Build(type,grade);
                    var target=Enemy(true,p);
                    tower.TickAttack(tower.Config.CooldownSec);
                    target.Init(EnemyConfig(true),null);
                    tower.TickAttack(.7f);
                    Assert.AreEqual(type==2?100:100-tower.Config.Power,target.CurrentHp);
                    Assert.IsFalse(tower.Flight.Active);
                }
                CombatSystem.Instance.Grid.Clear();
                foreach(int type in new[]{2,6})
                {
                    CombatSystem.Instance.Grid.Clear();
                    var tower=Build(type,grade);
                    var original=Enemy(false,p);
                    tower.TickAttack(tower.Config.CooldownSec);
                    SetProperty(original,"IsAlive",false);
                    var entrant=Enemy(true,Vector2.right*1.5f);
                    tower.TickAttack(.7f);
                    Assert.AreEqual(type==2?100:100-tower.Config.Power,entrant.CurrentHp);
                    Assert.IsFalse(tower.Flight.Active);
                }
                CombatSystem.Instance.Grid.Clear();
                var mortar=Build(6,grade);
                Enemy(false,Vector2.right);
                mortar.TickAttack(2);
                Assert.AreEqual(0,mortar.FireCount);
            }
            finally
            {
                SetConfig("Global",oldGlobal);
                SetConfig("BulletTable",oldBullets);
            }
        }
    }
}
