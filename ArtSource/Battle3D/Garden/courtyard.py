"""Jiangnan courtyard. Every feature is geometry, including the tile rolls,
gilt ridge ornaments, openwork windows, paper lantern ribs and tassels.
"""
from maya_shapes import Form, sin, cos, pi, tau, color, mix

# Unglazed grey-green ceramic, lacquer, elm, bronze, plaster and limestone.
TILE='264957'
WET='142f3e'
RIM='80b1a2'
JADE='258279'
RED='c63722'
WINE='68221e'
DARK='3e2624'
GOLD='f7b746'
BRASS='b5692f'
PALE='ffdc80'
STONE='a7aba2'


def lantern(m, p, k=1):
    x,y,z=p
    def lat(rows,paint,n=12):
        m.turn(p,[(h*k,r*k,c) for h,r,c in rows],n,paint)
    lat([(-.155,.054,WINE),(-.138,.108,'c6301b'),(-.088,.151,'f33b1b'),
         (.002,.169,'ff6c30'),(.083,.153,'ff401e'),(.137,.11,'bd2718'),(.15,.059,WINE)],RED,12)
    for sign in (-1,1):
        lat([(sign*.15-.02,.088,'803921'),(sign*.15,.095,GOLD),(sign*.15+.015,.083,PALE)],GOLD)
    for j in range(6):
        a=tau*j/6
        m.sweep([(x+cos(a)*r*k,y+h*k,z+sin(a)*r*k)
                 for h,r in [(-.14,.11),(-.082,.152),(.0,.17),(.082,.154),(.14,.11)]],
                .007*k,3,'ff9c45')
    m.sweep([(x,y+.158*k,z),(x,y+.315*k,z)],.011*k,5,WINE)
    lat([(-.37,.032,'ed3320'),(-.25,.017,'ab2219'),(-.235,.032,GOLD),
         (-.208,.024,PALE),(-.2,.014,WINE),(-.157,.01,'dd3319')],RED,7)


def canopy(m, y, w, depth, rise, lift, bays, fine):
    """Section through a curved roof. Lateral ends flare outward and up."""
    def P(u,t,side,dy=0):
        k=abs(u)**3.6
        return (u*w*(.83+.17*t) if fine else u*w,
                y+rise*(1-t)**1.85+lift*k*(.53+.47*t)+dy, side*depth*t)
    steps=5 if fine else 2
    for side in (-1,1):
        rows=[]
        for i in range(bays+1):
            u=i*2./bays-1
            row=[]
            for j in range(steps+1):
                t=j/steps
                tint=mix(WET,'53767b',.18+.46*t+.16*(i%2))
                row.append(m.v(P(u,t,side),tint))
            rows.append(row)
        for i in range(bays):
            for j in range(steps):
                f=[rows[i][j],rows[i][j+1],rows[i+1][j+1],rows[i+1][j]]
                m.face(*(f if side>0 else reversed(f)))
        for i in range(bays+1):
            u=i*2./bays-1
            outer=i in (0,bays)
            r=(.033 if fine else .029)* (1.28 if outer else 1)
            roll=[P(u,j/steps,side,r*.24) for j in range(steps+1)]
            if fine or outer:
                m.sweep(roll,r,5 if outer else 4, RIM if outer else ['4e7375','426269','5f7f7b'][i%3])
            else:
                # Open-backed half rolls sit flush against the solid ceramic roof.
                strips=[]
                for x,h,z in roll:
                    strips.append([m.v((x+dx*r,h+dy*r,z),c) for dx,dy,c in
                        [(-1,-.27,'37606a'),(-.23,.91,'678989'),(.32,.96,'739391'),(1,-.27,'264650')]])
                for a,b in zip(strips,strips[1:]):
                    for k in range(3):
                        q=[a[k],b[k],b[k+1],a[k+1]]
                        m.face(*(q if side>0 else reversed(q)))
            if fine:
                a,b,c=roll[-1]
                m.sweep([(a,b,c),(a,b,c+side*.032)],r*1.14,7,GOLD if outer else '84a99f')
        for d,r,c in [(-.045,.05,WET),(-.062,.019,GOLD if fine else RIM)]:
            m.sweep([(x,h,z+side*(.04 if r<.02 else 0)) for x,h,z in
                     [P(i*2/bays-1,1,side,d) for i in range(0,bays+1,2 if fine else bays)]],r,5,c)
        if fine:
            for sign in (-1,1):
                a,b,c=P(sign,1,side)
                m.sweep([(a-.13*sign,b-.05,c-side*.1),(a,b,c),
                         (a+.105*sign,b+.112,c+.042*side),(a+.118*sign,b+.20,c+.055*side)],
                        [.06,.058,.035,0],7,GOLD)
                m.turn((a,b-.155,c),[(0,.033),(.044,.014),(.097,.009)],6,BRASS)
    # Continuous ridge. The gilt strip follows the same profile.
    for dy,r,tint in [(0,.072,WET),(.051,.049,'53787a'),(.088,.022,GOLD if fine else RIM)]:
        m.sweep([P(i*2/bays-1,0,1,dy) for i in range(0,bays+1,2 if fine else bays)],r,6,tint)
    if fine:
        for sign in (-1,1):
            x,h,z=P(sign,0,1)
            m.sweep([(x-.14*sign,h-.028,z),(x+.02*sign,h+.02,z),
                     (x+.12*sign,h+.14,z),(x+.122*sign,h+.26,z),
                     (x+.013*sign,h+.23,z),(x+.036*sign,h+.172,z)],
                    [.08,.096,.073,.053,.041,.013],7,[WET,JADE,JADE,GOLD,GOLD,BRASS])


