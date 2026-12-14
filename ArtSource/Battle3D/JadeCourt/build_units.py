"""mayapy -B build_units.py Towers|Enemies OUTPUT_DIRECTORY [check]"""
from pathlib import Path
import sys,json
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'CourtyardStudy'))
import study as c
from study import pipeline,m
import maya.standalone

def preflight():
    info,_=pipeline.raw_emit()
    old=here.parent/info['folder']/info['name']/'v002'/'export.json'
    assert set(info['parts'])==set(json.loads(old.read_text('utf8'))['parts']),info['name']
    print(info['name'],info['triangles'],*(round(x,3) for x in info['bounds'][1]))
    pipeline.occluders.clear()
    pipeline.paint.clear()

def run(group,folder,dry):
    assert group in ('Towers','Enemies')
    if group=='Towers':
        import pavilions as units
    else:
        import wilds as units
    pipeline.version='v003'
    pipeline.script_dirs=[pipeline.HERE,c.here,here]
    pipeline.output=Path(folder).resolve()
    pipeline.raw_emit=m.emit
    m.emit=preflight if dry else pipeline.emit
    m.solid=pipeline.painted
    if dry:
        units.build()
        return
    assert not (pipeline.output/group).exists()
    maya.standalone.initialize(name='python')
    try:
        from maya import cmds,mel
        from maya.api import OpenMaya as om
        pipeline.cmds,pipeline.mel,pipeline.om=cmds,mel,om
        assert not cmds.ls(type='mesh') and not cmds.file(q=True,sn=True)
        cmds.loadPlugin('fbxmaya',quiet=True)
        units.build()
    finally:
        maya.standalone.uninitialize()

if __name__=='__main__':
    run(sys.argv[1],sys.argv[2],sys.argv[3:]==['check'])
