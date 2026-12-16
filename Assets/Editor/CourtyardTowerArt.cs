using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Q = UnityEngine.Quaternion;
using C = UnityEngine.Color;

namespace FTProject.EditorTools
{
    // Units are board cells. The local front of each head is +Z.
    // Paint alpha is the finish channel of BattleSurface, independent of visibility.
    internal sealed partial class CourtyardTowerArt
    {
        const string Models = "Assets/Art/Battle3D/Models/Towers/";
        const string Prefabs = "Assets/Prefabs/Battle3D/Towers/";
        static C Pigment(int rgb, float finish=.42f) =>
            new C((rgb>>16)/255f, ((rgb>>8)&255)/255f, (rgb&255)/255f, finish);
        static C Shade(C c,float factor) => new C(c.r*factor,c.g*factor,c.b*factor,c.a);
        static readonly C ink=Pigment(0x0f2037,.17f), dark=Pigment(0x301c27,.18f),
            wood=Pigment(0x8c3323,.24f), red=Pigment(0xe62b15), tile=Pigment(0x06515e),
            jade=Pigment(0x13c7a4), ice=Pigment(0x7fffe6,.81f), cream=Pigment(0xffedb5),
            bronze=Pigment(0xa14418), gold=Pigment(0xffb52e,.572f), sun=Pigment(0xffe890,.56f),
            blue=Pigment(0x146bbd), cyan=Pigment(0x40dbef,.65f), steel=Pigment(0x507896),
            green=Pigment(0x13b773), lime=Pigment(0xbcff48,.77f), violet=Pigment(0x7031db),
            lilac=Pigment(0xd38bff,.89f), fire=Pigment(0xff7019,.69f), white=Pigment(0xfff9d6,.92f);
        static readonly C blush=Pigment(0xffbecb,.74f),orchid=Pigment(0xb953ff,.78f),indigo=Pigment(0x352276);
        static readonly V X=V.right,Y=V.up,Z=V.forward;
        static readonly int[] Both={-1,1};
        static V P(float x,float y,float z) => new V(x,y,z);
        static V Rad(float angle) => new V(Sin(angle),0,Cos(angle));

        // Rings can change both radius and slope. This keeps silhouettes clean at
        // small scale without the dense pole topology of built-in sphere meshes.
        sealed class PaintMesh
        {
            readonly List<V> positions=new List<V>(), normals=new List<V>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> triangles=new List<int>();

            void Add(V p,V n,C c)
            {
                positions.Add(p);
                normals.Add(n);
                colors.Add(c);
            }
            void Tri(int a,int b,int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }
            public void Face(V a,V b,V c,C color)
            {
                var n=V.Cross(b-a,c-a).normalized;
                int first=positions.Count;
                Add(a,n,color); Add(b,n,color); Add(c,n,color);
                Tri(first,first+1,first+2);
            }
            public void Body(V o,Q rot,V scale,int sides,C color,params Vector2[] rings)
            {
                for(int j=1;j<rings.Length;j++)
                {
                    var a=rings[j-1]; var b=rings[j];
                    var delta=b-a;
                    bool facet=sides<=8;
                    int first=positions.Count;
                    for(int i=0;i<sides;i++)
                    {
                        float angle=(i+.5f)*2*PI/sides;
                        V r=Rad(angle), next=Rad(angle+2*PI/sides);
                        V point(V axis,Vector2 ring) => o+rot*V.Scale(Y*ring.x+axis*ring.y,scale);
                        V nr=(facet?(r+next).normalized:r)*delta.x-Y*delta.y;
                        V normal=rot*P(nr.x/scale.x,nr.y/scale.y,nr.z/scale.z).normalized;
                        var low=Shade(color,j==1 ? .77f : .91f);
                        if(facet)
                        {
                            int k=positions.Count;
                            Add(point(r,a),normal,low);
                            Add(point(next,a),normal,low);
                            Add(point(next,b),normal,color);
                            Add(point(r,b),normal,color);
                            if(a.y>0) Tri(k,k+1,k+2);
                            if(b.y>0) Tri(k,k+2,k+3);
                        }
                        else
                        {
                            Add(point(r,a),normal,low);
                            Add(point(r,b),normal,color);
                            int k=first+i*2,l=first+((i+1)%sides)*2;
                            if(a.y>0) Tri(k,l,l+1);
                            if(b.y>0) Tri(k,l+1,k+1);
                        }
                    }
                }
            }

            // Curved, tapered strokes for horns, plumes, leaves and cloud scrolls.
            public void Sweep(V a,V b,V c,float radius,float end,C start,C tip,int steps=6,float flat=1)
            {
                int first=positions.Count;
                var forward=(c-a).normalized;
                var refAxis=Abs(V.Dot(forward,Y))>.87f?Z:Y;
                for(int j=0;j<=steps;j++)
                {
                    float t=(float)j/steps;
                    var m=V.Lerp(a,b,t); var n=V.Lerp(b,c,t);
                    var center=V.Lerp(m,n,t);
                    var tangent=(n-m).normalized;
                    var side=V.Cross(refAxis,tangent).normalized;
                    var up=V.Cross(tangent,side);
                    float w=Lerp(radius,end,t)*(.94f+.22f*Sin(t*PI));
                    for(int i=0;i<6;i++)
                    {
                        float angle=PI*i/3;
                        float x=Sin(angle),y=Cos(angle);
                        Add(center+(side*x+up*y*flat)*w,(side*x+up*y/flat).normalized,
                            Shade(C.Lerp(start,tip,t),.91f+.09f*y));
                        if(j==0) continue;
                        int k=first+j*6+i,l=first+j*6+(i+1)%6;
                        Tri(k-6,k,l);Tri(k-6,l,l-6);
                    }
                }
            }
            // A different normal on every band makes a glazed surface look like a stack
            // of rings. Use the normal of the underlying ellipsoid instead.
            public void Orb(V center, V scale, C color, int sides, Q rotation)
            {
                int first = positions.Count, rows = Max(4, sides/2);
                for (int j = 0; j <= rows; ++j)
                {
                    float a = PI * (j/(float)rows - .5f);
                    C paint = Shade(color, .89f + .11f*Sin(a));
                    for (int i = 0; i < sides; ++i)
                    {
                        V r = Rad((i+.5f)*2*PI/sides)*Cos(a) + Y*Sin(a);
                        V n = P(r.x/scale.x, r.y/scale.y, r.z/scale.z).normalized;
                        Add(center + rotation*V.Scale(r,scale), rotation*n, paint);
                        if (j == 0) continue;
                        int k = first + j*sides + i, l = first + j*sides + (i+1)%sides;
                        if (j > 1) Tri(k-sides, l-sides, l);
                        if (j < rows) Tri(k-sides, l, k);
                    }
                }
            }

