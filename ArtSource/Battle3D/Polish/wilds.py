"""Jade Court bestiary. Body profiles are (z, belly, withers, half width)."""
import study as c
from study import (m,part,polar,add,mul,pi,tau,sin,cos,box,ball,wheel,curl,body,plate,rod,
                   iron,steel,edge,copper,brass,patina,black,umber,walnut,coal,ivory,ruby,jade,fire,side)

pairs=(-1,1)
bone='~E2CEAC'
snow='~EEEAE1'
blue='#254966'
gold='+F0BA63'
slate='~464955'
sand='~C78C53'
rust='~A54F27'
moss='#487046'
violet='#673F76'
ice='*87E8FF'
glow='*FFBC47'
shadow='~272631'
teal='#278480'
skins={
 'pine':(ivory,'~BAA187','~766352','~423E3C'),
 'ash':('~A2A3A6','~676979',slate,shadow),
 'coal':('~796155',slate,shadow,'~151622'),
 'snow':(snow,'~F4EBD6','~C2CED1','~859AA8'),
 'fox':(ivory,sand,rust,'~63352E'),
 'sable':('~C79D6B','~8B5C39','~684136',umber),
 'straw':(ivory,'~E7C38F',sand,'~9B6136'),
 'clay':('~EFBDA4','~D99276','~B56C54','~844939'),
 'jade':('~A1AF88','~6C926F','~3F645C','~25424B')
}

def stud(p,r,gem,axis=(0,1,0)):
    wheel([(0,r,iron),(.013,r,brass),(.019,r*.77,gold),(.022,r*.67,coal),
           (.027,r*.51,gem),(.04,0,ivory)],8,p,axis,True)

def armor(y,w,z,paint,n=3):
    for j in range(n):
        d=z-j*.088; h=y-.015*j
        plate([(d-.064,w,h-.007,.114),(d-.044,w,h,.119),(d+.041,w*.93,h+.005,.11)],
              paint if j%2==0 else iron,brass,coal)
    stud((0,y-.004,z-.021),.046,jade if paint!=ruby else fire)

def crest(x,y,z,color,n=3):
    for j in range(n):
        d=z-j*.049
        curl([(x,y-.041,d),(x,y+.05,d-.033),(x,y+.128-j*.012,d-.093)],
             [.027,.022,0],[iron,color,gold],7)

# Round the spine between authored sections while keeping land marks and pivots.
def body(sections,coat,n=16,soft=True):
    rings=[]
    for i,(a,b) in enumerate(zip(sections,sections[1:])):
        rings.append(a)
        if abs(b[0]-a[0])<.042:continue
        prev=sections[max(0,i-1)]
        post=sections[min(i+2,len(sections)-1)]
        rings.append(tuple((x+y)*.5+(x+y-u-v)*.053 if j else (x+y)*.5
                           for j,(x,y,u,v) in enumerate(zip(a,b,prev,post))))
    c_original(rings+[sections[-1]],coat,n,soft)
c_original=c.body
c.body=body

def eyes(x,y,z,color=fire):
    # Seat the socket in the cheek and flatten the cornea so the far eye
    # does not protrude through the silhouette at grazing angles.
    for s in pairs:
        ball(((x-.003)*s,y,z),(.017,.022,.026),'~201722',10,6)
        ball(((x+.009)*s,y,z+.004),(.006,.016,.018),color,9,5)
        ball(((x+.012)*s,y+.001,z+.006),(.005,.013,.012),'~191323',8,5)
        ball(((x+.016)*s,y+.008,z+.01),(.003,.0048,.0048),'*FFFFEF')
        curl([(s*(x-.006),y+.012,z+.022),(s*(x+.004),y+.021,z),
              (s*x,y+.021,z-.034)],[.003,.007,0],[walnut,umber,coal])

def gaze(s,p,boar=False):
    if s==1:eyes(*p)
c.eye=gaze

def recoat(skin,paint):
    # Re-dye the existing shaded fur gradient while retaining dark noses and claws.
    tones=skins[skin]
    for obj in m.parts.values():
        records=c.pipeline.paint[id(obj)]
        for i,(idx,col,f,v) in enumerate(records):
            value=sum(col)/3
            if f==.05 and value>.17:
                t=min(2.999,max(0,(.87-value)*4.5))
                a=int(t);rho=t-a
                col=[((1-rho)*int(tones[a][j:j+2],16)+rho*int(tones[a+1][j:j+2],16))/255 for j in (1,3,5)]
            if f==.18 and paint and (col[1]>col[0]*1.3 or col[0]>col[1]*1.8):
                col=[int(paint[j:j+2],16)/255*(.78+value*.64) for j in (1,3,5)]
            records[i]=(idx,col,f,v)

def scale(sx,sy,sz):
    def stretch(p):return (p[0]*sx,p[1]*sy,p[2]*sz)
    for name,obj in m.parts.items():
        p,vs,fs=obj
        vs[:]=map(stretch,vs)
        new=(stretch(p),vs,fs)
        c.pipeline.paint[id(new)]=c.pipeline.paint.pop(id(obj))
        m.parts[name]=new
    c.pipeline.occluders[:]=[(*stretch((x,y,z)),r*(sx*sy*sz)**(1/3)) for x,y,z,r in c.pipeline.occluders]

