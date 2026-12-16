using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using C = UnityEngine.Color;

namespace FTProject.EditorTools
{
    // Grades II and III use their own silhouettes. Grade I still uses the original
    // six builders. Emission sockets describe the artwork, never extra damage events.
    internal sealed partial class CourtyardTowerArt
    {
        bool Crown => rank == 2;
        readonly List<V> sockets = new List<V>();
        readonly List<V> wheels = new List<V>();

        // The palette supplies pigment only. BattleSurface reads the vertex alpha as
        // material finish, so a purple band can stay metallic and a gem can still glow.
        C enamel, lacquer, recess, burnish, edging, jewelTone, gleam;

        void SetGradeColors()
        {
            var tones=TowerGradePalette.For(rank+1);
            C Paint(C tint,float finish)
            {
                tint.a=finish;
                return tint;
            }
            enamel=Paint(tones.Body, Crown ? .562f : .443f);
            lacquer=Paint(tones.Lacquer,.435f);
            recess=Paint(tones.Inset,.235f);
            burnish=Paint(tones.Metal,.52f);
            edging=Paint(tones.Trim,Crown ? .565f : .466f);
            jewelTone=Paint(tones.Jewel,.78f);
            gleam=Paint(tones.Light,.86f);
        }

        void UpperGrade(int type)
        {
            mesh = foot;
            // Short gilt drum on the second grade, taller flared pavilion on the third.
            float lift = Crown ? .137f : .073f;
            var collar = Y*(deck+.06f);
            Tube(collar,collar+Y*lift,.248f,lacquer,8,Crown?1.39f:1.14f);
            if (Crown)
            {
                Disc(collar+Y*.045f,.29f,.024f,edging,8);
                for(int i=0;i<8;i++)
                {
                    V d=Rad((i+.5f)*PI*.25f);
                    V a=collar+d*.205f;
                    mesh.Plume(a,a+d*.17f+Y*.11f,a+d*.255f+Y*.172f,Y,.116f,lacquer,enamel,edging);
                }
            }
            deck += lift;
            Disc(Y*(deck+.055f),Crown?.356f:.299f,.044f,enamel,8);
            Disc(Y*(deck+.079f),Crown?.319f:.282f,.042f,recess,8);
            mesh = head;
            switch(type)
            {
                case 1: Kingfisher(); break;
                case 2: Phoenix(); break;
                case 3: Lotus(); break;
                case 4: Orrery(); break;
                case 5: DragonCourt(); break;
                case 6: Bell(); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(type));
            }
            muzzle=sockets[0];
        }