            // One folded leaf, feather or blade of flame. A raised vein catches the sun,
            // while the rolled back and the thin outer seam stay dark against the sky.
            public void Plume(V a,V b,V c,V face,float width,C root,C tip,C piping)
            {
                const int steps=8, cols=8;
                int first=positions.Count;
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps;
                    V m=V.Lerp(a,b,t), n=V.Lerp(b,c,t);
                    V axis=(n-m).normalized;
                    V across=V.Cross(face,axis).normalized;
                    V up=V.Cross(axis,across);
                    V p=V.Lerp(m,n,t);
                    float w=width*(.37f*(1-t)+.81f*Sin(PI*Pow(t,.79f))+.012f);
                    C shade=C.Lerp(root,tip,t*t);
                    void Point(float x,float height,C tint)
                    {
                        V normal=(up*(height<0?-1:1)+across*x*.72f).normalized;
                        Add(p+(x*across+height*up)*w,normal,tint);
                    }
                    Point(-1,0,piping);
                    Point(-.82f,.09f,shade);
                    Point(-.12f,.32f,Shade(shade,.80f));
                    Point(0,.402f,piping);
                    Point(.15f,.32f,shade);
                    Point(.84f,.08f,shade);
                    Point(1,0,piping);
                    Point(0,-.19f,Shade(shade,.71f));
                    if(j==0) continue;
                    for(int i=0;i<cols;i++)
                    {
                        int k=first+j*cols+i,l=first+j*cols+(i+1)%cols;
                        Tri(k-cols,k,l); Tri(k-cols,l,l-cols);
                    }
                }
            }

            readonly List<Vector2> finishUV = new List<Vector2>();
            V[] projection;
            float[] blocked;

            // Bake soft crevice shadows from all three rigid parts in their rest pose.
            // The projected depth fields are discarded after baking. UV.x tags only these
            // models for the enamel lighting in BattleSurface, UV.y carries visibility.
            public static void ShadeAssembly(params PaintMesh[] parts)
            {
                const int size=144, samples=28;
                const float scale=99;
                var depth=new float[size*size];
                var center=Y*.53f;
                foreach(var part in parts)
                {
                    part.projection=new V[part.positions.Count];
                    part.blocked=new float[part.positions.Count];
                }
                for(int j=0;j<samples;j++)
                {
                    float y=2*(j+.5f)/samples-1;
                    V dir=Rad(j*2.399963f)*Sqrt(1-y*y)+Y*y;
                    V right=V.Cross(Y,dir).normalized, up=V.Cross(dir,right);
                    for(int i=0;i<depth.Length;i++) depth[i]=-2;
                    foreach(var part in parts)
                    {
                        var q=part.projection;
                        for(int i=0;i<q.Length;i++)
                        {
                            V p=part.positions[i]-center;
                            q[i]=P(V.Dot(p,right)*scale+size*.5f,V.Dot(p,up)*scale+size*.5f,V.Dot(p,dir));
                        }
                        var tri=part.triangles;
                        for(int i=0;i<tri.Count;i+=3)
                        {
                            V a=q[tri[i]], b=q[tri[i+1]], c=q[tri[i+2]];
                            V s=b-a,t=c-a;
                            float det=s.x*t.y-s.y*t.x;
                            if(Abs(det)<.0001f) continue;
                            float inv=1/det;
                            int x0=Max(0,CeilToInt(Min(a.x,Min(b.x,c.x))));
                            int x1=Min(size-1,FloorToInt(Max(a.x,Max(b.x,c.x))));
                            int y0=Max(0,CeilToInt(Min(a.y,Min(b.y,c.y))));
                            int y1=Min(size-1,FloorToInt(Max(a.y,Max(b.y,c.y))));
                            for(int iy=y0;iy<=y1;iy++) for(int ix=x0;ix<=x1;ix++)
                            {
                                float u=((ix-a.x)*t.y-(iy-a.y)*t.x)*inv;
                                float v=((iy-a.y)*s.x-(ix-a.x)*s.y)*inv;
                                if(u<0||v<0||u+v>1) continue;
                                int k=iy*size+ix;
                                depth[k]=Max(depth[k],a.z+u*s.z+v*t.z);
                            }
                        }
                    }
                    foreach(var part in parts)
                    {
                        for(int i=0;i<part.positions.Count;i++)
                        {
                            float facing=V.Dot(dir,part.normals[i]);
                            if(facing<=0) continue;
                            V p=part.projection[i];
                            int x=Clamp(RoundToInt(p.x),0,size-1), z=Clamp(RoundToInt(p.y),0,size-1);
                            float overlap=depth[x+z*size]-p.z;
                            part.blocked[i]+=facing*Clamp01((overlap-.008f)*58);
                        }
                    }
                }
                foreach(var part in parts)
                {
                    for(int i=0;i<part.positions.Count;i++)
                        part.finishUV.Add(new Vector2(-1,1-Clamp01(part.blocked[i]*4/samples)));
                }
            }
            public void Finish(Mesh m,V pivot)
            {
                for(int i=0;i<positions.Count;i++) positions[i]-=pivot;
                m.Clear();
                if(positions.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(positions); m.SetNormals(normals); m.SetColors(colors);
                if(finishUV.Count==0)
                    for(int i=0;i<positions.Count;i++) finishUV.Add(new Vector2(-1,1));
                m.SetUVs(0,finishUV);
                m.SetTriangles(triangles,0);
                m.RecalculateBounds();
                EditorUtility.SetDirty(m);
            }
        }

