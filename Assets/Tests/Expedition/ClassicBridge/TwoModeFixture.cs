using System.Collections.Generic;
using System.IO;
using FTProject;
using NUnit.Framework;
using UnityEngine;

namespace Songfeng.OfflineTests
{
    // Data-contract fixture only. No SaveManager initialization, database, or user preferences.
    public sealed class TwoModeFixture
    {
        static LevelLayout Boundary(int cleared)
        {
            var metrics=new LevelRunMetrics
            {
                runId="classic-example",expectedWaveCount=25,completedWaveCount=cleared,
                hp=17,maxHp=20,combatElapsedSeconds=cleared*18,levelElapsedSeconds=cleared*26
            };
            for(int i=1;i<=cleared;i++)metrics.waves.Add(new WaveRunMetrics{ordinal=i,hp=17});
            return new LevelLayout
            {
                levelId=1,roundCursor=cleared,resourcesSaved=true,runSaved=true,runMetrics=metrics,
                hp=17,maxHp=20,gold=91,goldCarry=.25f,towerCount=1,
                towers=new List<TowerLayoutEntry>{new TowerLayoutEntry{row=2,col=3,type=1,level=1,hasInvested=true,investedGold=30}}
            };
        }

        [Test]
        public void KeepIndependentWaveBoundaries()
        {
            var campaign=new LevelLayoutBook();
            campaign.Upsert(Boundary(17));
            var history=new WaveRestartHistory{levelId=1,runId="classic-example"};
            for(int i=1;i<=25;i++)history.roundIds.Add(i);
            for(int i=0;i<17;i++)history.checkpoints.Add(new WaveRestartCheckpoint{layout=Boundary(i),roundId=i+1});
            campaign.waveHistories.Add(history);

            var catalog=Catalog.Load(File.ReadAllText("Assets/Expedition/Content/ExpeditionBook.json"),
                File.ReadAllText("Assets/ConfigJson/tbtowerinfo.json"),
                File.ReadAllText("Assets/ConfigJson/tbbulletdata.json"));
            var game=new Game(catalog,new Archive());
            game.Start(1,"T01",new List<string>{"GA","GL","FL"},null,"two-mode");
            game.Enter("L01");
            game.r.wave=6;
            game.r.report.cleared=5;
            game.r.phase="reveal";
            game.r.draft=new WaveDraft{map="L01",wave=6,enemy="MN03",towers=new[]{"TN01","TN03","TN07"}};
            string before=JsonUtility.ToJson(campaign);
            string checkpoint=Newtonsoft.Json.JsonConvert.SerializeObject(game.profile);
            var restored=new Game(catalog,Newtonsoft.Json.JsonConvert.DeserializeObject<Archive>(checkpoint));
            restored.SelectWaveEffect("TN03");
            Assert.AreEqual("TN03",restored.TowerModifier);
            Assert.AreEqual("MN03",restored.EnemyModifier);
            restored.Finish("abandon");
            var previous=JsonUtility.FromJson<LevelLayoutBook>(before);
            Assert.AreEqual(18,previous.Find(1).roundCursor+1);
            Assert.AreEqual(25,previous.Find(1).runMetrics.expectedWaveCount);
            Assert.AreEqual(30,previous.Find(1).towers[0].investedGold);
            Assert.AreEqual(442,previous.Find(1).runMetrics.levelElapsedSeconds);
            Assert.AreEqual(16,previous.waveHistories[0].checkpoints[16].layout.roundCursor);
            Assert.AreEqual(before,JsonUtility.ToJson(campaign));
            Assert.IsNull(game.r.draft.selected);
            Assert.AreEqual("reveal",game.r.phase);
        }
    }
}
