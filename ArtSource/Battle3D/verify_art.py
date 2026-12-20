"""Cross-check exported Maya manifests against the Unity builder's measured Prefab inventory."""
import csv,hashlib,io,json,re,sys
from pathlib import Path
art=Path(__file__).resolve().parent
# Keep Unity-relative paths when Battle3D is mounted through a junction.
mounted_art = Path('D:/U/game_tower/ArtSource/Battle3D')
if mounted_art.is_dir() and mounted_art.resolve() == art:
    art = mounted_art
repo=art.parents[1]
progress=repo/'.battle3d-progress'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text('utf-8-sig'))
def guid(asset):return re.search(r'^guid: (\w+)$',Path(str(asset)+'.meta').read_text('utf-8-sig'),re.M).group(1)
def dimensions(s):return [float(x) for x in s.strip('()').split(',')]
def build(all_assets):
    campaign=read(progress/'campaign.json')
    entries=read(progress/('all-import.json' if all_assets else 'L01-import.json'))
    measured=(art/'Polish'/'unity.tsv').read_text('utf-8-sig').splitlines()
    units={line.split('\t',1)[0]:line for line in measured}
    assert len(units)==len(measured)==116
    towers=(art/'Ascension'/'unity.tsv').read_text('utf-8-sig').splitlines()
    current_towers={line.split('\t',1)[0]:line for line in towers}
    assert set(current_towers)=={k for k in units if k.startswith('B3D_Tower_')}
    units.update(current_towers)
    for line in entries:
        key=line.split('\t',1)[0]
        if key.startswith(('B3D_Enemy_', 'B3D_Tower_')):
            current=units[key].split('\t')
            old=line.split('\t')
            assert current[:6]==old[:6] and current[9:]==old[9:],key
    entries=[units.get(line.split('\t',1)[0],line) for line in entries]
    enemies=campaign['usage']
    expected=set(campaign['towerKeys'])|{'Meter','Tile_Ground'}|{name for name,e in enemies.items() if all_assets or '1' in e['levelFirstWave']}
    assert len(entries)==len(expected)
    names=set()
    ids=set()
    mat=repo/'Assets/Art/Battle3D/Materials/BattlePalette.mat'
    color=repo/'Assets/Art/Battle3D/Textures/Palette.png'
    assert digest(color)==digest(art/'Palette.png') and guid(color) in mat.read_text()
    finish=mat.parent/'Finish.png'
    assert guid(finish) in mat.read_text()
    script=guid(repo/'Assets/Scripts/Presentation3D/BattleModel.cs')
    output=io.StringIO()
    table=csv.writer(output,lineterminator='\n')
    table.writerow('逻辑键,家族,关卡和初见波,空中,参考,3D资源名,造型与复用,版本,可编辑源,FBX导出,FBX_SHA256,导出记录,导入路径,FBX_GUID,Prefab,Prefab_GUID,包名,下界XYZ,上界XYZ,枢轴,三角面,骨骼,部件,渲染器数,单部件材质槽,共享材质,共享贴图,动作,预览,检查'.split(','))
    for entry in sorted(entries):
        name,model,mid,prefab,pid,bundle,lo,hi,tri,n,parts=entry.split('\t')
        key=name[4:];kind=model.split('/')[-2]
        assert name=='B3D_'+key and key in expected and key not in names and mid not in ids and pid not in ids
        ids.update((mid,pid));names.add(key)
        version='v005' if name in current_towers else 'v004' if name in units else 'v002' if key=='Meter' else 'v001'
        root=art/kind/name/version
        exp=read(root/'export.json')
        assert exp['name']==name and exp['triangles']==int(tri) and int(n)==len(exp['parts'])
        assert set(exp['parts'])==set(parts.split(',')) and all(exp['parts'].values())
        assert digest(root/'Geometry.ma')==exp['sha256']
        for ext in ('.ma','.fbx'):
            f=root/(name+ext)
            assert exp[f.relative_to(art).as_posix()]==[f.stat().st_size,digest(f)]
        sha=digest(root/(name+'.fbx'))
        assert sha==digest(repo/model) and mid==guid(repo/model) and pid==guid(repo/prefab)
        data=(repo/prefab).read_text('utf8')
        assert data.count('guid: '+mid)==int(n) and data.count('guid: '+guid(mat))==int(n)
        assert script in data and bundle.startswith('battle3d_')
        for side,values in enumerate([dimensions(lo),dimensions(hi)]):
            for dim,val in enumerate(values):
                src=exp['bounds'][(1-side if dim==0 else side)][dim]
                assert abs(val-(-src if dim==0 else src))<.00002,(name,val,src)
        preview=root/'Preview.png'
        origin='足底中心' if kind=='Enemies' else '格心地表'
        used='L01–30';family=kind;air='';reference='BrandKit/00_Guidelines';joints=[]
        if kind=='Enemies':
            spec=enemies[key];family=spec['family'];air='是' if 1 in spec['isFlying'] else '否'
            used=' '.join('L%02d/W%02d'%(int(k),v) for k,v in spec['levelFirstWave'].items())
            reference='Assets/_UIAssets/UI/TacticalForge/Portraits/'+key+'.png'
            joints=['HitAnchor','HpAnchor','ShadowAnchor','Visual']
            motion='部件待机、'+('悬浮飞行' if air=='是' else '分节蠕动' if 'Segment0' in parts else '地面移动')+'、受击、减速、死亡、归池'
        elif kind=='Towers':
            family=key[6:-1]
            reference='Assets/_UIAssets/Tower/'+('retard' if family=='Retard' else family)
            motion='晶体旋转/浮动/脉冲' if family=='Retard' else '转向/开火'
            joints=['YawPivot','UiAnchor','FxOrigin']
        else:
            motion='静态'
            if key=='Meter':used='仅校准'
        assert (repo/reference).exists()
        for joint in joints:assert re.search(r'\n  '+joint+r': \{fileID: -?[1-9]\d*\}',data),(name,joint)
        prefix=root.relative_to(repo).as_posix()+'/'
        table.writerow([key,family,used,air,reference,name,exp['style'],version,prefix+name+'.ma',prefix+name+'.fbx',sha,prefix+'export.json',model,mid,prefab,pid,bundle,lo,hi,origin,tri,0,parts,n,1,'BattlePalette','Finish.png / 512² / Linear / Android ETC2 RGB / MipMap' if name in units else 'Palette.png / 512² / sRGB / 无压缩 / 无 MipMap',motion,prefix+'Preview.png' if preview.exists() else '未采集','Maya/Unity 尺寸、面数、哈希、引用通过'])
    assert names==expected
    return output.getvalue()
if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    print(build('--l01' not in sys.argv),end='')
