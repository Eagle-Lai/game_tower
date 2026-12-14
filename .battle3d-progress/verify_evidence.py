# Run python -B .battle3d-progress/verify_evidence.py from anywhere. Read only.
import collections
import csv
import hashlib
import json
import os
import pathlib
import re
import struct
import zlib
if not __debug__:
    raise RuntimeError("Run without -O to enable evidence checks")
root = pathlib.Path(__file__).resolve().parent
os.chdir(root.parent)
def read(name):
    return (root / name).read_text("utf-8-sig")
def parse(name):
    return json.loads(read(name))

# Compare the approved level list with the live tables and the recorded runs.
brief=next(pathlib.Path.cwd().glob('*3D改版_Prompt.md')).read_text('utf-8-sig')
appendix=[[y.strip() for y in x.strip('|').split('|')] for x in brief.splitlines() if re.match(r'\| L\d\d ',x)]
fam=[[y.strip() for y in x.strip('|').split('|')] for x in brief.split('### 附表 B')[-1].splitlines() if re.match(r'\| [A-Za-z]+ \|',x)]
campaign=json.loads(read("campaign.json"))
grid=json.loads(read("r2-select-final/verification.json"))
scenes=json.loads(pathlib.Path("Assets/ConfigJson/tbsceneinfo.json").read_text('utf-8-sig'))
maps={x['id']:x for x in json.loads(pathlib.Path("Assets/ConfigJson/tblevelmap.json").read_text('utf-8-sig'))}
trial=sum([json.loads(read(f'trial-{i}.json')) for i in [10,20,30]],[])
assert grid['passed'] and grid['briefings']==30 and len(appendix)==len(trial)==len(scenes)==len(grid['assets'])==30 and len(fam)==16 and not campaign['errors']
out=[]
for i,(a,t,s,p) in enumerate(zip(appendix,trial,scenes,grid["assets"]),1):
 assert i==t['level']==s['id']==p['levelId']
 m=maps[s['mapId']]
 x=pathlib.Path(p['path'])
 png=x.read_bytes()
 assert struct.unpack(">II",png[16:24])==(1024,576) and x.with_suffix('.png.meta').is_file()
 assert t['picked']==m['cols']*m['rows']==t['map']==p['cols']*p['rows'] and t['count']>=1 and t['state']=='RoundRunning' and t['closed'] and t['before']==t['beforeFx']==t['delta']==0
 assert t["resources"].split()[0]==t["after"].split()[0]
 waves=[w for w in campaign['waves'] if w['level']==i]
 assert [w["roundId"] for w in waves]==s['RoundList'] and len(waves)==25
 group={y for w in waves for y in w['composition']}
 air={k for k in group if campaign['usage'][k]['isFlying']==[1]}
 assert {k[6:] for k in group-air}==set(a[4].split("、")) and {k[6:] for k in air}=={a[5]}
 assert a[1]==f"{m['cols']}×{m['rows']}" and int(a[2])==t['obstacles']==''.join(m['cells']).count('#') and int(a[6])==waves[-1]['roundId']
 assert a[3]==("S" if m["airSpawnRow"]<0 else f"{m['airSpawnRow']},{m['airSpawnCol']}")
 out.append(dict(id=i,map=m['id'],size=a[1],airEntry=a[3],waveCount=len(waves),lastRoundId=waves[-1]['roundId'],planned=sum(w['count'] for w in waves),testedCells=t['picked'],firstWaveObserved=t['count'],closed=t['closed'],handlesAfter=t['after'].split()[0],preview=p['path'],sha=hashlib.sha256(png).hexdigest()))
for family,n,members in fam:
 g=[k[6:] for k,v in campaign['usage'].items() if v['family']==family]
 assert len(g)==int(n) and sorted(g)==sorted(members.split('、'))
assert all(pathlib.Path('Assets/Prefabs/Enemy/Enemy_'+k+'.prefab').is_file() for k in campaign['unused'])
print('OK',len(out),len(fam),len(campaign['unused']),sum(x['testedCells'] for x in out),sum(x['planned'] for x in out))

