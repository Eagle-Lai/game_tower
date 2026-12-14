"""Foliage, rocks and garden details. Designed for a 45 degree camera."""
from random import Random
from maya_shapes import Form, sin, cos, tau, pi, color, mix


def clump(m, rng, pos, size, tile, angle=0):
    """Undulating closed crown with a dome, lower skirt and return to the branch."""
    x,y,z=pos
    w,h,d=size
    u0=.246 if tile%2==0 else .748
    v0=.759 if tile<2 else .261
    count=16 if w>.52 else 12
    phase=rng.random()*tau
    rows=[]
    for rad,lift,value,uvr in [(0,-.79,.4,0),(.76,-.60,.51,.164),(.99,-.19,.69,.212),
                               (1,.09,.83,.187),(.89,.46,.98,.147),(.58,.88,1,.083),(0,1.08,1,0)]:
        row=[]
        for i in range(count if rad else 1):
            a=tau*i/count
            wobble=.07*cos(5*a+phase)+.055*sin(3*a+phase)+.041*sin(9*a-phase)
            r=rad*(1+wobble)
            xx,zz=cos(a)*r,sin(a)*r
            px=x+w*(xx*cos(angle)-zz*sin(angle))
            pz=z+d*(xx*sin(angle)+zz*cos(angle))
            py=y+h*(lift+rad*(.11*sin(4*a+phase)+.13*cos(3*a+phase)))
            # Follow arc length over the dome so turning a tree reveals fresh
            # leaves on every side, even on the almost vertical skirt.
            uv=(u0+uvr*cos(a+phase),v0+uvr*sin(a+phase))
            row.append(m.v((px,py,pz),color('ffffff',value),uv))
        rows.append(row)
    m.skin(rows)


