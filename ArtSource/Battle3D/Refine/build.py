"""Maya standalone only. Build new unit sources without modifying any live scene or Unity asset."""
import sys,hashlib,json,math
from pathlib import Path
import maya.standalone
HERE=Path(__file__).resolve().parent
ART=HERE.parent
sys.path.insert(0,str(ART))
sys.path.insert(0,str(HERE))
import mesh_library as m
import towers

digest=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
original=m.solid
paint={}
occluders=[]
m.paint_stops=None
version='v002'
script_dirs=[HERE]

def painted(verts,faces,col,soft=False):
    """Retain the palette UVs for legacy primitives. White swatches carry custom gradients."""
    base=col[0] if isinstance(col,list) else col
    stops=m.paint_stops or [base]*len(verts)
    m.paint_stops=None
    assert len(stops)==len(verts)
    box=[(min(a),max(a)) for a in zip(*verts)]
    center=tuple((a+b)*.5 for a,b in box)
    radius=math.prod((b-a)*.5 for a,b in box)**(1/3)
    idx=len(occluders)
    occluders.append((*center,radius))
    records=paint.setdefault(id(m.mesh),[])
    for p,c in zip(verts,stops):
        if isinstance(c,int):
            code=m.colors[c%128]
            color=[min(1,int(code[j:j+2],16)/255*(1.16 if c>=128 else 1)) for j in (0,2,4)]
            finish=.43 if c%128 in (3,4,13,14,61) else .08
        else:
            color=[int(c[j:j+2],16)/255 for j in (1,3,5)]
            finish={'+':.54,'#':.18,'*':.88,'~':.05}[c[0]]
        v=(p[1]-box[1][0])/max(.001,box[1][1]-box[1][0])
        assert 0<=v<=1
        records.append((idx,color,finish,v))
    original(verts,faces,col if isinstance(base,int) else 7,soft)

def shade(record,p,normal):
    own,color,finish,v=record
    x,y,z=p
    # Short-range form occlusion from neighbouring volumes in bind pose.
    shade=0.
    for i,(a,b,c,r) in enumerate(occluders):
        if i==own or r<.021:continue
        dx,dy,dz=a-x,b-y,c-z
        d2=dx*dx+dy*dy+dz*dz
        if d2>9*r*r:continue
        facing=dx*normal.x+dy*normal.y+dz*normal.z
        if facing>-.25*r:
            shade+=min(1,(facing+.25*r)/math.sqrt(d2+.0001))*max(0,r*r/(d2+.3*r*r)-.1)
    amount=min(.34,.34*shade)+.13*(1-v)+.09*max(0,1-y/.17)
    if finish>.8:amount*=.22
    return om.MColor((color[0]*(1-amount),color[1]*(1-amount*.98),color[2]*(1-amount*.71),finish))

def emit():
    info,data=raw_emit()
    name=info['name']
    old=ART/info['folder']/name/'v001'
    prev=json.loads((old/'export.json').read_text('utf-8-sig'))
    assert set(prev['parts'])==set(info['parts'])
    folder=output/info['folder']/name/version
    folder.mkdir(exist_ok=False,parents=True)
    geo=folder/'Geometry.ma'
    geo.write_bytes(data.encode())
    cmds.file(geo.as_posix(),open=True,force=True,prompt=False,executeScriptNodes=False)
    assert cmds.objExists('|'+name)
    cmds.undoInfo(state=False)
    for part,(origin,vs,fs) in m.parts.items():
        path=cmds.ls(part,long=True)[0]
        assert path.startswith('|'+name+'|')
        sel=om.MSelectionList();sel.add(path)
        dag=sel.getDagPath(0);dag.extendToShape()
        mesh=om.MFnMesh(dag)
        normals=mesh.getVertexNormals(True)
        cols=[shade(rec,m.add(v,origin),n) for rec,v,n in zip(paint[id(m.parts[part])],vs,normals)]
        assert len(cols)==mesh.numVertices
        mesh.createColorSet('paint',False,om.MFnMesh.kRGBA)
        mesh.setCurrentColorSetName('paint')
        mesh.setVertexColors(cols,list(range(mesh.numVertices)))
        cmds.setAttr(path+'|'+part+'Shape.displayColors',True)
        assert not cmds.polyInfo(path,nonManifoldEdges=True) and not cmds.polyInfo(path,nonManifoldVertices=True)
        assert cmds.polyEvaluate(path,t=True)==info['parts'][part]
    ma=folder/(name+'.ma')
    fbx=folder/(name+'.fbx')
    cmds.select('|'+name,replace=True)
    cmds.file(rename=ma.as_posix())
    cmds.file(save=True,type='mayaAscii')
    cmds.file(ma.as_posix(),open=True,force=True,prompt=False,executeScriptNodes=False)
    assert all(cmds.polyColorSet(p,q=True,allColorSets=True)==['paint'] for p in info['parts'])
    cmds.select('|'+name,replace=True)
    info['selection']=cmds.ls(sl=True,long=True)
    assert info['selection']==['|'+name]
    mel.eval('FBXResetExport;')
    info['flags']={'BakeComplexAnimation':False,'SmoothingGroups':True,'Triangulate':True,
        'EmbeddedTextures':False,'Cameras':False,'Lights':False,'Constraints':False,
        'InputConnections':False,'InAscii':False,'SmoothMesh':False}
    for key,value in info['flags'].items():
        mel.eval('FBXExport%s -v %s;'%(key,str(value).lower()))
    mel.eval('FBXExportUpAxis y;')
    mel.eval('FBXExportFileVersion -v "FBX202000";')
    mel.eval('FBXExport -f "%s" -s;'%fbx.as_posix())
    assert fbx.read_bytes().startswith(b'Kaydara FBX Binary')
    for f in (ma,fbx): info[f.relative_to(output).as_posix()]=[f.stat().st_size,digest(f)]
    info['maya']=cmds.about(version=True)
    info['fbx']=cmds.pluginInfo('fbxmaya',q=True,v=True)
    info['scripts']={f.name:digest(f) for base in script_dirs for f in base.glob('*.py')}
    (folder/'export.json').write_text(json.dumps(info,indent=2),encoding='utf-8')
    paint.clear();occluders.clear()
    print(name,info['triangles'],flush=True)
    return name

if __name__=='__main__':
    group=sys.argv[1]
    output=Path(sys.argv[2]).resolve()
    assert group in ('Towers','Enemies','Inlays')
    raw_emit=m.emit
    m.emit=emit
    m.solid=painted
    maya.standalone.initialize(name='python')
    try:
        from maya import cmds,mel
        from maya.api import OpenMaya as om
        assert not cmds.ls(type='mesh') and not cmds.file(q=True,sn=True)
        cmds.loadPlugin('fbxmaya',quiet=True)
        if group=='Towers':
            for k in range(3):
                for lv in range(3):towers.build(k,lv)
        else:
            import creatures
            creatures.build(group=='Inlays')
    finally:
        maya.standalone.uninitialize()
