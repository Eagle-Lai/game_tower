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

def terrace(k,lv):
    part('Base')
    accent=[red,'#D56D21',celadon][k]
    for y,width,height,tint in [(.036,.716,.072,'#55525A'),(.082,.68,.039,'#B6A88D'),
            (.12,.651,.058,'#857C71'),(.158,.707,.036,ink),(.181,.664,.02,copper),
            (.202,.676,.031,[wine,walnut,tile][k])]:
        box((0,y,0),(width,height,width),tint,b=.27,bevel=.007)
    # Corner lanterns create distinct landmarks visible from the board camera.
    for i in range(4):
        if lv==2:
            wheel([(.214,.066,ink),(.268,.058,brass),(.279,.046,accent),(.336,.04,
                   [amber,flame,aqua][k]),(.351,.052,gold),(.39,0,accent)],8,polar(i*pi/2+pi/4,.372,0))
        a=i*pi/2
        box(polar(a,.33,.111),(.333,.077,.034),ink,a,.18,.006)
        box(polar(a,.349,.112),(.267,.041,.013),accent,a,.15,.003)
        seal(polar(a,.351,.113),.055,accent,polar(a,1,0))
        a+=pi/4
        box(polar(a,.376,.107),(.124,.163,.132),'#C5B899',a,.23,.012)
        box(polar(a,.375,.193),(.141,.055,.14),ink,a,.2,.009)
        box(polar(a,.374,.219),(.123,.02,.125),copper,a,.23,.004)
        wheel([(.226,.055,ink),(.24,.048,brass),(.248,.038,accent),(.255+lv*.018,.028,
               accent if not lv else [amber,amber,aqua][k]),(.265+lv*.018,0,gold)],
               8,polar(a,.375,0),facets=True)
    wheel([(.205,.298,black),(.226,.32,iron),(.24,.319,edge),(.247,.293,ink),
           (.259,.276,accent),(.274,.28,brass),(.285,.266,gold),(.29,.25,ink)],16,facets=True)
    part('YawPivot')

def vermilion(lv):
    m.begin('Tower_Normal'+str(lv),'Vermilion bird')
    terrace(0,lv)
    wheel([(.277,.211,ink),(.307,.229,iron),(.327,.218,brass),(.349,.188,wine)],16,facets=True)
    box((0,.421,-.048),(.321,.178,.352),wine,b=.32,bevel=.024)
    h=.45+.012*lv
    for s in ([-1,1] if lv else [0]):
        x=s*(.084+.005*lv)
        scale=1 if lv else 1.26
        wheel([(y,r*scale,tint) for y,r,tint in [
              (.045,.081,ink),(.163,.082,iron),(.176,.079,edge),(.19,.07,ink),
              (.239,.066,steel),(.246,.072,copper),(.278,.071,gold),(.283,.064,ink),
              (.391,.054,steel),(.403,.064,ink),(.431,.067,copper),(.442,.066,gold),
              (.468,.066,iron),(.478,.056,edge),(.479,.04,black),(.43,.035,coal)]],
              12,(x,h,0),(0,0,1),True)
    for s in [-1,1]:
        x=s*(.145+.024*lv)
        box((x,.439,-.05),(.099,.197,.366),red,b=.29,bevel=.013)
        wheel([(0,.085,ink),(.029,.092,copper),(.04,.081,gold),(.049,.073,wine),
               (.055,.055,ink),(.063,.033,amber)],12,(x+s*.031,.43,-.041),(s,.14,0),True)
        for j in range(lv):
            # Layered upright, recurved plumage over the shoulder.
            d=.148+.025*lv+j*.049
            z=.116-.065*j
            tip=.566+.059*lv-.023*j
            curl([(s*(d-.043),.451,z),(s*d,.525,z-.076),(s*(d+.009),.556,z-.205),
                  (s*(d+.026),tip-.035,z-.294),(s*(d+.043+.031*j),tip+.022*j,z-.34)],
                 [.028,.052,.044,.027,0],[wine,red,'#EB4930',copper,gold],8)
            curl([(s*d,.569,z-.058),(s*(d+.012),.592,z-.185),(s*(d+.027),tip-.014,z-.3)],
                 [.012,.009,0],[gold,brass,cream])
    # Gold-edged carapace with a diamond-shaped sun and split crest.
    box((0,.524,-.05),(.29,.081,.345),ink,b=.27,bevel=.013)
    box((0,.56,-.054),(.267,.032,.315),brass,b=.33,bevel=.007)
    box((0,.578,-.05),(.241,.031,.29),red,b=.31,bevel=.008)
    seal((0,.594,-.017),.106,amber)
    for j in range(lv):
        leaf(pi,[(.095,.59,.054,.018,wine),(.157,.628,.055,.027,red),
             (.2,.685,.027,.014,brass),(.248,.721,0,0,gold)],j*.056)
    if lv==2:
        for s in [-1,1]:
            curl([(s*.065,.56,.091),(s*.117,.607,.002),(s*.114,.625,-.14),
                  (s*.162,.682,-.23),(s*.205,.708,-.205)],
                 [.016,.021,.02,.014,0],[copper,gold,gold,brass,cream],8)
        # Scarlet pinions sweep across the corners, clear of the paired barrels.
        for s in (-1,1):
            for j in range(3):
                leaf(s*(1.55+.33*j),[(.11,.53,.042,.026,wine),(.243,.61,.09,.04,red),
                     (.342,.667,.074,.032,'#FF6024'),(.405,.711,.048,.021,gold),
                     (.46,.795-j*.036,0,0,cream)],-.05)
        wheel([(0,.093,ink),(.04,.108,gold),(.057,.082,wine),(.113,.059,amber),(.151,0,flame)],8,(0,.6,-.026))
    m.emit()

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