        readonly PaintMesh foot=new PaintMesh(), head=new PaintMesh(), moving=new PaintMesh();
        PaintMesh mesh;
        int rank;
        float deck;
        V muzzle,pivot;
        static Vector2 R(float h,float radius)=>new Vector2(h,radius);
        static Q Axis(V dir) => Q.FromToRotation(Y,dir.normalized);
        void Disc(V p,float r,float h,C c,int n=12) => Tube(p-Y*h*.5f,p+Y*h*.5f,r,c,n);
        void Tube(V a,V b,float r,C c,int n=12,float ratio=1)
        {
            float h=(b-a).magnitude;
            float d=Min(h*.25f,r*.13f);
            mesh.Body(a,Axis(b-a),V.one,n,c,R(0,0),R(0,r*.86f),R(d,r),R(h-d,r*ratio),R(h,.88f*r*ratio),R(h,0));
        }
        void Sphere(V p,V size,C c,int sides=12) => mesh.Orb(p,size,c,sides,Q.identity);
        void Bead(V p,float r,C c) => Sphere(p,V.one*r,c,6);
        void Box(V p,V size,C c,float pitch=0,float roll=0,float yaw=0)
        {
            var rot=Q.Euler(pitch,yaw,roll);
            mesh.Body(p,rot,size*.5f,4,c,R(-1,0),R(-1,1.22f),R(-.74f,1.4142f),R(.74f,1.4142f),R(1,1.22f),R(1,0));
        }
        void Curl(V a,V b,V c,float r,C start,C tip,float flat=1) =>
            mesh.Sweep(a,b,c,r,.003f,start,tip,6,flat);
        void Gem(V p,V s,C a,C b)
        {
            mesh.Body(p,Q.identity,s,6,a,R(-1,0),R(-.08f,1),R(.18f,.89f));
            mesh.Body(p,Q.identity,s,6,b,R(.18f,.89f),R(1,0));
        }

        // Curved bands and tear-shaped inlays use the same local frame as the head.
        void Arc(V center, V right, V up, float r, float start, float end, float thickness, C color, int segments=16)
        {
            V At(float t) => center + r*(right*Cos(t*Deg2Rad)+up*Sin(t*Deg2Rad));
            for (int i=0;i<segments;i++)
            {
                var a=At(Lerp(start,end,i/(float)segments));
                var b=At(Lerp(start,end,(i+1f)/segments));
                mesh.Sweep(a,(a+b)*.5f,b,thickness,thickness,color,color,1);
            }
        }

        void Eye(V point,V forward,float radius,C iris)
        {
            var rot=Q.LookRotation(forward);
            V p=point+forward*radius*.34f;
            mesh.Orb(point,P(1.17f,1.14f,.61f)*radius,ink,12,rot);
            mesh.Orb(p,P(.96f,.92f,.54f)*radius,iris,12,rot);
            mesh.Orb(p+forward*(radius*.32f),P(.56f,.67f,.43f)*radius,dark,10,rot);
            Bead(p+rot*P(-.26f,.31f,.71f)*radius,radius*.24f,white);
        }

        void Blossom(V p, V axis, float size, C tint)
        {
            var q=Q.LookRotation(axis);
            for(int i=0;i<5;i++)
            {
                V side=q*(Q.AngleAxis(i*72,Z)*Y);
                mesh.Orb(p+side*size*.54f,P(.38f,.54f,.20f)*size,tint,8,Q.LookRotation(axis,side));
            }
            Bead(p+axis*size*.19f,size*.32f,gold);
        }