def prototype(model,k,skin,accent):
    # Build into the current batch without exporting the study under its original key.
    emit=m.emit
    try:
        m.emit=lambda:None
        model()
    finally:m.emit=emit
    m.key='B3D_Enemy_'+k
    m.styleName='Jade Court / '+k+' / '+skin
    if k not in ('Wolf','Boar','Scarab'):recoat(skin,accent)
    part('Body')
    if model==c.wolf:
        if k in ('Watchdog','PossessedWatchdog','WolfHound','WinterWolfTypeB','WinterWarg','Warg','Cerberus'):
            armor(.459,.158,.121,accent,4 if 'Warg' in k else 2)
        if k=='Cerberus':
            part('Head')
            for s in pairs:
                ball((s*.139,.354,.234),(.094,.089,.123),shadow,10,6)
                ball((s*.16,.33,.351),(.062,.04,.074),slate,10,5)
                ball((s*.16,.338,.41),(.041,.032,.031),black)
                rod((s*.17,.393,.211),(s*.227,.505,.193),.048,coal,0)
                ball((s*.204,.386,.308),(.021,.012,.017),fire)
        if k=='WinterWolfTypeA':
            for s in pairs:
                curl([(s*.065,.394,.154),(s*.102,.471,.106),(s*.132,.512,-.002)],
                     [.039,.031,0],[slate,teal,ice])
        if k=='Pug':
            p,vs,fs=m.parts['Head']
            vs[:]=[(x*1.17,y*.88,z*.57) for x,y,z in vs]
            scale(.91,.67,.67)
        elif 'Warg' in k:
            crest(0,.448,.23,accent,4)
            scale(1.17,1.08,1.03)
        elif k in ('Watchdog','Husky','WolfHound'):scale(1.07,.95,.89)
    if model==c.boar:
        if k=='RoyalBoar':
            for s in pairs:crest(s*.078,.456,.072,ruby,4)
            stud((0,.48,.11),.07,jade)
        elif k=='MinerBoar':
            part('Head');stud((0,.408,.233),.062,glow,(0,.77,.64))
        elif k=='PirateBoar':
            part('Head')
            box((.124,.258,.313),(.033,.065,.066),coal,.3,.28,.009)
            for s in pairs:rod((s*.08,.394,.174),(s*.22,.431,.03),.033,ruby,0)
        elif k=='PossessedBlackBoar':crest(0,.463,.052,violet,5)
    if model==c.scarab:
        if 'Queen' in k:
            for s in pairs:
                curl([(s*.085,.236,.13),(s*.14,.349,.052),(s*.18,.485,-.04),(s*.124,.552,-.136)],
                     [.049,.048,.025,0],[accent,iron,brass,ivory],8)
            scale(1.03,1.21,1.05)
        elif k=='ScarabMounted':armor(.449,.165,-.024,ruby)
    m.emit()

def foot(s,front,x,z,h,thigh,skin,hoof=False):
    a=x*s
    knee=z+(.046 if not front else -.024)+.021*s
    ankle=z+.058*s-(.06 if not front else 0)
    curl([(a*.64,h,z),(a,h*.82,z),(a,h*.58,knee),(a,h*.28,ankle),(a,.038,ankle+.013)],
         [thigh*.88,thigh,.61*thigh,.39*thigh,.36*thigh],
         [skin[3],skin[2],skin[1],skin[1],skin[0]],9)
    if hoof:
        wheel([(0,.039,black),(.021,.044,coal),(.059,.026,skin[3])],8,(a,0,ankle+.023),facets=True,stretch=1.27)
    else:
        ball((a,.029,ankle+.036),(thigh*.61,.029,.064),skin[1],9,5)
        for i in (-1,0,1):
            ball((a+i*thigh*.33,.017,ankle+.071-.008*abs(i)),(.016,.017,.029),skin[0],6,4)

def striped_back(sections,p):
    rings=[];colors=[]
    # Densify only the striped region. Break up the stripes at each flank.
    for i,(a,b) in enumerate(zip(sections,sections[1:])):
        for j in range(7+(i==len(sections)-2)):
            z,lo,hi,w=[v+(u-v)*j/7 for v,u in zip(a,b)]
            ring=[]
            for q in range(20):
                angle=tau*q/20
                t=sin(angle);x=w*cos(angle)*(1+.08*t)
                ring.append((x,lo+(hi-lo)*(.5+.5*t),z))
                phase=79*z+1.6*t+.6*sin(28*x+44*z)+.7*sin(62*z)
                stripe=t>-.31 and cos(phase)>.67-.31*t
                colors.append(coal if stripe else p[0 if t<-.41 else 1 if t<.24 else 2])
            rings.append(ring)
    c.shell(rings,colors)

