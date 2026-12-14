"""Build the editable L01 Maya view around the exported FBX shapes."""
from math import sin, cos, tan, radians, tau
from maya import cmds
from maya_shapes import Form, color


def arrange(items, kit, library, stage, layout):
    groups = {}
    for name in ('Meadow', 'Architecture', 'Trees', 'Border', 'Foreground', 'Gates'):
        groups[name] = cmds.createNode('transform', name=name, parent=stage)
    for i, rec in enumerate(items):
        name = rec['name']
        if rec.get('front'):
            group = 'Foreground'
        elif name in ('Lawn', 'Pebbles', 'Petals', 'Rocks'):
            group = 'Meadow'
        elif name in ('JadeSeal','CinnabarSeal'):
            group = 'Gates'
        elif name in ('Paifang','GardenWall','Lantern','CornerTower','Pavers'):
            group = 'Architecture'
        elif name in ('Bamboo','ShrubLeaves','Verge','Flowers'):
            group = 'Border'
        else:
            group = 'Trees'
        obj = cmds.instance(library[name], name='View_%s_%03d'%(name,i))[0]
        obj = cmds.parent(obj, groups[group], relative=True)[0]
        offset = 1.18/tan(radians(layout['pitch'])) if group == 'Foreground' else 0
        cmds.setAttr(obj+'.translate',-rec['x']*100,rec['y']*100,(rec['z']+offset)*100,type='double3')
        cmds.setAttr(obj+'.rotateY',-rec['angle'])
        cmds.setAttr(obj+'.scale',rec['sx'],rec['sy'],rec['sz'],type='double3')
    cmds.hide(kit)
    if layout:
        # Mirror the tiled shader coordinates on the oversize lawn, within Maya only.
        lawn = next(item for item in items if item['name']=='Lawn')
        place = cmds.shadingNode('place2dTexture', asUtility=True, name='MeadowTiling')
        for dim, span, offset in [('U',layout['cols']+.89,.1),('V',layout['rows']+3.26,.57)]:
            repeat = lawn['sx' if dim=='U' else 'sz']/span
            cmds.setAttr(place+'.mirror'+dim, True)
            cmds.setAttr(place+'.repeat'+dim, repeat)
            cmds.setAttr(place+'.offset'+dim, .5+offset/span-.5*repeat)
        cmds.connectAttr(place+'.outUV','SpringLawnAlbedo.uvCoord', force=True)
        cmds.connectAttr(place+'.outUvFilterSize','SpringLawnAlbedo.uvFilterSize', force=True)
        # Maya can replace a file texture with the colour set in shaded mode.
        # Keep the set for export and show the foliage atlas in textured mode.
        for name in library:
            if name.endswith('Leaves'):
                cmds.setAttr('|'+kit+'|'+name+'|'+name+'Shape.displayColors',False)
    return groups


def paths(config):
    """Model the level's two short approaches for Maya. Unity evaluates them per level."""
    root=cmds.createNode('transform', name='MayaGroundDetails')
    m=Form()
    def strip(profile):
        prev=None
        for a,b in profile:
            row=[]
            for i in range(19):
                t=i/18
                x,z=(a[j]*(1-t)+b[j]*t for j in (0,1))
                edge=min(i,18-i)
                tint='e9b887' if edge>1 else 'c69462' if edge==1 else 'a7b550'
                light=1+.034*sin(19*x+23*z)+.013*cos(21*z-9*x)
                row.append(m.v((x,.003,z),color(tint,light)))
            if prev:
                for i in range(len(row)-1): m.face(prev[i],prev[i+1],row[i+1],row[i])
            prev=row
    for item in config['items']:
        if item['name'] not in ('JadeSeal','CinnabarSeal'): continue
        x,z=item['x'],item['z']
        assert abs(x)==config['cols']/2-.5, 'The provided dressing is for the first courtyard.'
        sign=1 if x>0 else -1
        profile=[]
        for i in range(121):
            u=-1.14+i*.048
            width=max(.03,.49+max(-.84,min(2,u))*.32-max(0,-u-.64)*.44)
            p=x+sign*u
            h=max(.015,width+.05*sin(p*6)+.035*sin(p*37))
            k=max(.015,width+.034*sin(p*8)+.041*cos(p*29))
            profile.append(((p,z-sign*h),(p,z+sign*k)))
        strip(profile)
    z=config['rows']/2
    strip([((x,z+.75+.056*sin(x*4.7)+.022*cos(x*19)),(x,z+1.69))
           for x in [i*.11-4.4 for i in range(113)]])
    m.emit('PackedEarth',root,'GardenPaintSG',True)
    shade(config,root)
    return root


