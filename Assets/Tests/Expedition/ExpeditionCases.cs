using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Songfeng;

namespace FTProject.ExpeditionTests
{
    // All archives are synthetic. Never point these fixtures at a player directory.
    public class ExpeditionCases
    {
        Catalog book;
        static List<string> Loadout()=>new List<string>{"GA","GL","FL"};

        [SetUp]
        public void ReadTable()
        {
            book=Catalog.Load(File.ReadAllText("Assets/Expedition/Content/ExpeditionBook.json"),
                File.ReadAllText("Assets/ConfigJson/tbtowerinfo.json"),
                File.ReadAllText("Assets/ConfigJson/tbbulletdata.json"));
        }

        static void Prepare(Game g)
        {
            g.Start(1,"T01",Loadout(),null,"expedition-fixture");
            g.Enter("L01");
        }

        Game First()
        {
            var g=new Game(book,new Archive());
            Prepare(g);
            return g;
        }

        static void PrepareWave(Game g,int wave,string tower="TP01",string enemy="MP01")
        {
            g.r.wave=wave;
            g.r.phase="reveal";
            string group=tower.Substring(0,2);
            var choices=new[]{tower,group+"01",group+"02",group+"03"}.Distinct().Take(3).ToArray();
            g.r.draft=new WaveDraft{map=g.r.map,wave=wave,enemy=enemy,towers=choices};
            g.SelectWaveEffect(tower);
        }

        static int Empty(Game g)=>Enumerable.Range(0,g.map.width*g.map.height).First(c=>g.Preview(c)!=null);

        [TestCase(30, 1)]
        [TestCase(30, 3)]
        [TestCase(60, 2)]
        [TestCase(144, 3)]
        public void EqualSimulationTimeHasIdenticalCombat(int fps,int speed)
        {
            Game Setup()
            {
                var g=First();
                g.Build(g.map.Start+g.map.width,"GA");
                g.Begin();
                return g;
            }

            var baseline=Setup();
            var actual=Setup();
            var clock=new BattleClock();
            clock.Reset(speed);
            for(int i=0;i<6*BattleClock.TicksPerSecond;i++)baseline.Step();
            for(int frame=0;frame<fps*6/speed;frame++)
            {
                int due=clock.ConsumeFrame(1d/fps);
                for(int i=0;i<due;i++)actual.Step();
            }

            Assert.AreEqual(360,actual.r.tick);
            Assert.Greater(baseline.r.log.damage,0);
            Assert.AreEqual(baseline.r.log.damage,actual.r.log.damage);
            Assert.AreEqual(baseline.r.gold,actual.r.gold);
            Assert.AreEqual(baseline.r.towers[0].cd,actual.r.towers[0].cd);
            Assert.AreEqual(baseline.r.pending.Count,actual.r.pending.Count);
            CollectionAssert.AreEqual(baseline.r.mobs.Select(m=>(m.id,m.distance,m.hp)),
                actual.r.mobs.Select(m=>(m.id,m.distance,m.hp)));
        }

        [Test]
        public void SpeedChangesDoNotRescaleRemaindersOrTransferBacklogAcrossWaves()
        {
            var clock=new BattleClock();
            Assert.AreEqual(0,clock.ConsumeFrame(1d/120));
            clock.CycleSpeed();
            Assert.AreEqual(2,clock.Speed);
            Assert.AreEqual(1,clock.ConsumeFrame(1d/240));
            clock.CycleSpeed();
            Assert.AreEqual(3,clock.Speed);
            Assert.AreEqual(120,clock.ConsumeFrame(1));
            clock.CycleSpeed();
            Assert.AreEqual(1,clock.Speed);
            Assert.AreEqual(61,clock.ConsumeFrame(1d/60));
            clock.Reset(3);
            clock.ConsumeFrame(2);
            clock.ClearPendingSteps();
            Assert.AreEqual(3,clock.ConsumeFrame(1d/60));
            clock.Reset();
            Assert.AreEqual(1,clock.Speed);
        }