def quadruped(k,family,skin,accent):
    m.begin('Enemy_'+k,family+' / '+skin)
    p=skins[skin]
    horse=family=='steed';ox=family=='ox';ram=family=='ram'
    bear=family=='bear';cat=family=='cat';pig=family=='swine'
    low=family in ('rodent','hare','lizard','quill')
    width=.135 if horse or cat else .168
    withers=.538 if horse else .471 if ox or bear else .415
    belly=.253 if horse else .177 if cat else .132
    part('Body')
    profile=striped_back if 'Tiger' in k else body
    profile([(-.314,belly+.058,withers-.079,.058),(-.249,belly,withers,width*.84),
          (-.168,belly-.01,withers+.01,width),(-.075,belly+.009,withers-.012,width*.92),
          (.048,belly-.011,withers-.01,width),(.162,belly-.024,withers+.021,width*1.04),
          (.227,belly+.014,withers,width*.87),(.274,belly+.063,withers-.053,width*.54)],p)
    if horse or ox or ram:
        h=.604 if horse else .471 if ox else .433
        curl([(0,withers-.113,.134),(0,withers-.064,.215),(0,h-.049,.266),(0,h,.308)],
             [.116,.116,.093,.069],[p[2],p[2],p[1],p[1]],12)
        if horse:
            for j in range(6):
                d=.231-.031*j
                curl([(0,h-.029-.019*j,d),(0,h+.062-.021*j,d-.019),
                      (0,h+.074-.027*j,d-.092)],[.032,.04,0],[p[3],shadow,coal],8)
        if k in ('Nightmare','BullMounted','Burro','Pony'):
            armor(withers+.045,width*1.09,.041,accent)
        if k in ('Sheep','Ram'):
            for j in range(6):
                ball((0,.321,-.2+.07*j),(.181,.132,.095),p[1],10,6)
        part('Head',(0,h-.044,.257))
        w=.092 if horse else .131 if ox else .098
        body([(.23,h-.06,h+.052,w*.63),(.3,h-.087,h+.081,w),(.364,h-.114,h+.05,w),
              (.434,h-.158,h-.018,.076),(.492,h-.174,h-.081,.066)],p)
        ball((0,h-.13,.477),(.079,.053,.048),umber if skin=='straw' else slate,10,6)
        eyes(w*.856,h+.003,.364)
        for s in pairs:
            curl([(s*w*.61,h+.022,.393),(s*w*.88,h+.025,.35),(s*w*.96,h+.015,.313)],
                 [.006,.015,0],[p[1],p[2],p[3]])
        for s in pairs:
            length=.177 if k in ('Donkey','Burro') else .108
            curl([(s*.051,h+.052,.301),(s*.08,h+.098,.275),(s*.101,h+length,.247)],
                 [.033,.025,0],[p[2],p[1],p[3]])
            ball((s*.039,h-.119,.515),(.012,.009,.014),black)
            if ox or ram or k=='Nightmare':
                end=[(s*.221,h+.143,.335),(s*.247,h+.219,.386)]
                if k=='Ram':end=[(s*.174,h+.014,.202),(s*.19,h-.064,.29),(s*.213,h+.018,.349)]
                if k in ('Goat','Nightmare'):end=[(s*.159,h+.178,.217),(s*.211,h+.224,.115)]
                points=[(s*.082,h+.034,.29),(s*.17,h+.083,.267)]+end
                curl(points,[.046,.044]+[.031]*(len(end)-1)+[0],[umber,sand]+[bone]*len(end),9)
    elif low:
        part('Head',(0,.266,.202))
        body([(.156,.18,.363,.071),(.261,.143,.389,.132),(.327,.138,.34,.116),
              (.413,.159,.273,.072),(.468,.177,.223,.032)],p)
        eyes(.095,.285,.348)
        ball((0,.21,.466),(.031,.024,.021),coal)
        if family!='lizard':
            for s in pairs:
                if family=='hare':
                    curl([(s*.054,.349,.261),(s*.077,.51,.196),(s*.102,.648,.117),(s*.119,.71,.092)],
                         [.039,.054,.032,0],[p[1],p[1],p[2],p[3]],9)
                    curl([(s*.054,.379,.296),(s*.076,.502,.244),(s*.099,.647,.15)],
                         [.014,.026,0],['~B77767','~D39385',p[1]])
                else:
                    ball((s*.104,.362,.244),(.062,.068,.035),p[3],9,5)
                    ball((s*.107,.366,.261),(.049,.052,.025),'~B47768',9,5)
                for j in range(3):
                    rod((s*.042,.217,.43),(s*.188,.208+j*.025,.381+j*.019),.004,bone,0)
        part('Body')
        if family=='quill':
            # Fan out in staggered rows with dark roots and ivory tips.
            for j in range(5):
                for i in range(-3,4):
                    x=i*.042+.011*(j%2)
                    z=.15-.083*j
                    h=.373-.012*i*i
                    lift=.16+.03*cos(2*i+j)-.016*j
                    curl([(x,h,z),(x*1.14,h+lift*.48,z-.065),
                          (x*1.42,h+lift*.78,z-.133),(x*1.7,h+lift,z-.235)],
                         [.029,.031,.018,0],[umber,'~70452C',bone,'~FFF4CF'],6)
        elif family=='lizard' or k=='InfectedRat':
            for j in range(6):
                for i in range(-2,3):
                    x=i*.061;z=.14-.062*j;h=.392-i*i*.015
                    rod((x,h-.024,z),(x*1.48,h+.166+.032*sin(j*3),z-.182),.037,
                        bone if family=='quill' else accent,0,5)
        if k=='RatKing':
            part('Head');crest(0,.386,.268,brass,3);stud((0,.359,.303),.044,ruby)
    else:
        part('Head',(0,.303,.18))
        w=.144 if bear or pig else .126
        h=.45 if bear else .394
        body([(.152,.223,h-.067,.087),(.239,.17,h,w),(.309,.16,h+.019,w*1.03),
              (.371,.157,h-.018,w*.8),(.42,.158,h-.085,.084),(.462,.172,.252,.063)],p)
        ball((0,.237,.455),(.043 if cat else .067,.029 if cat else .047,.034),p[2] if pig else coal,12,6)
        eyes(w*.76,h-.089,.369)
        for s in pairs:
            curl([(s*w*.41,h-.081,.402),(s*w*.74,h-.067,.365),(s*w*.88,h-.048,.313)],
                 [.008,.017,0],[p[0],p[1],p[2]])
            if cat:
                for j in range(3):
                    curl([(s*.083,.303-.031*j,.335),(s*.117,.289-.028*j,.316),
                          (s*.14,.249-.024*j,.25)],[.019,.022,0],[p[1],p[0],ivory])
                if 'Tiger' in k:
                    for j in range(3):
                        curl([(s*.012,.403,.329-j*.037),(s*.076,.389,.304-j*.036),
                              (s*.108,.351,.299-j*.029)],[.004,.012,0],[coal,shadow,coal])
            if pig:
                ball((s*.034,.237,.49),(.012,.016,.009),coal)
                rod((s*.077,.342,.248),(s*.181,.462,.218),.054,p[2],0,8)
                if k in ('Swine','Hog'):rod((s*.076,.17,.411),(s*.114,.267,.455),.024,bone,0)
            else:
                ball((s*.096,h,.245),(.048,.056,.039),p[3],10,6)
                ball((s*.096,h,.263),(.032,.039,.028),p[1])
                ball((s*.048,.221,.424),(.061,.049,.051),p[0],9,5)
                rod((s*.073,.215,.44),(s*.069,.079 if k=='SabretoothTiger' else .161,.453),.018,bone,0,8)
                if k=='Lion':
                    for j in range(6):
                        a=pi*(j+.5)/6
                        curl([(s*.111*sin(a),.31+.118*cos(a),.229),(s*.172*sin(a),.31+.155*cos(a),.165),
                              (s*.212*sin(a),.283+.202*cos(a),.079)],[.066,.064,0],[sand,rust,umber],8)
        part('Body')
        if k in ('BearMounted','PossessedBlackBear','BattlePanther','Porky'):armor(withers+.055,width*1.1,.118,accent,4)
    part('Tail',(0,withers-.094,-.25))
    if family=='hare' or bear:ball((0,.276,-.306),(.066,.075,.061),p[0])
    elif pig:curl([(0,.313,-.276),(.052,.336,-.339),(.088,.286,-.345),(.038,.257,-.35),(.015,.31,-.364)],
                  [.019,.015,.013,.012,0],[p[2]]*5)
    else:
        r=.014 if family=='rodent' else .084 if family=='lizard' else .042 if horse else .024
        t=withers-.083
        curl([(0,t,-.223),(.018,t-.01,-.309),(.059,t-.082,-.394),(.108,t-.16,-.447),
              (.148,.11,-.508),(.207,.146 if cat else .083,-.565)],
             [r*1.5,r*1.32,r,r*1.13,r*.69,0],[p[2],p[2],p[3],p[3],p[3],p[1]],9)
    for s in pairs:
        part(side(s)+'Leg',(0,withers-.131,0))
        for front in (False,True):foot(s if front else -s,front,width*.69,.16 if front else -.191,withers-.055,
                                   .063 if horse else .078 if not bear else .099,p,horse or ox or pig or ram)
    if low:scale(.88,.81,.82) if family=='hare' else scale(.84,.62,.86)
    elif k in ('Piggy','Goat','Pony'):scale(.82,.83,.83)
    elif cat:scale(.92,1.05,1.04)
    m.emit()

