"""Vermilion bird, solar pavilion and jade astrolabe. Forward is local Z."""
from study import (m,part,polar,add,mul,unit,cross,pi,tau,sin,cos,box,ball,wheel,curl,
                   roof,iron,steel,edge,copper,brass,patina,black,umber,walnut,coal)
from towers import leaf

red='#C52F20'
wine='#771E23'
ink='#17283B'
gold='+F8C571'
cream='+FFE39D'
amber='*FFA533'
flame='*FFF3AB'
celadon='#258D85'
aqua='*62ECD9'
mist='*D4FFEA'
tile='#254757'

def seal(p,r,color,axis=(0,1,0)):
    wheel([(0,r,ink),(.012,r,gold),(.017,.78*r,brass),(.018,.68*r,ink),
           (.021,.51*r,color),(.039,0,cream)],4,p,axis,True)

def eaves(y,r,n,high):
    roof(y,r,n,high)
    for j in range(n):
        a=tau*(j+.5)/n
        curl([polar(a,r*.32,y+high),polar(a,r*.5,y+high*.63),
              polar(a,r*.74,y+.066),polar(a,r*.966,y+.052)],
             [.006,.009,.009,.011],[tile,'#537784','#578A88',brass],5)
        # Golden silhouette following the concave eave.
        curl([polar(a+q*tau/n,r*w,y+h) for q,w,h in
              [(-.5,1.112,.077),(-.167,.971,.037),(.167,.971,.037),(.5,1.112,.077)]],
              [.008,.008,.008,.008],[brass,gold,copper,brass],5)

def orbit(center,axis,r,paint,studs):
    t=unit(axis)
    u=unit(cross(t,(0,1,0)))
    v=cross(t,u)
    rings=[];colors=[]
    for j in range(40):
        a=tau*j/40
        ray=add(mul(u,cos(a)),mul(v,sin(a)))
        rings.append([add(center,add(mul(ray,r+dr),mul(t,w))) for dr,w in
                      [(-.022,-.021),(-.022,.021),(.022,.021),(.022,-.021)]])
        colors.extend([ink,gold,paint,brass])
        if studs and j%10==0:
            seal(add(center,mul(ray,r+.006)),.042,aqua,ray)
    faces=[[4*j+q,4*j+(q+1)%4,(4*j+4)%160+(q+1)%4,(4*j+4)%160+q] for j in range(40) for q in range(4)]
    m.paint_stops=colors
    m.solid(sum(rings,[]),faces,7,False)


scarlet='#E73420'
orange='*FF6116'
lapis='#15457C'
frost='#26B8E5'
snow='*DAFFFF'

def dais(k,lv):
    part('Base')
    dark=[wine,'#783119',lapis][k]
    light=[scarlet,amber,aqua][k]
    if lv==0:
        wheel([(0,.255,ink),(.035,.297,steel),(.068,.297,'#B3A58F'),(.087,.268,ink),
               (.097,.267,copper),(.14,.25,dark),(.159,.269,brass),(.181,.251,iron),
               (.192,.186,ink)],12,facets=True)
        for j in range(6):
            a=j*pi/3
            seal(polar(a,.253,.123),.038,light,polar(a,1,0))
    elif lv==1:
        for y,w,h,col in [(.038,.669,.076,steel),(.086,.633,.041,brass),(.143,.588,.088,dark),
                          (.201,.668,.05,ink),(.237,.656,.025,gold),(.261,.613,.026,dark)]:
            box((0,y,0),(w,h,w),col,b=.23,bevel=.008)
        for j in range(4):
            a=j*pi/2
            box(polar(a,.293,.143),(.29,.048,.025),ink,a)
            seal(polar(a,.305,.14),.055,light,polar(a,1,0))
            wheel([(.088,.064,ink),(.206,.055,copper),(.269,.065,gold),(.297,.048,light),
                   (.31,0,cream)],8,polar(a+pi/4,.342,0),facets=True)
    else:
        wheel([(0,.378,ink),(.045,.449,steel),(.079,.449,gold),(.096,.407,copper),
               (.181,.389,dark),(.217,.428,gold),(.254,.428,ink),(.273,.384,brass),
               (.297,.351,dark),(.316,.297,ink)],8,facets=True)
        for j in range(8):
            a=j*pi/4
            box(polar(a,.368,.143),(.219,.071,.024),ink,a,.24,.006)
            box(polar(a,.382,.143),(.148,.033,.014),light,a,.2,.004)
            a+=pi/8
            wheel([(.049,.059,copper),(.109,.055,gold),(.19,.043,dark),(.26,.061,brass),
                   (.302,.057,gold),(.341,.043,light),(.368,0,cream)],6,polar(a,.396,0),facets=True)
    # Inlaid stepped turntable and fine line inside the stone lip.
    y=[.188,.268,.31][lv]
    r=[.23,.287,.362][lv]
    wheel([(y-.009,r,ink),(y+.004,r,brass),(y+.011,r-.012,gold),
           (y+.013,r-.026,ink),(y+.014,r-.053,dark)],16,facets=True)
    if lv:
        for j in range(8):
            a=j*pi/4
            box(polar(a,r-.045,y+.018),(.064,.013,.024),gold,a,.35,.002)
    part('YawPivot')

