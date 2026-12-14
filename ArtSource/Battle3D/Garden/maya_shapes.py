"""Shared modeling tools for Maya 2025 standalone, dimensions in metres.
The drawing functions work in the battle's XZ coordinates. Only emit() mirrors
X on the way into Maya so the FBX is imported at exactly the planned location.
"""
from math import cos, sin, pi, tau
from maya import cmds
from maya.api import OpenMaya as om


def color(c, gain=1):
    if isinstance(c, str):
        c = tuple(int(c[i:i+2],16)/255 for i in (0,2,4))
    return tuple(min(1., v*gain) for v in c)


def mix(a, b, t):
    return tuple(x+(y-x)*t for x, y in zip(color(a), color(b)))


class Form:
    """One named Maya shape with face topology, UVs and vertex paint."""
    def __init__(self):
        self.points, self.rgba, self.uv, self.faces = [], [], [], []

    def v(self, p, paint, uv=None):
        if uv is None:
            x,y,z=p
            uv=(.5+.18*(x+.47*y), .5+.18*(z+.37*y))
        self.points.append(p)
        self.rgba.append(color(paint))
        self.uv.append(uv)
        return len(self.points)-1

    def face(self, *indices):
        self.faces.append(indices)

    def skin(self, rows, caps=True):
        """Stitch parallel profiles. The first and last may end in a pole."""
        for l,h in zip(rows, rows[1:]):
            n=max(len(l),len(h))
            for i in range(n):
                j=(i+1)%n
                if len(l)==1:
                    self.face(l[0],h[i],h[j])
                elif len(h)==1:
                    self.face(l[i],h[0],l[j])
                else:
                    self.face(l[i],h[i],h[j],l[j])
        if caps:
            if len(rows[0])>2:
                self.face(*rows[0])
            if len(rows[-1])>2:
                self.face(*reversed(rows[-1]))

    def box(self, p, size, paint, bevel=0, angle=0, top=1.0, foot=.89):
        """Horizontal chamfered timber or masonry. Bevel also eases the upper rim."""
        x,y,z=p
        a,b,d=[v*.5 for v in size]
        bevel=min(a*.48,b*.65,d*.48,bevel)
        rows=[]
        layers=[(-b,0,foot),(b,0,top)]
        if bevel:
            layers=[(-b,bevel*.55,foot*.86),(-b+bevel*.65,0,foot),
                    (b-bevel,0,top*.96),(b,bevel*.85,top*1.08)]
        ca,sa=cos(angle),sin(angle)
        for h,inset,gain in layers:
            w,r=a-inset,d-inset
            e=bevel
            if bevel:
                ring=[(w,-r+e),(w,r-e),(w-e,r),(-w+e,r),(-w,r-e),(-w,-r+e),(-w+e,-r),(w-e,-r)]
            else:
                ring=[(w,-r),(w,r),(-w,r),(-w,-r)]
            rows.append([self.v((x+xx*ca-zz*sa,y+h,z+zz*ca+xx*sa),color(paint,gain)) for xx,zz in ring])
        self.skin(rows)

    def turn(self, p, profile, n, paint, stretch=1., angle=0):
        """Lathe polygonal profiles around the vertical axis."""
        x,y,z=p
        rows=[]
        for k,item in enumerate(profile):
            h,r=item[:2]
            tint=item[2] if len(item)>2 else paint
            if not r:
                rows.append([self.v((x,y+h,z),tint)])
                continue
            rows.append([self.v((x+r*cos(a),y+h,z+r*sin(a)*stretch),tint)
                         for a in (angle+tau*i/n for i in range(n))])
        self.skin(rows)

    def sweep(self, path, radii, n, paint, roll=0, closed=False):
        """Tapered branches, roots, ridges and tiles with parallel-transport frames."""
        points=[om.MVector(*p) for p in path]
        rows=[]
        axis=None
        if not isinstance(radii,(list,tuple)):
            radii=[radii]*len(path)
        for k,pos in enumerate(points):
            tangent=(points[min(k+1,len(path)-1)]-points[max(0,k-1)]).normal()
            if axis is None:
                axis=om.MVector(1,0,0) if abs(tangent.x)<.9 else om.MVector(0,0,1)
            axis=(axis-tangent*(axis*tangent)).normal()
            bit=axis^tangent
            radius=radii[k]
            tint=paint[k] if isinstance(paint,list) else paint
            if radius<=0:
                rows.append([self.v(tuple(pos),tint)])
                continue
            row=[]
            for j in range(n):
                ang=tau*j/n+roll
                v=axis*cos(ang)+bit*sin(ang)
                row.append(self.v(tuple(pos+v*radius),color(tint, .94+.11*v.y-.035*v.x)))
            rows.append(row)
        if closed:
            rows.append(rows[0])
        self.skin(rows,not closed)

    def emit(self, name, parent, material, vertex_colors=True, smooth=54):
        """Create the editable Maya polygon object. Maya produces the final normals."""
        root=cmds.createNode('transform',name=name,parent=parent)
        sel=om.MSelectionList()
        sel.add(root)
        mesh=om.MFnMesh()
        # Maya FBX converts the handedness by reflecting X.
        sizes=[len(f) for f in self.faces]
        ids=[i for f in self.faces for i in reversed(f)]
        obj=mesh.create([om.MPoint(-100*x,100*y,100*z) for x,y,z in self.points],
                        sizes,ids,parent=sel.getDependNode(0))
        mesh=om.MFnMesh(obj)
        mesh.setName(name+'Shape')
        mesh.setUVs(*zip(*self.uv))
        mesh.assignUVs(sizes,ids)
        if vertex_colors:
            mesh.createColorSet('paint',False,om.MFnMesh.kRGBA)
            mesh.setCurrentColorSetName('paint')
            mesh.setVertexColors([om.MColor((*c,1.)) for c in self.rgba], list(range(len(self.points))))
            cmds.setAttr(root+'Shape.displayColors',True)
        cmds.sets(root,e=True,forceElement=material)
        cmds.polySoftEdge(root,angle=smooth,constructionHistory=False)
        return root