def wall():
    m=Form()
    m.box((0,.365,0),(2,.72,.28),'ffe5bd',top=.72,foot=.98)
    m.box((0,.086,0),(2,.17,.36),'77878b')
    m.box((0,.183,0),(2,.042,.38),STONE)
    m.box((0,.68,0),(2,.093,.37),WINE)
    m.box((0,.718,0),(2,.046,.42),RED)
    for side in (-1,1):
        # A lattice window within a chamfered octagonal frame.
        def loop(r,y,z,paint,thick):
            pts=[(r*cos(tau*(i+.5)/8),y+r*sin(tau*(i+.5)/8),side*z) for i in range(8)]
            m.sweep(pts,thick,4,paint,closed=True)
        for j in range(8):
            a,b=(j+.5)*pi/4,(j+1.5)*pi/4
            r=.22
            tri=[m.v((0,.434,side*.144),WET),m.v((cos(a)*r,.434+r*sin(a),side*.144),TILE),
                 m.v((cos(b)*r,.434+r*sin(b),side*.144),TILE)]
            m.face(*(tri if side>0 else reversed(tri)))
        loop(.22,.434,.153,DARK,.031)
        loop(.189,.434,.159,BRASS,.013)
        loop(.086,.434,.162,'bd6931',.018)
        for i in range(4):
            a=(i+.5)*pi/2
            m.sweep([(cos(a)*r,.434+r*sin(a),side*.16) for r in (.074,.193)],.015,4,GOLD)
    for xx in (-.845,.845):
        m.box((xx,.384,0),(.106,.724,.36),RED)
        m.box((xx,.133,0),(.155,.266,.42),'727878')
        m.box((xx,.261,0),(.163,.035,.43),'b9ae87')
        m.box((xx,.62,0),(.141,.049,.401),GOLD)
    canopy(m,.756,1.005,.292,.147,.0,14,False)
    return m


