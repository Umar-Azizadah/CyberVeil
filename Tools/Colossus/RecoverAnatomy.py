"""Read Level 1 from the developer's own Windows build. Keep generated meshes local.
Python 3.13, numpy and UnityPy 1.25.2. Pass CyberVeil_Data as the first argument."""
from pathlib import Path
import UnityPy,struct,sys
src=Path(sys.argv[1])
import math, numpy as np
from UnityPy.helpers.MeshHelper import MeshHandler
def vec(v):return np.array([v.x,v.y,v.z],float)
def mat(t):
 x,y,z,w=t.m_LocalRotation.x,t.m_LocalRotation.y,t.m_LocalRotation.z,t.m_LocalRotation.w
 m=np.eye(4);m[:3,3]=vec(t.m_LocalPosition)
 m[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])*vec(t.m_LocalScale)
 return m
def scan(lev):
 e=UnityPy.load(str(src/f'level{lev}'))
 tr={};go={};mesh={};ren={};other={};data={}
 for o in e.objects:
  typ=o.type.name
  if typ not in ('GameObject','Transform','MeshFilter','MeshRenderer','Light','Terrain','Mesh'):continue
  p=o.read()
  if typ=='GameObject':go[o.path_id]=p.m_Name
  elif typ=='Transform':tr[o.path_id]=p
  elif typ=='MeshFilter':mesh[p.m_GameObject.path_id]=p.m_Mesh
  elif typ=='MeshRenderer':ren[p.m_GameObject.path_id]=p
  elif typ=='Mesh':data[o.path_id]=p
  else:other[p.m_GameObject.path_id]=p
 def world(i):
  t=tr[i];m=mat(t);s=go[t.m_GameObject.path_id]
  if t.m_Father.path_id in tr:
   a,b=world(t.m_Father.path_id);m=a@m;s=b+'/'+s
  return m,s
 return [(world(i),mesh.get(t.m_GameObject.path_id),ren.get(t.m_GameObject.path_id),other.get(t.m_GameObject.path_id)) for i,t in tr.items()],data

rows,_=scan(1)
assemblies={};cache={}
def take(key,row,slot,angle=0):
 (m,name),ptr,r,v=row
 k=(ptr.m_FileID,ptr.m_PathID)
 if k not in cache:
  h=MeshHandler(ptr.deref().read());h.process()
  cache[k]=h,h.get_triangles()
 h,sets=cache[k]
 start=r.m_StaticBatchInfo.firstSubMesh;count=r.m_StaticBatchInfo.subMeshCount
 tri=np.concatenate([np.array(t,dtype=int).ravel() for t in sets[start:start+count] if len(t)] if count else [np.array(t,dtype=int).ravel() for t in sets if len(t)])
 ids,idx=np.unique(tri,return_inverse=True)
 xyz=np.array(h.m_Vertices)[ids,:3]
 normals=np.array(h.m_Normals)[ids,:3]
 uv=np.array(h.m_UV0)[ids,:2] if h.m_UV0 else np.zeros((len(ids),2))
 if not count:
  xyz=xyz@m[:3,:3].T+m[:3,3]
  normals=normals@np.linalg.inv(m[:3,:3])
 a=math.radians(angle);co,si=math.cos(a),math.sin(a)
 rot=np.array([[co,0,-si],[0,1,0],[si,0,co]])
 normals=normals@rot
 normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],.00001)
 assemblies.setdefault(key,[]).append((slot,np.column_stack((xyz@rot,normals,uv)),idx.astype('<i4')))
for row in rows:
 (m,name),ptr,r,v=row
 if name=='MainTerrain':
  hd=v.m_TerrainData.deref().read_typetree()['m_Heightmap']
  heights=np.array(hd['m_Heights'],dtype='<i2')
  assert hd['m_Resolution']==513 and hd['m_Scale']['y']==200
 if not ptr:continue
 n=name.split('/')[-1]
 if name.startswith('MainTerrain/Scifi Corridor/'):
  if n in ['Ring Circle','Wall Part','Pipe','Air Win','Floor Edge']:take('Ribs',row,0 if n in ('Pipe','Ring Circle') else 1,-26.96)
  if n=='Floor':take('Grate',row,2,-26.96)
 if name.startswith('Cleanser/Scene 1/GateAnimation/') and n in ['Gate','AnneauGate']:take('Cleanser',row,0,20.5)
 if name.startswith('MainTerrain/Sci-fi building 2/'):take('Lung',row,1 if n in ('pipes','base2') else 0)
 if name.startswith('MainTerrain/model (1)/'):take('Walker',row,0 if any(s in n for s in ('leg','corpus','LAMP','Cube.001','arc_','Cube.002')) else 1)
 if name.startswith('Golem/') and '/crystal_bundle (1)/' in name:take('Shard',row,4)
 if name.startswith('MainTerrain/'):
  for label,key,slot in [('Encient_Rocks_Scene/TreeLOWPOLY','Thorn',5),('Encient_Rocks_Scene/Plant','Bush',5),('Encient_Rocks_Scene/Plant.001','Fern',5),('AncientRuins_Scene/AncientRuins_Sword','Relic',0),('AncientRuins_Scene/AncientRuins_Shell (3)','Husk',0),('Encient_Rocks_Scene/Stone_Sculpture','Icon',3),('Light_03 (1)','Lamp',6),('Pillar_A','Buttress',3),('pCylinder3003','Knuckle',0),('pCylinder3006','Joint',0),('building_02_fbx.FBX (2)','Turret',0),('Floor Plating/plate02_f (11)','Scab',7),('BackgroundRestore/Rocks (10)/Rocks.000','Cliff',3),('Stylized_Rock','Boulder',3),('rocksSet1/rock3','Stone',3),('rocksSet1/rock6','StoneB',3),('AncientRuins_Scene/AncientRuins_Rock1','Small',3)]:
   if name=='MainTerrain/'+label:take(key,row,slot)
# Pivot each recovered assembly at the centre of its footprint, keep all internal offsets.
out=Path('Assets/Colossus/Resources/Anatomy.bytes')
expected={'Husk','Walker','Lung','Ribs','Grate','Cleanser','Thorn','Scab','Small','Bush','Fern','Lamp','Turret','Stone','Shard','Relic','Boulder','Buttress','Knuckle','Joint','Icon'}
assert expected <= set(assemblies),expected-set(assemblies)
with out.open('wb') as f:
 f.write(heights.tobytes())
 f.write(struct.pack('<i',len(assemblies)))
 for key,parts in sorted(assemblies.items()):
  bounds=np.vstack([v[:,:3] for _,v,_ in parts])
  anchor=(bounds.min(0)+bounds.max(0))/2;anchor[1]=bounds[:,1].min()
  print(key,len(bounds),np.ptp(bounds,axis=0).round(2))
  f.write(bytes([len(key)])+key.encode('ascii'))
  f.write(struct.pack('<i',len(parts)))
  for slot,data,idx in parts:
   data[:,:3]-=anchor
   f.write(struct.pack('<iii',slot,len(data),len(idx)))
   f.write(data.astype('<f4').tobytes());f.write(idx.tobytes())
