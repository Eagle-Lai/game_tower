# Read native Maya 2025 ASCII saves without evaluating any scene commands.
from pathlib import Path
import collections
import hashlib
import re
import csv
import json
import math

if not __debug__:
    raise RuntimeError("Run without -O")
directory = Path(__file__).resolve().parent
project = directory.parents[1]

def vectors(section, key, size, kind):
    stream = []
    for m in re.finditer(r'"' + re.escape(key) + r'\[(\d+)(?::(\d+))?\]"\s*(?:-type\s+"\w+")?([^;]+);', section):
        start = int(m[1])
        stop = int(m[2] or start) + 1
        assert start == len(stream)
        values = list(map(kind, m[3].split()))
        assert len(values) == size * (stop - start)
        stream.extend(tuple(values[i:i+size]) for i in range(0,len(values),size))
    assert stream, key
    return stream

def mesh(section):
    verts = vectors(section, ".vt", 3, float)
    edges = vectors(section, ".ed", 3, int)
    uv = vectors(section, ".uvst[0].uvsp", 2, float)
    if '".clst[0].clsp[' in section:
        paint = vectors(section, ".clst[0].clsp", 4, float)
        assert all(0 <= v <= 1 for rgba in paint for v in rgba)
        assert all(0 < rgba[3] < .97 for rgba in paint)
    assert all(0 <= u <= 1 and 0 <= v <= 1 for u,v in uv)
    padding = min(min(c * 16 % 1, 1 - c * 16 % 1) for v in uv for c in v) * 32
    assert padding > 6
    sides = collections.Counter()
    triangles = 0
    faces = re.findall(r'\bf (\d+)\s+([0-9\s-]+)\bmu 0 (\d+)\s+([0-9\s]+)',section)
    assert len(faces) == len(re.findall(r'\bf \d+',section))
    for n, ee, nc, uc in faces:
        ids = list(map(int, ee.split()))
        us = [uv[int(k)] for k in uc.split()]
        assert len(ids)==int(n)==int(nc)==len(us) and len(ids)>=3
        assert len({(int(u*16),int(v*16)) for u,v in us})==1
        assert abs(sum(u0*v1-v0*u1 for (u0,v0),(u1,v1) in zip(us,us[1:]+us[:1])))>1e-9
        chain=[]
        for e in ids:
            a,b,s=edges[e if e>=0 else -1-e]
            assert s in (0,1) and 0<=a<len(verts) and 0<=b<len(verts) and a!=b
            chain.append((a,b) if e>=0 else (b,a))
            sides[e]+=1
        assert all(a[1]==b[0] for a,b in zip(chain,chain[1:]+chain[:1]))
        assert len(set(j for j,k in chain))==len(ids)
        coords=[verts[j] for j,k in chain]
        for i in range(1,len(coords)-1):
            a,b,c=coords[0],coords[i],coords[i+1]
            x,y,z=(k-j for j,k in zip(a,b))
            u,v,w=(k-j for j,k in zip(a,c))
            assert math.hypot(y*w-z*v,z*u-x*w,x*v-y*u)>1e-7
            triangles+=1
    assert all(sides[k]==1 and sides[-k-1]==1 for k in range(len(edges)))
    return dict(vertices=len(verts),edges=len(edges),hardEdges=sum(s==0 for _,_,s in edges),faces=len(faces),triangles=triangles,uv=len(uv),minPaddingPx=round(padding,3))

def scan():
    result={}
    with (directory/"AssetIndex.csv").open(encoding="utf-8-sig") as f:
        for row in csv.DictReader(f):
            src=project/row["可编辑源"]
            data=src.read_bytes()
            ma=data.decode("utf-8",errors="replace")
            names=re.findall(r'^createNode (?:mesh|transform) -n "([^"]+)"',ma,re.M)
            assert names[0]==row["3D资源名"] and len(names)==len(set(names)),src
            parts={}
            for section in re.split(r'^createNode ',ma,flags=re.M):
                if section.startswith("mesh "):
                    key=re.match(r'mesh -n "([^"]+)" -p "([^"]+)"',section)[2]
                    assert key not in parts
                    parts[key]=mesh(section)
            assert len(parts)==int(row["渲染器数"]),src
            assert sum(v["triangles"] for v in parts.values())==int(row["三角面"]),src
            result[names[0]]=dict(sha256=hashlib.sha256(data).hexdigest(),parts=parts)
    return result

if __name__=="__main__":
    print(json.dumps(scan(),indent=2))
