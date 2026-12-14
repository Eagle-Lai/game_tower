"""Lacquer, kiln flame and ice lotus. Dimensions in cells, forward +Z."""
from math import sin,cos,tau,pi
import mesh_library as m
from mesh_library import add,sub,mul,cross,unit,norm,part,stack,ball

ink='#172030'
blue='#244059'
jade='#167278'
deep='#102F45'
red='#CB302B'
wine='#792138'
gold='+F8B84C'
pale='+FFE79A'
bronze='+A75B32'
white='*FFFFE1'
ice='*54F6FF'
aqua='#139DC4'
orange='*FF7823'
fire='*FFCE44'

def polar(a,r,y):
    return r*sin(a),y,r*cos(a)

def wheel(profile,n=20,center=m.O,axis=(0,1,0),facets=False,stretch=1):
    """Turn a contour with a separate paint stop on every ring."""
    axis=unit(axis)
    u=unit(cross(axis,(0,0,1) if abs(axis[2])<.9 else (0,-1,0)))
    v=cross(axis,u)
    rings=[]; colors=[]
    for y,r,tint in profile:
        p=add(center,mul(axis,y))
        ring=[add(p,add(mul(u,r*cos(a)),mul(v,r*stretch*sin(a)))) for a in
              [tau*i/n for i in range(n)]] if r else [p]
        rings.append(ring)
        colors.extend([tint]*len(ring))
    m.paint_stops=colors
    stack(rings,7,not facets)

def curl(points,radii,colors,n=6):
    rings=[]; shades=[]; guide=(0,0,1)
    for i,(p,r,c) in enumerate(zip(points,radii,colors)):
        t=unit(sub(points[min(i+1,len(points)-1)],points[max(i-1,0)]))
        if abs(sum(x*y for x,y in zip(guide,t)))>.99:guide=(1,0,0)
        v=unit(cross(t,guide));guide=cross(v,t)
        rings.append([add(p,add(mul(guide,r*cos(a)),mul(v,r*sin(a)))) for a in
                      [tau*j/n for j in range(n)]] if r else [p])
        shades.extend([c]*len(rings[-1]))
    m.paint_stops=shades
    stack(rings,7,True)

def leaf(a,profile,shift=0):
    """Arched petal, with a central crease, rolled edges and pointed tip."""
    rings=[]; colors=[]
    for r,y,w,h,tint in profile:
        p=polar(a,r,y)
        ring=[add(p,add(polar(a+pi/2,w*x,0),polar(a,-h*z*.56,h*z))) for x,z in
              [(1,0),(.66,.62),(0,1),(-.66,.62),(-1,0),(0,-.55)]] if w else [p]
        rings.append([add(v,(0,0,shift)) for v in ring])
        colors.extend([tint]*len(ring))
    m.paint_stops=colors
    stack(rings,7,True)

def base(k,lv):
    part('Base')
    trim,side,lit=[(red,wine,fire),('#E64A24','#562239',orange),(jade,deep,ice)][k]
    wheel([(0,.318,ink),(.026,.363,blue),(.052,.37,blue),(.07,.364,bronze),
           (.083,.366,gold),(.094,.341,bronze),(.117,.324,side),(.166,.328,trim),
           (.182,.353,bronze),(.201,.36,gold),(.213,.348,pale),(.22,.31,side),
           (.24,.289,ink),(.264,.276,blue),(.276,.245,trim)],24)
    for j in range(8):
        a=j*tau/8
        if j%2:
            leaf(a,[(.242,.086,.077,.028,ink),(.36,.116,.111,.066,side),
                    (.422,.131,.078,.049,trim),(.449,.177,0,0,gold)])
            leaf(a,[(.28,.162,.055,.013,bronze),(.381,.191,.054,.018,gold),(.446,.184,0,0,pale)])
        else:
            wheel([(.328,.057,bronze),(.36,.052,gold),(.372,.036,pale),
                   (.376,.031,side),(.39,0,lit)],8,(0,.135,0),polar(a,1,0),True)
        if lv:
            leaf(a+pi/8,[(.206,.199,.055,.023,side),(.31,.24,.084,.042,trim),
                          (.364,.248,.041,.025,gold),(.388,.271+.023*lv,0,0,pale)])
    wheel([(.258,.239,ink),(.274,.258,bronze),(.294,.255,gold),
           (.303,.235,lit),(.311,.22,side)],20)