def post(m,x,z,h,k):
    m.box((x,.063,z),(.39*k,.126,.39*k),'727981',.024*k)
    m.box((x,.155,z),(.302*k,.118,.302*k),STONE,.024*k)
    m.turn((x,.21,z),[(0,.158*k,'999686'),(.057,.117*k,'d9ceaa'),
        (.083,.113*k,WINE),(.104,.12*k,GOLD),(.143,.10*k,RED),
        (h-.48,.098*k,'e84b28'),(h-.44,.118*k,GOLD),(h-.39,.12*k,WINE),
        (h-.26,.1*k,RED)],10,RED)
    m.box((x,h-.1,z),(.31*k,.097,.31*k),WINE)
    m.box((x,h-.06,z),(.32*k,.032,.32*k),GOLD)
    m.box((x,h+.01,z),(.468*k,.087,.234*k),RED)
    m.box((x,h+.077,z),(.238*k,.081,.465*k),JADE)


def pavilion():
    """Open-sided vermilion paifang with cantilever brackets and twin lanterns."""
    m=Form()
    for sign in (-1,1):
        for z in (-.287,.287):
            post(m,.79*sign,z,1.30,1.)
        for side in (-1,1):
            x=.79*sign
            z=.392*side
            m.sweep([(x,.91,z),(x-sign*.19,1.072,z),(x-sign*.39,1.157,z)],
                [.068,.073,.042],6,RED)
            m.sweep([(x,.874,z),(x-sign*.22,1.045,z),(x-sign*.366,1.116,z)],
                .024,5,GOLD)
            for i in range(3):
                m.box((x,1.205+.085*i,z),(.43+.196*i,.072,.118+.1*i),[BRASS,JADE,RED][i])
        lantern(m,(sign*1.055,.986,-.56),1.04)
    m.box((0,1.226,0),(2.18,.221,.7),WINE)
    m.box((0,1.313,0),(2.31,.125,.79),RED)
    for side in (-1,1):
        z=.431*side
        m.box((0,1.221,z),(1.72,.133,.125),JADE)
        m.box((0,1.135,z),(1.815,.04,.14),GOLD)
        m.box((0,1.305,z),(2.05,.05,.17),GOLD)
        m.box((0,1.167,.603*side),(.769,.295,.208),GOLD,.015)
        m.box((0,1.167,.714*side),(.692,.224,.019),WET)
        # A gilt ruyi cloud forms the lintel crest. Readable independent of language.
        for sign in (-1,1):
            pts=[(x*sign*1.21,y+1.16,.731*side) for x,y in
                 [(0,-.045),(.10,-.04),(.126,.018),(.081,.055),(.047,.031),(.064,0)]]
            m.sweep(pts,.020,5,PALE)
            m.sweep([(.16*sign,1.156,.73*side),(.269*sign,1.176,.73*side)],.016,5,GOLD)
    canopy(m,1.43,1.336,.688,.461,.224,20,True)
    m.turn((0,1.89,0),[(0,.135),(.085,.124),(.12,.068),(.17,.085),(.256,0)],8,GOLD)
    return m


def beacon():
    """Lantern standard for the two sides of an open gate."""
    m=Form()
    m.box((0,.052,0),(.38,.104,.38),'727c7e',.02)
    m.box((0,.144,0),(.25,.113,.25),'b0afa0',.022)
    m.turn((0,0,0),[(.2,.097,WINE),(.245,.085,GOLD),(.27,.073,RED),(.938,.06,WINE),
                    (1.004,.088,GOLD),(1.056,.087,RED)],8,RED)
    m.box((0,1.056,-.164),(.138,.097,.605),WINE,.013)
    m.box((0,1.095,-.164),(.134,.024,.61),GOLD)
    m.sweep([(0,.802,0),(0,1.051,-.288)],.039,6,RED)
    m.turn((0,1.085,0),[(0,.115),(.085,.07),(.19,.012)],7,GOLD)
    lantern(m,(0,.77,-.394),.965)
    return m


