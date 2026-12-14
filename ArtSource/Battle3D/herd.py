from flock import *
def animal(k,shape,c,muzzle,mark,feature):
    begin('Enemy_'+k,f'{shape}, {feature}; coat {c}, muzzle {muzzle}, trim {mark}')
    pig=shape=='pig'
    bull=shape=='bull'
    wool=shape=='wool'
    cat=shape=='cat'
    rabbit=shape=='rabbit'
    bear=shape=='bear'
    dog=shape=='dog'
    horse=shape=='horse'
    fierce=dog or bear or cat
    part('Body')
    height=.279 if horse else .23 if bull else .181
    width=.149 if horse else .201 if pig or bear or wool else .167
    length=.21 if rabbit else .259
    ball((0,height,-.04),(width,.181 if pig or bear else .155,length),c,9,5)
    if 'saddle' in feature:saddle(height+.142,-.071)
    if 'spot' in feature:
        for i in [-1,0,1]:
            ball((.096*i,height+.112+(i==0)*.023,-.079-i*.06),(.049,.024,.044),mark,6,3)
    if 'stripe' in feature or 'harness' in feature:
        for i in [-1,0,1]:
            for s in (-1,1):
                rod((0,height+.149,-.081+i*.078),(s*width*.94,height+.057,-.104+i*.067),.019,mark,.025,5)
    if 'spike' in feature or 'mane' in feature:
        for j in range(4):
            rod((0,height+.129,.052-j*.068),(0,height+.215,.022-j*.076),.032 if 'spike' in feature else .064,mark,0,5)
    if wool:
        for j in range(3):
            for i in [-1,0,1]:ball((i*.114,height+.101-.021*abs(i),-.162+.122*j),(.097,.089,.092),c if i else c+128,6,3)
    part('Tail',(0,height,-.229))
    if rabbit:ball((0,height+.019,-.243),(.082,.069,.059),muzzle,7,4)
    elif pig:
        for i in range(6):
            a=pi*.34*i
            rod((.039*cos(a),height+.04*sin(a),-.273+.009*i),(.039*cos(a+1.16),height+.04*sin(a+1.16),-.266+.009*i),.012,muzzle,n=5)
    elif bear:
        ball((0,height+.046,-.279),(.058,.046,.048),c,6,4)
    else:
        rod((0,height,-.21),(.063,height+.044,-.299),.05 if dog or horse else .026,c,.031)
        rod((.061,height+.044,-.296),(.123,height+(.122 if cat else -.061),-.387),.048 if dog or horse else .031,mark,.016)
    part('Head',(0,height+.028,.098))
    h=height+(.127 if horse else .08 if bull or rabbit or wool else .057)
    if horse:rod((0,height,.034),(0,h,.18),.103,c,.113,7)
    w=.128 if horse else .161 if cat else .176
    ball((0,h,.143),(w,.158,.165),c,8,5)
    if 'collar' in feature:
        rod((0,h,.016),(0,h,.059),.179,mark,n=10)
        for i in (-1,0,1):
            rod((i*.077,h+.136,.037),(i*.092,h+.211,.022),.032,22,0,5)
    if 'mane' in feature or bear:
        for j in range(8):
            a=tau*j/8
            rod((.127*sin(a),h+.114*cos(a),.106),(.208*sin(a),h+.192*cos(a),.023),.067,mark,0,5)
    if rabbit:
        for s in (-1,1):
            ball((.096*s,h+.196,.094),(.058,.161,.044),c,7,4,(s*.194,1,-.38))
            ball((.098*s,h+.213,.124),(.031,.114,.019),muzzle,6,3,(s*.194,1,-.38))
    elif 'long ears' in feature:
        for s in (-1,1):ball((s*.083,h+.154,.099),(.058,.153,.045),mark,6,4,(s*.356,1,-.291))
    else:
        for s in (-1,1):
            if bear or k=='Pug':
                ball((s*.139,h+.089,.115),(.062,.066,.049),mark,6,4)
                ball((s*.14,h+.096,.139),(.041,.045,.031),muzzle,5,3)
            else:
                p=(s*(.22 if bull else .146),h+(.084 if bull else .196),.107)
                rod((s*.099,h+.074,.163),p,.069,c,0)
                rod((s*.099,h+.103,.196),p,.032,mark,0,5)
            if bull or k=='Goat':horn((s*.098,h+.107,.153),s,23)
            if k=='Ram':
                for i in range(7):
                    a=i*.69
                    b=a+.73
                    rod((s*.151,h+.096+.064*sin(a),.111+.067*cos(a)),(s*.151,h+.096+.064*sin(b),.111+.067*cos(b)),.029,21,n=5)
    if 'crest' in feature or horse:
        for j in range(3):rod(((j-1)*.049,h+.126,.159),((j-1)*.068,h+.202,.088),.045,mark,0)
    if 'helmet' in feature:
        disk(h+.074,.165,.082,3,8,z=.138)
        rod((0,h+.153,.119),(0,h+.176,.195),.046,14,n=6)
    if 'pirate' in feature:
        box((0,h+.142,.12),(.362,.096,.206),16,.12,.58,.019)
        box((0,h+.193,.162),(.08,.011,.077),7,.54,.16)
    if 'triple' in feature:
        for s in (-1,1):
            ball((s*.161,h+.032,.113),(.105,.092,.107),mark,6,4)
            ball((s*.175,h+.077,.193),(.035,.035,.044),12,5,3)
    if 'royal' in feature:crown(h+.141,.125)
    if 'mask' in feature:
        for s in [-1,1]:ball((s*.07,h+.083,.226),(.075,.072,.077),mark,6,4)
    eye(.078,h+.064,.252,.046,12 if ('spike' in feature or cat) else 7,True)
    if fierce:
        for s in [-1,1]:rod((s*.133,h+.119,.208),(s*.028,h+.084,.307),.024,mark,.011,5)
    if pig or bull or horse:
        ball((0,h-.039,.277),(.113,.079,.083),muzzle,8,4)
        for s in [-1,1]:
            ball((s*.045,h-.012,.348),(.016,.017,.013),16,5,3)
            if 'tusk' in feature:
                rod((s*.088,h-.07,.248),(s*.141,h+.024,.314),.038,6,.007,6)
    else:
        tip=.307 if rabbit or cat or k=='Pug' else .364
        rod((0,h-.029,.2),(0,h-.031,tip),.101,muzzle,.046,8)
        ball((0,h-.009,tip),(.039,.03,.021),16,6,4)
        if 'fang' in feature or rabbit:
            for s in (-1,1):
                x=s*(.016 if rabbit else .062)
                rod((x,h-.048,.297),(x,h-.125,.319),.018,6,.004,5)
    # Opposite fore and hind legs share a diagonal stride joint.
    for s in (-1,1):
        part(side(s)+'Leg',(0,height*.85,0))
        for j in (-1,1):
            x=s*j*width*.648;z=.132*j-.034
            rod((x,height*.79,z),(x,.041,z),.055 if horse else .064,c,.042,6)
            box((x,.035,z+.026),(.095,.07,.111),muzzle if fierce or rabbit else 17,b=.53)
    return emit()
