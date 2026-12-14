from first_wave import *
def chest(k):
    mimic=k=='Mimic'
    begin('Enemy_'+k,'toothed open chest' if mimic else 'latched treasure')
    part('Body')
    box((0,.121,0),(.476,.242,.337),19,b=.14,bevel=.014)
    for j in [0,.205]:
        box((0,j+.018,0),(.502,.036,.366),61,b=.1)
    for s in (-1,1):
        box((.193*s,.141,0),(.047,.278,.358),3,b=0)
        box((s*.19,.224,.186),(.021,.022,.014),13,b=0)
    if mimic:
        ball((0,.295,.015),(.228,.107,.166),16,8)
        ball((0,.264,.17),(.093,.048,.185),10,9,5,axis=(0,-.55,1))
        for j in range(-3,4):
            for d in (-1,1):rod((j*.057,.321+d*.089,.152),(j*.057,.321+d*.014,.173),.026,7,0,6)
    else:
        box((0,.187,.192),(.104,.095,.044),13,b=.12)
        box((0,.19,.218),(.038,.044,.023),17,b=0)
    part('Head',(0,.223,-.158))
    y=.398 if mimic else .239
    rod((-.232,y,0),(.232,y,0),.167,[20,61,21],n=12)
    for s in (-1,1):rod((s*.163,y,0),(s*.208,y,0),.175,3,n=12)
    return emit()
def lizard(k):
    begin('Enemy_'+k,'sapphire dorsal crystals')
    part('Body')
    ball((0,.118,0),(.132,.113,.238),12,8,4)
    for i in range(-2,3):
        rod((0,.176,.078*i),(0,.32-.026*abs(i),.078*i-.059),.047,13,0,4)
    part('Head',(0,.125,.129))
    box((0,.144,.207),(.245,.167,.249),12,b=.59,bevel=.025)
    eye(.085,.204,.254,.038)
    part('Tail',(0,.12,-.141))
    rod((0,.127,-.172),(.134,.069,-.444),.075,12,.006,6)
    for s in (-1,1):
        part(side(s)+'Leg',(s*.121,.096,0))
        for j in (-1,1):
            rod((s*.086,.116,.094*j),(s*.195,.046,.161*j),.051,20,.022)
            box((s*.195,.02,.168*j),(.083,.04,.062),13,b=.36)
    return emit()
def scorpion(k,c):
    begin('Enemy_'+k,'armored pincers / '+str(c))
    part('Body')
    for j in range(3):ball((0,.126,.118-j*.114),(.141-j*.012,.113,.118),c if j%2==0 else c+128,7,4)
    eye(.065,.19,.167,.04,13)
    for s in [-1,1]:
        part(side(s)+'Leg',(s*.115,.105,0))
        for j in (-1,0,1):
            rod((s*.081,.137,.098*j),(s*.183,.031,.128*j),.034,c,.016,5)
            ball((s*.183,.031,.128*j),(.026,.031,.026),17,5,4)
        part(side(s)+'Wing',(s*.101,.123,.119))
        rod((s*.101,.123,.119),(s*.224,.144,.217),.041,c,n=6)
        ball((s*.219,.15,.23),(.087,.073,.092),c+128,6,4)
        for t in (1,-1):rod((s*.216+t*.039,.156,.259),(s*.216+t*.013,.158,.361),.045,c,0)
    part('Tail',(0,.129,-.092))
    for j in range(5):ball((0,.137+j*.071,-.154-.132*sin(pi*j/5)),(.069,.076,.067),c if j%2 else c+128,6,3)
    rod((0,.431,-.234),(0,.375,-.067),.055,23,0)
    return emit()
def group_one():
    data=[]
    for k,c,w,h in [('AdvancedHen',30,27,21),('Chick',13,20,20),('Drake',19,21,41),('Duck',7,31,11),('ForestTurkey',20,12,22),('Gobbler',19,21,12),('Goose',31,7,20),('Hen',6,23,12),('Rooster',30,19,10),('Turkey',21,23,22),('WildRooster',21,6,11)]:
        data.append(bird(k,c,w,h))
    for k,c,a in [('DreadEye',18,31),('EvilEye',12,7),('MohawkBat',25,31),('Ghost',7,0),('FlyingDemon',27,31),('Wasp',12,13)]:
        data.append(flyer(k,c,a))
    for k,c,s in [('SlugQueen',27,0),('MeatBug',19,0),('Caterpillar',20,0),('CaveCaterpillar',18,22),('FancyParasite',13,14),('GreenParasite',81,23),('IceParasite',18,36),('MechanicalParasiteTypeA',12,3),('MechanicalParasiteTypeB',2,21),('MosquitoParasite',26,0),('VolcanoParasite',20,17)]:
        data.append(worm(k,c,s))
    for k,c,a in [('BugQueen',20,12),('MossQueen',81,30),('PurpleScarab',49,22),('ScarabMounted',19,11)]:
        data.append(beetle(k,c,a))
    for k,c,f in [('CaveRat',6,26),('InfectedRat',25,80),('Porcupine',27,17),('PossessedRat',17,19),('RatKing',26,21)]:
        data.append(rat(k,c,f))
    data.extend([lizard('CrystalLizard'),scorpion('RedScorpion',10),scorpion('BlueScorpion',33),chest('Mimic'),chest('MimicChest')])
    return data
if __name__=='__main__':run(group_one(),'Flock')