        [Test]
        public void LivePlacementReroutesWithoutMovingTheEnemyAndSaleOnlyRefundsOnce()
        {
            var g=First();
            g.Begin();
            for(int i=0;i<600&&(g.r.mobs.Count==0||g.map.At(g.r.mobs[0].p)==g.map.Start);i++)g.Step();
            var mob=g.r.mobs.First();
            var position=mob.p;
            int cell=g.map.At(position),balance=g.r.gold;
            var original=g.r.path.ToArray();
            var preview=g.Preview(cell);
            Assert.IsNotNull(preview);
            CollectionAssert.AreEqual(original,g.r.path);
            g.Build(cell,"GA");
            Assert.AreEqual(0,position.Distance(mob.p),1e-6);
            Assert.AreEqual(g.map.End,mob.path.Last());
            CollectionAssert.AreEqual(preview,g.r.path);
            var tower=g.TowerAt(cell);
            int id=tower.id;
            tower.target=mob.id;tower.beats=5;tower.cd=.5*g.Interval(tower);
            g.Upgrade(id);
            Assert.AreEqual(mob.id,g.Find(id).target);
            Assert.AreEqual(5,tower.beats);
            Assert.AreEqual(.5,tower.cd/g.Interval(tower),1e-6);
            int paid=tower.paid,refund=g.Refund(tower);
            Assert.AreEqual(70,g.RefundPercent(tower));
            Assert.AreEqual(paid*70/100,refund);
            g.Sell(id);
            Assert.Throws<InvalidOperationException>(()=>g.Sell(id));
            Assert.AreEqual(balance-paid+refund,g.r.gold);
            CollectionAssert.AreEqual(original,g.r.path);
            g.Build(cell,"GA");
            Assert.AreNotEqual(id,g.TowerAt(cell).id);
        }

        [Test]
        public void ClosingLastExitOrChoosingWaveEffectCannotSpendOrChangeTheRoute()
        {
            var g=First();
            int start=g.map.Start;
            g.Build(start-g.map.width,"GA");
            g.Build(start+g.map.width,"GA");
            int balance=g.r.gold;
            var path=g.r.path.ToArray();
            Assert.IsNull(g.Preview(start+1));
            Assert.Throws<InvalidOperationException>(()=>g.Build(start+1,"GA"));
            g.r.wave=2;
            g.r.phase="reveal";
            g.r.draft=new WaveDraft{map=g.r.map,wave=2,enemy="MP02",towers=new[]{"TP01","TP03","TP04"}};
            int id=g.r.towers[0].id;
            Assert.Throws<InvalidOperationException>(()=>g.Build(Empty(g),"GA"));
            Assert.Throws<InvalidOperationException>(()=>g.Upgrade(id));
            Assert.Throws<InvalidOperationException>(()=>g.Sell(id));
            Assert.Throws<InvalidOperationException>(()=>g.Begin());
            CollectionAssert.AreEqual(path,g.r.path);
            Assert.AreEqual(balance,g.r.gold);
            Assert.AreEqual(2,g.r.towers.Count);
        }

        [Test]
        public void AllMapsHaveTenWavesAndSeparateAirOrigins()
        {
            foreach(var map in book.maps)
            {
                var g=new Game(book,new Archive());
                g.Start(1,"T01",Loadout(),map.id,"practice");
                Assert.AreEqual(map.Start,g.r.path.First());
                Assert.AreEqual(map.End,g.r.path.Last());
                Assert.AreEqual(map.airStart[0]-1,map.P(map.Air).x);
                Assert.AreEqual(map.airStart[1]-1,map.P(map.Air).y);
                Assert.AreEqual(10,map.waveNumbers.Length);
                Assert.AreEqual(1,g.r.wave);
                Assert.IsNull(g.r.weather);
                Assert.IsNull(g.r.wind);
                Assert.AreEqual(map.baseGold+20,g.r.gold);
                Assert.AreEqual(map.chapter,g.Elite(5).Select(id=>book.Get(id).group).Distinct().Count());
                Assert.IsFalse(g.Elite(5).Contains("F12")&&g.Elite(5).Contains("F13"));
                Assert.IsTrue(g.r.practice);
                Assert.AreEqual(0,g.profile.visits.Sum());
            }
        }

