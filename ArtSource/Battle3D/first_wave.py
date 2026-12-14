from mesh_library import *
def horn(a,s=1,col=23):
    x,y,z=a
    rod(a,(x+s*.04,y+.067,z-.013),.036,col,.019,6)
    rod((x+s*.04,y+.067,z-.013),(x+s*.036,y+.112,z-.018),.02,col,0,6)
def crown(y,z):
    disk(y,.081,.038,13,8,z=z)
    for i in range(5):rod((.052*sin(i*tau/5),y+.024,z+.052*cos(i*tau/5)),(.085*sin(i*tau/5),y+.091,z+.085*cos(i*tau/5)),.033,13,0,5)
    ball((0,y+.045,z+.061),(.018,)*3,10,5,3)
def worm(k,c,spike):
    slug=k=='SlugQueen'
    tooth='Parasite' in k
    metal='Mechanical' in k
    begin('Enemy_'+k,f'peristaltic / {c} / {spike} / '+('spiked' if spike else 'speckled'))
    for i in range(5):
        h=[.128,.162,.177,.153,.104][i]
        z=.218-.115*i
        part('Segment'+str(i),(0,h,z))
        ball((0,h,z),(h*1.04,h,.132-i*.008),c if i%2==0 else c+128,9,4)
        if i and spike:
            for x in ([0] if metal else [-.064,.064] if k=='Crawler' else [0,-.071,.071] if i<=2 else [0]):
                y=1.84*h;d=.105 if metal else .08
                rod((x,y,z),(x*1.38,y+d,z-.042),.044,spike,0 if k!='FancyParasite' else .032,5)
                if metal:rod((x,y+.023,z),(x,y+.033,z),.055,3,n=8)
        elif i:
            ball((-.042,h*1.936,z),(.031,.01,.036),22,6,3)
        if i and k in ('Caterpillar','MeatBug'):
            for s in (-1,1):ball((s*h,.049,z),(.046,.048,.045),12,5,3)
        if i==0:
            if tooth:
                ball((0,.121,.315),(.107,.102,.056),0,8)
                for j in range(-2,3):
                    for d in (-1,1):rod((j*.038,.12+.058*d,.355),(j*.038,.12+.012*d,.38),.019,7,0,5)
            else:
                eye(.066,.177,.288,.042,12 if spike else 22,True)
                for s in (-1,1):
                    rod((s*.115,.219,.282),(s*.018,.192,.328),.017,17,.009,5)
                if slug:crown(.242,.218)
            if k=='MeatBug':rod((0,.119,.292),(0,.03,.398),.017,11,.006,5)
    return emit()
def saddle(y,z):
    box((0,y,z),(.294,.068,.25),61,b=.28,bevel=.02)
    box((0,y+.045,z),(.213,.048,.196),18,b=.13)
    for s in [-1,1]:box((s*.169,y-.083,z),(.028,.174,.046),13,b=0)
def beetle(k,c,eyeCol):
    queen=k.endswith('Queen')
    begin('Enemy_'+k,'beetle / '+str(c)+' / '+str(eyeCol))
    part('Body')
    ball((0,.226,-.064),(.197,.158,.246),c,9,5)
    rod((0,.373,-.193),(0,.39,.066),.016,21,n=5)
    for s in [-1,1]:
        ball((s*.084,.328,-.059),(.069,.048,.142),c+128,7,3)
        if queen:
            for i in range(3):
                y=.384-.031*abs(i-1);z=-.162+i*.123
                if k=='MossQueen':rod((s*.094,y-.034,z),(s*.104,y+.05,z),.02,31,n=5)
                ball((s*.111,y+(.052 if k=='MossQueen' else 0),z),(.057,.044,.058),eyeCol,6,3)
    if 'Mounted' in k:saddle(.392,-.07)
    part('Head',(0,.217,.092))
    ball((0,.193,.165),(.144,.108,.13),c,8,4)
    for s in (-1,1):
        ball((s*.066,.248,.239),(.057,.056,.055),eyeCol,7,4)
        ball((s*.067,.29,.26),(.018,)*3,7,5,3)
        horn((s*.076,.251,.161),s,c+128)
        rod((s*.079,.164,.24),(s*.103,.114,.343),.035,22,.013,6)
        rod((s*.103,.114,.343),(s*.041,.117,.369),.016,22,0,5)
        part(side(s)+'Leg',(s*.115,.213,0))
        for i in (-1,0,1):
            p=(s*(.212-.022*i*i),.274,.137*i-.021)
            rod((s*.09,.158,.088*i),p,.029,c,.027,5)
            rod(p,(s*(.292-.022*i*i),.035,.188*i-.021),.032,c+128,.016,5)
            ball((s*(.292-.022*i*i),.035,.188*i-.021),(.041,.035,.041),17,6,4)
    return emit()
