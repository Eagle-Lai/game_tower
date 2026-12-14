"""Refined silhouettes and species-specific markings built on the existing rig recipes."""
import mesh_library as m
from math import sin,cos,pi
from towers import curl,wheel,ink,gold,pale,bronze,white
from mesh_library import part,side,add,mul,sub,norm

round_form=m.ball
straight=m.rod
block=m.box
export=m.emit

def name():return m.key.removeprefix('B3D_Enemy_')

def fur(c):
    if not isinstance(c,int):return c
    lookup={16:'~2D2131',17:'~53332E',18:'~915234',19:'~B36638',20:'~CC883F',
            21:'~F0AA51',22:'~FFE19D',23:'~FFF2C4',25:'~493446',26:'~725059',
            27:'~A56952',28:'~D59B74',29:'~EAC397',30:'~F3D8AE',31:'~FFF2D7'}
    if name() in ('Bat','MohawkBat','DreadEye','FlyingDemon','EvilEye'):
        lookup.update({25:'~3F3656',26:'~634765',27:'~BA6470',154:'~926086',153:'~684468'})
    if name() in ('Rat','CaveRat','InfectedRat','RatKing','Porcupine','PossessedRat'):
        lookup.update({26:'~745646',28:'~E5AD7F',21:'~F4907B'})
    if 'Scarab' in name() or name() in ('MossQueen','BugQueen'):
        lookup.update({18:'+844B30',146:'+C08138',49:'+643B85',177:'+B262B1'})
    if 'peristaltic' in m.styleName:
        lookup.update({20:'~CD8736',148:'~E29945',18:'~975232',146:'~B86B35'})
    return lookup.get(c,c)

def ball(p,sz,c,n=7,m_count=4,axis=(0,1,0)):
    extent=max(sz)
    if extent>.123:n,m_count=14,8
    elif extent>.074:n,m_count=10,6
    elif extent>.04:n,m_count=8,5
    else:n,m_count=max(n,6),max(m_count,4)
    if name()=='Chicken' and p[1]>.44:c='#F79518'
    if 'pointed muzzle' in m.styleName and p[2]>.3:c='#361F2D'
    if 'beetle' in m.styleName and p[1]==.248:
        c='*FF9D12'
        p=add(p,(0,.005,.009))
    if m.styleName.startswith('pig,') and p[2]==.277:c='~F79580'
    if 'beetle' in m.styleName and p[1]==.328:sz=(.088,.062,.169)
    if name()=='Chicken' and p[1]==.212:sz=(.196,.178,.218)
    round_form(p,sz,fur(c),n,m_count,axis)

def eye(x,y,z,r=.043,iris=7,glint=False):
    # A dark eye rim, ivory or amber iris, pupil and a separate catch light.
    r*=1.11
    for s in (-1,1):
        p=(x*s,y,z)
        up=(s*.22,.54,.81)
        round_form(p,(r,r*1.05,r*.87),'~341E29',12,7)
        round_form(add(p,mul(up,r*.36)),(r*.84,r*.9,r*.77),
                   '#FFBA30' if iris in (12,22,14) else fur(iris),10,6)
        q=add(p,mul(up,r*.855))
        round_form(q,(r*.51,r*.57,r*.46),'#151124',9,6)
        round_form(add(q,(-r*.138,r*.41,r*.259)),(r*.213,)*3,white,6,4)

def rod(a,b,r,c,q=None,n=6):
    if isinstance(c,list):return straight(a,b,r,c,q,n)
    if q is None:q=r
    if name()=='Chicken' and a[1]==.295:
        return wheel([(0,.039,bronze),(.043,.064,gold),(.081,.051,'#FF952B'),
                      (.098,0,'#F78027')],10,a,sub(b,a),stretch=.63)
    if r>.04 and q<r*.6:
        return wheel([(0,r*.78,fur(c)),(norm(sub(b,a))*.29,r,fur(c)),
                      (norm(sub(b,a)),q,fur(c))],max(7,n),a,sub(b,a))
    straight(a,b,r,fur(c),q,n)

def box(p,sz,c,yaw=0,b=.1,bevel=0):
    if p[1]<.05 and b>.35:
        return round_form(p,(sz[0]*.58,sz[1]*.5,sz[2]*.59),fur(c),8,4)
    block(p,sz,fur(c),yaw,b,bevel)