assert out == parse("campaign-crosscheck.json")['levels']
# Inspect every imported model, including its source FBX, Prefab GUID and preview.
rows=list(csv.DictReader(open('ArtSource/Battle3D/AssetIndex.csv',encoding='utf-8-sig')))
assert len(rows)==118
for row in rows:
    for file_key,guid_key in [('Prefab','Prefab_GUID'),('导入路径','FBX_GUID')]:
        p=pathlib.Path(row[file_key])
        assert p.is_file() and ('guid: '+row[guid_key]) in pathlib.Path(str(p)+'.meta').read_text('utf-8-sig'),p
    for k in ('导入路径','FBX导出'):
        assert hashlib.sha256(pathlib.Path(row[k]).read_bytes()).hexdigest()==row['FBX_SHA256'],row[k]
    assert pathlib.Path(row['可编辑源']).stat().st_size>0
    assert pathlib.Path(row['预览']).stat().st_size>0
print("FBX source, Unity import, GUID and previews",len(rows))
# Read the first completed run from the original full-level queue.
win=json.loads(read("r3-p30-31/unity-results.json"))[-1]
assert win['valid'] and win['metrics']['victory'] and win['presentation']['active3D'] and win['metrics']['completedWaveCount']==25
def table(name):return {x['id']:x for x in json.loads(pathlib.Path('Assets/ConfigJson/tb'+name+'.json').read_text('utf-8-sig'))}
waveList,groups,units,towers=[table(name) for name in ['rounddata','enemylist','enemydata','towerinfo']]
scene=table("sceneinfo")[1]
plan=json.loads(read("L01-p31.json"))
assert len(win['operations'])==len(plan)==99
for i,(u,v) in enumerate(zip(plan,win["operations"])):
 assert all(v[k]==u[k] for k in ("towerId","row","col","action")) and u['waveOrdinal']<=v['waveOrdinal']
 assert v['cost']==towers[v['towerId']]['prices'] and v['balanceAfter']>=0 and v['sourceIndex']==i
pages=[]
for n,(ri,w,b) in enumerate(zip(scene['RoundList'],win["metrics"]['waves'],win['waveBoundaries']),1):
 assert n==w['ordinal']==b['beforeWave']
 expected=collections.Counter(id for group in waveList[ri]['EnemyIndexs'] for id in groups[group]['EnemyIndexs'])
 actual=collections.Counter(u['enemyId'] for u in win['enemyOutcomes'] if u['waveOrdinal']==n)
 assert expected==actual and sum(expected.values())==w['expected']==w['successfulSpawned']==w['killed']+w['leaked']
 members=collections.Counter()
 for k,v in actual.items():members[units[k]['resName'][6:]]+=v
 assert all(towers[u['towerId']]['level']==u['level'] for u in b['layout'])
 placed={(v['row'],v['col']):v['towerId'] for v in win['operations'] if v['waveOrdinal']<n or v['waveOrdinal']==n and v['timeMs']==0}
 assert placed=={(v['row'],v['col']):v['towerId'] for v in b['layout']},n
 assert len(placed)==b['towerCount']
 assert len(b['pathCells'])==b['pathLength']+1
 assert all((y,x) not in placed for x,y in b['pathCells'])
 wops=[{'i':x['sourceIndex']+1,'t':x['timeMs'],'c':x['col'],'r':x['row'],'id':x['towerId'],'cost':x['cost'],'balance':x['balanceAfter']} for x in win['operations'] if x['waveOrdinal']==n]
 pages.append(dict(n=n,round=ri,members=members,count=w['successfulSpawned'],killed=w['killed'],leak=w['leaked'],boss=w['bossLeaked'],peak=w['peakAlive'],cash=b['cash'],hp=b['hp'],endHp=w['hp'],endCash=w['gold'],carry=b['goldCarry'],layout=[[x['col'],x['row'],x['towerId']] for x in b['layout']],path=b['pathCells'],ops=wops))
