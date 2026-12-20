"""Build the native Maya kit and optionally a complete editable battle view.
Run using Maya 2025 mayapy -B build_garden.py NEW_DIRECTORY [layout.json].
No actions are sent to any interactive instance. Existing output is never replaced.
"""
import hashlib
import json
import sys
from pathlib import Path
import maya.standalone

HERE=Path(__file__).resolve().parent
PROJECT=HERE.parents[2]
unity_root = Path('D:/U/game_tower')
if unity_root.is_dir() and (unity_root/'ArtSource/Battle3D/Garden').resolve() == HERE:
    PROJECT = unity_root
ART=PROJECT/'Assets/Art/Battle3D/Garden'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def surface(name, texture=None):
    shader=cmds.shadingNode('lambert',asShader=True,name=name)
    sg=cmds.sets(empty=True,renderable=True,noSurfaceShader=True,name=name+'SG')
    cmds.connectAttr(shader+'.outColor',sg+'.surfaceShader',force=True)
    cmds.setAttr(shader+'.diffuse',.83)
    cmds.setAttr(shader+'.ambientColor',.27,.27,.27,type='double3')
    cmds.setAttr(shader+'.color',1,1,1,type='double3')
    if texture:
        tex=cmds.shadingNode('file',asTexture=True,name=name+'Albedo')
        cmds.setAttr(tex+'.fileTextureName',(ART/texture).as_posix(),type='string')
        cmds.connectAttr(tex+'.outColor',shader+'.color',force=True)
    return sg


def audit(transform):
    sel=om.MSelectionList()
    sel.add(transform)
    path=sel.getDagPath(0)
    path.extendToShape()
    mesh=om.MFnMesh(path)
    it=om.MItMeshPolygon(path)
    zero=0
    while not it.isDone():
        if it.getArea()<1.e-7: zero+=1
        it.next()
    edges=cmds.polyInfo(transform,nonManifoldEdges=True) or []
    verts=cmds.polyInfo(transform,nonManifoldVertices=True) or []
    return dict(vertices=mesh.numVertices,triangles=cmds.polyEvaluate(transform,t=True),
                faces=mesh.numPolygons,uv=mesh.numUVs(),colorSets=mesh.getColorSetNames(),
                bounds=[round(i,4) for i in cmds.exactWorldBoundingBox(transform)],
                zeroArea=zero,badEdges=len(edges),badVertices=len(verts))


def build(folder):
    assert not cmds.file(query=True,sceneName=True) and not cmds.ls(selection=True)
    assert not cmds.ls(type='mesh') and not cmds.file(query=True,modified=True)
    cmds.currentUnit(linear='cm')
    if cmds.upAxis(q=True,axis=True)!='y':
        cmds.upAxis(axis='y')
    cmds.loadPlugin('fbxmaya',quiet=True)
    cmds.undoInfo(state=False)
    kit=cmds.createNode('transform',name='B3D_GardenKit')
    materials=[surface('GardenPaint'),surface('LivingGreen','GardenLeaves.png'),surface('SpringLawn','GardenGrass.png')]
    library={}
    info=dict(maya=cmds.about(version=True),api=cmds.about(apiVersion=True),
              fbx=cmds.pluginInfo('fbxmaya',q=True,v=True),unit=cmds.currentUnit(q=True,linear=True),
              axis=cmds.upAxis(q=True,axis=True),parts={})
    def add(name,form,material=0,smooth=43):
        obj=form.emit(name,kit,materials[material],material!=2,smooth)
        library[name]=obj
        item=info['parts'][name]=audit(obj)
        print(name,item['vertices'],item['triangles'],item['bounds'])
        if item['zeroArea'] or item['badEdges'] or item['badVertices'] or item['vertices']!=item['uv']:
            raise ValueError((name,item))
    add('Lawn',planting.meadow(),2)
    for i,name in enumerate(('Pine','CloudPine','Peach')):
        stem,canopy=planting.tree(i)
        add(name,stem,0,66)
        add(name+'Leaves',canopy,1,83)
    stem,canopy=planting.elder()
    add('Elder',stem,0,66)
    add('ElderLeaves',canopy,1,83)
    add('Petals',planting.petals())
    add('ShrubLeaves',planting.shrubs(),1,84)
    add('Bamboo',planting.bamboo())
    add('Rocks',planting.rockery())
    add('Pebbles',planting.rockery(True))
    add('Flowers',planting.spray())
    add('Verge',planting.verge())
    add('GardenWall',courtyard.wall())
    add('Paifang',courtyard.pavilion())
    add('CornerTower',courtyard.corner_tower())
    add('Lantern',courtyard.beacon())
    add('JadeSeal',courtyard.sigil(True))
    add('CinnabarSeal',courtyard.sigil(False))
    add('Pavers',courtyard.terrace())
    path=folder/'B3D_GardenKit.fbx'
    cmds.select(kit,replace=True)
    info['selection']=cmds.ls(sl=True,long=True)
    if info['selection'] != ['|B3D_GardenKit']: raise RuntimeError(info['selection'])
    mel.eval('FBXResetExport;')
    # Keep Maya's authored normals. Unity triangulates the polygons on import.
    info['flags']={'BakeComplexAnimation':False,'SmoothingGroups':True,'Triangulate':False,
                   'EmbeddedTextures':False,'Cameras':False,'Lights':False,'Constraints':False,
                   'InputConnections':False,'InAscii':False,'SmoothMesh':False}
    for key,value in info['flags'].items():
        mel.eval('FBXExport%s -v %s;'%(key,str(value).lower()))
    mel.eval('FBXExportUpAxis y;')
    mel.eval('FBXExportFileVersion -v "FBX202000";')
    mel.eval('FBXExport -f "%s" -s;'%path.as_posix())
    assert path.read_bytes().startswith(b'Kaydara FBX Binary')
    info['FBX_SHA256']=digest(path)
    info['bytes']=path.stat().st_size
    return kit,library,info