def vermilion(lv):
    m.begin('Tower_Normal'+str(lv),['Red finch','Twin drummers','Vermilion phoenix'][lv])
    dais(0,lv)
    y=[.183,.26,.304][lv]
    wheel([(y,.182,ink),(y+.035,.203,brass),(y+.105,.166,wine),(y+.143,.181,red)],12,facets=True)
    h=[.357,.509,.585][lv]
    if lv==0:
        wheel([(.26,.17,ink),(.348,.196,red),(.416,.176,scarlet),(.461,.111,red),
               (.468,.103,brass),(.489,.069,wine),(.51,0,amber)],12)
    else:
        box((0,h-.065,-.034),(.462,.225,.327),wine,b=.32,bevel=.025)
        for s in (-1,1):
            x=s*.175
            box((x,h+.01,-.032),(.194,.219,.378),ink,b=.27,bevel=.021)
            box((x,h+.109,-.052),(.2,.068,.337),red,b=.34,bevel=.017)
            box((x,h+.14,-.051),(.138,.024,.254),gold,b=.4,bevel=.006)
            wheel([(0,.112,ink),(.025,.114,brass),(.04,.087,wine),(.061,.067,scarlet),
                   (.072,.041,amber)],10,(s*.257,h,-.048),(s,0,0),True)
            if lv==1:
                leaf(s*2.39,[(.092,.557,.071,.025,wine),(.237,.641,.089,.036,scarlet),
                    (.314,.696,.063,.029,red),(.372,.752,.032,.018,gold),(.412,.798,0,0,cream)])
        seal((0,h+.053,.049),.085,amber)
    if lv==0:
        seal((0,.499,0),.074,red)
        for s in (-1,1):
            wheel([(0,.081,ink),(.017,.082,copper),(.024,.068,gold),(.029,.05,wine),
                   (.035,.035,amber)],10,(s*.174,.35,0),(s,0,0),True)
            curl([(s*.067,.402,.154),(s*.108,.432,.051),(s*.095,.431,-.077),
                  (s*.034,.395,-.172)],[.008,.013,.012,0],[brass,gold,copper,brass])
    else:
        for s in (-1,1):
            box((s*.175,h+.154,-.051),(.112,.014,.213),wine,b=.32,bevel=.004)
            seal((s*.175,h+.163,-.051),.052,amber)
            for i in (-1,1):
                box((s*.175,h+.163,-.051+i*.077),(.082,.011,.016),gold,b=.25)
    for s in ([0] if not lv else [-1,1]):
        scale=[.87,1,1.12][lv]
        wheel([(d,r*scale,col) for d,r,col in [(.076,.097,ink),(.173,.095,iron),
               (.199,.102,copper),(.223,.101,gold),(.236,.084,ink),(.327,.079,steel),
               (.345,.098,brass),(.39,.098,gold),(.406,.088,iron),(.411,.061,black),
               (.354,.053,coal)]],12,(s*.137,h,0),(0,0,1),True)
    if lv==2:
        # Golden bird mask, swept paired wings and three raised tail plumes.
        for s in (-1,1):
            for j in range(4):
                a=s*(1.16+j*.359)
                leaf(a,[(.086,.576,.051,.035,wine),(.267,.704,.097,.056,red),
                     (.357,.759+.029*j,.087,.044,scarlet),(.421,.8+.037*j,.044,.03,gold),
                     (.483,.848+.052*j,0,0,cream)])
            curl([(s*.059,.758,.09),(s*.187,.799,.121),(s*.295,.829,.111),(s*.398,.887,.148)],
                 [.037,.04,.021,0],[copper,gold,cream,gold],8)
        for j in (-1,0,1):
            leaf(pi+j*.38,[(.064,.697,.065,.035,red),(.197,.819,.071,.051,scarlet),
                 (.27,.927-.061*abs(j),.042,.022,gold),(.329,1.043-.086*abs(j),0,0,flame)])
        ball((0,.761,.032),(.133,.118,.145),scarlet,14,9)
        for s in (-1,1):
            ball((s*.083,.798,.129),(.042,.035,.041),ink,8,5)
            ball((s*.086,.799,.149),(.024,.022,.03),flame,8,5)
        wheel([(0,.094,copper),(.043,.079,gold),(.162,0,cream)],5,(0,.771,.138),(0,-.32,1),True)
        seal((0,.866,.06),.068,amber)
        for s in (-1,1):
            for j in range(3):
                a=s*(1.16+j*.359)
                curl([polar(a,.169,.702),polar(a,.28,.768+j*.025),
                      polar(a,.382,.817+.035*j),polar(a,.454,.84+.048*j)],
                     [.009,.014,.01,0],[copper,gold,cream,amber],6)
    m.emit()