def sun(lv):
    m.begin('Tower_Power'+str(lv),'Solar pavilion')
    terrace(1,lv)
    wheel([(.277,.208,ink),(.305,.232,copper),(.317,.229,gold),(.331,.213,wine),
           (.435,.177,red),(.456,.202,umber)],8,facets=True)
    for j in range(8):
        a=j*pi/4
        box(polar(a,.198,.38),(.102,.102,.016),amber,a,.19,.004)
        box(polar(a,.212,.38),(.019,.112,.02),wine,a)
        p=polar(a+pi/8,.216,0)
        wheel([(.287,.039,ink),(.31,.039,gold),(.324,.03,red),(.399,.031,red),
               (.412,.041,brass),(.445,.046,wine)],8,p,facets=True)
    if lv:
        eaves(.395,.32+lv*.019,8,.139)
    else:
        wheel([(.39,.21,wine),(.42,.252,iron),(.44,.253,gold),(.476,.185,tile),(.49,.15,brass)],8,facets=True)
    h=.52
    if lv==2:
        wheel([(.47,.153,ink),(.53,.174,brass),(.598,.142,red),(.63,.171,copper)],8,facets=True)
        eaves(.545,.228,8,.133)
        h=.657
        # Raised solar disk over the second roof and eight rays.
        orbit((0,.724,-.107),(0,.64,1),.259,gold,False)
        for j in range(8):
            a=tau*j/8
            leaf(a,[(.17,.57,.035,.02,wine),(.285,.633,.067,.028,red),
                 (.335,.69,.048,.02,gold),(.389,.769,0,0,flame)])
    r=.132+.011*lv
    wheel([(h+dy,r*w,tint) for dy,w,tint in [(-.052,.86,ink),(0,1.09,tile),(.014,1.1,gold),
          (.028,.96,wine),(.067,.93,red),(.073,1.03,iron),(.09,1.04,copper),(.105,1,gold),
          (.104,.84,ink),(.081,.72,'#E34014'),(.074,.63,amber),(.077,0,flame)]],16,facets=True)
    if not lv:
        m.emit()
        return
    for j in range(4+lv):
        a=tau*j/(4+lv)
        curl([polar(a,.053,h+.078),polar(a+.48,.05,h+.129),
              polar(a+1.01,.037,h+.159+.032*(j%2)),polar(a+1.43,.052,h+.19+.025*(j%2)+.022*lv)],
             [.038,.034,.018,0],['*FF4510','*FF7518','*FFBC26','*FF5B16'],7)
    curl([(0,h+.086,0),(0,h+.143,0),(.025,h+.195,.015),(-.018,h+.253+.018*lv,-.02)],
         [.067,.058,.031,0],[amber,flame,'*FFFFB9',amber],10)
    if lv:
        for j in range(4):
            a=j*pi/2
            wheel([(.288,0,red),(.328,.022,brass),(.341,.032,wine),(.373,.042,'*FF6431'),
                   (.404,.038,amber),(.412,.028,gold),(.461,.01,wine)],8,polar(a,.305,0),facets=True)
    m.emit()