print([(w["n"],w["members"],w["peak"],w["endHp"]) for w in pages if w['n'] in [1,3,5,11,24,25]])
print('OK',sum(x['count'] for x in pages),max(w["peak"] for w in pages))

# Confirm matched-speed results from the six-run queue.
runs=parse('r3-matrix/unity-results.json')
assert len(runs)==6
for speed in (1,2,3):
    pair=[r for r in runs if r['speed']==speed]
    assert len(pair)==2
    vr={r["presentation"]["view"] for r in pair}
    assert vr=={"2D","3D"}
    a,b=pair
    for r in pair:
        pr=r['presentation']
        assert pr['cameraEnabled'] and pr['isolated'] and pr['active3D']==(pr['view']=='3D')
        assert r['valid'] and r['metrics']['victory'] and not r['metrics']['debugOverride']
        assert r['metrics']['completedWaveCount']==25 and r['metrics']['successfulSpawned']==10236
        assert r['metrics']['killed']==10233 and r['metrics']['leaked']==3
        assert len(r['operations'])==len(plan) and r['stars']==5 and r['finalGold']==276
        assert pr['end']==pr['afterRepeat'] and pr['end']['clears']==1 and pr['end']['nextUnlocked']
        assert pr['before']['clears']==0 and not pr['before']['nextUnlocked']
    for k in ('waveBoundaries','operations','towerContributions','finalTowerSignature','finalPathCells','finalGold','stars'):
        assert a[k]==b[k],(speed,k)
    for k in a["metrics"]:
        if k!="runId":
            assert a['metrics'][k]==b['metrics'][k],(speed,k)
    for k in ('waves','end','afterRepeat','goldCarry','seed'):
        assert a['presentation'][k]==b['presentation'][k],(speed,k)
    assert len(a['enemyOutcomes'])==len(b['enemyOutcomes'])==10236
    offset=b['enemyOutcomes'][0]['spawnSerial']-a['enemyOutcomes'][0]['spawnSerial']
    for x,y in zip(a['enemyOutcomes'],b['enemyOutcomes']):
        assert dict(x,spawnSerial=x['spawnSerial']+offset)==y,(speed,x['step'])
    print("Exact pair",speed,"x",len(a['enemyOutcomes']),"outcomes")
for model in ("2D","3D"):
 d=parse(f"r3-l30-{model}/result.json")
 assert d['status']=='finished' and d['round']==750 and d['stageActive']==(model=='3D')
 assert d['counts']==campaign["waves"][-1]['composition']
 assert d['serials']==d['expected']==d['spawned']==d['killed']==726
 assert d['leaked']==d['completedCampaignWaves']==d['stars']==0
 print(model,'L30 isolated',d['counts']['Enemy_FlyingDemon'],d['peak'],d['peakStep'],d['hp'],d['gold'])
history=parse('r3-history/result.json')
print([x['point'] for x in history])
assert [i['gold'] for i in history]==[100,198,212,198,212,198,198,100,100,100,100]
z=[x for x in parse('r3-cleanup/result.json') if x['point']=='closed']
assert len(z)==10
for y in z:
 assert all(y[k]==0 for k in ('pool','combatTowers','combatEnemies','modelHandles','overlayMaterials','objects3D','stages','stageMeshes','fx','damageText','sceneTowers','sceneEnemies'))
print("cycle counts",len(z),"listeners",{y['listeners'] for y in z})
print('10 levels, mixed session allocated bytes',z[0]['allocatedBytes'],z[-1]['allocatedBytes'])
print('preload refs',z[-1]['bundleRefs'])
# Validate files in the isolated FreeTower build. Does not require an Android device.
base='r2-yoo/Bundles/Android/FreeTower/B3D-R2/'
d=json.loads(read(base+'FreeTower_B3D-R2.report'))
items=[]
for b in d['BundleInfos']:
 f=root/base/b['FileName']
 emb=root/'r2-yoo/Embedded/FreeTower'/b['FileName']
 data=f.read_bytes()
 items.append(dict(name=b['BundleName'],size=b['FileSize'],sizeMatch=len(data)==b['FileSize'],embedded=emb.is_file() and emb.read_bytes()==data,md5=hashlib.md5(data).hexdigest()==b['FileHash'],crc=zlib.crc32(data)==b['FileCrc'],dependencies=b['DependBundles']))

