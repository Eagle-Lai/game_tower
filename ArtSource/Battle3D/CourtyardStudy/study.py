"""Courtyard study C, independent Maya batch. Unchanged runtime model identifiers."""
from math import sin,cos,pi,tau,sqrt
import sys,json,hashlib
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'Refine'))
import build as pipeline
import mesh_library as m
from mesh_library import add,sub,mul,unit,cross,ball,box,rod,part,stack,side
from towers import wheel,curl,polar
import maya.standalone

black='~191C20'
umber='~433028'
walnut='~75432C'
lightwood='~AF7746'
iron='#30404A'
edge='+87979B'
steel='#526771'
copper='+A56B3C'
brass='+DAA760'
ivory='~EED8AC'
ruby='#A33225'
patina='#246258'
coal='~251F22'
fire='*FF9D40'
jade='*79DAC7'

def shell(rings,colors,soft=True):
    m.paint_stops=colors
    stack(rings,7,soft)

def body(sections,coat,n=16,soft=True):
    """Model the spine, flank, tucked belly and throat independently in Z sections."""
    rings=[]; colors=[]
    for z,b,t,w in sections:
        rings.append([])
        for j in range(n):
            a=tau*j/n
            h=sin(a)
            x=w*cos(a)*(1+.08*h)
            rings[-1].append((x,(b+t)*.5+(t-b)*.5*h,z))
            colors.append(coat[0 if h<-.44 else 1 if h<.22 else 2 if h<.78 else 3])
    shell(rings,colors,soft)

def plate(sections,paint,trim,lining,detail=True):
    """Ridged curved lamella with folded-under edges over the back."""
    rings=[];colors=[]
    for i,(z,w,y,drop) in enumerate(sections):
        r=[]
        for x,h in [(-1,1),(-.8,.55),(-.48,.21),(-.12,.045),(0,0),(.12,.045),(.48,.21),(.8,.55),(1,1),
                    (1,1.14),(.48,.42),(0,.2),(-.48,.42),(-1,1.14)]:
            r.append((w*x,y-drop*h,z-.023*abs(x)))
            colors.append((trim if i==0 or abs(x)==1 or x==0 else paint) if len(r)<=9 else lining)
        rings.append(r[::-1])
        colors[-len(r):]=colors[-len(r):][::-1]
    shell(rings,colors,False)
    if detail:
        z,w,y,d=sections[1]
        for s in (-1,1):
            ball((s*w*.49,y-.21*d+.003,z-.012),(.011,.009,.011),brass,7,4)

def leg(s,front,boar):
    """The diagonal pairs are separate, with a bent hock and a weight-bearing wrist."""
    x=s*(.098 if boar else .077)
    z=.17 if front else -.19
    sign=s
    if front:
        spine=[(x*.56,.382,z),(x*1.04,.308,z-.012),(x,.234,z-.023),
               (x,.175,z+.024*sign),(x,.101,z+.068*sign),(x,.054,z+.084*sign+.006)]
        widths=[.029,.064,.053,.033,.024,.022]
    else:
        spine=[(x*.53,.375,z),(x*.9,.318,z-.012),(x,.259,z+.005),
               (x,.192,z+.04+.025*sign),(x,.115,z-.046+.056*sign),(x,.052,z-.05+.083*sign)]
        widths=[.028,.078,.084,.05,.024,.02]
    tones=['~49352C','~674433','~79513A','~5C4134',umber,coal] if boar else ['~474442','~615E59','~877D6C','~AC997E','~D4C7AC','~BCAB8E']
    if boar:spine=[(x,y*.84+.006,z) for x,y,z in spine]
    curl(spine,[v*(1.17 if boar else 1) for v in widths],tones,10)
    x,y,z=spine[-1]
    if boar:
        wheel([(0,.039,black),(.016,.043,'~392E2B'),(.052,.026,coal)],8,(x,0,z+.009),facets=True,stretch=1.25)
        wheel([(.058,.024,copper),(.066,.03,brass),(.092,.029,iron),(.099,.028,brass)],9,(x,0,z))
    else:
        ball((x,.03,z+.019),(.035,.03,.052),'~B5A183',10,6)
        for o in (-1,0,1):
            ball((x+.018*o,.017,z+.051-.006*abs(o)),(.014,.017,.024),'~D0BD9C',7,4)