        // A scalloped porcelain plinth with colored lacquer between two gilt reveals.
        // The stones on the front and back mark grade even if the turret turns away.
        void Pedestal(int type)
        {
            mesh=foot;
            C c=new[]{tile,blue,red,green,violet,red,jade}[type];
            C stone=new[]{ice,cyan,fire,lime,lilac,fire,ice}[type];
            C baseShadow=ink, panel=tile, rimMetal=bronze, band=gold, highlight=sun;
            if(rank>0)
            {
                SetGradeColors();
                c=enamel;
                stone=jewelTone;
                baseShadow=recess;
                panel=lacquer;
                rimMetal=burnish;
                band=edging;
                highlight=gleam;
            }
            float r=.378f+.02f*rank;
            int sides=type==3||type==4?12:8;
            deck=.211f+.036f*rank;
            float rim=deck-.047f;
            mesh.Body(V.zero,Q.identity,V.one,sides,baseShadow,R(.006f,0),R(.006f,r-.022f),R(.03f,r+.013f),
                R(.071f,r),R(.091f,r-.026f),R(rim,r-.024f),R(rim+.036f,0));
            Disc(Y*.063f,r+.006f,.031f,band,sides);
            Tube(Y*.081f,Y*rim,r-.021f,panel,sides,1.015f);
            Disc(Y*rim,r+.016f,.032f,rimMetal,sides);
            Disc(Y*(rim+.019f),r+.017f,.025f,band,sides);
            Tube(Y*(rim+.025f),Y*(deck+.019f),r+.008f,baseShadow,sides,.89f);
            Disc(Y*(deck+.023f),r*.82f,.03f,Shade(c,rank==0?.75f:1f),sides);
            Disc(Y*(deck+.043f),r*.72f,.036f,band,16);
            Disc(Y*(deck+.063f),r*.66f,.047f,baseShadow,16);
            float mid=(rim+.08f)*.5f;
            for(int i=0;i<sides;i++)
            {
                float angle=i*360f/sides;
                var v=Rad(angle*Deg2Rad);
                float width=2*(r-.025f)*Sin(PI/sides);
                V p=v*((r-.017f)*Cos(PI/sides))+Y*mid;
                Box(p,P(width*.90f,rim-.08f,.022f),i%2==0?Shade(c,rank==0?.78f:1f):panel,0,0,angle);
                int num=i%(sides/2)==0?rank+1:1;
                for(int j=0;j<num;j++)
                {
                    V jewel=p+v*.015f+V.Cross(Y,v)*((j-(num-1)*.5f)*.077f);
                    Gem(jewel,P(.047f,.046f,.047f),rimMetal,band);
                    Bead(jewel+v*.02f,.024f,i%2==0?stone:highlight);
                }
            }
            for(int i=0;i<4;i++)
            {
                V dir=Rad((i+.5f)*PI*.5f),q=dir*(r-.078f)+Y*deck;
                V end=q+dir*.143f+Y*(.07f+.034f*rank);
                mesh.Plume(q-dir*.11f+Y*.029f,q+dir*.12f-Y*.023f,end,Y,.099f,panel,c,band);
                if(rank>0) Bead(end,.023f,highlight);
                if(rank==2)
                    mesh.Plume(q-dir*.126f,q+dir*.02f+Y*.146f,end+Y*.058f,dir+Y,.062f,rimMetal,stone,band);
            }
            mesh=head;
        }

        void Rotor()
        {
            // Azure kingfisher. The dark eye stripe and sweeping blue cheek feathers
            // contain the pale rotary head and stay legible when viewed from above.
            V p=Y*(deck+.286f);
            float length=.49f+.024f*rank;
            Sphere(p-Z*.061f,P(.308f,.259f,.308f),ink,16);
            Sphere(p+P(0,.07f,-.065f),P(.309f,.228f,.299f),blue,18);
            Sphere(p-Y*.122f,P(.253f,.124f,.253f),tile);
            foreach(int s in Both)
            {
                var side=p+P(s*.25f,-.02f,-.065f);
                Tube(side,side+X*(s*.068f),.167f,bronze);
                Tube(side+X*(s*.061f),side+X*(s*.091f),.143f,gold);
                Tube(side+X*(s*.09f),side+X*(s*.115f),.117f,ink);
                Gem(side+X*(s*.116f),P(.055f,.094f,.082f),blue,cyan);
                V eye=p+P(s*.183f,.124f,.15f);
                Eye(eye,P(.46f*s,.23f,.86f).normalized,.066f,ice);
                mesh.Sweep(p+P(.025f*s,.152f,.204f),eye+P(.029f*s,.132f,.022f),
                    p+P(.321f*s,.185f,-.109f),.043f,.007f,gold,sun);
                for(int i=0;i<2+rank;i++)
                {
                    V a=side+P(.024f*s,.103f-i*.039f,.107f);
                    V b=a+P(s*(.081f+.016f*rank),.037f-i*.028f,-.196f);
                    V e=p+P(s*(.342f+.048f*rank+.012f*i),.31f+.047f*rank-i*.112f,-.327f-.035f*rank+i*.024f);
                    mesh.Plume(a,b,e,P(s,.68f,.27f),.092f,blue,i%2==0?cyan:ice,i==0?gold:tile);
                }
                if(rank==2)
                    mesh.Plume(p+P(.068f*s,.216f,-.047f),p+P(.221f*s,.47f,-.14f),
                        p+P(.265f*s,.432f,-.43f),Y,.084f,gold,cream,sun);
            }
            mesh.Plume(p+P(0,.204f,.133f),p+P(0,.487f+.031f*rank,-.063f),
                p+P(0,.289f+.065f*rank,-.389f),Y+Z,.106f,red,fire,gold);
            Gem(p+P(0,.208f,.151f),P(.096f,.106f,.077f),bronze,gold);
            Gem(p+P(0,.221f,.192f),P(.056f,.069f,.059f),blue,ice);
            Tube(p+Z*.099f,p+Z*.217f,.203f,bronze);
            Tube(p+Z*.171f,p+Z*.225f,.21f,gold);
            pivot=p;
            muzzle=p+Z*length;
            mesh=moving;
            Tube(p+Z*.176f,p+Z*.244f,.18f,ink);
            int barrels=3+rank;
            for(int i=0;i<barrels;i++)
            {
                float a=i*PI*2/barrels;
                V q=p+P(Cos(a),Sin(a),0)*.105f;
                Tube(q+Z*.208f,q+Z*length,.064f,steel,10);
                Tube(q+Z*(length-.076f),q+Z*(length+.002f),.065f,ink,10);
                Tube(q+Z*(length-.023f),q+Z*.001f+Z*length,.064f,gold,10);
                Tube(q+Z*length,q+Z*(length+.009f),.042f,dark,10);
            }
            Tube(p+Z*(length-.154f),p+Z*(length-.064f),.183f,tile);
            Tube(p+Z*(length-.157f),p+Z*(length-.137f),.19f,gold);
            Tube(p+Z*(length-.093f),p+Z*(length-.062f),.19f,gold);
            Bead(p+Z*(length-.055f),.05f,cyan);
        }