assert len(items)==55
assert all(x['md5'] and x['crc'] and x['sizeMatch'] and x['embedded'] for x in items)
print("Android bundle CRC32, MD5 and embedded copies",len(items))
for name in ('baseline-tests.json','final-r1-tests.json','r2-tests.json'):
    tests=parse(name)['summary']
    assert tests['total']==tests['passed'] and not tests['failed']
    print(name,tests["passed"])
# Native mesh audit and R4 regression against the earlier six-run matrix.
import runpy
geometry=runpy.run_path('ArtSource/Battle3D/verify_topology.py')['scan']()
assert geometry == parse('maya-topology.json')
assert len(geometry)==118 and sum(len(d['parts']) for d in geometry.values())==555
print('Native Maya files, hierarchy, face winding and UVs',len(geometry))
def canonical(r):
    out={k:v for k,v in r.items() if k not in ('wallSeconds','performance','storagePath')}
    out['metrics']={k:v for k,v in r['metrics'].items() if k!='runId'}
    out['presentation']={k:v for k,v in r['presentation'].items() if k!='shots'}
    base=min(o['spawnSerial'] for o in r['enemyOutcomes'])
    out['enemyOutcomes']=[dict(o,spawnSerial=o['spawnSerial']-base) for o in r['enemyOutcomes']]
    return out
def regress(folder,expected):
    result=parse(folder+'/unity-results.json')
    assert len(result)==len(expected)
    for row,mode in zip(result,expected):
        assert row['speed']==3 and row['presentation']['view']==mode
        ref=next(r for r in runs if r['speed']==3 and r['presentation']['view']==mode)
        assert canonical(ref)==canonical(row), (folder,mode)
        print(folder,mode,'x3 replay vs R3 complete, exact match after removing run-specific fields')
regress('r4-matrix',['3D','2D'])
regress('r4-contrast',['3D','2D'])
regress('r4-final',['3D','2D'])
switch=parse('r4-switch/result.json')
assert len(switch)==72
closed=switch[2::3]
combat=switch[1::3]
assert sum(x['point']=='immediate' for x in combat)==3
assert sum(x['active3D'] for x in combat)==10
for a,b,h in zip(switch[::3],combat,closed):
    assert a['test'] and b['test'] and h['test']
    assert a['level']==b['level']==h['level']
    assert a['point']=='before' and h['point']=='closed'
    assert b['angle']==(65 if b['active3D'] else 0)
    assert b['modelHandles']==(17 if b['active3D'] else 0)
    assert bool(b['legacyKeys'])!=b['active3D']
    assert h['bundleRefs']=={'config':1} and h['refCount']==1
    assert not h['active3D'] and not h['legacyKeys'] and h['camera'] and h['background']
    assert h['events']==a['events'] and h['listeners']==42
    assert all(h[k]==0 for k in ('pool','combatTowers','combatEnemies','angle','legacyFX','labelMaterials','modelHandles','overlayMaterials','objects3D','stages','stageMeshes','fx','damageText','sceneTowers','sceneEnemies'))
