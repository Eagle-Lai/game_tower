"""Generate native Maya ASCII mesh data outside the DCC. No embedded scripts or scene commands."""
from math import sin,cos,pi,sqrt,tau
from pathlib import Path
import hashlib, json, os, struct,zlib,sys
OUT=Path(__file__).resolve().parent
PROJECT=OUT.parents[1]
unity_root = Path('D:/U/game_tower')
if unity_root.is_dir() and (unity_root/'ArtSource/Battle3D').resolve() == OUT:
    PROJECT = unity_root
def write(name,data):
    if (PROJECT/'.battle3d-progress/control.json').exists():
        c=json.loads((PROJECT/'.battle3d-progress/control.json').read_text('utf-8-sig'))
        assert c["controller"]=="/root" and c["state"]=="执行中" and "ArtSource" in c["scopes"]["/root"]
    p=OUT/name
    assert OUT in p.resolve().parents and not Path(str(p)+'.meta').exists()
    data=data if isinstance(data,bytes) else data.encode('utf-8')
    if p.exists():
        if p.read_bytes()==data:return
        raise FileExistsError(p)
    p.parent.mkdir(parents=True,exist_ok=True)
    with p.open('xb') as f:f.write(data)
# Each UV island samples the centre 60% of a 32px paint swatch. No reliance on external materials.
colors="""111620 263342 42536A 70849D A1B9D2 DDEBF0 FFF9E6 FFFFFF
562831 A73032 E34738 FF7640 FFA01A FFCD48 FFE78D FFF5BA
29212A 493231 684431 925D35 B78043 D6A65C F4CC8D FFE4B6
29252A 484147 665654 8D7462 AC9380 CEBA94 EADAC2 FFF1DA
092539 105789 158FBC 1DD4EF 7DE8FF C8F7FF 3366CE 83B6FF
123628 2F6247 539B51 92BD47 C7EB73 EFFABA 39E89C 006E74
352943 663D7D 9652B3 E187FB F8BEFF 962552 FF4D73 FFA0A0
242A35 344055 495771 5E7392 4A3226 C0833D FFAE41 35E0FF
151B25 1C2736 233147 35465C 577087 8093A4 89B8BB F3ECDA
67191B 9C2021 C82621 E5422D FF5528 FF943E FFC94D FFEDAB
34342C 56533B 797350 A59E68 C8CC82 DDDEAC 536D38 92A542
232437 4D5371 657A96 859FBA A8C7DB C5E4F6 ECF6FF 93FFF6
321931 572258 793660 974E74 BA7489 F8A694 D38DDF CA3B61
242028 353136 554B50 74656B 917E7C AE9587 D2B3A1 F3D9BB
202020 2D2726 483733 64443B 876556 A7836C D29A75 F7CDA9
1A242B 34424C 586875 78888C 9DA5AE BBBFBE C6D1D1 E7EBE6""".split()
def palette():
    def chunk(t,x):return struct.pack('>I',len(x))+t+x+struct.pack('>I',zlib.crc32(t+x))
    # 16x16 lookup table, the bottom 8 rows contain base paint, top 8 contain highlights.
    values=[bytes.fromhex(c) for c in colors]
    values += [bytes(min(255,round(d*1.14+10)) for d in v) for v in values]
    raw=b''.join((b'\0'+b''.join(c*32 for c in values[r*16:r*16+16]))*32 for r in reversed(range(16)))
    write('Palette.png',b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',512,512,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))
O=(0,0,0)
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def mul(v,k):return tuple(x*k for x in v)
def cross(u,v):return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
def norm(v):return sqrt(sum(x*x for x in v))
def unit(v):return mul(v,1/norm(v))
def fmt(v):return ' '.join(f'{x:.6g}' for x in v)
def begin(k,style):
    global key,parts,styleName
    key='B3D_'+k; parts={};styleName=style
def part(name,p=O):
    global mesh
    if name not in parts:parts[name]=(p,[],[])
    mesh=parts[name]
def solid(verts,faces,col,soft=False):
    org,vv,ff=mesh
    i=len(vv)
    vv.extend(sub(v,org) for v in verts)
    for j,f in enumerate(faces):
        if len(f)<3:raise ValueError('invalid face')
        ff.append(([i+k for k in f],col[j%len(col)] if isinstance(col,list) else col,soft))
def stack(rings,col,soft):
    v=[];f=[];prev=None
    for ring in rings:
        ids=list(range(len(v),len(v)+len(ring)))
        v+=ring
        if prev is None:
            if len(ids)>1:f.append(ids[::-1])
        else:
            for i in range(max(len(prev),len(ids))):
                quad=[prev[i%len(prev)],prev[(i+1)%len(prev)],ids[(i+1)%len(ids)],ids[i%len(ids)]]
                f.append(list(dict.fromkeys(quad)))
        prev=ids
    if len(prev)>1:f.append(prev)
    solid(v,f,col,soft)
def lathe(center,rx,rz,profile,col,n=8,yaw=0,axis=(0,1,0),soft=False):
    t=unit(axis)
    u=unit(cross(t,(0,0,1) if abs(t[2])<.95 else (0,-1,0)))
    w=cross(t,u)
    rings=[]
    for y,r in profile:
        p=add(center,mul(t,y))
        rings.append([add(p,add(mul(u,rx*r*cos(a)),mul(w,rz*r*sin(a)))) for a in [yaw+tau*j/n for j in range(n)]] if r else [p])
    stack(rings,col,soft)
def ball(p,sz,c,n=7,m=4,axis=(0,1,0)):
    x,y,z=sz
    lathe(p,x,z,[(-y,0)]+[(-y*cos(i*pi/m),sin(i*pi/m)) for i in range(1,m)]+[(y,0)],c,n,0,axis,True)
def rod(a,b,r,c,q=None,n=6):
    lathe(a,r,r,[(0,1),(norm(sub(b,a)),1 if q==None else q/r)],c,n,0,sub(b,a))
def box(p,sz,c,yaw=0,b=.1,bevel=0):
    x,y,z=[i/2 for i in sz];d=min(x,z)*b
    loop=[(-x+d,z),(x-d,z),(x,z-d),(x,-z+d),(x-d,-z),(-x+d,-z),(-x,-z+d),(-x,z-d)] if b else [(-x,z),(x,z),(x,-z),(-x,-z)]
    profile=[(-y,1),(y-bevel,1),(y,1-bevel/min(x,z))] if bevel else [(-y,1),(y,1)]
    stack([[add(p,(r*(i*cos(yaw)+j*sin(yaw)),h,r*(j*cos(yaw)-i*sin(yaw)))) for i,j in loop] for h,r in profile],c,False)
def disk(y,r,h,c,n=12,x=0,z=0):
    lathe((x,y,z),r,r,[(0,.91),(.25*h,1),(.8*h,1),(h,.9)],c,n,pi/n)
def emit():
    group='Enemies' if key.startswith('B3D_Enemy_') else 'Towers' if key.startswith('B3D_Tower_') else 'Board'
    lines=['//Maya ASCII 2025 scene','requires maya "2025";','currentUnit -l centimeter -a degree -t film;',f'createNode transform -n "{key}";']
    parent=key
    if group=='Enemies':
        lines.append(f'createNode transform -n "Visual" -p "{key}";')
        parent='Visual'
    allv=[];counts={};used=set()
    for name,(origin,vs,fs) in parts.items():
        assert vs and fs,(key,name,"empty mesh")
        edges={};uvs=[];polys=[];refs={};counts[name]=0
        allv.extend(add(origin,v) for v in vs)
        for f,c,soft in fs:
            counts[name]+=len(f)-2
            assert 0<=c<256 and len(f)==len(set(f))
            used.add(c);idx=[];mu=[];N=len(f)
            for i in range(1,N-1):
                assert norm(cross(sub(vs[f[i]],vs[f[0]]),sub(vs[f[i+1]],vs[f[0]])))>1e-8,(key,name,f)
            for j,a in enumerate(f):
                b=f[(j+1)%N]
                if (b,a) in edges:
                    eid=-edges[b,a][0]-1
                else:
                    assert (a,b) not in edges
                    eid=len(edges); edges[a,b]=eid,soft
                u,v=sorted((a,b));refs[u,v]=refs.get((u,v),0)+1
                idx.append(str(eid));mu.append(str(len(uvs)))
                angle=tau*j/N
                uvs.append(((c%16+.5+.3*cos(angle))/16,(c//16+.5+.3*sin(angle))/16))
            polys.append('f %s %s mu 0 %s %s'%(N,' '.join(idx),N,' '.join(mu)))
        assert all(i==2 for i in refs.values())
        lines += [f'createNode transform -n "{name}" -p "{parent}";',f'setAttr ".t" -type "double3" {fmt(mul(origin,100))};',
            f'createNode mesh -n "{name}Shape" -p "{name}";','setAttr ".uvst[0].uvsn" -type "string" "map1";','setAttr ".cuvs" -type "string" "map1";',
            f'setAttr -s {len(uvs)} ".uvst[0].uvsp[0:{len(uvs)-1}]" -type "float2" '+ ' '.join(fmt(v) for v in uvs)+';',
            f'setAttr -s {len(vs)} ".vt[0:{len(vs)-1}]" '+ ' '.join(fmt(mul(v,100)) for v in vs)+';',
            f'setAttr -s {len(edges)} ".ed[0:{len(edges)-1}]" '+ ' '.join(f'{a} {b} {int(sm)}' for (a,b),(i,sm) in edges.items())+';',
            f'setAttr -s {len(fs)} ".fc[0:{len(fs)-1}]" -type "polyFaces" '+'\n'.join(polys)+';',
            f'connectAttr "{name}Shape.iog" ":initialShadingGroup.dsm" -na;']
    data='\n'.join(lines)+'\n'
    bounds=[[round(func(v),6) for v in zip(*allv)] for func in (min,max)]
    assert abs(bounds[0][1] if group!='Board' else bounds[1][1])<.001,(key,bounds)
    return dict(name=key,folder=group,style=styleName,bounds=bounds,parts=counts,triangles=sum(counts.values()),palette=sorted(used),sha256=hashlib.sha256(data.encode()).hexdigest()),data

def board(k):
    begin(k,'1m positive Z arrow' if k=='Meter' else 'steel cassette')
    part('Plate')
    if k=='Meter':
        box((0,-.5,0),(1,1,1),3,b=0)
        box((0,-.013,0),(.07,.026,.64),35,b=0)
        for s in (-1,1):box((s*.092,-.013,.27),(.06,.026,.31),13,-s*.77,b=0)
    else:
        box((0,-.093,0),(.976,.178,.976),65,b=.14)
        box((0,-.035,0),(.94,.07,.94),[57]+[58]*8+[67]*8+[66],b=.115,bevel=.024)
    return emit()
def tower(k,lv):
    begin('Tower_'+k+str(lv),['copper','paired','crowned'][lv]+' '+k)
    part('Base')
    col={'Normal':10,'Power':11,'Retard':35}[k]
    disk(.0,.32+.013*lv,.096,0,12)
    for i in range(4):
        a=pi*.25+i*pi/2
        x,z=sin(a),cos(a)
        box((.305*x,.105,.305*z),(.157,.17,.33),[1,2,2,2,2,1,2,1,2,4,4,3,3,3,3,3,3,61 if k=='Normal' else 2],a,.28,.014)
        box((.406*x,.194,.406*z),(.114,.012,.039),col,a,0)
        if lv==2:
            box((.367*x,.238,.367*z),(.093,.113,.113),3,a,.2,.01)
            box((.367*x,.30,.367*z),(.065,.018,.072),13,a,0)
    disk(.13,.306+lv*.018,.082,61 if k=='Normal' else 2)
    disk(.202,.28+lv*.016,.047,13 if k=='Normal' else col)
    disk(.232,.269+lv*.016,.066,1)
    part('YawPivot')
    if k=='Normal':
        disk(.28,.225,.157,9 if lv!=1 else 61)
        box((0,.445,-.056),(.325+lv*.035,.2,.305),[8,61,72][lv],0,.44,.03)
        for x in ([0] if not lv else [-.097,.097]):
            rod((x,.465,.05),(x,.465,.267),.078,3,.064,8)
            rod((x,.465,.077),(x,.465,.157),.088,13,n=8)
            box((x,.465,.28),(.16,.154,.144),[10,12,9][lv],0,.3,.012)
            rod((x,.465,.344),(x,.465,.365),.049,14,n=8)
        for i in range(lv+1):disk(.544,.038,.023,13,6,(i-lv*.5)*.084,-.064)
    elif k=='Power':
        box((0,.38,0),(.405,.235,.415),2,0,.29,.03)
        for s in (-1,1):
            box((s*.19,.434,-.022),(.096,.191+.046*lv,.362),[3,61,3][lv],0,.22,.02)
            if lv:box((s*.19,.555+.024*(lv-1),-.022),(.05,.024,.195),11,b=0)
        disk(.48,.174,.071,60)
        ball((0,.54,.035),(.138,.124+.03*lv,.137),[11,12,13],8)
        box((0,.432,.206),(.184,.088,.09),11,0,.1)
    else:
        disk(.276,.21,.065,33,8)
        disk(.329,.185,.021,36,8)
        for i in range(1+2*lv):
            a=i*pi/2+pi/4
            x,y,z,r=(0,.565,0,.163) if i==0 else (.211*sin(a),.449,.211*cos(a),.068)
            lathe((x,y,z),r,r,[(-1.23*r,0),(-.39*r,1),(.29*r,.92),(1.39*r,0)],[34,35,36,37,39,36],6)
    return emit()
def eye(x,y,z,r=.043,iris=7,glint=False):
    for s in [-1,1]:
        p=(x*s,y,z)
        ball(p,(r,r,r),iris,6,3)
        ball((x*s,y+r*.49,z+r*.56),(r*.59,r*.55,r*.57),0,5,3)
        if glint:ball((x*s-.005,y+r*.88,z+r*.82),(r*.24,)*3,7,4,2)
def side(s):return 'Left' if s<0 else 'Right'
def bird(k,c=31,wing=22,crest=13):
    duck=k in ('Duck','Goose','Drake')
    turkey=k in ('Gobbler','Turkey','ForestTurkey')
    chick=k=='Chick'
    high=.035 if k in ('Goose','Rooster','WildRooster') else 0
    begin('Enemy_'+k,('fan tail' if turkey else 'wide beak' if duck else 'crested bird')+f' / {c} {wing} {crest}')
    part('Body')
    ball((0,.212,-.025),(.188,.176,.206),c,9,5)
    if k=='Chicken':
        ball((-.067,.356,-.061),(.06,.033,.055),19)
        ball((.104,.309,-.131),(.047,.031,.038),20,6,3)
    for i in range(-2 if turkey else -1,3 if turkey else 2):
        rod((0,.226,-.168),(.09*i,.376-.022*abs(i),-.282+abs(i)*.034),.062,wing if i else c,.018,5)
    part('Head',(0,.29,.086))
    ball((0,.315+high,.093),(.164,.159,.158),c,8,5)
    if not duck:
        for i in range(1 if chick else 3):
            ball((0,.456+high+.017*(i==1),.027+.06*i),(.038,.063,.043),crest,6,3)
    elif k=='Drake':ball((0,.41,.035),(.065,.084,.085),crest)
    eye(.078,.369+high,.218,.057,7,True)
    if duck:box((0,.294+high,.257),(.168,.046,.148),12,0,.55)
    else:rod((0,.295+high,.219),(0,.287+high,.327),.058,12,.006,6)
    for s in (-1,1):
        part(side(s)+'Wing',(s*.152,.277,-.016))
        ball((s*.171,.22,-.032),(.061,.108,.142),wing,7,4)
        rod((s*.168,.223,-.046),(s*.194,.27,-.2),.069,c,.005,5)
        part(side(s)+'Leg',(s*.079,.114,0))
        rod((s*.079,.132,0),(s*.079,.02,0),.026,11,n=5)
        box((s*.079,.02,.031),(.084,.04,.113),12,0,.55)
    return emit()

def run(models,batch):
    palette()
    entries=[]
    for info,data in models:
        name=info['name'];path=Path(info['folder'])/name/'v001'
        write(path/'Geometry.ma',data)
        entries.append(info)
    write(batch+'.json',json.dumps(entries,indent=2))
    print(len(entries),sum(x['triangles'] for x in entries),[(x['name'],x['triangles'],x['bounds']) for x in entries[:5]])
if __name__=='__main__':run([board('Meter'),board('Tile_Ground'),tower('Normal',0),bird('Chicken')],'Pilot')