def bird(k,skin,accent):
    m.begin('Enemy_'+k,'Courtyard fowl / '+skin)
    p=skins[skin]
    water=k in ('Goose','Drake','Duck')
    fan=k in ('Turkey','ForestTurkey','Gobbler')
    rooster=k in ('AdvancedHen','Rooster','WildRooster')
    part('Body')
    body([(-.273,.228,.357,.041),(-.193,.168,.364,.103),(-.061,.132,.38,.147),
          (.068,.148,.395,.144),(.159,.211,.408,.098),(.192,.253,.38,.048)],p)
    for j in range(-4,5):
        a=j*.305
        x=(.266 if fan else .106)*sin(a)
        h=.31+(.318 if fan else .204 if rooster else .145)*cos(a)
        d=-.28 if fan else -.445 if rooster else -.348
        d+=.021*abs(j)
        curl([(0,.275,-.119),(x*.59,h-.064,-.237),(x*.9,h-.009,d+.047),
              (x,h,d),(x*.97,h-.008,d-.034),(x*.9,h-.032,d-.06)],
             [.027,.04,.034,.029,.018,0],[p[3],accent,'#377578','#20586A','#17324A',ivory],8)
    h=.613 if k=='Goose' else .407 if water else .507
    part('Head',(0,.324,.126))
    curl([(0,.271,.11),(0,.342,.166),(0,h-.049,.184),(0,h,.238)],
         [.107,.092,.057,.048],[p[1],p[2],p[1],accent if water else p[2]],12)
    ball((0,h,.242),(.1,.098,.112),accent if water else p[1],16,10)
    eyes(.082,h+.014,.298)
    body([(.288,h-.039,h+.016,.054),(.352,h-.039,h-.002,.062 if water else .042),
          (.437 if water else .414,h-.043,h-.026,.043 if water else .008)],[walnut,sand,'#D98821',gold],10)
    if not water:
        for j in range(4):
            d=.291-j*.04
            ball((0,h+.083,d-.017),(.024,.068 if rooster else .045-.004*j,.032),'#DA3625',10,6)
        ball((0,h-.074,.299),(.036,.064,.033),ruby)
    for s in pairs:
        part(side(s)+'Wing',(s*.103,.307,.062))
        ball((s*.128,.286,.006),(.046,.089,.147),p[1],14,8)
        for row in range(2):
            for j in range(5):
                y=.353-.031*j
                x=s*(.127+.022*sin(.73*j)+.019*row)
                z=-.274+.027*j+.133*row
                curl([(x*.8,y-.023,.096),(x,y,.046),(x*1.08,y-.01,z+.091),
                      (x*.98,y-.009,z+.026),(x*.87,y+.009,z)],
                      [.021,.031,.029,.021,0],
                      [p[1],p[1],p[1] if row else '#367F81',p[2] if row else '#21465B',ivory],8)
        part(side(s)+'Leg',(s*.056,.177,0))
        x=s*.059;z=s*.058
        curl([(x,.21,0),(x,.136,-.019),(x,.034,z)],[.043,.021,.013],[p[1],sand,walnut],8)
        for i in (-1,0,1):
            rod((x,.026,z),(x+i*.047,0,z+.091-.018*abs(i)),.016,sand,0)
    if k=='Chick':scale(.64,.62,.65)
    elif k=='AdvancedHen':
        part('Body');armor(.418,.157,.031,ruby,2)
    elif fan:scale(1.13,1.08,1.11)
    m.emit()