print('R4 repeated exits',len(closed),'counts',sorted(set(h['handles'] for h in closed)),'editor allocated range',min(h['allocatedBytes'] for h in closed),max(h['allocatedBytes'] for h in closed))
history=parse('r4-history-final/result.json')
assert len(history)==14
assert [x["gold"] for x in history]==[100,198,212,198,212,198,198,212,198,198,100,100,100,100]
assert all(x['test'] for x in history)
assert len(history[3]['legacyKeys'])>0 and not history[4]['legacyKeys']
assert history[6]['active3D'] and history[8]['active3D']
assert history[-2]['towerCount']==0 and history[-1]['modelHandles']==0
unload=parse("r4-unload.json")
a,b=unload['before'],unload['after']
assert a['legacyTextures']==82 and not b['legacyTextures'] and not b['legacyTextureBytes']
assert a['handles']==b['handles']==74 and a['bundleRefs']==b['bundleRefs']=={'config':1}
assert not a['legacyKeys'] and not b['legacyKeys']
print('Test-only unload, editor memory before/after',a['allocatedBytes'],b['allocatedBytes'])
boot=parse("r4-boot.json")
pre,during,post=[boot[k] for k in ('bootBefore','bootReady','bootAfter')]
assert during['boot'] and during['IsTestStorage'] and during['entry']=='Boot' and during['ctx']==during['owner'] and during['ctx'].startswith('b3d-boot-')
assert all(pre[k]==post[k] for k in ('scene','dirty','ctx','entry','owner','screen','IsTestStorage','isPlaying'))
assert not post['ctx'] and not post['dirty']
pause=parse("r4-pause.json")
assert pause['IsTestStorage'] and pause['Speed']==3 and pause['frozen'] and pause['resumed']
assert pause['n']==135 and pause['collisions']==pause['barClash']==0
assert abs(pause['start']-pause['after']-.05)<1e-5
trace=read('r4-frames/trace.txt')
spans=re.findall(r'(\S+) alpha=1 text=.*? lines=1 toolBottom=([\d.]+) tipTop=([\d.]+) tipBottom=([\d.]+) textY=([\d.]+?)\.\.([\d.]+) boardTop=([\d.]+)',trace)
assert len(spans)==8 and 'DONE' in trace and 'restored 18' in trace
for name,*bounds in spans:
    hud,hi,lo,t1,t2,board=map(float,bounds)
    assert hud>hi>=t2>t1>=lo>board
    for state in ['ready','wave']:
        png=(root/'r4-frames'/f'{name}-{state}.png').read_bytes()
        assert struct.unpack('>II',png[16:24])==tuple(map(int,name.split('-')[0].replace('safe','1600x720').split('x')))
last=parse('r4-l30/result.json')
assert last['round']==750 and last['stageActive'] and last['counts']==campaign['waves'][-1]['composition']
assert last['serials']==last['expected']==last['spawned']==last['killed']==726
assert last['peak']==53 and last['peakStep']==4371 and last['layout']['towerCount']==75 and last['stars']==last['completedCampaignWaves']==0
print("R4 isolated Boot, pause, HUD and L30 pressure verified")
# Recheck the recorded Unity change set, not arbitrary developer files.
entries = list(csv.DictReader((root/'changes.csv').open(encoding='utf-8-sig')))
assert len({x['路径'] for x in entries}) == len(entries)
for item in entries:
    f=pathlib.Path(item['路径'])
    assert f.exists() and f.stat().st_size==int(item['文件大小']) and hashlib.sha256(f.read_bytes()).hexdigest()==item['SHA256'], f
    if f.suffix=='.meta':
        assert f.with_suffix('').exists(),f
    else:
        assert pathlib.Path(str(f)+'.meta').is_file(),f
print('Listed Unity files and corresponding metadata',len(entries))
assemblies = parse('r4-dll.json')
assert len(assemblies)==6 and 'compilerFailed=False' in read('r4-hybrid/result.txt')
for d in assemblies:
    check=root/'r4-hybrid'/'Android'/(d['name']+'.dll')
    assert check.stat().st_size==d['size'] and d['identity']==d['name'] and not d['editor']
    assert not any(s.startswith('UnityEditor') for s in d['allRefs'])
    if d['name']=='FTProject.Runtime':
        assert all(d[k] for k in ('entry','stage','projection','models','devGuard','notEditor','marker','rootPath','releaseLevelResources','clearPending'))
print("Android hot update DLLs",len(assemblies))
last_test=parse('r4-tests.json')
assert last_test['summary']['total']==last_test['summary']['passed']==len(last_test['results'])==86
assert all(x['status']=='Passed' for x in last_test['results'])
print("Final EditMode cases",last_test['summary'])

print("PASS — recorded evidence only. The Android player, device rendering and frame times are unverified.")