        // Lacquered festive sky arrows. Flight and rack share the same design.
        void SkyArrow(V p,V dir,float scale)
        {
            var q=Q.LookRotation(dir);
            V At(float z)=>p+dir*(z*scale);
            Tube(At(-.26f),At(.12f),.075f*scale,white,10);
            Tube(At(-.248f),At(-.17f),.08f*scale,ink,10);
            Tube(At(-.19f),At(-.16f),.083f*scale,gold,10);
            Tube(At(.079f),At(.113f),.085f*scale,gold,10);
            mesh.Body(At(.11f),Axis(dir),scale*V.one,10,red,R(0,.088f),R(.067f,.082f),R(.17f,.038f),R(.212f,0));
            for(int i=0;i<4;i++)
            {
                V v=q*(Q.AngleAxis(90*i,Z)*Y)*scale;
                var edge=At(-.28f)+v*.142f;
                V a=At(-.062f)+v*.051f,b=At(-.22f)+v*.054f;
                mesh.Face(a,b,edge,red);
                mesh.Face(edge,b,a,red);
                Tube(a,edge,.01f*scale,gold,5);
            }
        }

        void Rockets()
        {
            // A phoenix with ivory pinions. The dark collars frame a long porcelain
            // body so the red tips don't read as buttons when seen from the front.
            V p=Y*(deck+.187f);
            Sphere(p-Y*.034f,P(.308f,.142f,.262f),wood,16);
            Disc(p-Y*.036f,.285f,.048f,gold);
            V dir=Q.Euler(-27,0,0)*Z;
            V up=V.Cross(dir,X);
            int count=rank+2;
            for(int i=0;i<count;i++)
            {
                V o=p+X*((rank==1?i-1:i%2-.5f)*(rank==1?.205f:.244f));
                if(rank==2 && i>1)o+=up*.216f;
                if(rank==1 && i==1)o+=up*.098f;
                o+=Y*.164f;
                V At(float t)=>o+dir*t;
                Tube(At(-.334f),At(.07f),.119f,wood,10);
                Tube(At(-.282f),At(.018f),.124f,red,10);
                Tube(At(-.31f),At(-.261f),.132f,gold,10);
                Tube(At(.013f),At(.081f),.135f,gold,10);
                Tube(At(.061f),At(.098f),.112f,ink,10);
                mesh.Sweep(At(-.284f)+up*.115f,At(-.103f)+up*.148f,At(.055f)+up*.12f,
                    .023f,.014f,gold,sun);
                mesh=moving;
                SkyArrow(At(.23f),dir,1);
                mesh=head;
            }
            foreach(int s in Both)
            {
                V side=p+X*(s*(rank==1?.31f:.249f));
                Sphere(side+Y*.049f,P(.083f,.189f,.241f),red);
                Tube(side,side+X*(s*.088f),.141f,bronze,10);
                Tube(side+X*(s*.066f),side+X*(s*.1f),.125f,gold);
                Tube(side+X*(s*.091f),side+X*(s*.107f),.092f,tile);
                Gem(side+X*(s*.11f),P(.05f,.078f,.077f),jade,ice);
                for(int i=0;i<2+rank;i++)
                {
                    V a=side+P(s*.019f,.076f-i*.027f,.128f);
                    V b=side+P(s*.132f,.302f-i*.064f,-.01f);
                    V c=side+P(s*(.135f+.024f*rank+.02f*i),.428f+.063f*rank-i*.112f,-.349f+.04f*i);
                    mesh.Plume(a,b,c,P(s,.64f,.3f),.094f,i%2==0?red:gold,i%2==0?sun:cream,gold);
                }
            }
            Gem(p+P(0,-.021f,.242f),P(.115f,.108f,.079f),bronze,gold);
            Gem(p+P(0,-.018f,.281f),P(.065f,.072f,.065f),red,fire);
            if(rank>0)
                mesh.Plume(p+P(0,.119f,-.211f),p+P(0,.389f,-.287f),
                    p+P(0,.44f+.125f*rank,-.433f),Z,.118f,red,sun,gold);
            pivot=p;
            muzzle=p+Y*.164f+dir*.552f+(rank==2?up*.11f:V.zero);
        }