def eye(s,p,boar=False):
    x,y,z=p
    ball((x*s,y,z),(.013,.014,.026),black,9,5)
    ball(((x+.009)*s,y+.002,z+.004),(.007,.007,.014),fire,8,4)
    curl([((x-.009)*s,y+.007,z+.03),((x+.004)*s,y+.023,z-.004),
          ((x+.009)*s,y+.027,z-.054)],[.006,.014,0],[umber,walnut,umber] if boar else [coal,'~60564D','~C6B092'])

def wolf():
    m.begin('Enemy_Wolf','Pine ridge wolf')
    part('Body')
    body([(-.285,.235,.336,.039),(-.254,.202,.377,.085),(-.2,.19,.4,.109),
          (-.111,.215,.39,.09),(-.03,.203,.397,.1),(.073,.172,.41,.118),
          (.144,.171,.442,.132),(.202,.208,.466,.115),(.27,.29,.45,.085),
          (.309,.315,.426,.062)],['~DDCAAA','~A6917C','~72695F','~3F4141'])
    # Ruffled hackles, longer on the shoulder than the flanks.
    for i in range(4):
        z=.245-i*.052; y=.462-.014*i
        curl([(0,y-.057,z),(0,y-.02,z-.044),(0,y+.004,z-.112)],
             [.045,.042,0],['~6B6256','~51504D','~383C3D'],8)
    for s in (-1,1):
        for j in range(4):
            x=s*(.074+j*.007)
            curl([(x,.39-j*.031,.224),(x*1.18,.364-j*.032,.169),
                  (x*1.27,.322-j*.03,.074)],
                 [.042,.039,0],['~807566','~AB9E88','~DFCEAF'],8)
    part('Tail',(0,.303,-.226))
    curl([(0,.303,-.204),(.009,.31,-.27),(.02,.288,-.331),(.044,.239,-.394),
          (.058,.191,-.459),(.074,.16,-.537),(.101,.167,-.61)],
         [.042,.055,.062,.072,.062,.038,0],['~48413D','~544F49','~655C51','~756B5E','~514D47','~C1AF95','~FBEAC6'],12)
    part('Head',(0,.357,.223))
    body([(.218,.306,.425,.073),(.278,.315,.46,.101),(.324,.302,.459,.109),
          (.366,.309,.431,.091),(.397,.311,.394,.071),(.441,.314,.374,.057),
          (.503,.327,.369,.045)],['~F6E2C2','~C1AC8F','~847566','~494542'])
    body([(.351,.29,.33,.06),(.416,.291,.322,.049),(.494,.305,.327,.036)],
         ['~CABB9D','~E8D9BA',coal,black],12)
    ball((0,.355,.501),(.047,.029,.03),black,12,6)
    for s in (-1,1):
        eye(s,(.085,.385,.364))
        curl([(s*.065,.419,.303),(s*.075,.463,.289),(s*.096,.548,.251)],
             [.047,.041,0],['~50433B','~766C62',coal],8)
        curl([(s*.066,.445,.33),(s*.078,.477,.315),(s*.094,.524,.27)],
             [.023,.019,0],['~D5B795','~A68170','~544638'],7)
        for j in range(3):
            curl([(s*.076,.357-j*.019,.335),(s*.108,.351-j*.019,.308),
                  (s*(.146-.005*j),.34-j*.028,.238)],
                 [.03,.027,0],['~C3AD8E','~DFCAA7','~F4E4C8'],7)
        curl([(s*.04,.432,.354),(s*.063,.417,.368),(s*.078,.405,.388)],
             [.01,.013,0],['~AA9680','~DFD0AF',ivory])
        rod((s*.047,.32,.443),(s*.044,.296,.449),.009,ivory,0,6)
        part(side(s)+'Leg',(0,.281,0))
        leg(s,True,False);leg(-s,False,False)
        part('Head')
    m.emit()