        [Test]
        public void WaveChoiceExpiresOnceAndUsesOnlyTheOfferedCards()
        {
            var g=First();
            g.Begin();
            g.r.pending.Clear();
            g.Step();
            var draft=g.r.draft;
            var offered=draft.towers.ToArray();
            string enemy=draft.enemy;
            Assert.AreEqual(30d,draft.remainingSeconds);
            Assert.IsFalse(g.AdvanceWaveChoice(29.75));
            Assert.Throws<InvalidOperationException>(()=>g.SelectExpiredWaveEffect());
            Assert.IsTrue(g.AdvanceWaveChoice(.25));
            Assert.Throws<InvalidOperationException>(()=>g.SelectWaveEffect(offered[0]));
            g.SelectExpiredWaveEffect();
            Assert.AreEqual("ready",g.r.phase);
            CollectionAssert.Contains(offered,g.TowerModifier);
            Assert.AreEqual(enemy,g.EnemyModifier);
            Assert.IsNull(g.r.weather);
            Assert.IsNull(g.r.wind);
            Assert.IsFalse(g.AdvanceWaveChoice(30));
            Assert.Throws<InvalidOperationException>(()=>g.SelectExpiredWaveEffect());
            g.Begin();
            Assert.AreEqual(draft.selected,g.r.weather);
            Assert.AreEqual(enemy,g.r.wind);
        }

        [Test]
        public void ManualWaveChoiceCancelsTheTimeout()
        {
            var g=First();
            g.Begin();
            g.r.pending.Clear();
            g.Step();
            var chosen=g.r.draft.towers[1];
            Assert.IsFalse(g.AdvanceWaveChoice(29.99));
            g.SelectWaveEffect(chosen);
            Assert.IsFalse(g.AdvanceWaveChoice(1));
            Assert.Throws<InvalidOperationException>(()=>g.SelectExpiredWaveEffect());
            Assert.AreEqual(chosen,g.TowerModifier);
        }

        [Test]
        public void TowerChoicesHaveOneSignOnEveryMap()
        {
            foreach(var map in book.maps)
            {
                string last=null;
                for(int wave=2;wave<=map.waveNumbers.Length;wave++)
                {
                    var choices=Dice.TowerChoices("practice",map.chapter,map.id,wave,last);
                    Assert.AreEqual(3,choices.Length);
                    Assert.AreEqual(3,choices.Distinct().Count());
                    Assert.IsFalse(choices.Contains(last));
                    Assert.IsTrue(choices.All(id=>id[1]==choices[0][1]),map.id+" wave "+wave);
                    last=choices[wave%3];
                }
            }
        }

        [Test]
        public void IndependentDrawsRespectExclusions()
        {
            var signs=new HashSet<string>();
            for(int seed=0;seed<100;seed++)
            {
                string t=null,m=null;
                for(int wave=2;wave<=10;wave++)
                {
                    string a=Dice.Side(seed.ToString(),1,"L01",wave,"T",t);
                    string b=Dice.Side(seed.ToString(),1,"L01",wave,"M",m);
                    var candidates=Dice.TowerChoices(seed.ToString(),1,"L01",wave,t);
                    Assert.AreEqual(3,candidates.Distinct().Count());
                    Assert.IsFalse(candidates.Contains(t));
                    Assert.AreEqual(a,candidates[0]);
                    Assert.IsTrue(candidates.All(id=>id[1]==a[1]));
                    Assert.AreNotEqual(a,t);
                    Assert.AreNotEqual(b,m);
                    Dice.Draw(seed+"/crit/"+wave,10000);
                    Dice.Side(seed.ToString(),1,"L01",wave,"T","TN05");
                    Assert.AreEqual(b,Dice.Side(seed.ToString(),1,"L01",wave,"M",m));
                    signs.Add(a.Substring(1,1)+b.Substring(1,1));
                    t=a;m=b;
                }
            }
            CollectionAssert.AreEquivalent(new[]{"PP","PN","NP","NN"},signs);
        }