def giant(k,skin,accent):
    m.begin('Enemy_'+k,'Mountain clan / '+skin)
    p=skins[skin]
    monk=k=='Monkey'
    helm=k in ('Dreadnought','Juggernaut','Punisher','Butcher')
    part('Body')
    wheel([(.222,.13,umber),(.275,.148,accent),(.316,.125,coal),(.332,.132,brass),
           (.358,.121,umber),(.452,.181,iron if helm else p[2]),(.514,.207,accent),
           (.539,.149,accent),(.556,.088,p[2])],12,stretch=.76)
    for i in range(8):
        a=i*pi/4
        box(polar(a,.127,.266),(.085,.116,.032),iron if helm else walnut,a,.2,.006)
        box(polar(a,.146,.234),(.078,.017,.013),brass,a)
    stud((0,.332,.102),.044,ruby,(0,0,1))
    for j in range(3):
        for s in pairs:rod((0,.378+j*.035,.11),(s*.146,.421+j*.041,.076),.014,
                            brass if j==2 else accent,.021)
    if monk:
        part('Tail',(0,.277,-.074))
        curl([(0,.28,-.078),(.046,.203,-.208),(.141,.261,-.34),(.113,.414,-.368),(.041,.47,-.321)],
             [.037,.026,.023,.022,0],[p[2],p[1],p[2],p[2],p[3]],8)
    part('Head',(0,.518,.058))
    ball((0,.55,.09),(.114,.129,.114),p[2],12,8)
    box((0,.507,.169),(.159,.098,.12),p[1],b=.41,bevel=.021)
    for s in pairs:
        rod((s*.009,.585,.204),(s*.095,.608,.159),.019,p[3],.026)
        ball((s*.051,.572,.193),(.022,.015,.017),fire)
        ball((s*.052,.574,.206),(.01,.012,.007),coal)
        rod((s*.067,.473,.207),(s*.076,.549,.244),.018,ivory,0)
        if not monk:
            curl([(s*.083,.557,.081),(s*.14,.616,.059),(s*.18,.724,-.018)],
                 [.04,.037,0],[p[3],brass if helm else p[1],bone],8)
        else:ball((s*.109,.555,.076),(.046,.051,.035),sand)
    if helm:
        wheel([(.583,.137,brass),(.611,.135,iron),(.67,.103,accent),(.686,.046,brass)],
              12,(0,0,.085),facets=True)
        crest(0,.665,.141,accent)
    elif k not in ('Monkey','Zombie'):crest(0,.639,.121,p[3])
    for s in pairs:
        x=s*.083
        part(side(s)+'Leg',(x,.271,0))
        foot(s,True,.082,0,.292,.081,[coal,umber,p[2],p[3]])
        x=s*.176
        part(side(s)+'Wing',(x,.49,0))
        curl([(x*.68,.48,0),(x,.474,.003),(x*1.38,.384,.013),(x*1.4,.285,.119),(x*1.33,.235,.155)],
             [.071,.099,.063,.071,.044],[p[3],p[2],p[1],accent,brass],10)
        ball((x*1.31,.217,.158),(.071,.077,.082),p[2],9,6)
        wheel([(.453,.109,iron),(.477,.118,brass),(.532,.099,accent),(.568,.052,iron),
               (.575,.026,gold)],10,(x,0,0),facets=True)
        if helm:rod((x,.531,0),(x*1.6,.65,-.04),.048,brass,0)
    if monk:scale(.72,.74,.87)
    if k=='Zombie':scale(.69,1,.81)
    m.emit()