def boar():
    m.begin('Enemy_Boar','Lamellar boar')
    part('Body')
    body([(-.341,.152,.298,.063),(-.283,.139,.358,.136),(-.17,.116,.391,.173),
          (0,.105,.428,.186),(.123,.101,.447,.187),(.201,.132,.408,.163),
          (.261,.179,.334,.115)],['~43312A','~75432E','~6C402D','~3C2A28'])
    for j in range(5):
        z=-.273+j*.09
        y=[.383,.417,.442,.466,.477][j]
        w=[.16,.182,.194,.204,.2][j]
        plate([(z-.029,w,y-.016,.129),(z-.012,w,y-.005,.132),(z+.061,w*.97,y,.134)],
              iron if j%2==0 else steel,copper if j%2 else brass,coal)
    for s in (-1,1):
        for j in range(4):
            z=-.196+j*.105
            x=s*(.17+.02*sin(j*.92))
            box((x,.242,z),(.028,.102,.093),ruby if j%2 else walnut,b=.19,bevel=.004)
            ball((x*1.08,.246,z),(.009,.013,.013),brass,6,4)
        wheel([(0,.091,iron),(.018,.096,copper),(.03,.082,brass),(.034,.068,iron),
               (.037,.044,patina),(.046,.026,brass),(.052,0,copper)],
              12,(s*.158,.294,.133),(s,.28,0),True)
    part('Tail',(0,.271,-.285))
    curl([(0,.275,-.292),(.015,.237,-.36),(.03,.175,-.38),(.053,.133,-.37)],
         [.017,.011,.022,0],[umber,walnut,coal,black])
    part('Head',(0,.26,.188))
    body([(.131,.151,.37,.11),(.212,.117,.396,.161),(.298,.1,.326,.137),
          (.37,.1,.262,.111),(.428,.109,.212,.079),(.476,.125,.211,.074)],
         ['~4B3028','~81503B','~734632','~453131'])
    ball((0,.17,.477),(.079,.049,.025),'~50332D',12,6)
    plate([(.173,.15,.424,.083),(.199,.165,.422,.086),(.273,.132,.376,.071),
           (.362,.064,.276,.042)],'#43565D',brass,coal)
    curl([(0,.42,.145),(0,.475,.139),(0,.539,.082)],[.044,.034,0],[ruby,'#BB3928',umber])
    for s in (-1,1):
        eye(s,(.122,.255,.305),True)
        ball((s*.035,.176,.498),(.014,.011,.006),black,8,4)
        curl([(s*.104,.309,.232),(s*.16,.345,.207),(s*.204,.378,.15)],
             [.05,.039,0],[umber,walnut,coal],8)
        curl([(s*.074,.137,.371),(s*.123,.124,.399),(s*.164,.143,.416),
              (s*.19,.199,.418),(s*.189,.276,.395)],
             [.032,.031,.025,.015,0],['~A38154','~D1AE77',ivory,'~FFF1CE',ivory],9)
        part(side(s)+'Leg',(0,.221,0))
        leg(s,True,True);leg(-s,False,True)
        part('Head')
    m.emit()

def scarab():
    m.begin('Enemy_Scarab','Verdigris automaton')
    part('Body')
    body([(-.331,.165,.225,.053),(-.269,.107,.301,.148),(-.155,.076,.326,.215),
          (.014,.081,.303,.214),(.123,.11,.286,.167)], [coal,iron,steel,iron],12,False)
    for i in range(4):
        z=-.284+i*.098
        w=[.156,.211,.224,.205][i]
        y=[.32,.36,.361,.34][i]
        plate([(z-.035,w*.84,y-.028,.102),(z-.016,w,y-.006,.126),
               (z+.065,w,y,.141)],patina if i%2==0 else '#367B72',brass,umber)
    wheel([(.32,.058,iron),(.371,.064,copper),(.383,.053,brass),(.386,.043,black),
           (.395,.03,jade),(.406,0,'*C4F1D2')],10,(0,0,-.116),facets=True)
    part('Head',(0,.171,.104))
    body([(.064,.12,.27,.12),(.153,.09,.289,.173),(.233,.093,.239,.149),
          (.269,.118,.184,.092)],[copper,black,iron,steel],12,False)
    plate([(.098,.166,.314,.101),(.13,.185,.326,.098),(.234,.119,.257,.077)],patina,brass,iron)
    for s in (-1,1):
        ball((s*.096,.181,.239),(.039,.015,.022),jade,8,4)
        curl([(s*.102,.138,.23),(s*.154,.119,.302),(s*.126,.103,.376),(s*.051,.118,.428)],
             [.033,.034,.02,0],[brass,iron,edge,brass],6)
        part(side(s)+'Leg',(s*.119,.179,0))
        for i in (-1,0,1):
            a=(s*.146,.159,i*.102-.035)
            b=(s*(.32-.043*i*i),.235,i*.219-.026)
            c=(s*(.426-.034*i*i),.062,i*.297-.025)
            rod(a,b,.034,iron,.043,8)
            ball(b,(.047,)*3,copper,8,5)
            wheel([(0,.032,coal),(.026,.039,brass),(.058,.041,patina),
                   (.124,.033,iron),(m.norm(sub(c,b)),.017,edge)],7,b,sub(c,b),True)
            rod(c,(c[0]+s*.035,0,c[2]+.023),.021,iron,0,6)
        part('Head')
    m.emit()