def dressing(kit,library,layout):
    """Match the actual Unity stage via instances, leaving the single export root hidden."""
    stage=cmds.createNode('transform',name='SpringCourtyard')
    if layout:
        config=json.loads(layout.read_text(encoding='utf-8-sig'))
        items=config['items']
        angle=config['pitch']
        width=config['width']
        target=config['target']
    else:
        items=[dict(name=n,x=(i%5-2)*3.2,y=0,z=(1.5-i//5)*3.4,angle=0,sx=1,sy=1,sz=1)
               for i,n in enumerate(library.keys())]
        angle,width,target=45,18,[0,.57,0]
    groups=maya_layout.arrange(items,kit,library,stage,config if layout else None)
    if layout:
        maya_layout.paths(config)
        maya_layout.camera(config,groups['Foreground'])
        maya_layout.light()
    from math import radians,cos,sin
    cam='persp'
    cmds.setAttr(cam+'.translate',-target[0]*100,target[1]*100+3000*sin(radians(angle)),
                 target[2]*100-3000*cos(radians(angle)),type='double3')
    cmds.setAttr(cam+'.rotate',-angle,180,0,type='double3')
    cmds.setAttr('perspShape.centerOfInterest',3000)
    cmds.setAttr('perspShape.orthographic',True)
    cmds.setAttr('perspShape.orthographicWidth',width*100)
    cmds.setAttr('perspShape.nearClipPlane',1)
    cmds.setAttr('perspShape.farClipPlane',15000)
    cmds.setAttr('defaultResolution.width',1920)
    cmds.setAttr('defaultResolution.height',1080)
    cmds.setAttr('defaultResolution.deviceAspectRatio',16./9)
    cmds.select(clear=True)
    return len(items)


def make(folder,layout):
    folder.mkdir(exist_ok=False,parents=True)
    kit,library,info=build(folder)
    info['instances']=dressing(kit,library,layout)
    scene=folder/'SpringCourtyard.ma'
    cmds.file(rename=scene.as_posix())
    cmds.file(save=True,type='mayaAscii')
    info['MA_SHA256']=digest(scene)
    cmds.file(scene.as_posix(),open=True,force=True,prompt=False)
    info['reopened']=cmds.file(q=True,sn=True)
    assert len(cmds.ls('View_*',type='transform'))==info['instances']
    if layout:
        info['layout_SHA256']=digest(layout)
        info['recheck']=maya_layout.check(json.loads(layout.read_text(encoding='utf-8-sig')))
    for name in info['parts']:
        again=audit('|B3D_GardenKit|'+name)
        for key in ('vertices','faces','triangles','zeroArea','badVertices','badEdges','colorSets'):
            assert again[key]==info['parts'][name][key],(name,key,again)
    info['scripts']={p.name:digest(p) for p in HERE.glob('*.py')}
    info['textures']={p.name:digest(p) for p in ART.glob('*.png')}
    (folder/'export.json').write_text(json.dumps(info,indent=2),encoding='utf-8')
    print('Maya native scene reopened:',info['instances'],'instances,',len(library),'parts,',info['bytes'],'bytes FBX')


if __name__=='__main__':
    out=Path(sys.argv[1]).resolve()
    layout=Path(sys.argv[2]).resolve() if len(sys.argv)>2 else None
    maya.standalone.initialize(name='python')
    try:
        from maya import cmds,mel
        from maya.api import OpenMaya as om
        import planting,courtyard,maya_layout
        make(out,layout)
    finally:
        maya.standalone.uninitialize()