        [Test]
        public void PreviewIsReadOnlyAndRefundUsesThePaidAmount()
        {
            var g=First();
            int c=Empty(g),cash=g.r.gold;
            var path=g.Preview(c);
            Assert.IsNull(g.Preview(g.map.Start));
            Assert.IsNull(g.Preview(g.map.End));
            Assert.AreEqual(cash,g.r.gold);
            g.Build(c,"GA");
            CollectionAssert.AreEqual(path,g.r.path);
            var t=g.TowerAt(c);
            g.Upgrade(t.id);
            Assert.AreEqual(58,t.paid);
            Assert.AreEqual(40,g.Refund(t));
            g.Sell(t.id);
            Assert.AreEqual(cash-18,g.r.gold);
            Assert.Throws<InvalidOperationException>(()=>g.Sell(t.id));
        }

        [Test]
        public void ActualWavesUseTheNativeBudget()
        {
            var g=new Game(book,new Archive());
            g.Start(1,"T02",Loadout(),null,"gold");
            g.Enter("L01");
            var ga=book.Stats("GA");
            ga.damage=100000;ga.radiusCells=100;ga.intervalSeconds=.02;
            g.Build(Empty(g),"GA");
            // Simulate the rest of the example's spending independently of combat balance.
            g.r.gold=150-144;
            for(int i=1;i<=2;i++)
            {
                if(i==2)g.r.gold-=28;
                g.Begin();
                for(int tick=0;tick<6000&&g.Fighting;tick++)g.Step();
                Assert.AreEqual("reveal",g.r.phase);
                Assert.AreEqual(i+1,g.r.wave);
                var draft=g.r.draft;
                Assert.AreEqual(3,draft.towers.Length);
                Assert.IsNull(g.r.weather);
                Assert.IsNull(g.r.wind);
                Assert.Throws<InvalidOperationException>(()=>g.Begin());
                Assert.Throws<InvalidOperationException>(()=>g.SelectWaveEffect(draft.enemy));
                g.SelectWaveEffect(draft.towers[1]);
                Assert.AreEqual(draft.towers[1],g.TowerModifier);
                Assert.AreEqual(draft.enemy,g.EnemyModifier);
                Assert.Throws<InvalidOperationException>(()=>g.SelectWaveEffect(draft.towers[0]));
            }
            Assert.AreEqual(72,g.r.gold);
            Assert.AreEqual("ready",g.r.phase);
            Assert.IsTrue(g.Editable);
            g.Begin();
            Assert.IsTrue(g.Fighting);
        }

        [Test]
        public void ModifiersActivateOnlyOnStartAndExpireAtChapterEnd()
        {
            var g=First();
            g.Build(Empty(g),"GA");
            var tower=g.r.towers.Single();
            double range=g.Range(tower);
            g.r.wave=10;
            double health=g.Health(0);
            PrepareWave(g,10,"TP03","MP02");
            Assert.AreEqual(range,g.Range(tower));
            Assert.AreEqual(health,g.Health(0));
            g.Begin();
            Assert.IsNull(g.r.draft);
            Assert.AreEqual("TP03",g.r.log.tower);
            Assert.AreEqual("MP02",g.r.log.monster);
            Assert.Greater(g.Range(tower),range);
            Assert.Greater(g.Health(0),health);
            Assert.Throws<InvalidOperationException>(()=>g.Begin());
            g.r.pending.Clear();
            g.Step();
            Assert.AreEqual("chapter",g.r.phase);
            Assert.IsNull(g.r.draft);
            Assert.IsNull(g.r.weather);
            Assert.IsNull(g.r.wind);
            Assert.AreEqual("TP03",g.r.report.waves.Single().tower);
            g.NextChapter();
            Assert.AreEqual("route",g.r.phase);
            Assert.AreEqual(2,g.r.chapter);
            CollectionAssert.AreEqual(Loadout(),g.r.loadout);
            Assert.Throws<InvalidOperationException>(()=>g.NextChapter());
        }

