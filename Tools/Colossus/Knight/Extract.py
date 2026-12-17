"""Prepare the CyberKnight pivots and preview meshes from the original project FBX.

Run from the Unity project directory with Blender --background --factory-startup
--python Tools/Colossus/Knight/Extract.py. No Blender add-ons or source edits.
The source scene stores paint as face-corner colours and has 23,527 unweighted
vertices. Bake that paint, rebind the suit to the existing joint pivots, and
share a single instance of the lighter arcane axe between the two hands.
"""
import bpy, pathlib, mathutils
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(pathlib.Path('Assets/Art/Characters/PLAYER/MAINPLAYER.fbx').resolve()), use_anim=False)

import numpy as np
import struct
def prop(src,field,n,dtype=np.float32):
    v=np.empty((len(src),n),dtype=dtype)
    src.foreach_get(field,v.ravel())
    return v
objects=[o for o in bpy.data.objects if o.type=='MESH']
hero=next(o for o in objects if 'Cyber' in o.name)
arm=bpy.data.objects['Armature']
axe=min(objects,key=lambda o:len(o.data.vertices))
def colors(m):
    loop=prop(m.loops,'vertex_index',1,np.int32).ravel()
    cs=prop(m.color_attributes[0].data,'color_srgb',4)
    v=np.zeros((len(m.vertices),4),dtype=np.float32)
    v[loop]=cs
    return v
world=prop(hero.data.vertices,'co',3)@np.array(hero.matrix_world)[:3,:3].T+np.array(hero.matrix_world)[:3,3]

target=pathlib.Path('Build/Stock/Knight')
target.mkdir(exist_ok=True,parents=True)
scale=1.93/np.ptp(world[:,2])
origin=np.array([0,world[:,2].min(),.17])
def unity(xyz):
    return (xyz[..., [0,2,1]]*[-1,1,-1]-origin)*scale

import sys
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent))
from Weights import skin

def export(o,is_body,ratio):
    # Decimate in bind space. Keep colours and shape without runtime modifiers.
    o.modifiers.clear()
    mod=o.modifiers.new('Budget','DECIMATE')
    mod.ratio=ratio
    obj=o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m=obj.to_mesh()
    m.calc_loop_triangles()
    assert len(m.vertices)<65536
    tri=prop(m.loop_triangles,'vertices',3,np.int32)[:,::-1].astype('<u2')
    coords=prop(m.vertices,'co',3)
    normals=prop(m.vertices,'normal',3)
    rgb=colors(m)
    if is_body:
        mat=np.array(o.matrix_world)
        xyz=coords@mat[:3,:3].T+mat[:3,3]
        pos=unity(xyz)
        normals=(normals@mat[:3,:3].T)[:,[0,2,1]]*[-1,1,-1]
        bind=skin(xyz)
        name='CyberKnight'
    else:
        # Native long axis +Y. Shift the grip to local zero and the longer
        # cutting edge to +Z for the wrist animation and the two trail anchors.
        pos=(coords+[0,.51,0])*[.69,.69,-.69]
        normals=normals*[1,1,-1]
        bind=np.empty((len(pos),0))
        name='ArcaneAxe'
    normals/=np.maximum(.00001,np.linalg.norm(normals,axis=1,keepdims=True))
    vertex=np.column_stack([pos,normals]).astype('<f4')
    paint=np.round(rgb*255).astype(np.uint8)
    data=np.column_stack([np.ascontiguousarray(vertex).view(np.uint8),paint,bind]).astype(np.uint8)
    assert np.isfinite(vertex).all() and tri.max()<len(pos)
    with (target/(name+'.bytes')).open('wb') as f:
        f.write(struct.pack('<II',len(pos),tri.size))
        if is_body:
            names=['Spine1','Spine2','Spine3','Head','LeftArm','LeftHand','RightArm','RightHand','LeftLeg','LeftFoot','RightLeg','RightFoot']
            for joint in names:
                p=arm.matrix_world@arm.data.bones[joint].head_local
                f.write(struct.pack('<fff',*unity(np.array(p))))
        f.write(data.tobytes())
        f.write(tri.tobytes())
    print(name,len(pos),'vertices',len(tri),'triangles',pos.min(axis=0),pos.max(axis=0))
    obj.to_mesh_clear()
export(hero,True,.36)
export(axe,False,.43)