def details():
    k=name()
    style=m.styleName
    if style.startswith(('crested','wide beak','fan tail')):
        h=.035 if k in ('Goose','Rooster','WildRooster') else 0
        for s in (-1,1):
            part('Head')
            round_form((s*.115,.303+h,.201),(.034,.016,.018),'~FF9169',8,4)
            part(side(s)+'Wing')
            for j in range(3):
                round_form((s*(.202+j*.005),.253-.038*j,-.087+j*.019),
                           (.031,.088-.009*j,.031),'~FFF0BD' if k=='Chicken' else 22,8,4,(s*.06,.45,-1))
        if k=='Chicken':
            part('Body')
            round_form((0,.169,.154),(.114,.099,.063),'~FFF8DF',10,5)
            part('Head')
            round_form((.095,.405,.154),(.052,.031,.047),'~C28033',9,5)
    elif k in ('Mimic','MimicChest'):
        part('Body')
        for j in range(3):
            block((0,.064+.057*j,.169),(.342,.052,.007),
                  ['#633336','#894134','#AB5F33'][j],b=0)
        for s in (-1,1):
            for h in (.075,.175):
                round_form((s*.193,h,.181),(.017,.017,.011),gold,7,4)
        part('Head')
        y=.398 if k=='Mimic' else .239
        for s in (-1,1):
            wheel([(.213,.163,bronze),(.231,.171,gold),(.237,.157,pale),
                   (.239,.14,bronze),(.24,.119,'#552C33'),(.242,.096,'#9D5133'),
                   (.243,.049,gold),(.248,0,bronze)],16,(0,y,0),(s,0,0))
            for a in (.28,.95,1.56,2.2,2.85):
                round_form((s*.184,y+.174*sin(a),.174*cos(a)),(.017,)*3,gold,7,4)
        for a in (.31,.79,1.30,1.83,2.34,2.84):
            start=(-.162,y+.164*sin(a),.164*cos(a))
            straight(start,add(start,(.324,0,0)),.007,'#6B3433',None,6)
        wheel([(.141,.08,bronze),(.163,.088,gold),(.18,.074,pale),(.182,.06,ink),
               (.202,.046,'#D73241' if k=='Mimic' else '#139697'),
               (.216,0,'*FFAA3B' if k=='Mimic' else '*8BFFFF')],8,(0,y,0),(0,.91,.41),True)
    elif k in ('DreadEye','EvilEye'):
        part('Body')
        iris,inner=('#8B2367','*FF5686') if k=='DreadEye' else ('#AD4521','*FFB328')
        wheel([(.052,.073,ink),(.104,.095,ink),(.116,.088,iris),
               (.128,.074,inner),(.132,.049,iris),(.136,.043,ink),(.145,0,ink)],
              16,(0,.219,.075),(0,.56,.83))
        round_form((.028,.325,.174),(.02,)*3,white,8,5)
        for s in (-1,1):
            curl([(s*.011,.337,.139),(s*.086,.355,.11),(s*.155,.369,.05),
                  (s*.19,.407,-.014)],[.017,.03,.021,0],[ink,iris,inner,pale],7)
            part(side(s)+'Wing')
            curl([(s*.091,.188,.064),(s*.31,.268,.125),(s*.34,.266,.055),
                  (s*.462,.294,.004)],[.021,.025,.014,0],[ink,iris,inner,pale],6)
            part('Body')
    elif style.startswith('aerial') and k.endswith('Bat'):
        for s in (-1,1):
            part(side(s)+'Wing')
            curl([(s*.11,.194,.058),(s*.226,.238,.101),(s*.313,.27,.12),
                  (s*.351,.27,.067),(s*.459,.296,.005)],
                 [.024,.022,.018,.012,0],['~442E4D','~613C5E','~A06770','~754059','~F2A576'])
            part('Head')
            round_form((s*.023,.164,.241),(.009,.009,.006),ink,6,3)
            straight((s*.056,.128,.203),(s*.053,.081,.224),.018,6,0,6)
            round_form((s*.042,.297,.119),(.023,.011,.02),'~C08E99',7,4)
    elif style.startswith('pointed'):
        part('Head')
        for s in (-1,1):
            round_form((s*.087,.154,.227),(.059,.045,.047),'~EEB882',9,5)
            curl([(s*.022,.247,.257),(s*.072,.273,.242),(s*.139,.28,.195)],
                 [.009,.019,0],['~432636','~53322E','~A36439'])
            for j in range(2):
                straight((s*.101,.152,.246),(s*.212,.155+j*.022,.232+j*.047),.006,23,0,5)
        part('Body')
        for s in (-1,1):
            round_form((s*.069,.262,-.037),(.033,.023,.052),'~A17351',8,4)
    elif style.startswith('peristaltic'):
        for i in range(1,5):
            part('Segment'+str(i))
            h=[.128,.162,.177,.153,.104][i]
            z=.218-.115*i
            for s in (-1,1):
                round_form((s*h*.89,1.45*h,z),(.031,.029,.03),
                           '+FFB54A' if k in ('Crawler','Larva') else pale,7,4)
                if k in ('Larva','Crawler'):
                    round_form((s*h*.94,.048,z+.012),(.047,.046,.054),'~733B25',8,4)
        if 'Parasite' not in k:
            part('Segment0')
            round_form((0,.086,.293),(.102,.054,.058),'~FFBE56',10,6)
            curl([(-.09,.111,.319),(-.052,.101,.34),(0,.121,.347),
                  (.052,.101,.34),(.09,.111,.319)],[.005,.009,.009,.009,.005],[ink]*5,5)
    elif style.startswith('beetle'):
        part('Body')
        for s in (-1,1):
            for j in range(2):
                round_form((s*.102,.385-j*.012,-.052-.07*j),(.024,.012,.027),pale,7,4)
            part('Head')
            round_form((s*.069,.233,.226),(.065,.067,.062),ink,12,6)
            part(side(s)+'Leg')
            for i in (-1,0,1):
                round_form((s*(.212-.022*i*i),.274,.137*i-.021),(.038,.037,.036),bronze,7,4)
            part('Body')
    elif style.startswith('biped'):
        part('Head')
        if 'helmet' in style:
            wheel([(.59,.174,bronze),(.606,.181,gold),(.618,.159,pale),
                   (.633,.146,'#40526A'),(.669,0,ink)],14,(0,0,.041))
            for s in (-1,1):
                curl([(s*.133,.56,.035),(s*.217,.584,.016),(s*.247,.642,-.033)],
                     [.046,.031,0],[bronze,gold,pale],8)
        if k!='Monkey':
            for s in (-1,1):
                round_form((s*.033,.427,.239),(.019,.011,.009),'~3F2529',6,4)
                part(side(s)+'Wing')
                wheel([(.228,.076,ink),(.24,.084,bronze),(.252,.082,gold),(.258,.08,ink)],
                      9,(s*.22,0,.061))
                part('Head')
    elif '; coat ' in style:
        shape=style.split(',')[0]
        part('Head')
        h={'horse':.406,'bull':.31,'rabbit':.261,'wool':.261}.get(shape,.238)
        for s in (-1,1):
            if shape in ('pig','bull','horse'):
                round_form((s*.113,h+.002,.243),(.041,.025,.024),'~F3A07B',8,4)
            else:
                tip=.307 if shape in ('rabbit','cat') or k=='Pug' else .364
                round_form((s*.043,h-.044,tip-.043),(.055,.041,.046),
                           '~FFDEA6' if shape!='dog' else '~EBC093',9,5)
            if shape in ('dog','cat','lean','bear'):
                for j in range(2):
                    straight((s*.128,h+.014-j*.04,.158),(s*(.202-j*.012),h+.042-j*.072,.103),
                             .042,22 if shape=='lean' else int(style.split('muzzle ')[-1].split(',')[0]),0,7)
            if shape=='cat':
                for i in range(2):
                    straight((s*.081,h-.04,.288),(s*.196,h-.032+i*.037,.321-i*.016),.006,23,0,5)
        if shape in ('horse','bull','lean','wool','rabbit') and 'helmet' not in style:
            for i in (-1,0,1):
                round_form((i*.036,h+.144,.169),(.032,.036,.069),'~F8CB83',8,5,(.16*i,.21,.97))
    m.styleName=style+' / painted'
    return export()

def build(inlays_only=False):
    # Bind the original family generators to the upgraded primitives for this standalone run.
    m.emit=details
    m.ball,m.eye,m.rod,m.box=ball,eye,rod,box
    import herd as recipes
    if inlays_only:
        recipes.chest('Mimic')
        recipes.chest('MimicChest')
        recipes.flyer('DreadEye',18,31)
        recipes.flyer('EvilEye',12,7)
        return
    recipes.bird('Chicken')
    recipes.worm('Larva',20,0)
    recipes.worm('Crawler',18,14)
    recipes.flyer('Bat',26,31)
    recipes.beetle('Scarab',18,12)
    recipes.rat('Rat',26,28)
    recipes.group_one()
    recipes.herd()