def tree(kind):
    """A winding pine, a cloud-pruned old pine or a peach tree."""
    rng=Random(5199+kind)
    m,leaf=Form(),Form()
    bark=['724635','643a28','743a2a'][kind]
    trunk=[
        [(0,-.04,0),(.02,.13,0),(-.08,.40,.03),(-.16,.65,.06),(.02,.93,.01),(.09,1.21,.04),(.02,1.57,.14)],
        [(0,-.04,0),(-.04,.16,0),(.07,.38,0),(.18,.67,.01),(.13,.96,.08),(-.17,1.24,.15),(-.28,1.64,.20)],
        [(0,-.04,0),(.04,.18,0),(-.06,.43,0),(-.18,.71,.08),(-.29,.87,.16),(-.37,1.1,.19),(-.29,1.47,.12)]][kind]
    m.sweep(trunk,[.26,.19,.132,.107,.079,.065,.037],10,[color(bark,k) for k in (.54,.79,1,1.05,1.02,.92,.72)])
    for i in range(7):
        a=i*tau/7+.42
        l=rng.uniform(.36,.67)
        tip=[(0,.27,0),(.2*cos(a),.097,.2*sin(a)),(.66*l*cos(a+.2),.045,.66*l*sin(a+.2)),
             (l*cos(a-.02),.021,l*sin(a-.02)),(1.19*l*cos(a-.22),-.004,1.19*l*sin(a-.22))]
        m.sweep(tip,[.075,.079,.041,.016,0],6,color(bark,rng.uniform(.81,1.06)))
    # Tapered seams in the bark catch an oblique glint on the lit side.
    for sign in (-1,1):
        m.sweep([(x+sign*dx,y,z-dz) for (x,y,z),dx,dz in zip(trunk[1:],(.11,.06,.052,.04,.03,.02),(.145,.105,.09,.068,.052,.03))],
                [.003,.012,.014,.009,.006,0],5, 'aa6742' if sign<0 else '4c2b24')
    groups=[
        [(-.55,.93,.11,.63,.36,.57,1),(.55,1.06,.21,.65,.39,.61,0),
         (-.18,1.19,-.37,.60,.34,.52,1),(-.35,1.42,.34,.64,.34,.52,0),(.095,1.68,.02,.78,.47,.68,0)],
        [(.83,1.01,.15,.66,.26,.49,1),(.54,1.18,-.21,.47,.24,.40,1),
         (-.62,1.34,.06,.80,.28,.50,1),(.09,1.57,.22,.56,.29,.49,0),(-.34,1.81,.14,.65,.32,.53,1)],
        [(.36,.91,.38,.40,.26,.41,3),(.64,1.15,-.07,.58,.35,.47,3),(-.65,1.02,-.26,.43,.27,.39,3),
         (-.76,1.29,.25,.49,.30,.41,3),(-.10,1.27,-.23,.51,.28,.44,3),(-.21,1.59,.18,.69,.36,.51,3)]][kind]
    for j,(x,y,z,w,h,d,t) in enumerate(groups):
        k=2 if j==0 else min(5,2+(j+1)//2)
        q=trunk[k]
        path=[q,(q[0]+x*.47,q[1]+.09,q[2]+z*.3),(x*.95,y-.34,z*.96),(x,y,z)]
        m.sweep(path,[.082,.064,.043,.015],6,bark)
        if j<3:
            m.sweep([path[1],(x*.88+.14,y-.26,z-.1),(x+.27,y-.18,z-.24),(x+.34,y-.022,z-.22)],
                    [.036,.025,.014,.003],4,'583125')
        clump(leaf,rng,(x,y,z),(w,h,d),t,rng.uniform(-.45,.46))
    if kind==1:
        # Fine curling tips and two exposed roots, echoing the calligraphic twists
        # of a mature courtyard pine. The tips stay outside the playable area.
        points=[(.10,.34,0),(.32,.57,-.07),(.69,.54,-.17),(.87,.57,-.19),
                (1.09,.77,-.12),(1.21,.79,-.09),(1.31,.70,-.1),(1.28,.61,-.1),
                (1.21,.61,-.1),(1.2,.66,-.10)]
        m.sweep(points,[.09,.068,.047,.034,.025,.021,.017,.012,.009,0],6,bark)
        for sign in (-1,1):
            path=[(.04,.20,.04),(.29,.08,sign*.16),(.58,.045,sign*.14),
                  (.79,.033,sign*.22),(.88,.03,sign*.38),(.83,.024,sign*.55),
                  (.67,.025,sign*.59),(.59,.022,sign*.51),(.62,.015,sign*.44),(.69,.014,sign*.45)]
            m.sweep(path,[.105,.069,.045,.037,.029,.024,.019,.016,.012,.003],6,bark)
    return m,leaf


def elder():
    """Old pine with a hollow trunk, graceful exposed roots and a cloud canopy."""
    m,leaf=Form(),Form()
    rng=Random(7353)
    bark='794127'
    trunk=[(0,-.06,0),(-.04,.09,0),(.008,.27,-.024),(.09,.45,-.013),
           (.086,.77,.04),(-.03,1.03,.073),(-.11,1.31,.14),(.09,1.48,.11),(.2,1.68,.09)]
    m.sweep(trunk,[.32,.25,.17,.157,.149,.17,.129,.081,.018],10,
            [color(bark,k) for k in (.51,.84,1,1.16,1.02,.83,.71,.72,.75)])
    def curl(path,r,k=6):
        m.sweep(path,r,k,[color(bark,.72+.26*sin(i*1.14)) for i in range(len(path))])
    # Fine spirals at the ends turn up out of the earth.
    curl([(.05,.65,.0),(.21,.34,-.023),(.34,.18,-.19),(.56,.088,-.21),
          (.91,.046,-.34),(1.11,.039,-.53),(1.08,.039,-.72),(.9,.048,-.81),
          (.765,.056,-.747),(.75,.052,-.64),(.82,.047,-.59),(.86,.043,-.66)],
         [.073,.099,.065,.058,.04,.033,.031,.026,.024,.019,.016,.002])
    curl([(.03,.45,0),(-.105,.22,.035),(-.08,.107,-.31),(.12,.047,-.56),(.23,.043,-.86),
          (.142,.039,-1.06),(-.074,.04,-1.1),(-.192,.05,-.98),(-.19,.052,-.87),
          (-.076,.033,-.832),(-.034,.031,-.916)],
         [.121,.145,.081,.064,.047,.038,.032,.031,.026,.02,.003])
    for i in range(5):
        a=tau*i/5
        l=rng.uniform(.44,.77)
        curl([(0,.31,.01),(.23*cos(a),.11,.23*sin(a)),(.82*l*cos(a-.15),.035,.82*l*sin(a-.15)),
              (l*cos(a+.08),-.01,l*sin(a+.08))],[.086,.083,.035,.004])
    for side in (-1,1):
        curl([(.07,.67,.0),(.27*side,.93,-.02),(.51*side,.94,-.02),(.62*side,1.31,0)],
             [.124,.103,.071,.031])
    curl([(.32,.94,-.07),(.64,.81,-.1),(.89,.83,-.115),(1.03,.94,-.13),
          (1.0,1.039,-.15),(.91,1.047,-.18),(.93,.98,-.19)],
          [.046,.038,.032,.026,.022,.016,.003],5)
    # Bark around a knothole, built into the visible side.
    def knot(t,r,depth):
        return (.078+.085*r*cos(t)+.063*r*sin(t),.485+.187*r*sin(t),-.167-.038*cos(t)**2-depth)
    ring=[knot(i*tau/14,1,.0) for i in range(14)]
    m.sweep(ring,.03,6,'ad6437',closed=True)
    c=m.v(knot(0,0,0),'1d1a17')
    edge=[m.v(knot(i*tau/14,1,.0),'40211a') for i in range(14)]
    for i in range(14): m.face(c,edge[(i+1)%14],edge[i])
    for j,(x,y,z,w,h,d,tile) in enumerate([(-.47,1.28,.14,.67,.38,.50,1),
                (.51,1.35,.11,.61,.36,.48,0),(.01,1.53,-.26,.86,.35,.61,1),
                (.025,1.845,.046,.86,.42,.68,0),(-.1,2.126,.016,.54,.27,.45,0)]):
        clump(leaf,rng,(x,y,z),(w,h,d),tile,.11*j)
    return m,leaf


def petals():
    """Handful of small cupped peach petals dispersed in the lee of a tree."""
    m=Form()
    rng=Random(176)
    for i in range(42):
        a=rng.random()*tau
        r=rng.uniform(.33,1.57)
        x,z=r*cos(a)+.33,.52*r*sin(a)-.34
        c=rng.choice(['ffe9cb','ffb5a7','f18a89','ffd8be'])
        a=rng.random()*tau
        h=rng.uniform(.016,.049)
        p=[m.v((x+h*u*cos(a)-h*v*sin(a),y,z+h*v*cos(a)+h*u*sin(a)),color(c,k))
           for u,v,y,k in [(-1,0,.009,.7),(.2,.55,.012,1),(1,0,.022,1.1),(.26,-.61,.010,.95)]]
        m.face(*p)
    return m


def shrubs():
    m=Form()
    rng=Random(1337)
    for x,y,z,w,h,d,k in [(-.23,.12,0,.39,.30,.36,1),(.18,.20,.09,.42,.33,.40,0),(.04,.12,-.16,.32,.24,.28,2)]:
        clump(m,rng,(x,y,z),(w,h,d),k)
    return m


def blade(m, base, tip, arch, width, tint, twist):
    x,y,z=base
    dx,dy,dz=tip[0]-x,tip[1]-y,tip[2]-z
    ax,az=cos(twist)*width,sin(twist)*width
    a=m.v(base,color(tint,.48))
    b=m.v((x+.38*dx-ax,y+.42*dy+arch,z+.38*dz-az),tint)
    c=m.v((x+.50*dx,y+.5*dy+arch+.014,z+.50*dz),color(tint,1.2))
    d=m.v((x+.38*dx+ax,y+.42*dy+arch,z+.38*dz+az),color(tint,.81))
    e=m.v(tip,color(tint,1.08))
    m.face(a,b,c)
    m.face(a,c,d)
    m.face(b,e,c)
    m.face(c,e,d)


def bamboo():
    m=Form()
    rng=Random(522)
    for j,(x,z,h,bend) in enumerate([(-.18,-.07,.95,-.22),(.09,.13,1.63,.19),(-.11,.20,1.9,-.35),(.21,-.19,1.24,.31)]):
        steps=int(h*3.5)+1
        stem=lambda t:(x+bend*t*t,h*t,z+.09*t)
        m.sweep([stem(i/steps) for i in range(steps+1)],[.035-.016*i/steps for i in range(steps+1)],7,'86a048')
        for k in range(1,steps):
            pp=stem(k/steps)
            r=.043-.016*k/steps
            m.turn(pp,[(-.013,r*.86),(-.007,r),(.009,r,'d8cf71'),(.014,r*.76)],7,'587748')
            if k<steps//2: continue
            sign=1 if (k+j)%2==1 else -1
            base=(pp[0]+.17*sign,pp[1]+.10,pp[2]-.07)
            m.sweep([pp,base],[.014,.008],5,'67804a')
            for n in range(6):
                a=tau*n/6+rng.random()*.45
                tip=(base[0]+.20*sign+.23*cos(a),base[1]+rng.uniform(-.21,.32),base[2]+.32*sin(a))
                blade(m,base,tip,.06,.049,rng.choice(['468145','286049','81b94a','a3c84a','649946']),a+1.55)
    return m


def stone(m,rng,p,size,base,cap=None):
    """Split granite with a slightly tilted upper plane."""
    x,y,z=p
    w,h,d=size
    n=rng.randrange(6,9)
    a0=rng.random()*tau
    dx,dz=rng.uniform(-.31,.31),rng.uniform(-.27,.27)
    shape=[(cos(a0+i*tau/n)*rng.uniform(.83,1.08),sin(a0+i*tau/n)*rng.uniform(.83,1.08)) for i in range(n)]
    rows=[]
    for j,(k,r,g) in enumerate([(-.06,.9,.49),(.25,1,.75),(.76,.79,1),(1,.57,1.19)]):
        row=[]
        for i,(u,v) in enumerate(shape):
            t=r*rng.uniform(.91,1.1)
            tint=cap if j==3 and cap else color(base,g*rng.uniform(.92,1.02))
            row.append(m.v((x+w*(u*t+dx*k),y+h*k*(1+.14*u+.06*v),z+d*(v*t+dz*k)),tint))
        rows.append(row)
    m.skin(rows)


def rockery(small=False):
    rng=Random(4232 if small else 52)
    m=Form()
    if not small:
        stone(m,rng,(-.08,0,.05),(.30,.47,.26),'7a847f','a1aa68')
        stone(m,rng,(.20,0,.10),(.23,.29,.25),'767d78','b8bf88')
        stone(m,rng,(-.18,0,-.16),(.23,.21,.24),'a3aa96','bec5a8')
        stone(m,rng,(.22,0,-.16),(.135,.14,.17),'ada48c')
    else:
        stone(m,rng,(.04,0,0),(.16,.10,.13),'a8a58d')
        stone(m,rng,(-.10,0,-.07),(.09,.06,.09),'d1ba98')
        stone(m,rng,(.16,0,.07),(.068,.063,.071),'8d9678')
    for j in range(3 if small else 7):
        a=tau*j/7+.2
        radius=.16 if small else .32
        x,z=radius*cos(a),radius*sin(a)
        for k in range(6):
            b=a+rng.uniform(-1.3,1.3)
            l=rng.uniform(.05,.16)*(.55 if small else 1)
            blade(m,(x,.002,z),(x+l*cos(b),l*rng.uniform(.59,1.88),z+l*sin(b)),.024,l*.18,
                rng.choice(['789637','b3bb42','557c39','c0cd4b']),b+1.57)
    return m


def meadow():
    m=Form()
    m.face(*[m.v((x,0,z),'ffffff',(x+.5,z+.5)) for x,z in [(-.5,-.5),(-.5,.5),(.5,.5),(.5,-.5)]])
    return m


def spray():
    """Meadow flowers on the unplayable verge."""
    rng=Random(729)
    m=Form()
    for j in range(13):
        x,z=rng.uniform(-.32,.32),rng.uniform(-.25,.25)
        a=tau*rng.random()
        for k in range(4):
            a+=1.57
            l=rng.uniform(.06,.17)
            blade(m,(x,-.01,z),(x+l*cos(a),l*rng.uniform(.65,1.45),z+l*sin(a)),.044,.027,
                rng.choice(['78a438','a9bc41','52813b','c8d851']),a+1.57)
        if j>4: continue
        y=rng.uniform(.115,.23)
        m.sweep([(x,.005,z),(x,y,z)],[.009,.006],4,'648138')
        for k in range(5):
            a+=tau/5
            blade(m,(x,y,z),(x+.072*cos(a),y+.01,z+.072*sin(a)),.008,.033,
                  'fff4d5' if j%3 else 'ff9c71',a+1.57)
        m.turn((x,y,z),[(.009,.027),(.035,.019)],5,'ffb333')
    return m


def verge():
    """A single metre of broken grass fringe, local long direction X."""
    m=Form()
    rng=Random(8831)
    for j in range(35):
        x=j/34-.5+rng.uniform(-.013,.013)
        z=rng.uniform(-.066,.066)+.039*cos(x*8)
        for _ in range(rng.randint(1,3)):
            h=rng.uniform(.055,.15)*(.86+.14*cos(12*x))
            a=rng.uniform(-.2,1.1)
            tip=(x+h*rng.uniform(-.13,.83),h,z+h*sin(a))
            tint=rng.choice(['a4b940','c1c850','bec553','9faf39','96a63e'])
            i=m.v((x-.013,-.004,z),color(tint,.69))
            k=m.v((x+.013,-.004,z),color(tint,.63))
            b=m.v((x+.034,h*.6,z+.012),color(tint,.95))
            t=m.v(tip,color(tint,1.07))
            m.face(i,t,b)
            m.face(i,b,k)
    return m