        // Use one shared rotor mesh and keep the socket locations on the yaw pivot,
        // independent from the recoil of the decorative geometry.
        void Mount(Transform yaw, Mesh motion)
        {
            Transform Child(string name)
            {
                var t=yaw.Find(name);
                if(t) return t;
                t=new GameObject(name).transform;
                t.SetParent(yaw,false);
                return t;
            }
            for(int i=1;i<sockets.Count;i++)
                Child("FxOrigin"+(i+1)).localPosition=sockets[i];
            for(int i=1;i<wheels.Count;i++)
            {
                var node=Child("Mechanism"+(i+1));
                node.localPosition=wheels[i];
                var filter=node.GetComponent<MeshFilter>();
                if(!filter) filter=node.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh=motion;
                var renderer=node.GetComponent<MeshRenderer>();
                if(!renderer) renderer=node.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=yaw.GetComponent<MeshRenderer>().sharedMaterial;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
        }

        void Kingfisher()
        {
            // A low, wide pair under swept wings becomes a triangular cluster framed
            // by an upright fan of peacock eyes. Broad color blocks survive HUD scale.
            V p=Y*(deck+.267f);
            Sphere(p-Z*.069f,P(.338f,.24f,.251f),enamel,16);
            Sphere(p+P(0,.023f,.039f),P(.318f,.202f,.23f),lacquer);
            foreach(int s in Both)
            {
                V mount=p+P(s*(Crown?.184f:.206f),Crown?-.044f:.007f,.035f);
                wheels.Add(mount);
                V shoulder=p+P(.26f*s,.016f,-.084f);
                Tube(shoulder,shoulder+X*(.121f*s),.157f,edging,10);
                Gem(shoulder+X*(.131f*s),P(.078f,.132f,.122f),blue,ice);
                if(!Crown)
                {
                    for(int j=0;j<3;j++)
                    {
                        V a=shoulder+P(.042f*s,.083f-j*.049f,.059f);
                        V end=p+P(s*(.578f-.035f*j),.285f-j*.101f,-.213f-.064f*j);
                        mesh.Plume(a,a+P(.162f*s,.16f,-.017f),end,P(s*.4f,1,.5f),.108f,enamel,j==1?ice:jewelTone,edging);
                    }
                    Eye(p+P(s*.096f,.202f,.095f),P(s*.38f,.36f,.85f).normalized,.063f,ice);
                    mesh.Plume(p+P(s*.021f,.218f,.151f),p+P(s*.143f,.403f,-.019f),
                        p+P(s*.253f,.357f,-.28f),Y+Z,.106f,lacquer,gleam,edging);
                }
            }
            if(Crown)
            {
                wheels.Add(p+P(0,.232f,.036f));
                for(int j=-3;j<=3;j++)
                {
                    float angle=j*.376f;
                    V d=X*Sin(angle)+Y*Cos(angle);
                    V a=p+P(0,.055f,-.12f)+d*.09f;
                    V b=p+P(0,.074f,-.273f)+d*.613f;
                    mesh.Plume(a,(a+b)*.5f+Z*.072f,b,Z+Y*.46f,.133f,Abs(j)%2==0?enamel:lacquer,gleam,edging);
                    V eye=V.Lerp(a,b,.74f)+Z*.081f;
                    Sphere(eye,P(.069f,.073f,.028f),enamel,8);
                    Sphere(eye+Z*.018f,P(.05f,.056f,.028f),tile,8);
                    Bead(eye+Z*.041f,.03f,ice);
                }
                Gem(p+P(0,.095f,.242f),P(.072f,.077f,.051f),gold,ice);
            }
            else
            {
                mesh.Plume(p+P(0,.193f,.081f),p+P(0,.498f,.023f),p+P(0,.374f,-.291f),Z+Y,.087f,lacquer,jewelTone,edging);
                Gem(p+P(0,.227f,.148f),P(.061f,.083f,.041f),gold,fire);
            }
            foreach(V q in wheels)
            {
                Tube(q-Z*.097f,q+Z*.137f,.164f,enamel,12);
                Tube(q+Z*.076f,q+Z*.156f,.173f,edging,12);
                sockets.Add(q+Z*.465f);
            }
            pivot=wheels[0];
            mesh=moving;
            V At(float z)=>pivot+Z*z;
            Tube(At(.123f),At(.192f),.146f,ink);
            for(int i=0;i<4;i++)
            {
                V offset=Q.AngleAxis(90*i,Z)*Y*.082f;
                Tube(At(.164f)+offset,At(.431f)+offset,.052f,steel,8);
                Tube(At(.371f)+offset,At(.446f)+offset,.057f,recess,8);
                Tube(At(.421f)+offset,At(.444f)+offset,.058f,edging,8);
                Tube(At(.441f)+offset,At(.45f)+offset,.035f,dark,8);
            }
            Tube(At(.292f),At(.377f),.15f,enamel);
            Tube(At(.335f),At(.358f),.153f,edging);
            Bead(At(.389f),.044f,cyan);
        }

        void Phoenix()
        {
            // A three-point fan evolves into two banks framing a long-necked phoenix.
            V p=Y*(deck+.231f);
            Sphere(p-Y*.019f,P(.347f,.178f,.237f),enamel,14);
            Disc(p-Y*.045f,.324f,.059f,edging);
            V dir=Q.Euler(-27,0,0)*Z, up=V.Cross(dir,X);
            pivot=p;
            void Pod(V center,float scale)
            {
                mesh=head;
                V At(float f)=>center+dir*(f*scale);
                Tube(At(-.33f),At(.069f),.135f*scale,recess,10);
                Tube(At(-.284f),At(.013f),.146f*scale,enamel,10);
                Tube(At(-.312f),At(-.261f),.154f*scale,edging,10);
                Tube(At(.004f),At(.085f),.154f*scale,edging,10);
                Tube(At(.078f),At(.106f),.122f*scale,lacquer,10);
                mesh=moving;
                SkyArrow(At(.229f),dir,scale*1.09f);
                sockets.Add(At(.58f));
            }
            foreach(int s in Both)
            {
                V side=p+X*(s*(Crown?.271f:.259f));
                if(Crown)
                {
                    for(int j=0;j<3;j++)
                        Pod(side+Y*.035f+up*(j*.229f)+X*(j*.019f*s),.817f);
                }
                else Pod(side+Y*.095f,.94f);
                mesh=head;
                V cheek=side+P(s*.104f,.026f,-.096f);
                Tube(cheek,cheek+X*(s*.074f),.146f,burnish,10);
                Gem(cheek+X*(s*.079f),P(.058f,.107f,.127f),red,sun);
                for(int j=0;j<(Crown?4:3);j++)
                {
                    V a=cheek+P(s*.031f,.137f-j*.04f,.025f);
                    V e=side+P(s*(.22f+.016f*j),(Crown?.629f:.389f)-j*.118f,-.319f+j*.042f);
                    mesh.Plume(a,a+P(s*.113f,.182f,-.032f),e,P(s,.46f,.26f),.115f,
                        j%2==0?enamel:lacquer,j%2==0?jewelTone:gleam,edging);
                }
            }
            if(!Crown)
            {
                Pod(p+Y*.337f-Z*.035f,1.065f);
                mesh=head;
                Gem(p+P(0,.09f,.233f),P(.134f,.136f,.096f),burnish,edging);
                Gem(p+P(0,.104f,.291f),P(.071f,.085f,.072f),lacquer,jewelTone);
                return;
            }
            V headPoint=p+P(0,.536f,.024f);
            mesh.Sweep(p+Z*.145f,p+P(0,.287f,.327f),headPoint,.148f,.109f,lacquer,enamel);
            Sphere(headPoint,P(.138f,.149f,.168f),enamel);
            Curl(headPoint+Z*.105f,headPoint+P(0,.054f,.243f),headPoint+P(0,-.091f,.281f),.084f,gold,sun);
            foreach(int s in Both)
            {
                Eye(headPoint+P(s*.084f,.039f,.105f),P(.49f*s,.27f,.85f),.048f,cream);
                Curl(headPoint+P(s*.058f,.08f,0),headPoint+P(.142f*s,.192f,-.085f),
                    headPoint+P(.096f*s,.216f,-.276f),.051f,gold,sun);
            }
            Gem(p+P(0,.11f,.258f),P(.11f,.133f,.067f),jade,ice);
        }

        void Lotus()
        {
            // Two side gourds with a wide lotus, then a spring tree bearing three
            // fruit. The tree sways with the kettle, the jade spout stays fixed.
            V p=Y*(deck+.261f);
            for(int i=0;i<8;i++)
            {
                V d=Rad((i+.5f)*PI*.25f);
                V a=p-Y*.184f+d*.112f;
                mesh.Plume(a,a+d*.24f-Y*.048f,a+d*.34f+Y*(.101f+.058f*(i%2)),Y,
                    .138f,lacquer,enamel,edging);
            }
            V lip=p+P(0,-.007f,.417f);
            mesh.Sweep(p+Z*.181f,p+P(0,-.132f,.357f),lip,.083f,.061f,tile,jade);
            Tube(lip-P(0,.033f,.045f),lip,.101f,edging);
            Tube(lip,lip+Z*.012f,.076f,ink);
            Sphere(lip+P(0,-.04f,.028f),P(.056f,.078f,.048f),lime);
            Bead(lip+P(-.023f,-.015f,.062f),.019f,white);
            sockets.Add(lip);
            pivot=p;
            mesh=moving;
            Sphere(p,P(.272f,.219f,.254f),enamel,18);
            Disc(p+Y*.152f,.207f,.067f,lacquer);
            Disc(p+Y*.17f,.218f,.035f,edging);
            foreach(int s in Both)
            {
                Eye(p+P(.136f*s,.07f,.206f),P(.49f*s,.31f,.81f),.062f,cream);
                Bead(p+P(.192f*s,-.008f,.182f),.029f,blush);
            }
            if(!Crown)
            {
                foreach(int s in Both)
                {
                    V pod=p+P(s*.312f,.125f,-.033f);
                    Sphere(pod,P(.159f,.19f,.153f),lacquer);
                    Disc(pod+Y*.098f,.143f,.036f,edging);
                    Sphere(pod+Y*.193f,P(.116f,.134f,.114f),jewelTone);
                    Curl(pod+Y*.284f,pod+P(.127f*s,.421f,0),pod+P(s*.208f,.329f,0),.047f,green,lime);
                    Blossom(pod+P(0,.071f,.143f),Z,.062f,blush);
                }
                V bud=p+Y*.292f;
                Sphere(bud,P(.144f,.202f,.144f),enamel);
                for(int i=0;i<9;i++)
                {
                    V d=Rad(i*PI*2/9);
                    mesh.Plume(bud,bud+d*.20f-Y*.046f,bud+d*.271f+Y*(.189f+.05f*(i%2)),
                        Y,.107f,enamel,blush,edging);
                }
                Sphere(bud+Y*.126f,P(.131f,.088f,.132f),sun);
                Blossom(bud+Y*.193f,Y,.102f,white);
                return;
            }
            V knot=p+P(.014f,.411f,-.079f);
            mesh.Sweep(p+Y*.086f,p+P(-.155f,.314f,0),knot,.112f,.059f,lacquer,edging);
            for(int j=-1;j<=1;j++)
            {
                V canopy=knot+P(j*.303f,j==0?.232f:.083f,.036f);
                mesh.Sweep(knot-Y*.083f,knot+X*(.252f*j),canopy,.052f,.026f,burnish,enamel);
                for(int i=0;i<6;i++)
                {
                    V d=Rad(i*PI/3);
                    mesh.Plume(canopy,canopy+Y*.093f+d*.168f,canopy+d*.23f-Y*.056f,Y,.10f,
                        i%2==0?lacquer:green,enamel,edging);
                }
                Blossom(canopy+Y*.078f,(Y+Z*.62f).normalized,j==0?.166f:.115f,blush);
                V fruit=canopy+P(j*.083f,-.168f,.143f);
                Tube(fruit,canopy+Z*.137f,.014f,gold,6);
                Sphere(fruit,P(.097f,.133f,.094f),j==0?lime:green);
                Bead(fruit+P(-.044f,.031f,.073f),.028f,white);
                if(j!=0) Blossom(canopy+P(j*.087f,.008f,.154f),Z,.078f,cream);
            }
        }

        void Prism(V p,float width,float height,C shade,C top)
        {
            for(int i=0;i<6;i++)
            {
                V a=p+Rad(i*PI/3)*width;
                V b=p+Rad((i+1)*PI/3)*width;
                V c=V.Lerp(a,p+Y*height,.56f)+Rad(i*PI/3)*width*.19f;
                V d=V.Lerp(b,p+Y*height,.56f)+Rad((i+1)*PI/3)*width*.19f;
                mesh.Face(a,b,d,i%2==0?shade:top);
                mesh.Face(a,d,c,i%3==0?ice:lilac);
                mesh.Face(c,d,p+Y*height,i%2==0?top:blush);
                mesh.Face(a,p-Y*height,b,i%2==0?indigo:shade);
            }
        }

        void Orrery()
        {
            V p=Y*(deck+.161f);
            Disc(p-Y*.059f,.25f,.094f,enamel);
            Disc(p,.267f,.041f,edging);
            Disc(p+Y*.025f,.208f,.037f,ice);
            for(int i=0;i<9;i++)
            {
                V d=Rad(i*2*PI/9);
                V a=p-Y*.06f+d*.084f;
                mesh.Plume(a,a+d*.209f-Y*.006f,a+d*.285f+Y*.177f,Y,.108f,lacquer,enamel,edging);
            }
            pivot=p+Y*(Crown?.451f:.32f);
            sockets.Add(pivot);
            if(!Crown)
            {
                // An open lyre with paired prismatic tines and a levitating spark.
                foreach(int s in Both)
                {
                    V q=p+P(s*.256f,.26f,-.032f);
                    mesh.Sweep(p+X*s*.119f,q-X*s*.037f,q+X*s*.144f,.059f,.026f,burnish,edging);
                    V fork=q+P(s*.18f,.086f,-.061f);
                    mesh.Plume(p+X*s*.19f,fork,fork+P(s*.037f,.264f,0),Z,.096f,lacquer,jewelTone,edging);
                    Disc(q,.155f,.036f,edging,8);
                    Prism(q+Y*.119f,.136f,.31f,enamel,s==1?ice:jewelTone);
                }
                mesh=moving;
                Sphere(pivot,P(.124f,.13f,.124f),cyan,14);
                Arc(pivot,X,P(0,.722f,.692f),.174f,0,360,.014f,edging,24);
                Gem(pivot+Z*.104f,P(.065f,.089f,.051f),blue,white);
                return;
            }
            // A sun dial with eight sun rays, two crossed orbits and a stellar core.
            V axis=P(0,.832f,-.554f), hub=pivot-Z*.093f;
            Arc(hub,X,axis,.422f,0,360,.035f,enamel,48);
            Arc(hub,X,axis,.378f,0,360,.015f,jewelTone,40);
            for(int i=0;i<8;i++)
            {
                float a=i*PI*.25f;
                V d=X*Cos(a)+axis*Sin(a);
                V q=hub+d*.42f;
                mesh.Plume(q-d*.13f,q+d*.074f,q+d*(i%2==0?.196f:.124f),Z+Y*.6f,
                    .089f,lacquer,enamel,edging);
                Bead(q+Z*.036f,.048f,gleam);
            }
            foreach(int s in Both)
                mesh.Sweep(p+X*.12f*s,p+P(.354f*s,.01f,-.077f),hub+P(.364f*s,-.155f,.108f),.058f,.031f,bronze,gold);
            mesh=moving;
            Prism(pivot,.198f,.329f,violet,orchid);
            for(int s=-1;s<=1;s+=2)
                Arc(pivot,X,P(0,.464f*s,.886f),.304f,0,360,.013f,edging,32);
            for(int i=0;i<3;i++)
            {
                V q=pivot+Rad(i*PI*2/3)*.296f;
                Gem(q,P(.064f,.118f,.067f),lacquer,gleam);
            }
        }

        void DragonCourt()
        {
            V saddle=Y*(deck+.156f);
            pivot=saddle;
            Sphere(saddle,P(.326f,.16f,.273f),lacquer);
            Disc(saddle+Y*.02f,.315f,.044f,edging);
            if(!Crown)
            {
                // Two long, outward curving necks above a shared brazier.
                foreach(int s in Both)
                {
                    V q=saddle+P(s*.245f,.373f,-.005f);
                    V start=saddle+X*(s*.103f);
                    mesh.Sweep(start,start+P(s*.256f,.148f,-.176f),q,.137f,.132f,lacquer,enamel);
                    mesh.Sweep(start+Z*.122f,start+P(s*.225f,.157f,.004f),q+Z*.083f,.062f,.042f,burnish,edging);
                    DragonMask(q,.71f,s,false);
                }
                Gem(saddle+P(0,.104f,.209f),P(.106f,.157f,.09f),edging,jewelTone);
                return;
            }

            // The imperial mask has a crown and a broad gold mane. Smaller guardian
            // heads flank it below the jaw so the three faces read in a top-down view.
            V center=saddle+P(0,.394f,-.082f);
            Sphere(center-Y*.172f,P(.252f,.225f,.232f),lacquer);
            for(int i=-3;i<=3;i++)
            {
                V d=P(Sin(i*.367f),Cos(i*.367f),0);
                V a=center-Z*.117f+d*.129f;
                mesh.Plume(a,a+d*.29f-Z*.144f,a+d*(i==0?.48f:.427f)-Z*.189f,
                    Z+Y*.51f,.143f,i%2==0?lacquer:enamel,gleam,edging);
            }
            DragonMask(center,.94f,0,true);
            foreach(int s in Both)
            {
                V guard=saddle+P(s*.354f,.138f,.115f);
                mesh=head;
                mesh.Sweep(saddle+X*(.16f*s),guard-Z*.231f,guard,.111f,.106f,lacquer,enamel);
                DragonMask(guard,.518f,s,false);
            }
        }

        void DragonMask(V p,float k,int side,bool imperial)
        {
            mesh=head;
            Q q=Q.Euler(0,side*13,0);
            V At(float x,float y,float z)=>p+q*P(x,y,z)*k;
            C skin=Crown && !imperial ? lacquer : enamel;
            C edge=imperial?cream:edging;
            Sphere(At(0,0,-.05f),P(.292f,.258f,.259f)*k,skin,16);
            mesh.Orb(At(0,-.056f,.193f),P(.176f,.153f,.142f)*k,dark,12,q);
            mesh.Orb(At(0,-.101f,.305f),P(.122f,.07f,.036f)*k,fire,10,q);
            mesh.Orb(At(0,.018f,.267f),P(.219f,.089f,.162f)*k,edge,14,q);
            mesh.Orb(At(0,.061f,.315f),P(.189f,.094f,.116f)*k,imperial?lacquer:enamel,14,q);
            foreach(int s in Both)
            {
                Bead(At(s*.087f,.116f,.394f),.035f*k,ink);
                Eye(At(s*.176f,.144f,.149f),q*P(s*.425f,.291f,.857f),.096f*k,imperial?ice:sun);
                Curl(At(s*.046f,.188f,.246f),At(s*.206f,.393f,.159f),At(s*.34f,.193f,-.056f),
                    .063f*k,imperial?red:edging,gleam);
                Curl(At(s*.148f,.003f,.347f),At(s*.171f,-.095f,.385f),At(s*.118f,-.163f,.422f),
                    .041f*k,cream,white);
                Curl(At(s*.157f,.176f,-.117f),At(s*.338f,.347f,-.18f),At(s*.29f,.502f,-.294f),
                    .084f*k,imperial?burnish:recess,imperial?gleam:edging);
                if(imperial)
                    Curl(At(s*.223f,.256f,-.139f),At(s*.455f,.35f,-.084f),At(s*.464f,.485f,-.197f),.065f,red,sun);
                if(side==0 || s==side)
                {
                    for(int j=0;j<3;j++)
                        mesh.Plume(At(s*.187f,.114f-j*.074f,.101f),At(s*.398f,.099f-j*.088f,-.035f),
                            At(s*.421f,.284f-j*.143f,-.241f),q*P(s,.5f,.83f),k*.127f,lacquer,jewelTone,edge);
                    mesh.Sweep(At(s*.176f,.009f,.332f),At(s*.496f,-.177f,.369f),At(s*.415f,.126f,.231f),
                        .027f*k,.009f*k,edging,cream);
                }
            }
            Gem(At(0,.239f,.115f),P(.094f,.147f,.089f)*k,burnish,edging);
            Gem(At(0,.255f,.176f),P(.064f,.095f,.058f)*k,imperial?red:jade,imperial?fire:ice);
            if(imperial) Blossom(At(0,.366f,.008f),P(0,.46f,.89f),.111f,red);
            mesh=moving;
            mesh.Orb(At(0,-.186f,.194f),P(.183f,.075f,.192f)*k,skin,14,q);
            mesh.Orb(At(0,-.145f,.232f),P(.171f,.046f,.159f)*k,edge,12,q);
            sockets.Add(At(0,-.091f,.439f));
            mesh=head;
        }

        void Bell()
        {
            V p=Y*(deck+.238f);
            pivot=p;
            Sphere(p-Y*.045f,P(.35f,.184f,.249f),lacquer);
            Disc(p-Y*.08f,.331f,.061f,edging);
            foreach(int s in Both)
            {
                V side=p+P(.315f*s,0,0);
                Tube(side-X*s*.11f,side+X*s*.091f,.172f,burnish,10);
                Tube(side+X*s*.071f,side+X*s*.114f,.143f,edging,10);
                Gem(side+X*s*.119f,P(.069f,.127f,.112f),lacquer,jewelTone);
                if(Crown)
                {
                    V horn=p+P(s*.326f,.077f,-.033f);
                    mesh.Sweep(horn,horn+P(s*.411f,.237f,-.008f),horn+P(s*.136f,.489f,-.011f),
                        .093f,.026f,bronze,sun);
                    V tip=p+P(s*.361f,.692f,-.231f);
                    Tube(side-Z*.157f,tip,.024f,gold,8);
                    Bead(tip,.048f,sun);
                    for(int i=0;i<3;i++)
                    {
                        V a=tip-Y*(.06f+i*.121f);
                        mesh.Plume(a,a+P(s*.19f,.086f,-.178f),a+P(s*.172f,-.095f,-.29f),
                            P(s*.35f,.13f,1),.122f,i==1?bronze:wood,i==1?sun:red,gold);
                    }
                }
                else
                {
                    V a=side-Y*.063f-Z*.143f;
                    mesh.Plume(a,a+P(s*.287f,.148f,-.112f),a+P(s*.178f,.36f,-.25f),Z+Y,.121f,lacquer,jewelTone,edging);
                }
            }
            mesh=moving;
            if(Crown)
            {
                // Heavy flared temple bell, a raised scalloped guard and lion brows.
                Drum(p,.339f,.547f,true);
                foreach(int s in Both)
                {
                    V point=p+P(s*.204f,.197f,.362f);
                    Eye(point,P(s*.35f,.14f,.927f),.071f,sun);
                    mesh.Sweep(point-X*(s*.117f),point+P(s*.016f,.178f,.023f),point+P(s*.21f,.071f,-.129f),
                        .047f,.017f,bronze,gold);
                }
                Gem(p+P(0,.115f,.347f),P(.082f,.129f,.092f),red,fire);
            }
            else
                foreach(int s in Both) Drum(p+X*s*.208f,.164f,.486f,false);
        }

        void Drum(V p,float r,float length,bool ornate)
        {
            V dir=P(0,.81915f,.57358f);
            V At(float f)=>p+dir*f;
            Tube(At(-.131f),At(length-.043f),r*.86f,recess,16,1.09f);
            Tube(At(.03f),At(.091f),r,edging,14);
            Tube(At(.102f),At(.156f),r,enamel,14);
            for(int i=0;i<10;i++)
            {
                V d=Q.AngleAxis(i*36,dir)*X;
                V a=At(.125f)+d*(r*.81f);
                V b=At(length-.05f)+d*r;
                mesh.Plume(a,(a+b)*.5f+d*.066f,b,d,r*.32f,lacquer,enamel,edging);
            }
            V crown=At(length);
            var rot=Axis(dir);
            mesh.Body(crown,rot,V.one*r,16,burnish,R(-.42f,.88f),R(-.3f,1.17f),R(-.13f,1.18f));
            mesh.Body(crown,rot,V.one*r,16,enamel,R(-.22f,1.18f),R(-.11f,1.2f),R(.1f,1.11f),R(.156f,.96f));
            mesh.Body(crown,rot,V.one*r,16,lacquer,R(.156f,.96f),R(.181f,.86f),R(.14f,.74f));
            mesh.Body(crown,rot,V.one*r,16,edging,R(.14f,.74f),R(.11f,.647f),R(0,.61f));
            mesh.Body(crown,rot,V.one*r,16,ink,R(0,.61f),R(-.244f,.56f),R(-.25f,0));
            Tube(crown-dir*r*.24f,crown-dir*r*.18f,r*.47f,wood,14);
            Tube(crown-dir*r*.175f,crown-dir*r*.116f,r*.351f,fire,14);
            if(ornate) for(int i=0;i<8;i++)
            {
                V d=Q.AngleAxis(45*i,dir)*X;
                V q=crown+dir*.045f+d*(r*.87f);
                mesh.Orb(q,P(.039f,.052f,.037f),i%2==0?jewelTone:gleam,8,rot);
            }
            sockets.Add(crown+dir*(r*.22f));
        }
    }
}
