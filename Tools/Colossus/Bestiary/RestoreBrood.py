"""Owner-only import from the original Windows player. Run with Python, UnityPy
1.25.2 and numpy. Arguments are the CyberVeil_Data and recovered project folders.
Generated art stays local like Restore.ps1. Never copy a duplicate source GUID.
"""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import struct
import sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler


def transform(t):
    q = t.m_LocalRotation
    x,y,z,w = q.x,q.y,q.z,q.w
    m = np.eye(4)
    m[:3,:3] = [[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]
    for i,k in enumerate("xyz"):
        m[:3,i] *= getattr(t.m_LocalScale,k)
        m[i,3] = getattr(t.m_LocalPosition,k)
    return m


def part(index,root):
    obj = objects[index]
    t = obj.m_Component[0].component.read()
    m = np.eye(4)
    while t.m_GameObject.path_id != root:
        m = transform(t) @ m
        t = t.m_Father.read()
    source = next(c.component.read().m_Mesh.read() for c in obj.m_Component
                  if c.component.type.name in ("SkinnedMeshRenderer","MeshFilter"))
    h = MeshHandler(source)
    h.process()
    p = np.array(h.m_Vertices)[:,:3] @ m[:3,:3].T + m[:3,3]
    n = np.array(h.m_Normals)[:,:3] @ np.linalg.inv(m[:3,:3])
    uv = np.array(h.m_UV0)[:,:2]
    faces = np.array(h.get_triangles()[0],dtype="<i4")
    if root == 103 and len(faces)>1000:
        # Collapse the original mask's subpixel bevel loops into a single LOD
        # in head-bone coordinates. Preserve hard normals and atlas seams.
        key = np.hstack((p/.007, n/np.linalg.norm(n,axis=1)[:,None], uv*8))
        _,ids,remap = np.unique(np.round(key),axis=0,return_index=True,return_inverse=True)
        p,n,uv = p[ids],n[ids],uv[ids]
        faces = remap.reshape(-1)[faces]
        faces = faces[(np.diff(np.sort(faces,axis=1),axis=1)>0).all(axis=1)]
    n /= np.maximum(1e-8,np.linalg.norm(n,axis=1)[:,None])
    a,b,c = p[faces].transpose(1,0,2)
    if np.sum(np.cross(b-a,c-a)*n[faces[:,0]])<0:
        faces = faces[:,::-1]
    return np.hstack((p,n,uv)),faces


def group(name,root,*indices):
    vertices,triangles = [],[]
    count = 0
    for index in indices:
        v,t = part(index,root)
        vertices.append(v)
        triangles.append(t+count)
        count += len(v)
    v,t = np.vstack(vertices),np.vstack(triangles)
    assert v.shape==(count,8) and count<65535 and t.min()>=0 and t.max()<count and np.isfinite(v).all()
    buffer.write(struct.pack("<ii",count,t.size))
    buffer.write(v.astype("<f4").tobytes())
    buffer.write(t.astype("<u2").tobytes())
    print(name,count,"vertices",len(t),"triangles")


player,project = map(Path,sys.argv[1:])
assets = Path(__file__).resolve().parents[3]/"Assets"
dest = assets/"Colossus/Resources/Bestiary"
mesh = project/"Assets/Art/Characters/MonsterPack3D/Meshes/Bat.fbx"
meta = mesh.with_suffix(".fbx.meta")
assert sha256(mesh.read_bytes()).hexdigest()=="df565910a7daeb7ccf0aa2da98bbb0ab6064a85baa5034dbdcd7dcd5ae446619"
assert sha256(meta.read_bytes()).hexdigest()=="0c2b908c4f1a273d89c0c6f0b08515760a045446cf25d343881fb749bdd96ddb"
if (assets/"Art/Characters/MonsterPack3D/Meshes/Bat.fbx.meta").exists():
    raise RuntimeError("The original Bat meta is already in the project. Check for duplicate GUIDs.")
file = UnityPy.load(str(player/"sharedassets2.assets"))
objects = {o.path_id:o.read() for o in file.objects if o.type.name=="GameObject"}
for i,name in [(69,"Bat"),(103,"head"),(147,"Kroenen Mask (1)"),(160,"slimeEnhanced"),
               (140,"pSphere1"),(115,"SHEILD_DRAGON_ENGINE")]:
    assert objects[i].m_Name==name
buffer = BytesIO()
buffer.write(b"CVB1")
group("Slime",160,140)
group("Gauntlets",160,54,113)
group("Heart",160,190)
group("Dragon shield",115,115)
group("Mask",103,51,131)
group("Breather",103,42,73,97,171,194)
imports = {
    meta.name:meta.read_bytes(),
    mesh.name:mesh.read_bytes(),
    "Brood.bytes":buffer.getvalue(),
    "Veil.png":(assets/"Vfx/Particles/Matthew Guz/Slash Effects FREE/Textures/5-Fire_.png").read_bytes(),
    "Dragon.png":(assets/"Art/Characters/Shield/LOWgood_default_BaseColor.png").read_bytes(),
    "Slime.png":(assets/"Art/Characters/slimeEnemy/UV_slime.png").read_bytes()
}
for action in ("Flap","Down"):
    clip = assets/f"Art/Characters/MonsterPack3D/Animations/Bat/SA_Bat_{action}.anim"
    imports[clip.name] = clip.read_bytes()
for name,data in imports.items():
    path = dest/name
    if path.exists() and path.read_bytes()!=data:
        raise RuntimeError(f"Check existing local import at {path} before replacing it")
dest.mkdir(parents=True,exist_ok=True)
for name,data in imports.items():
    if not (dest/name).exists():
        (dest/name).write_bytes(data)