def orbit(center,axis,r,paint,studs):
    t=unit(axis)
    u=unit(cross(t,(0,1,0)))
    v=cross(t,u)
    rings=[];colors=[]
    for j in range(40):
        a=tau*j/40
        ray=add(mul(u,cos(a)),mul(v,sin(a)))
        rings.append([add(center,add(mul(ray,r+dr),mul(t,w))) for dr,w in
                      [(-.011,-.014),(-.011,.014),(.011,.014),(.011,-.014)]])
        colors.extend([ink,gold,paint,brass])
        if studs and j%10==0:
            seal(add(center,mul(ray,r+.006)),.042,aqua,ray)
    faces=[[4*j+q,4*j+(q+1)%4,(4*j+4)%160+(q+1)%4,(4*j+4)%160+q] for j in range(40) for q in range(4)]
    m.paint_stops=colors
    m.solid(sum(rings,[]),faces,7,False)

def moon(lv):
    m.begin('Tower_Retard'+str(lv),'Jade astrolabe')
    terrace(2,lv)
    wheel([(.282,.223,ink),(.305,.245,patina),(.318,.245,gold),(.348,.19,iron),
           (.365,.153,ink),(.379,.149,brass),(.402,.108,patina),(.414,.048,ink)],12,facets=True)
    for j in range(8):
        a=j*pi/4
        y=.404+.019*lv+.043*(j%2)
        leaf(a,[(.102,.304,.049,.012,ink),(.191,.343,.072,.036,patina),
             (.238,y-.051,.058,.031,celadon),(.261,y-.021,.026,.014,brass),
             (.284,y,0,0,cream)])
        if j%2 and lv==2:
            wheel([(.249,.037,ink),(.335,.035,brass),(.362,.032,celadon),(.402,0,aqua)],
                  6,polar(a,.352,0),facets=True)
    center=(0,.572+.033*lv,0)
    if lv==2:
        for j in range(6):
            a=j*pi/3
            leaf(a,[(.11,.36,.069,.023,ink),(.27,.463,.104,.04,celadon),
                 (.336,.585,.082,.043,aqua),(.38,.694,.047,.03,mist),(.423,.788,0,0,aqua)])
        orbit(center,(.16,.33,1),.255,gold,True)
    if lv:orbit(center,(0,1,-.38),.26+.021*lv,gold,True)
    if lv==2:orbit(center,(1,-.38,.13),.209,brass,False)
    wheel([(y*(1+.14*lv),r*(1+.19*lv),tint) for y,r,tint in
           [(-.138,0,patina),(-.045,.096,'#14847D'),(.02,.11,'#22C7BA'),
            (.067,.079,aqua),(.146,0,mist)]],6,center,facets=True)
    if lv==2:
        for j in range(4):
            a=j*pi/2+.24
            p=polar(a,.315,.631+.077*sin(a))
            wheel([(-.066,0,brass),(-.018,.032,celadon),(0,.037,aqua),(.065,0,mist)],5,p,facets=True)
    m.emit()

def build():
    for model in [vermilion,sun,moon]:
        for level in range(3):model(level)
