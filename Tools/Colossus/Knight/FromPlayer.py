"""Run after Extract.py. Supply the owner's original Windows CyberVeil_Data folder.
Requires numpy and UnityPy 1.25.2. Keeps all texture seams and the Level 1 scale.
"""
from io import BytesIO
from pathlib import Path
import struct
import sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from Weights import skin

level=UnityPy.load(str(Path(sys.argv[1])/'level1'))
meshes={}
for obj in level.objects:
    if obj.type.name!='GameObject':
        continue
    go=obj.read()
    if go.m_Name not in ('Mesh','polySurface265','polySurface266','polySurface267'):
        continue
    t=go.m_Component[0].component.deref().read()
    parent=t.m_Father.deref().read().m_GameObject.deref().read().m_Name if t.m_Father.path_id else ''
    if parent not in ('CyberKnight','BackAxe2'):
        continue
    for link in go.m_Component:
        part=link.component.deref()
        if part.type.name not in ('MeshFilter','SkinnedMeshRenderer'):
            continue
        mesh=part.read().m_Mesh.deref().read()
        h=MeshHandler(mesh)
        h.process()
        pos=np.array(h.m_Vertices)[:,:3]
        n=np.array(h.m_Normals)[:,:3]
        uv=np.array(h.m_UV0)[:,:2]
        tri=np.concatenate([np.array(v).reshape(-1,3) for v in h.get_triangles()]).astype('<i4')
        assert len(uv)==len(pos) and tri.min()>=0 and tri.max()<len(pos)
        a,b,c=pos[tri].transpose(1,0,2)
        if np.sum(np.cross(b-a,c-a)*n[tri[:,0]])<0:
            tri=tri[:,::-1].copy()
        local=t.m_LocalPosition
        meshes[go.m_Name]=pos,n,uv,tri,np.array([local.x,local.y,local.z])
        if parent=='CyberKnight':
            scale=t.m_LocalScale.x
            s=t.m_Father.deref().read().m_LocalScale
            native=np.array([s.x,s.y,s.z])*scale

pos,n,uv,tri,_=meshes.pop('Mesh')
assert len(pos)==135678 and len(meshes)==3
# Use the FBX preview's joint space, then apply the measured three-axis scale at the rig root.
factor=1.93/np.ptp(pos[:,1])
body=pos*factor-[0,pos[:,1].min()*factor,.139]
assert abs(np.ptp(pos[:,1])*native[1]-1.315045)<.0002
bind=skin(body[:,[0,2,1]]*[-1,-1,1]/(factor/100)+[0,-.17,.014])
pivots=Path('Build/Stock/Knight/CyberKnight.bytes').read_bytes()[8:152]
assert len(pivots)==144
def write(parts,rig=False):
    stream=BytesIO()
    stream.write(struct.pack('<ii',sum(len(p[0]) for p in parts),len(parts)))
    if rig:
        stream.write(pivots)
        stream.write((native/factor).astype('<f4').tobytes())
    for p,n,uv,_ in parts:
        floats=np.column_stack([p,n,uv]).astype('<f4')
        assert np.isfinite(floats).all()
        if rig:
            stream.write(np.column_stack([floats.view('u1'),bind]).tobytes())
        else:
            stream.write(floats.tobytes())
    offset=0
    for p,n,uv,faces in parts:
        stream.write(struct.pack('<i',faces.size))
        stream.write((faces+offset).astype('<i4').tobytes())
        offset+=len(p)
    return stream.getvalue()

knight=write([(body,n,uv,tri)],True)
parts=[]
# A quarter-turn around the handle puts the cutting edge on the rig's forward axis.
for key in sorted(meshes):
    v,n,uv,tri,centre=meshes[key]
    v=v+(centre-meshes['polySurface265'][4])*100
    v=(v+[0,4.05,0])*.104
    parts.append((v[:,[2,1,0]]*[-1,1,1],n[:,[2,1,0]]*[-1,1,1],uv,tri))
axe=write(parts)
out=Path('Assets/Colossus/Resources/Knight')
print('Body',len(pos),'bounds',np.ptp(pos,axis=0)*native,'scale',native/factor)
print('Axe',len(parts),'parts',np.ptp(np.vstack([p[0] for p in parts]),axis=0)*native/factor)
(out/'CyberKnight.bytes').write_bytes(knight)
(out/'ArcaneAxe.bytes').write_bytes(axe)