def humanoid(k,c,hair,armor,style):
    ape=k=='Monkey'
    begin('Enemy_'+k,'biped / '+style+f' / {c} {hair} {armor}')
    part('Body')
    ball((0,.239,-.023),(.146 if ape else .206,.187,.144),c,8,5)
    disk(.149,.154 if ape else .195,.061,armor,8)
    if 'plate' in style:box((0,.308,.038),(.39,.166,.243),armor,b=.52,bevel=.025)
    if not ape:box((0,.189,.149),(.086,.077,.034),13,b=.34)
    for s in (-1,1):
        part(side(s)+'Leg',(s*.089,.134,0))
        rod((s*.089,.136,0),(s*.096,.062,.021),.071,c,.056)
        box((s*.096,.039,.037),(.144,.078,.164),armor,b=.42,bevel=.02)
        part(side(s)+'Wing',(s*.168,.338,-.008))
        x=s*(.184 if ape else .228)
        rod((s*.142,.322,-.025),(x,.19,.085),.075,c,.059)
        ball((x,.181,.109),(.073,.073,.073),hair if ape else c,6,4)
        if not ape:
            disk(.266,.097,.083,armor,7,x,.018)
            if 'spike' in style:horn((x,.335,.021),s,23)
    part('Head',(0,.333,.04))
    ball((0,.437,.048),(.169,.146,.164),c,9,5)
    if ape:
        for s in (-1,1):
            ball((s*.159,.445,.023),(.092,.083,.05),hair,7,4)
            ball((s*.174,.462,.056),(.056,.05,.024),23,6,4)
        part('Tail',(0,.218,-.122))
        for j in range(7):
            a=j*.54
            rod((.101-.1*cos(a),.217,-.123-.162*sin(a)),(.101-.1*cos(a+.56),.217,-.123-.162*sin(a+.56)),.023,c,n=5)
        part('Head')
    ball((0,.418,.165),(.146,.09,.078),hair if ape else c+128,7,4)
    eye(.073,.48,.171,.044,14 if k=='Zombie' else 7,True)
    if not ape:
        for s in (-1,1):
            rod((s*.115,.522,.142),(s*.032,.498,.221),.026,17,.018,5)
            rod((s*.089,.39,.207),(s*.08,.452,.247),.02,7,0,5)
    if 'chef' in style:
        disk(.543,.122,.084,7,9,z=.038)
        for i in [-1,0,1]:ball((.064*i,.624,.025),(.074,.067,.095),7,6,4)
    elif 'helmet' in style:
        disk(.507,.178,.099,armor,9,z=.041)
        box((0,.578,.06),(.047,.077,.27),hair,b=.2)
    elif style=='undead':
        for s in [-1,1]:ball((s*.038,.57,.055),(.052,.031,.072),103,6,4)
    elif 'bald' not in style:
        for i in range(4):
            rod((0,.537,-.055+.055*i),(.013,.677-.018*abs(i-2),-.133+.056*i),.055,hair,.008,5)
    return emit()

