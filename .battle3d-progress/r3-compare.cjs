// Usage: node .battle3d-progress/r3-compare.cjs r3-matrix
// Prints a JSON report to stdout. No game files are modified.
const fs = require('fs');
const path = require('path');
const assert = require('assert').strict;
const input = process.argv[2];
const load = p => JSON.parse(fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, ''));
const actual = load(path.join(__dirname,input,'unity-results.json'));
const request = load(path.join(__dirname,input+'.json'));
const tolerance = 0.00001;
const report = {
  input, tolerance, stepSeconds: request.stepSeconds,
  ignore:['wallSeconds','performance','generated runId','storagePath','view / renderer and frame metadata'],
  normalized:['subtract first global spawn serial in each run from all its enemy serials'], pairs:[]
};
function view(r){ return r.presentation.view; }
function normalized(r) {
  const p=r.presentation;
  const {runId,...metrics}=r.metrics;
  const origin=Math.min(...r.enemyOutcomes.map(e=>e.spawnSerial));
  const enemyOutcomes=r.enemyOutcomes.map(e=>({...e,spawnSerial:e.spawnSerial-origin}));
  const {view,active3D,stageVisible,cameraEnabled,missingShots,shots,...probe}=p;
  return {metrics,enemyOutcomes,probe,
    ...Object.fromEntries(['initialGold','initialHp','finalGold','state','speed','valid','stars','pendingOperations',
      'operations','waveBoundaries','finalPathCells','finalTowerSignature','towerContributions'].map(k=>[k,r[k]]))};
}
for(const speed of [1,2,3]){
  const pair=actual.filter(r=>r.speed===speed).sort((a,b)=>view(a).localeCompare(view(b)));
  assert.deepEqual(pair.map(view),['2D','3D']);
  const [before,after]=pair;
  const reqs=request.runs.filter(r=>r.speed===speed);
  assert.equal(reqs[0].operationsPath,reqs[1].operationsPath);
  const plan=load(reqs[0].operationsPath);
  for (const r of pair) {
    const p=r.presentation, m=r.metrics;
    assert.equal(p.active3D,p.view==='3D');
    assert.equal(p.stageVisible,p.view==='3D');
    assert(p.cameraEnabled&&p.isolated&&p.missingShots===0);
    assert(p.before.stars===0&&!p.before.nextUnlocked&&p.before.clears===0);
    assert(r.initialHp===10&&r.initialGold===100&&r.valid&&m.victory&&!m.debugOverride);
    assert.equal(r.state,'finished');
    assert.equal(r.operations.length,plan.length);
    assert.equal(m.completedWaveCount,25);
    assert.equal(m.successfulSpawned,m.expectedEnemyCount);
    assert.equal(m.killed+m.leaked,m.expectedEnemyCount);
    assert.equal(r.enemyOutcomes.length,m.expectedEnemyCount);
    assert.equal(new Set(r.enemyOutcomes.map(e=>e.spawnSerial)).size,m.expectedEnemyCount);
    for(const [i,o] of r.operations.entries()){
      const scheduled=plan[i];
      assert.equal(o.sourceIndex,i);
      for (const k of ['action','row','col','towerId']) assert.equal(o[k],scheduled[k]);
      assert(o.balanceAfter>=0&&o.waveOrdinal>=scheduled.waveOrdinal);
    }
    assert.equal(p.waves.length,25);
    assert.equal(r.waveBoundaries.length,25);
    assert(p.end.stars===5&&p.end.nextUnlocked&&p.end.clears===1&&p.committed&&p.repeatAccepted);
    assert.deepEqual(p.end,p.afterRepeat);
    assert(r.storagePath.includes('BalanceTests'));
    for(const [i,w] of m.waves.entries()){
      assert(w.expected===w.successfulSpawned&&w.expected===w.killed+w.leaked);
      assert.equal(p.waves[i].ordinal,i+1);
      assert.equal(p.waves[i].speed,speed);
      if (i>0) assert(p.waves[i].startStep>r.waveBoundaries[i].step+1);
      const b=r.waveBoundaries[i];
      assert.equal(b.layout.reduce((sum,t)=>sum+t.invested,0),b.buildSpent+b.upgradeSpent);
    }
  }
  let maxError=0, firstDifference=null, checked=0;
  function compare(a,b,k,step) {
    if(a!==null&&typeof a==='object'&&b!==null&&typeof b==='object'){
      const frame = a.step ?? a.startStep ?? step;
      for(const key of new Set([...Object.keys(a),...Object.keys(b)]))compare(a[key],b[key],k+'.'+key,frame);
      return;
    }
    checked++;
    if(a===b)return;
    if(typeof a==='number'&&typeof b==='number'){
      const diff=Math.abs(a-b);
      maxError=Math.max(maxError,diff);
      if((!Number.isInteger(a)||!Number.isInteger(b))&&diff<=tolerance)return;
    }
    if(!firstDifference||(step!=null&&(firstDifference.step==null||step<firstDifference.step))) firstDifference={step,k,a,b};
  }
  compare(normalized(before),normalized(after),'run',null);
  const p=after.presentation;
  const waves=after.metrics.waves.map((w,i)=>{
    const start=p.waves[i], b=after.waveBoundaries[i], end=after.waveBoundaries[i+1];
    const counts={};
    for(const e of after.enemyOutcomes)if(e.waveOrdinal===i+1)counts[e.resName]=(counts[e.resName]||0)+1;
    return {...w,...start,pathCells:b.pathCells,operations:after.operations.filter(o=>o.waveOrdinal===i+1).length,
      autoWaitMs:i?start.startLevelMs-b.levelMs:0, endGoldCarry:end?end.goldCarry:p.goldCarry,counts};
  });
  report.pairs.push({speed,checked,maxError,firstDifference,operations:after.operations.length,steps:after.performance.samples,
    waves,shots:p.shots,cleared:p.end,afterRepeat:p.afterRepeat,finalGold:after.finalGold,finalGoldCarry:p.goldCarry,
    killed:after.metrics.killed,leaked:after.metrics.leaked,spawned:after.metrics.successfulSpawned,hp:after.metrics.hp});
}
report.pass=report.pairs.every(x=>!x.firstDifference);
console.log(JSON.stringify(report,null,2));
if(!report.pass)process.exitCode=1;