def sigil(entrance):
    """Sunken jade / cinnabar bronze gate plaques, local +Z indicates travel."""
    m=Form()
    edge='285a46' if entrance else '8e291c'
    middle='159768' if entrance else 'ce3e25'
    core='4add94' if entrance else 'ff5529'
    m.turn((0,0,0),[(-.013,.418,'73462e'),(.012,.403,'623921'),(.022,.39,BRASS),
                     (.034,.375,PALE),(.034,.338,GOLD),(.025,.328,DARK),(.025,.30,edge),
                     (.03,.287,middle),(.03,.13,core),(.03,0,core)],32,middle)
    for j in range(8):
        a=j*pi/4
        m.box((.357*cos(a),.038,.357*sin(a)),(.062,.014,.056), 'ffecab' if j%2==0 else edge,
              angle=a+pi/4)
    if entrance:
        # Broad white flight feather and inset brass chevron.
        for k in (-1,1):
            for dz,t in ((-.128,GOLD),(.058,'fff6c1')):
                m.sweep([(k*.134,.052,dz-.023),(0,.052,dz+.088)],.036,5,t)
    else:
        m.box((0,.044,0),(.262,.031,.262),'fff1a4',angle=pi/4)
        m.box((0,.065,0),(.159,.019,.159),edge,angle=pi/4)
        m.box((0,.079,0),(.092,.018,.092),PALE,angle=pi/4)
    return m


def terrace():
    m=Form()
    for x,z,w,h,ang in [(-.235,-.011,.276,.213,.067),(.14,.018,.425,.24,-.045)]:
        m.box((x,.014,z),(w,.062,h),'a4987e',.024,ang)
    return m


def corner_tower():
    """Four hip roof over a compact red gate pier with a bronze lotus finial."""
    m=Form()
    for y,w,h,tint in [(.09,.71,.18,'717979'),(.196,.67,.043,STONE),
                       (.56,.56,.70,WINE),(.87,.72,.088,BRASS),
                       (.963,.84,.12,RED),(1.025,.94,.038,JADE)]:
        m.box((0,y,0),(w,h,w),tint,.021)
    for sign in (-1,1):
        for back in (-1,1):
            m.turn((sign*.28,.214,back*.28),[(0,.068,GOLD),(.067,.08,RED),
                       (.57,.07,RED),(.604,.084,GOLD),(.725,.071,WINE)],7,RED)
        for j in range(3):
            m.box((sign*.286,.567,(j-1)*.106),(.021,.405,.036),'ffb649')
            m.box(((j-1)*.106,.567,sign*.286),(.036,.405,.021),'ffb649')
    for face in range(4):
        a=face*pi/2
        def point(u,t,dy=0):
            x=(.09+.49*t)*u
            z=.09+.49*t
            h=.995+.40*max(0.,1-t)**1.73+.132*abs(u)**2.8*t
            return (x*cos(a)+z*sin(a),h+dy,z*cos(a)-x*sin(a))
        prev=None
        for i in range(9):
            u=i/4-1
            strip=[m.v(point(u,j/4),mix(WET,'375964',j/4)) for j in range(5)]
            if prev:
                for j in range(4): m.face(prev[j],prev[j+1],strip[j+1],strip[j])
            prev=strip
            if i==8: continue
            path=[point(u,j/4,.008) for j in range(5)]
            if i==0:
                x,y,z=path[-1]
                path.extend([(x*1.15,y+.072,z*1.15),(x*1.20,y+.182,z*1.20)])
                m.sweep(path,[.05,.043,.04,.045,.049,.032,.004],6,[GOLD,RIM,RIM,RIM,GOLD,GOLD,PALE])
            else:
                m.sweep(path,[.008,.013,.017,.021,.025],5,'54797c')
        m.sweep([point(i*.25-1,1,-.031) for i in range(9)],.045,6,WET)
        m.sweep([point(i*.25-1,1.03,-.038) for i in range(9)],.026,5,BRASS)
    m.turn((0,1.37,0),[(0,.148,WET),(.06,.134,RIM),(.091,.118,GOLD),
                       (.115,.064,BRASS),(.183,.099,GOLD),(.308,0,PALE)],8,GOLD)
    lantern(m,(-.445,.675,-.416),.87)
    return m