def scorpion(k,accent):
    m.begin('Enemy_'+k,'River scorpion')
    part('Body')
    body([(-.25,.092,.156,.065),(-.118,.064,.237,.156),(.079,.067,.211,.159),
          (.207,.096,.17,.101)],[coal,iron,accent,iron])
    armor(.266,.161,.064,accent)
    eyes(.073,.169,.184,jade)
    part('Tail',(0,.148,-.167))
    points=[(0,.136,-.133),(0,.185,-.264),(0,.283,-.354),(0,.391,-.351),
            (0,.469,-.269),(0,.49,-.164),(0,.454,-.067)]
    for i,(a,b) in enumerate(zip(points,points[1:])):
        rod(a,b,.055-i*.003,accent,.066-i*.003,8)
        ball(b,(.061-i*.003,)*3,brass if i%2 else iron,8,4)
    rod(points[-1],(0,.339,-.016),.046,ivory,0)
    for s in pairs:
        part(side(s)+'Wing',(s*.121,.136,.096))
        curl([(s*.08,.14,.092),(s*.256,.124,.144),(s*.297,.167,.246),(s*.233,.181,.353)],
             [.044,.056,.04,.057],[accent,copper,iron,accent],8)
        for i in pairs:
            curl([(s*.248,.165,.312),(s*(.212+i*.043),.177,.382),(s*(.138+i*.024),.185,.459)],
                 [.057,.043,0],[accent,iron,bone],8)
        part(side(s)+'Leg',(s*.118,.117,0))
        for j in range(4):
            z=-.169+j*.082
            curl([(s*.101,.116,z),(s*(.24+.043*sin(j)),.176,z*1.24),
                  (s*.361,.058,z*1.62),(s*.391,0,z*1.74)],
                 [.023,.033,.014,0],[iron,accent,brass,black])
    m.emit()

def larva(k,accent,trim):
    m.begin('Enemy_'+k,'Segmented carapace / '+k)
    machine=k.startswith('Mechanical')
    for j in range(5):
        z=.293-.143*j
        x=.038*sin(j*1.6)
        w=[.138,.161,.148,.13,.097][j]
        y=w+.03
        part('Segment'+str(j),(x,y,z))
        wheel([(-y,w*.43,coal),(-y*.84,w*.77,umber),(-y*.45,w,accent),
               (y*.13,w,accent),(y*.51,w*.88,trim),(y*.69,w*.36,accent)],
              12,(x,y,z),facets=machine,stretch=.86)
        if machine or (j%2 and k!='Larva'):stud((x,y*1.65,z),w*.41,jade if machine else trim)
        for s in pairs:
            curl([(x+s*w*.61,.083,z),(x+s*w*1.06,.107,z+.014),(x+s*w*1.33,0,z+.046)],
                 [.034,.024,0],[accent,trim,coal])
            if not j:
                ball((s*.091,.172,.371),(.034,.034,.033),coal,10,6)
                ball((s*.102,.173,.389),(.022,)*3,fire)
                ball((s*.108,.174,.395),(.018,)*3,black)
                ball((s*.113,.184,.405),(.007,)*3,'*FFFFED')
                ball((s*.159,.39,.383),(.021,)*3,trim)
            else:
                ball((x+s*w*.94,y+.012,z),(.013,.029,.035),trim,8,5)
                curl([(s*.077,.191,.317),(s*.107,.287,.371),(s*.159,.39,.383)],
                     [.022,.018,0],[coal,accent,trim])
                rod((s*.069,.096,.361),(s*.034,.068,.484),.033,ivory,0)
        if k in ('SlugQueen','IceParasite','FancyParasite','VolcanoParasite','Crawler'):
            rod((x,y*1.54,z),(x,y*1.99+.041,z-.082),.039,trim,0)
    m.emit()