def foundation(accent):
    part('Base')
    # Granite plinth with a timber sill, stepped corner stones and inset panels.
    box((0,.042,0),(.715,.084,.715),'~5C5B54',b=.25,bevel=.014)
    box((0,.108,0),(.654,.105,.654),'~8A8171',b=.23,bevel=.013)
    box((0,.171,0),(.692,.043,.692),umber,b=.29,bevel=.009)
    box((0,.197,0),(.649,.034,.649),walnut,b=.29,bevel=.007)
    for i in range(4):
        a=i*pi/2
        box(polar(a,.336,.115),(.361,.067,.028),iron,a,.12,.005)
        box(polar(a,.354,.112),(.237,.034,.025),accent,a,.11,.004)
        for t in (-1,1):
            p=add(polar(a,.357,.113),polar(a+pi/2,t*.151,0))
            ball(p,(.013,)*3,brass,6,3)
        a+=pi/4
        box(polar(a,.38,.096),(.143,.184,.146),'~A09986',a,.23,.015)
        box(polar(a,.375,.198),(.148,.042,.148),iron,a,.21,.007)
        box(polar(a,.381,.224),(.072,.016,.076),copper,a,.16,.004)
        wheel([(.231,.024,umber),(.24,.022,brass)],6,polar(a,.381,0),facets=True)
        box(polar(a,.38,.064),(.149,.023,.151),'~554C43',a,.23,.004)
    wheel([(.206,.294,black),(.236,.312,iron),(.246,.309,edge),(.252,.272,black),
           (.277,.268,copper),(.283,.252,brass),(.288,.239,iron)],16,facets=True)

def roof(y,r,n,high):
    # Concave grey-green tiled eaves picked up from the existing perimeter gate.
    rings=[];colors=[]
    for rad,h,col in [(1,.012,'~33292A'),(1.025,.04,'#27393F'),(.97,.054,'#6F8884'),
                      (.73,.062,'#2F4F55'),(.45,high*.67,'#3A555C'),(.29,high,iron)]:
        row=[]
        for j in range(3*n):
            a=tau*j/(3*n)
            bend=(.035 if j%3==0 else -.003)*rad**2
            row.append(polar(a,r*rad*(1.09 if j%3==0 else .953),y+h+bend))
            colors.append(col)
        rings.append(row)
    shell(rings,colors,False)
    for j in range(n):
        a=tau*j/n
        curl([polar(a,r*.29,y+high+.011),polar(a,r*.51,y+high*.69+.009),
              polar(a,r*.85,y+.085),polar(a,r*1.1,y+.093),polar(a,r*1.16,y+.137)],
             [.014,.013,.012,.014,.005],[steel,'#789091','#617875',copper,brass],6)

def beacon():
    m.begin('Tower_Normal1','Vermilion watch platform')
    foundation(ruby)
    part('YawPivot')
    wheel([(.281,.218,iron),(.313,.237,steel),(.332,.215,iron),(.348,.217,umber)],12,facets=True)
    box((0,.424,-.072),(.411,.195,.339),walnut,b=.23,bevel=.021)
    for s in (-1,1):
        box((s*.19,.457,-.041),(.108,.204,.41),ruby,b=.31,bevel=.019)
        for j in (-1,1):
            box((s*.194,.473,-.04+j*.122),(.12,.194,.036),copper,b=.25,bevel=.006)
        wheel([(0,.076,umber),(.035,.081,copper),(.048,.068,brass),(.05,.05,iron),
               (.065,.037,steel)],10,(s*.221,.433,-.05),(s,0,0),True)
        x=s*.083
        wheel([(.053,.081,iron),(.166,.081,steel),(.178,.073,edge),(.183,.07,black),
               (.268,.062,steel),(.284,.069,copper),(.308,.068,brass),(.322,.056,iron),
               (.423,.054,steel),(.438,.065,iron),(.484,.066,iron),(.493,.055,edge),
               (.495,.043,black),(.459,.033,black)],12,(x,.458,0),(0,0,1),True)
    # Rear ridge and recessed top panel.
    box((0,.551,-.071),(.344,.074,.322),iron,b=.28,bevel=.014)
    box((0,.593,-.07),(.256,.025,.291),ruby,b=.27,bevel=.005)
    for s in (-1,1):
        box((s*.092,.611,-.071),(.014,.012,.253),brass,b=0)
        box((s*.2,.553,-.034),(.082,.045,.321),ruby,b=.27,bevel=.012)
        for z in (-.148,.074):
            wheel([(.571,.018,copper),(.587,.016,brass)],6,(s*.201,0,z),facets=True)
    for j in range(4):
        box((0,.619,-.143+j*.049),(.118,.014,.022),iron,b=.17)
    m.emit()