        [Test]
        public void EliteSplitDefersSettlement()
        {
            var g=First();
            PrepareWave(g,5);g.r.routes[0].first=new[]{"F13"};
            g.Build(Empty(g),"GA");
            book.Stats("GA").radiusCells=100;
            g.Begin();g.r.pending.Clear();
            g.r.mobs.Add(new Mob{id=99,type=5,hp=1,max=1,path=g.r.path,p=g.map.P(g.map.Start),step=1});
            g.Step();
            Assert.IsTrue(g.Fighting);
            Assert.AreEqual(2,g.r.pending.Count);
            Assert.IsTrue(g.r.pending.All(s=>s.extra));
        }

        [Test]
        public void EscapedBossEndsRun()
        {
            var g=First();
            PrepareWave(g,10);
            g.Begin();g.r.pending.Clear();
            g.r.mobs.Add(new Mob{id=99,type=6,hp=1000,max=1000,p=g.map.P(g.map.End),path=new List<int>{g.map.End}});
            g.Step();
            Assert.IsNull(g.r);
            Assert.AreEqual("loss",g.Result.result);
            Assert.IsFalse(g.Result.waves.Single().clear);
        }

        [Test]
        public void CompletedRunSettlesOnce()
        {
            var g=First();
            var report=g.r.report;
            foreach(string id in new[]{"L01","L11","L21"})
                for(int i=1;i<=10;i++)report.waves.Add(new Log{map=id,wave=i,clear=true});
            report.chapters=report.elites=3;report.cleared=30;
            g.Finish("win");
            Assert.AreEqual(229,g.profile.essence);
            Assert.AreEqual(2,g.profile.difficulty);
            Assert.AreEqual(3,g.profile.best.Count);
            Assert.Throws<InvalidOperationException>(()=>g.Finish("win"));
            g.Study(0);g.Study(2);g.Study(-1);
            Assert.AreEqual(169,g.profile.essence);
            Assert.IsTrue(g.profile.unlocked.Contains("T06"));
        }

        [Test]
        public void RestoresLatestTickIgnoresDuplicatesAndSeparatesPractice()
        {
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"SongfengFixture-"+Guid.NewGuid().ToString("N")));
            try
            {
                var store=new ExpeditionStore(dir.FullName,book);
                string token=store.Token;
                Assert.IsTrue(store.Apply(token,"start",Prepare));
                Assert.IsFalse(store.Apply(token,"start",Prepare));
                Assert.IsTrue(store.Apply(store.Token,"begin",g=>g.Begin()));
                for(int i=0;i<300;i++)store.Step();
                var restored=new ExpeditionStore(dir.FullName,book);
                Assert.AreEqual(store.Game.r.tick,restored.Game.r.tick);
                Assert.AreEqual(store.Game.r.mobs.Count,restored.Game.r.mobs.Count);
                var copy=new ExpeditionStore(dir.FullName,book,restored.Game.profile);
                Assert.IsNull(copy.Game.r);
                copy.Apply(copy.Token,"practice",g=>g.Start(1,"T01",Loadout(),"L28"));
                copy.Apply(copy.Token,"leave",g=>g.Finish("abandon"));
                Assert.AreEqual(0,copy.Game.profile.history.Count);
                Assert.AreEqual("L01",new ExpeditionStore(dir.FullName,book).Game.r.map);
                File.WriteAllText(Path.Combine(dir.FullName,"generation0.json"),"{broken");
                var backup=new ExpeditionStore(dir.FullName,book);
                Assert.IsNotNull(backup.Warning);
                Assert.AreEqual("ready",backup.Game.r.phase);
            }
            finally
            {
                foreach(var file in dir.GetFiles())file.Delete();
                dir.Delete();
            }
        }
    }
}