def sun(lv):
    m.begin('Tower_Power'+str(lv),['Coal brazier','Vermilion gate','Solar coronation'][lv])
    dais(1,lv)
    if lv==0:
        wheel([(.172,.117,ink),(.217,.149,copper),(.254,.192,red),(.297,.219,brass),
               (.316,.224,gold),(.314,.177,ink),(.293,.15,orange),(.314,0,flame)],12,facets=True)
        for j in range(6):
            a=tau*j/6
            leaf(a,[(.119,.229,.042,.024,wine),(.205,.277,.057,.022,red),(.241,.372,0,0,gold)])
        curl([(0,.299,0),(0,.372,0),(.032,.433,0),(-.02,.512,0)],
             [.119,.089,.051,0],[orange,amber,flame,orange],9)
    elif lv==1:
        wheel([(.254,.223,ink),(.29,.258,copper),(.302,.254,gold),(.333,.193,wine),
               (.512,.186,amber),(.54,.229,red)],8,facets=True)
        for j in range(8):
            a=j*pi/4
            wheel([(.282,.036,ink),(.329,.042,gold),(.359,.031,red),(.487,.032,red),
                   (.51,.045,gold),(.542,.052,wine)],8,polar(a+pi/8,.225,0),facets=True)
            box(polar(a,.191,.422),(.028,.168,.025),wine,a)
        eaves(.492,.35,4,.183)
        for j in range(4):
            a=j*pi/2
            wheel([(.391,0,red),(.426,.024,gold),(.441,.035,wine),(.477,.046,red),
                   (.511,.037,amber),(.526,.026,gold),(.58,.011,wine)],8,polar(a,.333,0),facets=True)
            seal(polar(a,.194,.613),.058,red,(sin(a)*.5,1,cos(a)*.5))
        wheel([(.633,.122,ink),(.692,.127,brass),(.713,.115,red),(.735,.116,gold),
               (.749,.093,orange),(.803,.068,amber),(.861,0,flame)],10,facets=True)
    else:
        wheel([(.294,.257,wine),(.374,.303,red),(.423,.349,ink),(.449,.356,brass),
               (.467,.338,gold),(.47,.279,red),(.429,.206,orange)],12,facets=True)
        for j in range(12):
            a=tau*j/12
            leaf(a,[(.153,.325,.059,.028,wine),(.331,.428,.096,.043,scarlet),
                 (.396,.515,.066,.032,orange),(.431,.56,.05,.024,gold),
                 (.468,.643+.138*(j%2),0,0,cream)])
        orbit((0,.725,-.075),(0,.68,1),.333,gold,False)
        for j in range(8):
            a=tau*j/8
            v=(sin(a),.827*cos(a),-.562*cos(a))
            wheel([(-.023,.031,red),(0,.044,brass),(.027,.031,amber),(.083,0,flame)],
                  5,add((0,.725,-.075),mul(v,.34)),v,True)
        orbit((0,.725,-.075),(0,.68,1),.288,red,False)
        # Separate floating sun and flame corona remain legible as the pavilion turns.
        wheel([(-.222,0,red),(-.166,.149,orange),(-.079,.209,orange),(0,.223,amber),
               (.095,.201,'*FFCB40'),(.173,.141,flame),(.213,.071,'*FFFBD1'),(.225,0,flame)],
              20,(0,.745,0))
        for j in range(8):
            a=tau*j/8
            curl([polar(a,.158,.68),polar(a+.29,.242,.755),polar(a+.53,.237,.883),
                  polar(a+.81,.196,1.017-.087*(j%2))],[.064,.045,.025,0],[red,orange,amber,flame],8)
    m.emit()