def kiln():
    m.begin('Tower_Power1','Kiln pavilion')
    foundation('#A05222')
    part('YawPivot')
    wheel([(.275,.209,iron),(.317,.223,walnut),(.354,.197,ruby),(.411,.172,umber),
           (.44,.212,copper)],8,facets=True)
    for j in range(8):
        a=j*pi/4
        box(polar(a,.194,.369),(.088,.094,.015),'*F89037',a,.15,.003)
        box(polar(a,.214,.369),(.021,.109,.024),umber,a,.2)
    roof(.396,.305,8,.159)
    for j in range(16):
        a=j*pi/8+pi/16
        curl([polar(a,.124,.523),polar(a,.217,.463),polar(a,.297,.449)],
             [.007,.007,.008],['#577278','#527078','#8BA39B'],5)
    wheel([(.498,.142,black),(.552,.159,iron),(.568,.159,copper),(.573,.132,umber),
           (.616,.127,iron),(.633,.145,steel),(.654,.146,copper),(.668,.14,brass),
           (.67,.111,coal),(.639,.1,'#C0411D'),(.628,.081,fire),(.632,0,'*FFE19A')],16,facets=True)
    for i in range(4):
        a=i*pi/2
        x,y,z=polar(a,.231,.337)
        box((x,y,z),(.064,.151,.067),ruby,a,.16,.005)
        box((x,y+.035,z),(.075,.023,.079),brass,a,.2,.004)
    m.emit()

def armillary():
    m.begin('Tower_Retard1','Jade armillary')
    foundation(patina)
    part('YawPivot')
    wheel([(.28,.225,iron),(.311,.233,patina),(.32,.23,brass),(.356,.156,steel),
           (.38,.128,iron),(.41,.084,copper),(.438,.071,brass)],12,facets=True)
    for j in range(4):
        a=j*pi/2+pi/4
        wheel([(.282,.034,copper),(.322,.039,brass),(.336,.036,iron),(.388,.024,patina),
               (.402,.033,copper),(.413,.033,brass),(.416,.026,iron),(.451,0,jade)],
               8,polar(a,.207,0),facets=True)
    center=(0,.582,0)
    for i,(axis,r) in enumerate([((0,1,.48),.243),((.33,.16,1),.213),((1,-.38,.13),.178)]):
        t=unit(axis);u=unit(cross(t,(0,1,0)));v=cross(t,u)
        rings=[];colors=[]
        for j in range(32):
            a=tau*j/32
            ray=add(mul(u,cos(a)),mul(v,sin(a)))
            rings.append([add(center,add(mul(ray,r+dr),mul(t,w))) for dr,w in
                          [(-.011,-.014),(-.011,.014),(.011,.014),(.011,-.014)]])
            colors.extend([iron,edge if i==1 else brass,copper if i!=1 else patina,iron])
        verts=sum(rings,[])
        faces=[[4*j+q,4*j+(q+1)%4,(4*j+4)%128+(q+1)%4,(4*j+4)%128+q] for j in range(32) for q in range(4)]
        m.paint_stops=colors
        m.solid(verts,faces,7,False)
    wheel([(-.133,0,patina),(-.064,.084,'#167467'),(.022,.098,'#37AD9F'),
           (.071,.071,jade),(.144,0,'*D3F9DE')],8,center,facets=True)
    m.emit()

if __name__=='__main__':
    folder=Path(sys.argv[1]).resolve()
    folder.mkdir(exist_ok=False,parents=True)
    pipeline.output=folder
    pipeline.raw_emit=m.emit
    m.emit=pipeline.emit
    m.solid=pipeline.painted
    maya.standalone.initialize(name='python')
    try:
        from maya import cmds,mel
        from maya.api import OpenMaya as om
        pipeline.cmds,pipeline.mel,pipeline.om=cmds,mel,om
        assert not cmds.ls(type='mesh') and not cmds.file(q=True,sn=True)
        cmds.loadPlugin('fbxmaya',quiet=True)
        for model in [wolf,boar,scarab,beacon,kiln,armillary]:model()
        record={p.relative_to(folder).as_posix():pipeline.digest(p) for p in folder.rglob('export.json')}
        record['study.py']=pipeline.digest(Path(__file__))
        (folder/'manifest.json').write_text(json.dumps(record,indent=2),encoding='utf-8')
    finally:
        maya.standalone.uninitialize()