def flyers(k,accent):
    m.begin('Enemy_'+k,'Night flight / '+k)
    eye=k.endswith('Eye')
    wasp=k=='Wasp'
    ghost=k in ('Ghost','FlyingDemon')
    part('Body')
    if ghost:
        wheel([(0,0,teal),(.109,.063,accent),(.262,.129,iron),(.374,.165,accent),
               (.472,.104,iron),(.539,0,accent)],12,facets=True)
        ball((0,.346,.109),(.111,.129,.073),ivory,16,10)
        stud((0,.436,.165),.036,jade,(0,.27,1))
        wheel([(.204,.121,iron),(.218,.147,brass),(.235,.151,accent),(.246,.149,gold)],16)
        for j in range(7):
            a=tau*j/7
            curl([polar(a,.105,.23),polar(a,.134,.172),polar(a+.35,.122,.089),
                  polar(a+.81,.087,.048)],[.035,.04,.02,0],[iron,accent,teal,jade],8)
        for s in pairs:
            ball((s*.046,.362,.165),(.033,.023,.019),coal)
            ball((s*.046,.362,.177),(.018,.012,.02),jade)
            curl([(s*.06,.426,.074),(s*.117,.487,.034),(s*.169,.581,-.046)],
                 [.048,.044,0],[copper,brass,ivory])
            for i in range(3):
                curl([(s*.083,.319,.021),(s*(.194+i*.023),.227+i*.064,-.126),
                      (s*(.151+i*.078),.066+i*.047,-.29),(s*(.19+i*.076),.16+i*.049,-.395)],[.054,.043,.023,0],[accent,iron,teal,jade])
        m.emit()
        return
    if eye:
        ball((0,.179,0),(.185,.179,.172),accent,16,10)
        for i in range(9):
            a=tau*i/9
            curl([(0,.21,.08),(.153*sin(a),.21+.147*cos(a),.089),
                  (.201*sin(a+.19),.21+.194*cos(a+.19),.05)],[.031,.026,0],[coal,brass,ivory])
        ball((.022,.244,.181),(.017,)*3,'*FFFFE1')
        wheel([(0,.132,brass),(.022,.116,ivory),(.038,.088,accent),(.057,.052,black),
               (.066,.024,fire)],16,(0,.213,.126),(0,.32,1))
    else:
        body([(-.338,.063,.08,.011),(-.195,0,.181,.092),(-.061,.029,.183,.076),
              (.056,.018,.244,.114),(.141,.047,.193,.068)],[coal,accent,slate,shadow])
        # Exact lowest point and a continuous profile along the abdomen.
        if wasp:
            for j in range(3):
                wheel([(-.021,.096,umber),(-.016,.098,gold),(.014,.098,sand)],10,
                      (0,.101,-.21+j*.061),(0,0,1))
        part('Head',(0,.124,.1))
        ball((0,.133,.165),(.108,.105,.112),accent,12,8)
        eyes(.066,.159,.246)
        for s in pairs:
            curl([(s*.057,.188,.139),(s*.084,.245,.113),(s*.136,.338,.064)],
                 [.029,.011,0] if wasp else [.055,.043,0],[accent,umber,shadow])
            rod((s*.038,.103,.257),(s*.031,.049,.259),.012,ivory,0)
        if not wasp:
                curl([(s*.06,.199,.18),(s*.084,.245,.156),(s*.13,.324,.078)],
                     [.022,.028,0],['~6A4045','~C86D65',shadow])
                ball((s*.024,.13,.265),(.033,.023,.019),'~885B59')
        if k=='MohawkBat':crest(0,.225,.21,ruby)
    for s in pairs:
        part(side(s)+'Wing',(s*.093,.162,0))
        if wasp:
            for j in range(2):
                curl([(s*.063,.171,0),(s*.273,.229,-.11*j),(s*.392,.249,.057-.252*j),
                      (s*.489,.266,.143-.424*j)],[.026,.072,.054,0],[steel,'#98BDB6',bone,ivory],9)
        else:
            for j in range(5):
                x=.15+.081*j
                curl([(s*.051,.154,.038),(s*(.156+.038*j),.234,.014*j),
                      (s*x,.246,-.107+.043*j),(s*(x+.022),.199,-.314+.086*j)],
                     [.036,.064,.056,0],[shadow,accent,'~795174' if not eye else accent,coal],8)
                curl([(s*.06,.186,.06),(s*(.156+.038*j),.293,.014*j),
                      (s*x,.3,-.107+.043*j),(s*(x+.022),.199,-.314+.086*j)],
                     [.015,.017,.011,0],[coal,'~AE7465',umber,bone])
            curl([(s*.089,.167,.05),(s*.312,.274,.122),(s*.526,.224,.111)],
                 [.032,.034,0],[umber,slate,bone])
    m.emit()