        void Gourd()
        {
            // Celadon garden spirit, with a blossom stopper, glazed belly and vine handles.
            V p=P(0,deck+.294f,-.038f);
            V neck=p+Z*.179f;
            mesh.Sweep(neck-Y*.056f,neck+Z*.12f-Y*.122f,neck+Z*.246f+Y*.044f,.087f,.052f,tile,jade);
            V lip=neck+Z*.241f+Y*.042f;
            Tube(lip-Z*.068f-Y*.063f,lip,.091f,gold,12,1.12f);
            Tube(lip,lip+Z*.014f,.068f,ink);
            Sphere(lip+P(0,-.041f,.033f),P(.048f,.076f,.046f),lime);
            Bead(lip+P(-.02f,-.021f,.071f),.014f,white);
            muzzle=lip;
            for(int i=0;i<7+rank;i++)
            {
                V v=Rad((i+.5f)*2*PI/(7+rank));
                V a=Y*(deck+.077f)+v*.085f;
                V e=a+v*(.293f+.018f*rank)+Y*(.119f+(i%2)*.065f);
                mesh.Plume(a,a+v*.259f-Y*.051f,e,Y,.138f,tile,i%2==0?lime:jade,gold);
            }
            pivot=p;
            mesh=moving;
            Sphere(p,P(.269f,.245f,.251f),green,20);
            Sphere(p+Y*.263f,P(.176f,.182f,.176f),Pigment(0x83de39,.46f),18);
            Disc(p+Y*.162f,.203f,.069f,tile);
            Disc(p+Y*.182f,.204f,.036f,gold);
            Disc(p+Y*.409f,.104f,.047f,gold);
            Disc(p+Y*.442f,.072f,.036f,wood);
            for(int i=0;i<3;i++)
            {
                var dir=Rad(i*2.0944f+.51f);
                V a=p+Y*.425f;
                mesh.Plume(a,a+dir*.162f+Y*.077f,a+dir*.252f-Y*.034f,Y,.096f,green,lime,ice);
            }
            Blossom(p+P(-.026f,.473f,.013f),P(-.26f,.81f,.54f).normalized,.115f+.017f*rank,blush);
            foreach(int s in Both)
            {
                Eye(p+P(.132f*s,.058f,.2f),P(.49f*s,.24f,.84f).normalized,.054f,cream);
                var spot=p+P(.174f*s,-.019f,.19f);
                Sphere(spot,P(.041f,.022f,.024f),blush,8);
                V q=p+X*(.161f*s);
                V hook=q+P(.16f*s,.232f,-.03f);
                mesh.Sweep(q-Y*.078f,q+P(.274f*s,.036f,0),hook,.034f,.019f,bronze,sun);
                mesh.Sweep(hook,hook+P(-.038f*s,.057f,0),hook+P(-.063f*s,-.018f,.01f),.019f,.009f,gold,sun);
                if(rank>0)
                {
                    mesh.Plume(q,q+P(.228f*s,.12f,-.21f),q+P(.235f*s,.364f,-.226f),Z+Y,.108f,jade,lime,gold);
                    Blossom(hook,P(.38f*s,.5f,.78f).normalized,.074f,rank==1?cream:blush);
                }
                if(rank==2)
                {
                    var high=q+P(.242f*s,.457f,-.12f);
                    mesh.Sweep(q+Y*.073f,q+P(.118f*s,.42f,-.12f),high,.027f,.013f,green,gold);
                    Sphere(high-Y*.056f,P(.054f,.077f,.054f),lime);
                    Bead(high+P(-.019f,-.029f,.044f),.019f,white);
                }
            }
        }

        void Thunder()
        {
            // A hand-cut gemstone floats above an open lotus. An inclined, broken
            // armillary ring frames it without hiding the front of the stone.
            V p=Y*(deck+.143f);
            Disc(p-Y*.039f,.246f,.107f,ink);
            Disc(p+Y*.007f,.246f,.035f,gold);
            Disc(p+Y*.044f,.197f,.049f,violet);
            Disc(p+Y*.079f,.151f,.027f,ice);
            for(int i=0;i<8;i++)
            {
                V dir=Rad((i+.5f)*PI*.25f);
                V a=p+dir*.107f-Y*.062f;
                V e=p+dir*(.358f+.018f*rank)+Y*(.135f+.081f*(i%2));
                mesh.Plume(a,a+dir*.26f-Y*.009f,e,Y,.135f,indigo,lilac,gold);
            }
            pivot=p+Y*(.381f+.041f*rank);
            muzzle=pivot;
            float r=.328f+.032f*rank;
            V arcUp=P(0,.854f,-.52f);
            V center=pivot-Z*.058f;
            Arc(center,X,arcUp,r,134,406,.029f,gold,36);
            Arc(center,X,arcUp,r-.034f,154,386,.011f,ice,28);
            for(int s=-1;s<=1;s+=2)
            {
                Gem(center+(s*X*.694f+arcUp*.719f)*r,P(.055f,.117f,.052f),blue,ice);
                var root=p+X*(s*.158f);
                var claw=center+X*s*r;
                mesh.Sweep(root,root+X*s*.223f+Y*.027f,claw,.057f,.017f,bronze,gold);
                Gem(claw,P(.041f,.086f,.065f),violet,lilac);
                if(rank>0)
                {
                    mesh.Plume(claw-Y*.139f,claw+X*s*.177f,claw+X*s*.084f+Y*.183f,
                        Z,.073f,indigo,lilac,gold);
                }
            }
            mesh=moving;
            float w=.187f+rank*.018f, h=.264f+rank*.023f;
            V high=pivot+Y*h, low=pivot-Y*h;
            for(int i=0;i<8;i++)
            {
                V a=pivot+Rad(i*PI*.25f)*w;
                V b=pivot+Rad((i+1)*PI*.25f)*w;
                V c=V.Lerp(a,high,.48f)+Rad(i*PI*.25f)*.038f;
                V d=V.Lerp(b,high,.48f)+Rad((i+1)*PI*.25f)*.038f;
                V f=V.Lerp(a,low,.36f);
                mesh.Face(a,b,d,i%2==0?violet:orchid);
                mesh.Face(a,d,c,i%3==0?ice:lilac);
                mesh.Face(c,d,high,i%2==0?orchid:blush);
                mesh.Face(a,f,b,i%2==0?indigo:blue);
                mesh.Face(f,low,b,i%2==0?violet:indigo);
            }
            if(rank>0)
            {
                V tilted=P(0,.51f,.86f);
                Arc(pivot,X,tilted,w+.081f,0,360,.012f,gold,30);
                for(int i=0;i<2+rank;i++)
                {
                    float angle=2*PI*i/(2+rank);
                    Gem(pivot+(X*Cos(angle)+tilted*Sin(angle))*(w+.081f),P(.042f,.084f,.042f),violet,ice);
                }
            }
        }