def shade(config,root):
    """Soft, non-casting projections for the orthographic hardware preview."""
    material=cmds.shadingNode('lambert',asShader=True,name='CourtyardShade')
    cmds.setAttr(material+'.color',.065,.106,.086,type='double3')
    sg=cmds.sets(empty=True,renderable=True,noSurfaceShader=True,name='CourtyardShadeSG')
    cmds.connectAttr(material+'.outColor',sg+'.surfaceShader')
    ramp=cmds.shadingNode('ramp',asTexture=True,name='ShadowFalloff')
    cmds.setAttr(ramp+'.type',0)
    cmds.setAttr(ramp+'.interpolation',1)
    for i,value in enumerate((0,.5,1)):
        slot=ramp+'.colorEntryList[%d]'%i
        cmds.setAttr(slot+'.position',value*.92)
        cmds.setAttr(slot+'.color',value,value,value,type='double3')
    cmds.connectAttr(ramp+'.outColor',material+'.transparency')
    m=Form()
    def disk(x,z,w,d,opacity):
        # The ramp wraps at V=1. Leave a white guard band for filtered samples.
        def v(dx,dz,a): return m.v((x+dx,.005,z+dz),'ffffff',(.5,.92*(1-a*opacity)))
        rows=[[v(0,0,1)]]
        for radius,gain in [(.55,1),(.78,.55),(1,0)]:
            rows.append([v(radius*w*cos(i*tau/14),radius*d*sin(i*tau/14),gain) for i in range(14)])
        m.skin(rows,False)
    for rec in config['items']:
        x,z,k,name=rec['x'],rec['z'],rec['sy'],rec['name']
        if rec['front'] or abs(x)>9.4 or abs(z)>6.4: continue
        if name in ('CloudPine','Pine','Elder','Peach'):
            disk(x+.12*k,z-.12*k,.72*k,.61*k,.54)
            disk(x+1.16*k,z-.12*k,1.42*k,.98*k,.31)
            disk(x+.53*k,z-.41*k,1.08*k,.86*k,.22)
        elif name in ('ShrubLeaves','Rocks'):
            disk(x+.08*k,z-.08*k,.75*k,.58*k,.42)
        elif name in ('Lantern','Flowers','Pebbles'):
            disk(x+.09*k,z-.07*k,.41*k,.34*k,.34)
        elif name in ('JadeSeal','CinnabarSeal'):
            disk(x+.04,z-.04,.52,.51,.42)
        elif name=='Paifang':
            disk(x+.18,z-.18,1.5,1.12,.43)
        elif name=='GardenWall':
            w,d=rec['sx']*1.76,.75
            if rec['angle']>45: w,d=d,w
            disk(x+.1,z-.18,w,d,.29)
    tr=m.emit('TreeShadows',root,sg,False)
    for flag in ('castsShadows','receiveShadows','primaryVisibility'):
        cmds.setAttr(tr+'Shape.'+flag,flag=='primaryVisibility')


def camera(config, foreground):
    """Drive the game camera fit and the foreground together, without script nodes."""
    rig=cmds.createNode('transform',name='GardenCameraRig')
    cmds.setAttr(rig+'.rotateY',180)
    cmds.addAttr(rig,longName='battlePitch',niceName='Battle pitch (degrees)',
                 attributeType='double',min=35,max=80,defaultValue=45,keyable=True)
    driver=rig+'.battlePitch'
    tilt=cmds.createNode('transform',name='Pitch',parent=rig)
    view,shape=cmds.camera(orthographic=True,nearClipPlane=1,farClipPlane=15000)
    view=cmds.rename(view,'GardenView')
    shape=cmds.listRelatives(view,shapes=True)[0]
    cmds.parent(view,tilt,relative=True)
    cmds.setAttr(view+'.translateZ',3000)
    cmds.setAttr(shape+'.centerOfInterest',3000)
    cmds.setAttr(shape+'.filmFit',1)
    cmds.setAttr(shape+'.verticalFilmAperture',cmds.getAttr(shape+'.horizontalFilmAperture')/config['aspect'])
    cmds.setAttr(shape+'.renderable',True)
    cmds.setAttr('perspShape.renderable',False)
    cmds.setAttr(shape+'.displayResolution',True)
    # Match BattleProjection.Fit at every integer degree, sampled at the 16:9 HUD safe area.
    for pitch in range(35,81):
        s,c=sin(radians(pitch)),cos(radians(pitch))
        d=config['rows']*.5+.14
        top=max(d*s,(d-.52)*s+1.78*c)
        bottom=-d*s-.4*c
        half=max((.5*config['cols']+1.12)/(config['aspect']*(1808/1920)),(top-bottom)/(2*752/1080))
        for attr,value in [(tilt+'.rotateX',-pitch),(rig+'.translateZ',50*(top+bottom)/s),
                           (shape+'.orthographicWidth',200*half*config['aspect']),
                           (foreground+'.translateZ',-118*c/s)]:
            cmds.setDrivenKeyframe(attr,currentDriver=driver,driverValue=pitch,value=value,
                                   inTangentType='linear',outTangentType='linear')
    cmds.setAttr(driver,45)
    return rig


