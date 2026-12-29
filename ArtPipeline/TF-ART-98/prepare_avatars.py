"""Freeze existing neutral standing review poses, no new animation or game behavior."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;s.frame_set(126);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
original=list(s.objects); baked=[]
for rig in ('Claire_Rig','Ethan_Rig'):
 parts=[o for o in original if o.type=='MESH' and o.parent and o.parent.name==rig and not o.hide_render]
 objs=[]
 for o in parts:
  ev=o.evaluated_get(dg);m=bpy.data.meshes.new_from_object(ev,preserve_all_data_layers=True,depsgraph=dg);q=bpy.data.objects.new('Frozen '+o.name,m);s.collection.objects.link(q);q.matrix_world=ev.matrix_world.copy();objs.append(q)
 bpy.ops.object.select_all(action='DESELECT')
 for o in objs:o.select_set(True)
 bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join();o=bpy.context.object;o.name='ART98_Standing_'+rig.split('_')[0]
 points=[o.matrix_world@v.co for v in o.data.vertices];lo=min(v.z for v in points);hi=max(v.z for v in points);assert 1.4<hi-lo<2.1,(rig,lo,hi)
 mid=Vector(((min(v.x for v in points)+max(v.x for v in points))/2,(min(v.y for v in points)+max(v.y for v in points))/2,lo))
 for v in o.data.vertices:v.co=o.matrix_world@v.co-mid
 o.matrix_world.identity();baked.append(o);print(rig,len(parts),hi-lo)
for o in original:bpy.data.objects.remove(o,do_unlink=True)
for im in bpy.data.images:
 if im.users:assert im.packed_file
bpy.ops.wm.save_as_mainfile(filepath=str(d/'FrozenAvatars.blend'),compress=True)