def guardian(lv):
    # Reclining guardian mask with gold brows and one or two inset lanterns.
    wheel([(.283,.177,ink),(.31,.23,wine),(.376,.256,red),(.477,.25,red),
           (.557,.21,red),(.603,.131,'#F05832'),(.615,0,'#FF8A42')],20,(0,0,-.032),stretch=.89)
    for s in (-1,1):
        a=s*1.48
        leaf(a,[(.086,.352,.075,.05,wine),(.206,.389,.132,.093,red),
                (.277,.408,.098,.064,red),(.32,.435,0,0,bronze)],-.034)
        curl([(s*.065,.56,.11),(s*.14,.574,.105),(s*.216,.552,.067),
              (s*.276,.547,.011),(s*.304,.582,-.044)],
             [.029,.038,.036,.023,0],[bronze,gold,pale,gold,pale])
        ball((s*.175,.505,.106),(.068,.056,.042),ink,10,6)
        ball((s*.18,.507,.134),(.048,.038,.024),fire,10,5)
        ball((s*.187,.514,.153),(.016,.029,.012),ink,8,4)
        if lv:
            curl([(s*.145,.51,-.103),(s*.206,.558,-.137),(s*.255,.605,-.167),
                  (s*.273,.65,-.215),(s*.257,.706,-.241)],
                 [.059,.067,.048,.027,0],[wine,bronze,gold,pale,pale],8)
        if lv==2:
            for j in range(2):
                leaf(s*(1.9+j*.44),[(.138,.334,.084,.03,wine),(.228,.432,.111,.052,red),
                     (.314,.505,.069,.032,gold),(.374,.599+j*.032,0,0,pale)],-.05)
    for x in ([0] if not lv else [-.105,.105]):
        r=.123 if not lv else .095
        wheel([(.106,r,ink),(.163,r*1.13,bronze),(.186,r*1.14,gold),(.205,r*.89,bronze),
               (.267,r*.86,red),(.278,r,gold),(.299,r*.96,pale),(.311,r*.97,red),
               (.34,r*1.09,red),(.364,r*1.05,gold),(.372,r*.79,pale),
               (.369,r*.72,ink),(.345,r*.58,wine),(.349,0,orange)],16,(x,.45,0),(0,0,1))
    wheel([(.573,.121,wine),(.611,.109,gold),(.621,.086,pale),(.626,.07,wine),
           (.645,.055,jade),(.669,0,ice)],12,(0,0,-.042),facets=True)
    if lv==2:
        for i in (-1,0,1):
            leaf(pi+i*.69,[(.038,.483,.04,.025,wine),(.155,.56,.079,.049,red),
                (.231,.636,.052,.025,orange),(.318,.728-.055*abs(i),0,0,pale)],-.044)

def kiln(lv):
    wheel([(.28,.164,ink),(.32,.224,blue),(.362,.253,wine),(.392,.249,red),
           (.416,.252,gold),(.429,.232,pale),(.435,.2,red),(.441,.187,orange),(.445,.15,fire)])
    for i in range(6):
        a=i*tau/6
        h=.492+lv*.044+.038*(i%2)
        leaf(a,[(.117,.278,.047,.03,ink),(.221,.337,.108,.056,blue),
                (.263,.413,.094,.035,'#614059'),(.281,h-.051,.064,.022,bronze),
                (.28,h-.027,.05,.024,gold),(.309,h+.01,0,0,pale)])
        curl([polar(a,.248,.318),polar(a,.296,.386),polar(a,.306,h-.046)],
             [.009,.023,0],[bronze,orange,fire],5)
        if lv==2:
            leaf(a+pi/6,[(.169,.314,.048,.023,red),(.256,.39,.066,.032,red),
                  (.32,.467,.04,.029,orange),(.364,.56,0,0,fire)])
    def flame(x,z,y,r,h,sign):
        rings=[]; stops=[]
        for t,w,d,c in [(0,.46,0,red),(.14,.84,-.13,'#FC421C'),(.37,1,-.12,orange),
                        (.616,.67,.166,'*FFE374' if sign>0 else '*FF9428'),
                        (.82,.34,.43,fire),(1,0,.12,orange)]:
            p=(x+sign*d*r,y+t*h,z-t*t*r*.42)
            rings.append([add(p,polar(tau*i/12,r*w,0)) for i in range(12)] if w else [p])
            stops.extend([c]*len(rings[-1]))
        m.paint_stops=stops
        stack(rings,7,True)
    flame(0,0,.419,.146,.299+.045*lv,1)
    for i in range(3+lv):
        x,_,z=polar(i*tau/(3+lv)+.17,.142,0)
        flame(x,z,.428,.059,.165+.068*(i%2),-1)

def lotus(lv):
    wheel([(.279,.172,deep),(.315,.199,jade),(.331,.2,aqua),(.345,.172,ice),(.35,.152,deep),(.353,.078,aqua)])
    for i in range(8):
        a=i*tau/8
        h=.395+.064*(i%2)+.018*lv
        leaf(a,[(.084,.269,.031,.015,deep),(.184,.303,.096,.043,jade),
                (.251,.342,.085,.033,aqua),(.287,h-.024,.046,.017,ice),
                (.319,h,0,0,white)])
        if i%2==0:
            leaf(a,[(.108,.264,.05,.01,bronze),(.215,.284,.064,.021,gold),
                    (.297,h-.06,.032,.011,pale),(.321,h+.008,0,0,gold)])
    def crystal(y,r,h,axis,offset):
        rings=[]; shades=[]
        for t,w,c,twist in [(0,0,deep,0),(.34,1,'#1969B9',.0),(.46,1.02,ice,.0),
                            (.69,.8,'#48CEFF',pi/8),(1,0,white,0)]:
            p=add(offset,mul(axis,y+h*t))
            rings.append([add(p,polar(tau*j/8+twist,r*w,0)) for j in range(8)] if w else [p])
            shades.extend([c]*len(rings[-1]))
        m.paint_stops=shades
        stack(rings,7,False)
    crystal(.359,.161,.407+.031*lv,(0,1,0),m.O)
    for i in range(2*lv):
        a=i*pi/lv+pi/2
        crystal(0,.067,.242,polar(a,.26,1),polar(a,.183,.367))
    if lv==2:
        for s in (-1,1):
            curl([(s*.19,.318,0),(s*.299,.402,0),(s*.336,.523,0),(s*.31,.646,0),
                  (s*.247,.724,0),(s*.193,.756,0)],[.032,.04,.033,.021,.015,0],
                 [bronze,gold,pale,gold,pale,white],8)

def build(k,lv):
    m.begin('Tower_'+['Normal','Power','Retard'][k]+str(lv),
            ['Cinnabar guardian','Lotus kiln','Glacial lotus'][k]+' / '+str(lv+1))
    base(k,lv)
    part('YawPivot')
    [guardian,kiln,lotus][k](lv)
    return m.emit()
