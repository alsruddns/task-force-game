"""Static original ART93 mesh articulated for visual-only neutral loop."""
import bpy,bmesh,sys,math,json,hashlib,struct
from pathlib import Path
from mathutils import Vector,Quaternion
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;o=bpy.data.objects['TF_ART93_InfectedCrow_ReducedCandidate'];original=Path(bpy.data.filepath)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(original)=='5e301adf30ae2994c039f5d54ea5574cc8ba13eafd5ca802bfd802fe0983dfca'
orig_points=[o.matrix_world@v.co for v in o.data.vertices]
# Recover disconnected authored surface groups in verified original geometry order.
bm=bmesh.new();bm.from_mesh(o.data);seen=set();groups=[]
for v in bm.verts:
 if v.index in seen:continue
 stack=[v];seen.add(v.index);g=[]
 while stack:
  u=stack.pop();g.append(u.index)
  for edge in u.link_edges:
   w=edge.other_vert(u)
   if w.index not in seen:seen.add(w.index);stack.append(w)
 groups.append(g)
bm.free();assert len(groups)==56
roles={'Body':[],'LeftWing':[],'RightWing':[]}
for i,g in enumerate(groups):
 role='LeftWing' if 8<=i<=24 else 'RightWing' if 25<=i<=41 else 'Body'
 if role!='Body':
  mean=sum(o.data.vertices[j].co.x for j in g)/len(g);assert mean<-.09 if role=='LeftWing' else mean>.09
 roles[role].extend(g)
assert sum(map(len,roles.values()))==1838
col=bpy.data.collections['ART93 reduced fantasy bird'];arm=bpy.data.armatures.new('ART95 visual motion armature');rig=bpy.data.objects.new('ART95_Crow_VisualRig',arm);col.objects.link(rig);bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig;bpy.ops.object.mode_set(mode='EDIT')
def bone(n,h,t,parent=None):
 b=arm.edit_bones.new(n);b.head=h;b.tail=t
 if parent:b.parent=arm.edit_bones[parent]
 return b
bone('Body',(0,0,0),(0,0,.45))
for sign,name in [(-1,'Left'),(1,'Right')]:
 bone(name+'Inner',(sign*.085,.015,.59),(sign*.48,.015,.59),'Body');bone(name+'Outer',(sign*.48,.015,.59),(sign*.96,.015,.59),name+'Inner')
bpy.ops.object.mode_set(mode='OBJECT')
names=['Body','LeftInner','LeftOuter','RightInner','RightOuter'];vg={n:o.vertex_groups.new(name=n) for n in names}
def smooth(x):
 x=max(0,min(1,x));return x*x*(3-2*x)
for i in roles['Body']:vg['Body'].add([i],1,'REPLACE')
for role in ('LeftWing','RightWing'):
 name=role.replace('Wing','')
 for idx in roles[role]:
  x=abs(o.data.vertices[idx].co.x)
  influence=smooth((x-.065)/.15)
  outer=smooth((x-.37)/.28)
  weights={'Body':1-influence,name+'Inner':influence*(1-outer),name+'Outer':influence*outer}
  for n,w in weights.items():
   if w>1e-8:vg[n].add([idx],w,'REPLACE')
# The original base mesh and surfaces are unchanged, only skin assignment in this clone.
mod=o.modifiers.new('ART95 visual deformation','ARMATURE');mod.object=rig;mod.use_deform_preserve_volume=True
o.name='TF_ART95_Crow_VisualMotionCandidate'
# Root object remains at original origin; artistic bob is a body bone pose only.
axis={}
for name in names:
 pb=rig.pose.bones[name];pb.rotation_mode='QUATERNION'
 axis[name]=(pb.bone.matrix_local.to_3x3().inverted()@Vector((0,1,0))).normalized()