def check(config):
    """Reopened-scene checks include shared shapes, world matrices and all controller connections."""
    driver='GardenCameraRig.battlePitch'
    for name in ('LivingGreenAlbedo','SpringLawnAlbedo'):
        from pathlib import Path
        assert Path(cmds.getAttr(name+'.fileTextureName')).is_file(), name
    report={}
    for pitch in (35,65,80,45):
        cmds.setAttr(driver,pitch)
        value=cmds.getAttr('Pitch.rotateX')
        width=cmds.getAttr(cmds.listRelatives('GardenView',shapes=True)[0]+'.orthographicWidth')
        front=cmds.getAttr('Foreground.translateZ')
        assert abs(value+pitch)<.0001 and abs(front+118/tan(radians(pitch)))<.0001
        report[pitch]=dict(widthCm=width,frontOffsetCm=front)
    assert abs(width-config['width']*100)<.005, width
    assert abs(cmds.getAttr('GardenCameraRig.translateZ')-config['target'][2]*100)<.005
    largest=0
    for i,rec in enumerate(config['items']):
        node='View_%s_%03d'%(rec['name'],i)
        pos=cmds.xform(node,q=True,worldSpace=True,translation=True)
        expected=(-rec['x']*100,rec['y']*100,rec['z']*100)
        largest=max(largest,max(abs(a-b) for a,b in zip(pos,expected)))
        assert cmds.listRelatives(node,shapes=True)==[rec['name']+'Shape'],node
        scale=cmds.xform(node,q=True,worldSpace=True,scale=True)
        assert max(abs(a-rec['s'+b]) for a,b in zip(scale,'xyz'))<.0001
        assert abs(cmds.getAttr(node+'.rotateY')+rec['angle'])<.0001
    assert largest<.005,largest
    return dict(controls=report,largestPositionErrorCm=largest,verifiedInstances=len(config['items']))


def light():
    """Baked vertex palettes and preview lighting for the native Maya view only."""
    sun=cmds.directionalLight(name='GardenSun', intensity=.88)
    tr=cmds.listRelatives(sun,parent=True)[0]
    cmds.setAttr(tr+'.translate',-420,910,160,type='double3')
    cmds.setAttr(tr+'.rotate',-54,-124,0,type='double3')
    cmds.setAttr(sun+'.useDepthMapShadows',True)
    cmds.setAttr(sun+'.dmapResolution',2048)
    cmds.setAttr(sun+'.dmapFilterSize',5)
    cmds.setAttr(sun+'.shadowColor',.41,.43,.48,type='double3')
    for name in ('SpringLawnAlbedo','LivingGreenAlbedo'):
        cmds.setAttr(name+'.ignoreColorSpaceFileRules',True)
        cmds.setAttr(name+'.colorSpace','Raw',type='string')
    for name,ambient,diffuse in [('SpringLawn',.44,.67),('LivingGreen',.56,.53),('GardenPaint',.62,.60)]:
        cmds.setAttr(name+'.diffuse',diffuse)
        cmds.setAttr(name+'.ambientColor',ambient,ambient,ambient,type='double3')
    for name,value in [('multiSampleEnable',True),('multiSampleCount',4),('ssaoEnable',True),
                       ('ssaoRadius',19),('ssaoFilterRadius',8),('ssaoAmount',.87)]:
        if cmds.objExists('hardwareRenderingGlobals.'+name):
            cmds.setAttr('hardwareRenderingGlobals.'+name,value)
    cmds.setAttr('LawnShape.castsShadows',False)
    cmds.setAttr('defaultRenderGlobals.currentRenderer','mayaHardware2',type='string')
    cmds.setAttr('defaultRenderGlobals.imageFormat',32)