        void Dragon()
        {
            // A lion-dance dragon with a rounded nose, ivory fangs, flame-shaped
            // cheek pieces and an articulated lower jaw. Keep the eyes above the snout.
            V p=Y*(deck+.349f);
            C scarlet=Pigment(0xcd2118), coral=Pigment(0xff5125), horn=Pigment(0xffde8a,.56f);
            Sphere(p-Z*.071f,P(.30f,.263f,.282f),scarlet,18);
            Sphere(p+P(0,-.055f,.181f),P(.175f,.142f,.148f),dark,16);
            Sphere(p+P(0,-.087f,.29f),P(.117f,.067f,.048f),fire,12);
            Sphere(p+P(0,.039f,.173f),P(.189f,.121f,.179f),coral,16);
            Sphere(p+P(0,.016f,.292f),P(.205f,.072f,.123f),gold,16);
            Sphere(p+P(0,.061f,.309f),P(.179f,.079f,.106f),red,16);
            Gem(p+P(0,.234f,.131f),P(.104f,.129f,.091f),gold,sun);
            Gem(p+P(0,.241f,.183f),P(.064f,.091f,.062f),jade,ice);
            for(int i=0;i<3;i++)
            {
                V a=p+P(0,.185f,.06f-i*.112f);
                mesh.Plume(a,a+P(0,.22f,-.063f),a+P(0,.169f+.038f*rank,-.27f),Y+Z,.119f,red,fire,gold);
            }
            foreach(int s in Both)
            {
                V nose=p+P(s*.083f,.106f,.365f);
                Sphere(nose,P(.045f,.033f,.038f),wood,10);
                Bead(nose+P(0,.015f,.014f),.026f,ink);
                V eye=p+P(.177f*s,.156f,.149f);
                Eye(eye,P(.436f*s,.297f,.849f).normalized,.092f,sun);
                V brow=p+P(.065f*s,.195f,.229f);
                mesh.Sweep(brow,eye+P(.023f*s,.189f,.029f),eye+P(.177f*s,.079f,-.165f),.046f,.006f,gold,sun);
                mesh.Sweep(p+P(.125f*s,-.007f,.33f),p+P(.158f*s,-.081f,.368f),
                    p+P(.114f*s,-.123f,.405f),.037f,.003f,cream,white);
                V cheek=p+P(.159f*s,.014f,.314f);
                V whisker=p+P(.412f*s,.033f,.285f);
                mesh.Sweep(cheek,p+P(.346f*s,-.155f,.43f),whisker,.021f,.016f,bronze,sun);
                mesh.Sweep(whisker,whisker+P(0,.111f,-.066f),whisker+P(-.078f*s,.072f,-.098f),.016f,.003f,sun,gold);
                for(int i=0;i<3+rank;i++)
                {
                    V a=p+P(.183f*s,.138f-.061f*i,.096f);
                    V b=a+P((.178f+.021f*rank)*s,-.009f-i*.015f,-.096f);
                    V e=p+P((.356f+.034f*rank)*s,.305f-.113f*i,-.266f+.01f*i);
                    mesh.Plume(a,b,e,P(s,.64f,.7f),.123f,i%2==0?scarlet:wood,i%2==0?fire:red,gold);
                }
                V baseHorn=p+P(.158f*s,.146f,-.083f);
                V end=p+P((.224f+.033f*rank)*s,.405f+.053f*rank,-.257f);
                Curl(baseHorn,p+P(.304f*s,.31f,-.068f),end,.079f,bronze,horn);
                if(rank>0)
                    Curl(V.Lerp(baseHorn,end,.38f),p+P(.405f*s,.285f,-.126f),p+P(.367f*s,.387f,-.158f),.051f,gold,cream);
                if(rank==2)
                    Curl(baseHorn,p+P(.062f*s,.397f,-.195f),p+P(.118f*s,.532f,-.308f),.067f,bronze,sun);
            }
            mesh=moving;
            pivot=p+P(0,-.139f,.095f);
            Sphere(pivot+P(0,-.028f,.129f),P(.176f,.067f,.181f),scarlet,16);
            Sphere(pivot+P(0,.005f,.161f),P(.165f,.047f,.151f),gold,16);
            Sphere(pivot+P(0,.03f,.141f),P(.14f,.029f,.125f),wood,12);
            for(int i=-1;i<=1;i++)
                Curl(pivot+P(i*.067f,-.046f,.247f),pivot+P(i*.065f,-.161f,.208f),pivot+P(i*.065f,-.168f,.122f),.042f,gold,fire);
            muzzle=p+P(0,-.074f,.412f);
        }