def chest(k,accent):
    m.begin('Enemy_'+k,'Lacquered spirit chest')
    part('Body')
    box((0,.113,0),(.506,.226,.389),walnut,b=.14,bevel=.011)
    for h in (.033,.19):box((0,h,0),(.528,.046,.414),iron,b=.13,bevel=.007)
    for s in pairs:
        box((s*.187,.129,0),(.051,.222,.421),brass,b=.21,bevel=.007)
        for h in (.036,.185):ball((s*.19,h,.212),(.019,.019,.012),gold)
        for i in range(3):box((s*.08,.079+.041*i,.196),(.143,.034,.015),umber,b=.15,bevel=.004)
    part('Head',(0,.221,-.166))
    for s in pairs:
        ball((s*.111,.401,.067),(.063,.036,.03),coal,10,6)
        ball((s*.111,.401,.085),(.029,.023,.02),fire,10,6)
        curl([(s*.037,.412,.092),(s*.133,.451,.067),(s*.201,.47,.026)],[.014,.021,0],[copper,gold,brass])
    wheel([(-.253,.187,brass),(-.23,.192,iron),(-.219,.189,accent),(.219,.189,accent),
          (.231,.192,iron),(.253,.187,brass)],12,(0,.338,-.057),(1,0,0),True,.64)
    box((0,.304,.031),(.531,.078,.405),accent,b=.16,bevel=.013)
    stud((0,.317,.231),.073,fire,(0,0,1))
    for i in range(-4,5):rod((i*.049,.277,.183),(i*.049,.201,.218),.024,bone,0)
    m.emit()

def build():
    recipes=[
        (c.wolf,'Wolf:pine BlackWolf:coal WhiteWolf:snow Husky:ash Cerberus:coal Pug:straw Watchdog:fox PossessedWatchdog:coal Warg:sable WinterWarg:snow WinterWolfTypeA:snow WinterWolfTypeB:ash WolfHound:pine'),
        (c.boar,'Boar:sable BlackBoar:coal MinerBoar:ash PirateBoar:fox RoyalBoar:straw PossessedBlackBoar:coal WinterBoar:snow'),
        (c.scarab,'Scarab:pine PurpleScarab:ash ScarabMounted:pine BugQueen:fox MossQueen:jade'),
        ('ox','Bull:sable Ox:ash Cow:straw BullMounted:coal'),
        ('ram','Sheep:snow Ram:pine Goat:sable'),
        ('steed','Horse:fox Pony:straw Nightmare:coal Donkey:ash Burro:pine'),
        ('cat','Tiger:fox SabretoothTiger:straw Lion:straw Panther:coal BattlePanther:ash'),
        ('bear','Bear:sable BearMounted:ash PossessedBlackBear:coal WinterBear:snow'),
        ('swine','Pig:clay Piggy:clay Hog:ash Porky:fox Swine:sable'),
        ('rodent','Rat:ash RatKing:sable CaveRat:pine InfectedRat:jade PossessedRat:coal'),
        ('hare','Bunny:snow DarkBunny:coal'),('lizard','CrystalLizard:jade'),('quill','Porcupine:sable'),
        (bird,'AdvancedHen:straw Chicken:snow Chick:straw Drake:ash Duck:pine ForestTurkey:jade Gobbler:sable Goose:snow Hen:fox Rooster:fox Turkey:ash WildRooster:sable'),
        (giant,'Butcher:sable Cannibal:fox Dreadnought:ash Juggernaut:coal Maneater:jade Monkey:straw Ogre:pine Punisher:sable Troll:jade WinterOgre:snow Zombie:ash')]
    accents={'pine':iron,'fox':ruby,'coal':violet,'ash':blue,'clay':walnut,'sable':ruby,'snow':teal,'jade':moss,'straw':patina}
    specials={'PirateBoar':blue,'RoyalBoar':ruby,'MinerBoar':brass,'BlackBoar':iron,'PurpleScarab':violet,
              'WinterWolfTypeB':teal,'Watchdog':steel,'WolfHound':patina,'Cerberus':ruby,'WinterWarg':blue,
              'Dreadnought':iron,'Juggernaut':ruby,'Goose':ivory,'Drake':patina,'Warg':iron,'ScarabMounted':ruby,
              'BattlePanther':teal,'InfectedRat':moss,'CrystalLizard':ice,'Punisher':iron,'WinterOgre':blue}
    for model,line in recipes:
        for recipe in line.split():
            k,skin=recipe.split(':')
            tint=specials.get(k,accents[skin])
            if isinstance(model,str):quadruped(k,model,skin,tint)
            elif model in (bird,giant):model(k,skin,tint)
            else:prototype(model,k,skin,tint)
    for k,color,trim in [('Caterpillar',moss,sand),('CaveCaterpillar',slate,copper),('Crawler',iron,ruby),
            ('FancyParasite',violet,gold),('GreenParasite',patina,moss),('IceParasite',blue,ice),
            ('Larva',sand,bone),('MeatBug',rust,umber),('MechanicalParasiteTypeA',iron,brass),
            ('MechanicalParasiteTypeB',teal,steel),('MosquitoParasite',walnut,slate),
            ('SlugQueen',violet,patina),('VolcanoParasite',coal,fire)]:larva(k,color,trim)
    for k,color in [('Bat',slate),('MohawkBat',rust),('Wasp',sand),('DreadEye',violet),('EvilEye',ruby),
                    ('Ghost',teal),('FlyingDemon',violet)]:flyers(k,color)
    scorpion('RedScorpion',ruby)
    scorpion('BlueScorpion',blue)
    chest('Mimic',ruby)
    chest('MimicChest',patina)
