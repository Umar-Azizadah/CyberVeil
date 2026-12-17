"""Blender 5.2 -b --factory-startup -P Tools/Colossus/RecoverStone.py -- path/to/rocksSet1.fbx
blocky Rocks by DJMaesen / bumstrum, CC BY. See docs/Colossus.md."""
import bpy, sys, pathlib, hashlib
src = pathlib.Path(sys.argv[-1])
assert src.name == 'rocksSet1.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
print('STONE',hashlib.sha256(src.read_bytes()).hexdigest(),len(meshes),sum(len(o.data.loop_triangles) for o in meshes))
for o in meshes:print(o.name,tuple(o.dimensions))
if sum(len(o.data.loop_triangles) for o in meshes)!=6030:raise ValueError('Check source model')
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:o.select_set(True)
bpy.context.view_layer.objects.active=meshes[0]
bpy.ops.object.join()
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='LOOSE')
bpy.ops.object.mode_set(mode='OBJECT')
out=pathlib.Path.cwd()/'Assets/Colossus/Resources/Stones'
out.mkdir(parents=True,exist_ok=True)
objs=sorted([o for o in bpy.context.scene.objects if o.type=='MESH'],key=lambda o:-len(o.data.vertices))
for i,o in enumerate(objs[:6]):
 bpy.ops.object.select_all(action='DESELECT')
 o.select_set(True)
 bpy.context.view_layer.objects.active=o
 bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
 o.location=(0,0,0)
 o.data.materials.clear()
 o.scale*=1/max(o.dimensions)
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 bpy.ops.export_scene.fbx(filepath=str(out/f'Stone{i}.fbx'),use_selection=True,bake_anim=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True)