        void Mortar()
        {
            // Turquoise bronze, deep indigo bore and a ceremonial vermilion banner.
            V p=Y*(deck+.257f);
            C patina=Pigment(0x0a877e,.45f);
            V dir=P(0,.81915f,.57358f), up=V.Cross(dir,X);
            float length=.415f+rank*.057f;
            Sphere(p-Y*.082f,P(.32f,.162f,.277f),wood,14);
            Disc(p-Y*.108f,.301f,.058f,gold);
            foreach(int s in Both)
            {
                V a=p+X*(s*.225f);
                Sphere(a,P(.133f,.207f,.236f),tile,14);
                Tube(a+X*(s*.066f),a+X*(s*.127f),.189f,bronze,10);
                Tube(a+X*(s*.115f),a+X*(s*.161f),.163f,gold,10);
                Tube(a+X*(s*.153f),a+X*(s*.182f),.131f,ink,10);
                Gem(a+X*(s*.184f),P(.055f,.111f,.11f),jade,ice);
                var bottom=a+P(.024f*s,-.105f,-.127f);
                V tip=bottom+P(.102f*s,.419f+.134f*rank,-.09f);
                mesh.Sweep(bottom,V.Lerp(bottom,tip,.45f),tip,.031f,.018f,wood,gold);
                Bead(tip,.041f,sun);
                for(int i=0;i<=rank;i++)
                {
                    V v=tip-Y*(.052f+i*.106f);
                    mesh.Plume(v,v+P(.11f*s,.069f,-.131f),v+P(.084f*s,-.078f,-.238f),
                        X*s+Z*.6f,.101f,red,i==0?fire:wood,gold);
                }
            }
            pivot=p;
            mesh=moving;
            V At(float f)=>p+dir*f;
            Tube(At(-.155f),At(length-.072f),.217f,patina,16,1.04f);
            Tube(At(.03f),At(.099f),.235f,bronze);
            Tube(At(.088f),At(.126f),.238f,gold);
            for(int i=0;i<8;i++)
            {
                V v=Q.AngleAxis(i*45,dir)*X;
                V start=At(.092f)+v*.191f;
                V end=At(length-.09f)+v*.216f;
                mesh.Plume(start,(start+end)*.5f+v*.045f,end,v,.092f,tile,jade,gold);
            }
            var crown=At(length);
            var basis=Axis(dir);
            mesh.Body(crown,basis,V.one,20,bronze,R(-.126f,.216f),R(-.075f,.273f),R(-.024f,.272f));
            mesh.Body(crown,basis,V.one,20,gold,R(-.062f,.272f),R(-.028f,.284f),R(.023f,.271f),R(.044f,.248f));
            mesh.Body(crown,basis,V.one,20,tile,R(.044f,.248f),R(.053f,.218f),R(.046f,.194f));
            mesh.Body(crown,basis,V.one,20,gold,R(.046f,.194f),R(.041f,.172f),R(.018f,.158f));
            mesh.Body(crown,basis,V.one,20,ink,R(.018f,.158f),R(-.067f,.146f),R(-.069f,0));
            Tube(crown-dir*.068f,crown-dir*.051f,.122f,wood,16);
            Tube(crown-dir*.051f,crown-dir*.043f,.084f,fire,16);
            for(int i=0;i<8;i++)
            {
                V radial=Q.AngleAxis(i*45,dir)*up;
                V jewel=crown+dir*.052f+radial*.221f;
                Bead(jewel,.026f,(i%2==0||rank==2)?sun:jade);
            }
            muzzle=crown+dir*.069f;
        }

        internal static void Bake(int type,int grade,string key)
        {
            var art=new CourtyardTowerArt {rank=grade};
            art.Pedestal(type);
            if (grade > 0) art.UpperGrade(type);
            else switch(type)
            {
                case 1: art.Rotor(); break;
                case 2: art.Rockets(); break;
                case 3: art.Gourd(); break;
                case 4: art.Thunder(); break;
                case 5: art.Dragon(); break;
                case 6: art.Mortar(); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(type));
            }

            var path=Models+key+".asset";
            var prefab=Prefabs+key+".prefab";
            var root=PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var view=root.GetComponent<BattleModel>();
                var yaw=view.YawPivot;
                var layer=yaw.Find("Mechanism");
                if (!layer)
                {
                    layer=new GameObject("Mechanism",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                    layer.SetParent(yaw,false);
                    var renderer=layer.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial=yaw.GetComponent<MeshRenderer>().sharedMaterial;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows=false;
                }
                var existing=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
                var body=existing.Single(m=>m.name==key);
                var plinth=existing.Single(m=>m.name=="Base");
                var motion=existing.FirstOrDefault(m=>m.name=="Mechanism");
                if (!motion)
                {
                    motion=new Mesh{name="Mechanism"};
                    AssetDatabase.AddObjectToAsset(motion,path);
                }
                PaintMesh.ShadeAssembly(art.foot,art.head,art.moving);
                art.foot.Finish(plinth,V.zero);
                art.head.Finish(body,V.zero);
                art.moving.Finish(motion,art.pivot);
                layer.localPosition=art.pivot;
                layer.GetComponent<MeshFilter>().sharedMesh=motion;
                if (grade > 0) art.Mount(yaw,motion);
                view.Parts=root.GetComponentsInChildren<MeshRenderer>();
                view.FxOrigin.localPosition=art.muzzle;
                view.UiAnchor.localPosition=Y*(Max(body.bounds.max.y,motion.bounds.max.y+art.pivot.y)+.066f);
                AssetDatabase.SaveAssetIfDirty(body);
                PrefabUtility.SaveAsPrefabAsset(root,prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        }

        internal static void BakeFlights()
        {
            foreach(var name in new[]{"SkyArrow","EmberShell","JadeDrop"})
            {
                var art=new CourtyardTowerArt();
                art.mesh=art.moving;
                switch(name)
                {
                    case "SkyArrow": art.SkyArrow(V.zero,Z,.87f); break;
                    case "EmberShell":
                        art.Sphere(V.zero,P(.131f,.131f,.152f),ink,12);
                        art.Tube(-Z*.031f,Z*.032f,.139f,gold);
                        art.Bead(Z*.137f,.046f,fire);
                        art.Tube(-Z*.159f,-Z*.109f,.074f,fire);
                        break;
                    case "JadeDrop":
                        art.Sphere(V.zero,P(.085f,.085f,.123f),green,10);
                        art.Bead(P(-.033f,.05f,.046f),.034f,lime);
                        art.Curl(-Z*.025f,-Z*.117f,-Z*.236f,.066f,green,lime);
                        break;
                }
                var path=Models+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!m)
                {
                    m=new Mesh {name=name};
                    AssetDatabase.CreateAsset(m,path);
                }
                art.mesh.Finish(m,V.zero);
                AssetDatabase.SaveAssetIfDirty(m);
            }
        }
    }
}