creatures="""Bunny rabbit 31 22 17 spot
DarkBunny rabbit 26 28 20 spot crest
Bull bull 26 28 20 spot
Burro horse 20 30 18 long ears
Cow bull 6 23 25 spot
Donkey horse 28 30 25 long ears spot
Goat lean 6 29 24 crest
Ox bull 21 30 18 spot crest
Ram wool 26 23 20 curly
Sheep wool 31 22 27 spot
Bear bear 19 18 20 mane
BlackWolf dog 25 17 16 mane fang
Cerberus dog 25 17 20 triple spike collar fang
Husky dog 30 7 26 spot mask
Nightmare dog 18 17 21 mane crest spike
PossessedBlackBear bear 16 18 20 spike fang
PossessedWatchdog dog 25 16 19 collar spike fang
Pug dog 21 25 17 mask
Warg dog 26 17 18 mane spot fang
Watchdog dog 18 16 21 collar spot
WhiteWolf dog 6 31 28 spot mane
WinterBear bear 6 27 26 stripe
WinterWarg dog 7 30 25 mane fang
WinterWolfTypeA dog 26 7 30 mask mane
WinterWolfTypeB dog 6 7 25 crest stripe
Wolf dog 26 28 18 spot mane
WolfHound dog 17 26 20 collar crest
BattlePanther cat 25 16 21 saddle stripe
Lion cat 21 22 12 mane
Panther cat 17 25 19 spot
SabretoothTiger cat 7 6 16 stripe fang
Tiger cat 12 6 17 stripe
Horse horse 19 21 26 saddle
Pony horse 20 21 17 crest
BearMounted bear 19 17 21 saddle
BullMounted bull 26 28 61 saddle
BlackBoar pig 25 26 17 tusk crest
Boar pig 19 21 17 tusk spot
Hog pig 21 22 18 tusk spot crest
MinerBoar pig 26 25 61 helmet harness tusk
Pig pig 21 20 19 spot
Piggy pig 23 21 20 spot
PirateBoar pig 19 27 16 pirate harness tusk
Porky pig 29 22 19 spot crest
PossessedBlackBoar pig 16 26 21 spike tusk
RoyalBoar pig 12 22 6 crest royal tusk
Swine pig 20 21 19 spot tusk
WinterBoar pig 7 27 17 crest stripe tusk"""
giants="""Monkey 21 22 20 tuft
Butcher 27 30 17 chef
Cannibal 20 17 23 spike
Dreadnought 26 12 2 plate spike
Juggernaut 27 21 60 plate helmet spike
Maneater 19 18 61 crest
Ogre 27 17 25 bald
Punisher 26 13 3 helmet plate
Troll 12 19 21 bald
WinterOgre 20 7 29 spike crest
Zombie 27 26 25 undead"""
def herd():
    result=[]
    for row in creatures.splitlines():
        k,shape,c,m,mark,features=row.split(' ',5)
        result.append(animal(k,shape,int(c),int(m),int(mark),features))
    for row in giants.splitlines():
        k,c,h,a,features=row.split(' ',4)
        result.append(humanoid(k,int(c),int(h),int(a),features))
    return result
if __name__=='__main__':run(herd(),'Herd')