for f in range(1,26):
 t=2*math.pi*(f-1)/24
 # Hand-authored cyclical aesthetic arcs, not a bird-flight or physics model.
 inner=math.radians(31*math.sin(t));outer=math.radians(12*(math.sin(t-.50)+math.sin(.50)))
 if f in (1,25):inner=outer=0
 for sign,name in [(1,'Left'),(-1,'Right')]:
  for suffix,v in [('Inner',inner),('Outer',outer)]:
   pb=rig.pose.bones[name+suffix];pb.rotation_quaternion=Quaternion(axis[name+suffix],sign*v);pb.keyframe_insert(data_path='rotation_quaternion',frame=f,group=name+suffix)
 body=rig.pose.bones['Body'];z=.026*(1-math.cos(t))
 if f in (1,25):z=0
 body.location=body.bone.matrix_local.to_3x3().inverted()@Vector((0,0,z));body.keyframe_insert('location',frame=f,group='Body')
rig.animation_data.action.name='ART95_NeutralWingLoop_24fps'
# Stable source neutral and evaluated seam checks.
def evaluated_points(frame):
 s.frame_set(frame);dg=bpy.context.evaluated_depsgraph_get();q=o.evaluated_get(dg);mesh=q.to_mesh();pts=[q.matrix_world@v.co for v in mesh.vertices];q.to_mesh_clear();return pts
start=evaluated_points(1);end=evaluated_points(25);err=max((a-b).length for a,b in zip(start,orig_points));seam=max((a-b).length for a,b in zip(start,end))
assert err<1e-5 and seam<1e-6
sum_error=max(abs(sum(g.weight for g in v.groups)-1) for v in o.data.vertices);assert sum_error<1e-6
sample=[]
for f in range(1,26):
 pts=evaluated_points(f);sample.append({'frame':f,'min_z':min(p.z for p in pts),'max_z':max(p.z for p in pts),'vertex_displacement_max':max((a-b).length for a,b in zip(start,pts))})
assert min(r['min_z'] for r in sample)>.01
assert max(r['vertex_displacement_max'] for r in sample)>.25
h=hashlib.sha256()
for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+'i'*len(p.vertices),*p.vertices))
assert h.hexdigest()=='c03a1f939339c87d3e252dc0b7ed0969c85e30fe3829747bc7103b796468cadf'
o.data.calc_loop_triangles();report={'original_source_sha256':sha(original),'geometry_sha256':h.hexdigest(),'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices),'material_slots':len(o.data.materials),'bones':names,'visual_groups':{k:len(v) for k,v in roles.items()},'weight_max_error':sum_error,'neutral_max_vertex_error':err,'loop_seam_max_vertex_error':seam,'sampled_frames':sample,'clip_frames':[1,25],'fps':24,'loop_duration_sec':1.0,'rig_root_translation':list(rig.location),'rig_root_rotation':list(rig.rotation_euler),'image_textures':len(bpy.data.images),'game_integration':False}
s.render.fps=24;s.frame_start=1;s.frame_end=24;s.frame_set(1)
s.render.engine='CYCLES';s.cycles.samples=12;s.cycles.use_denoising=False;s.cycles.device='CPU';s.cycles.seed=95;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=320;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART95_Crow_NeutralMotion.blend'),compress=True)
cam=s.camera
def view(vec,center,scale):
 p=Vector(center);cam.location=p+Vector(vec).normalized()*7;cam.rotation_euler=(p-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
for key,vec,center,sc in [('RTS',(-.36,-.64,1.68),(0,.08,.55),2.42),('Near',(-.80,-1.5,.82),(0,.08,.55),2.32)]:
 view(vec,center,sc)
 for i,f in enumerate(range(1,25,2)):
  s.frame_set(f);s.render.filepath=str(d/f'{key}_{i:02d}.png');bpy.ops.render.render(write_still=True)
report['render_count']=24;(d/'checks.json').write_text(json.dumps(report,indent=2));print('ART95 PASS',err,seam,report['visual_groups'])