def flyer(k,c,accent):
    ghost=k=='Ghost'
    bat=k.endswith('Bat')
    demon=k=='FlyingDemon'
    wasp=k=='Wasp'
    begin('Enemy_'+k,'aerial / '+k+f' / {c} {accent}')
    part('Body')
    ball((0,.152,-.029),(.145,.152,.172),c,8,6)
    if ghost:
        for i in (-1,0,1):rod((i*.069,.17,-.082),(i*.112,.064,-.239+abs(i)*.055),.065,7,0,6)
        for s in (-1,1):ball((s*.148,.132,.026),(.067,.041,.045),7)
        for x in (-.059,.059):ball((x,.212,.088),(.032,.048,.03),0)
        ball((0,.147,.13),(.027,.026,.023),0)
    elif bat or wasp:
        if wasp:
            for i in range(2):rod((0,.15,-.098*i),(0,.15,-.098*i-.034),.153-i*.026,16,n=9)
            rod((0,.15,-.145),(0,.123,-.286),.048,16,0,5)
        part('Head',(0,.163,.077))
        ball((0,.174,.098),(.15,.13,.133),c,8,5)
        eye(.077,.204,.189,.057,accent,True)
        for s in (-1,1):
            if bat:
                rod((s*.109,.218,.048),(s*.2,.383,-.018),.077,c,0)
                rod((s*.11,.235,.09),(s*.166,.34,.026),.043,27,0)
                rod((s*.11,.262,.195),(s*.021,.221,.243),.021,16,.009)
            else:horn((s*.057,.284,.121),s,17)
        if k=='MohawkBat':
            for i in range(3):rod((0,.259,.004+i*.052),(0,.393,-.042+i*.052),.049,12,0,5)
        ball((0,.153,.22),(.053,.038,.024),22)
    else:
        ball((0,.219,.075),(.139,.134,.119),accent,8,5)
        ball((0,.27,.15),(.073,.073,.067),16,6,4)
        ball((.023,.302,.187),(.031,)*3,7,6,4)
        if demon:
            for j in range(-2,3):rod((j*.042,.088,.106),(j*.042,.121,.198),.022,7,0)
            for i in range(7):
                a=tau*i/7
                rod((.12*sin(a),.16,.128*cos(a)),(.235*sin(a),.235,.243*cos(a)),.044,22,0)
    if not (ghost or demon):
        for s in (-1,1):
            part(side(s)+'Wing',(s*.106,.177,-.041))
            if wasp:
                ball((s*.238,.206,-.024),(.087,.193,.027),37,7,4,(s,.21,-.37))
                ball((s*.212,.174,-.135),(.048,.12,.021),36,7,3,(s,.12,-.95))
                continue
            p=(s*.087,.161,-.041)
            outer=[(.116,.17,.061),(.313,.256,.124),(.34,.254,.055),(.456,.283,.004),(.362,.246,-.076),(.401,.239,-.196),(.262,.193,-.16),(.217,.219,-.228),(.134,.163,-.14)]
            for j in range(len(outer)-1):
                a,b=[(s*x,y,z) for x,y,z in outer[j:j+2]]
                tri=[p,a,b] if s<0 else [p,b,a]
                # Convex solid wing panels, double-sided by thickness.
                if cross(sub(tri[1],p),sub(tri[2],p))[1]<0:tri.reverse()
                stack([tri,[add(v,(0,.012,0)) for v in tri]],c+128 if j%2==0 else c,False)
                if j%2:rod(add(p,(0,.011,0)),add(a,(0,.011,0)),.019,16,.006,5)
    return emit()

def rat(k,c,fur):
    begin('Enemy_'+k,f'pointed muzzle / {c} {fur}')
    part('Body')
    ball((0,.154,-.065),(.154,.138,.187),c,9,5)
    for i in range(-1,2):
        rod((i*.065,.239,-.098),(i*.081,.269,-.241),.053,fur,0,5)
    if k=='Porcupine':
        for j in range(3):
            for i in range(-2,3):rod((i*.048,.234,-.07*j),(i*.093,.363-.015*i*i,-.168-.082*j),.052,23 if (i+j)%2 else 17,0,5)
    if k in ('PossessedRat','InfectedRat'):
        for i in range(4):rod((0,.211,-.061*i),(0,.345,-.062*i-.057),.063,14 if k=='PossessedRat' else 42,0,6)
    part('Head',(0,.154,.081))
    ball((0,.175,.131),(.143,.132,.149),c,8,4)
    rod((0,.139,.166),(0,.118,.324),.101,fur,.032,7)
    ball((0,.121,.315),(.039,.032,.031),16,6,3)
    eye(.083,.22,.218,.042,12 if k!='CaveRat' else 10,True)
    if k=='RatKing':crown(.299,.128)
    for s in (-1,1):
        ball((s*.125,.266,.081),(.068,.086,.041),c,6,4)
        ball((s*.125,.282,.1),(.044,.059,.03),21,6,3)
        rod((s*.037,.103,.293),(s*.039,.072,.296),.015,7,.009,5)
        part(side(s)+'Leg',(s*.102,.083,0))
        for z in (-.123,.133):
            ball((s*.097,.073,z),(.053,.073,.064),fur,6,4)
            box((s*.099,.018,z+.035),(.064,.036,.089),28,b=.47)
    part('Tail',(0,.14,-.192))
    path=[(0,.14,-.176),(.01,.115,-.262),(.067,.12,-.347),(.148,.147,-.387),(.179,.184,-.342)]
    for i in range(4):rod(path[i],path[i+1],.023-.003*i,21+i%2,.02-i*.003,5)
    return emit()
def revised_meter():
    begin('Meter','positive Z arrow with raised inlay, 1 metre overall')
    part('Plate')
    box((0,-.503,0),(1,.994,1),3,b=0)
    box((0,-.015,0),(.07,.024,.64),35,b=0)
    for s in (-1,1):box((s*.092,-.013,.27),(.06,.026,.31),13,-s*.77,b=0)
    info,data=emit()
    write('Board/B3D_Meter/v002/Geometry.ma',data)
    write('Meter2.json',json.dumps([info],indent=2))
if __name__=='__main__':
    revised_meter()
    run([worm('Larva',20,0),worm('Crawler',18,14),flyer('Bat',26,31),beetle('Scarab',18,12),rat('Rat',26,28)]+[tower(t,n) for t in ['Normal','Power','Retard'] for n in range(3) if n or t!='Normal'],'First')