def crystal(p,r,h,axis=(0,1,0),bright=False):
    wheel([(-h,0,lapis),(-h*.33,r*.91,'#12629E'),(.07*h,r,frost),
           (.41*h,r*.83,'*95FFFF' if bright else aqua),(h,0,snow)],6,p,axis,True)

def moon(lv):
    m.begin('Tower_Retard'+str(lv),['Dewdrop','Jade compass','Crown of winter'][lv])
    dais(2,lv)
    y=[.183,.262,.31][lv]
    wheel([(y,.135,ink),(y+.028,.194,patina),(y+.064,.196,gold),(y+.094,.139,lapis),
           (y+.108,.094,aqua)],10,facets=True)
    for j in range(5 if not lv else 8):
        a=tau*j/(5 if not lv else 8)
        leaf(a,[(.061,y,.038,.016,lapis),(.154,y+.063,.07,.029,celadon),
             (.202,y+.107,.044,.025,frost),(.238,y+.147,0,0,cream)])
    if not lv:
        crystal((0,.405,0),.109,.158)
        wheel([(.318,.088,ink),(.332,.099,gold),(.343,.087,patina)],8,facets=True)
    if lv==1:
        orbit((0,.563,0),(0,1,-.38),.338,gold,True)
        for j in range(3):
            a=tau*j/3
            crystal(polar(a,.162,.555),.092,.207,(sin(a)*.38,1,cos(a)*.38))
        crystal((0,.602,0),.112,.244)
    if lv==2:
        for j in range(6):
            a=tau*j/6
            d=polar(a,.68,1)
            crystal(polar(a,.316,.603),.101,.269,d,True)
            for s in (-1,1):
                crystal(polar(a+s*.246,.349,.66),.044,.129,polar(a+s*1.03,1,.75),True)
            leaf(a+pi/6,[(.081,.358,.038,.019,ink),(.273,.489,.097,.042,lapis),
                  (.375,.534,.069,.032,frost),(.451,.631,0,0,snow)])
        orbit((0,.715,0),(0,.99,.14),.245,gold,False)
        crystal((0,.778,0),.171,.341,bright=True)
        for j in range(6):
            a=tau*j/6
            seal(polar(a,.238,.72-.034*cos(a)),.05,lapis)
    m.emit()

def build():
    for model in [vermilion,sun,moon]:
        for level in range(3):model(level)
