"""Original static fictional cosmic-horror game creature, art-only."""
import bpy,math,sys,json,hashlib,struct
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
out=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
asset=bpy.data.collections.new('ART90 original worm visual');stage=bpy.data.collections.new('Review studio only');s.collection.children.link(asset);s.collection.children.link(stage)
def link(o,c):
 for k in list(o.users_collection):k.objects.unlink(o)
 c.objects.link(o)
def mat(n,colors,rough=.63,noise=5,bump=.08,emission=0):
 m=bpy.data.materials.new(n);m.diffuse_color=(*colors[1],1);m.use_nodes=True;nd=m.node_tree.nodes;links=m.node_tree.links;p=nd['Principled BSDF'];p.inputs['Roughness'].default_value=rough
 if noise:
  tex=nd.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=noise;tex.inputs['Detail'].default_value=3;tex.inputs['Roughness'].default_value=.67
  tc=nd.new('ShaderNodeTexCoord');links.new(tc.outputs['Object'],tex.inputs['Vector']);r=nd.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(*colors[0],1);r.color_ramp.elements[1].color=(*colors[1],1);r.color_ramp.elements[0].position=.18;r.color_ramp.elements[1].position=.83
  links.new(tex.outputs['Fac'],r.inputs[0]);links.new(r.outputs['Color'],p.inputs['Base Color'])
  b=nd.new('ShaderNodeBump');b.inputs['Distance'].default_value=.045;b.inputs['Strength'].default_value=bump;links.new(tex.outputs['Fac'],b.inputs['Height']);links.new(b.outputs['Normal'],p.inputs['Normal'])
 else:p.inputs['Base Color'].default_value=(*colors[1],1)
 if emission:p.inputs['Emission Color'].default_value=(*colors[1],1);p.inputs['Emission Strength'].default_value=emission
 return m
# Muted original palette in keeping with ART74–76's charcoal/organic direction.
back=mat('ART90 dark bruised violet',((.013,.010,.017),(.065,.037,.057)),.72,5,.23)
belly=mat('ART90 ashen mauve folds',((.027,.020,.026),(.125,.076,.085)),.72,7,.16)
crest=mat('ART90 purple-gray raised organic crests',((.020,.018,.028),(.10,.075,.105)),.65,8,.22)
deep=mat('ART90 shadowed gray sockets',((.012,.013,.017),(.07,.047,.06)),.8,9,.12)
eye=mat('ART90 muted pale amber eye motif',((.11,.12,.095),(.34,.39,.29)),.50,0,0,.045)
ivory=mat('ART90 pale lilac crest edge',((.036,.025,.037),(.14,.101,.135)),.7,9,.12)
def mesh(n,verts,faces,mats,indices):
 d=bpy.data.meshes.new(n+'_Mesh');d.from_pydata(verts,[],[tuple(reversed(f)) for f in faces]);d.update();o=bpy.data.objects.new(n,d);asset.objects.link(o)
 for m in mats:d.materials.append(m)
 for i,p in enumerate(d.polygons):p.material_index=indices[i];p.use_smooth=True
 return o
def sample(ctrl,t):
 k=t*(len(ctrl)-1);i=min(int(k),len(ctrl)-2);u=k-i
 a,b,c,d=[Vector(ctrl[j]) for j in [max(0,i-1),i,i+1,min(i+2,len(ctrl)-1)]]
 return .5*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u)
def basis(ctrl,t):
 p=sample(ctrl,t);tangent=(sample(ctrl,min(1,t+.002))-sample(ctrl,max(0,t-.002))).normalized()
 ref=Vector((0,0,1))
 if abs(tangent.dot(ref))>.91:ref=Vector((0,1,0))
 side=tangent.cross(ref).normalized();up=side.cross(tangent).normalized()
 return p,tangent,side,up
def body_frame(t):
 p,tan,side,up=basis(controls,t);r=p.w
 return p.to_3d(),tan.to_3d().normalized(),side.to_3d().normalized(),up.to_3d().normalized(),r
# 4D catmull sample uses XYZ center and radius independently.
controls=[(-3.4,-.78,.27,.12),(-2.7,-.98,.48,.41),(-1.85,-.85,.62,.57),(-.94,-.43,.70,.64),(-.10,.33,.82,.69),(.68,1.02,1.03,.73),(1.23,1.38,1.59,.72),(1.19,1.27,2.34,.64),(.94,.83,2.98,.67),(.57,.21,3.25,.61),(.43,-.51,3.13,.40),(.42,-.86,3.04,.10)]
# Use XYZ-only tangent; radius remains separate.
def xyz_basis(ctrl,t):
 p=sample(ctrl,t);tangent=(sample(ctrl,min(1,t+.002)).to_3d()-sample(ctrl,max(0,t-.002)).to_3d()).normalized()
 ref=Vector((0,0,1))
 if abs(tangent.dot(ref))>.91:ref=Vector((0,1,0))
 side=tangent.cross(ref).normalized();up=side.cross(tangent).normalized()
 return p.to_3d(),tangent,side,up,p.w
V=[];F=[];I=[];rings=89;radial=28
# Transport one continuous side axis to avoid abrupt frame flips on the curved arch.
frames=[];prev=None
for i in range(rings):
 t=i/(rings-1);p,tan,side,up,r=xyz_basis(controls,t)
 if prev is not None:
  s0=prev-tan*prev.dot(tan)
  if s0.length>.1:side=s0.normalized();up=side.cross(tan).normalized()
 prev=side;frames.append((p,tan,side,up,r))
 for j in range(radial):
  a=2*pi*j/radial
  # Shallow nonuniform folds, irregular cross section and organic bulges.
  phase=t*16.8+.12*sin(t*19)+.08*cos(a*2+t*10)
  folds=1+.145*cos(2*pi*phase)*(.82+.18*sin(a*3))+.045*sin(a*5+t*15)
  v=p+side*(cos(a)*r*folds)+up*(sin(a)*r*.85*folds)
  V.append(tuple(v))
for i in range(rings-1):
 t=(i+.5)/(rings-1)
 for j in range(radial):
  a=2*pi*(j+.5)/radial;q=(j+1)%radial
  F.append((i*radial+j,i*radial+q,(i+1)*radial+q,(i+1)*radial+j))
  I.append(1 if t<.67 and (frames[i][2]*cos(a)+frames[i][3]*sin(a)).z<-.63 else 0)
F.extend([tuple(reversed(range(radial))),tuple((rings-1)*radial+j for j in range(radial))]);I.extend([0,0])
body=mesh('Worm continuous curved segmented body',V,F,[back,belly,crest],I)
# Swept tapering lobes: stylized broad skin crests, not hard armor or blades.
def lobe(name,ctrl,mat0,mat1=None,steps=15,rad=10,flat=.55):
 v=[];f=[];idx=[];prev=None
 for i in range(steps):
  t=i/(steps-1);p,tan,side,up,r=xyz_basis(ctrl,t)
  if prev is not None:
   ss=prev-tan*prev.dot(tan)
   if ss.length>.1:side=ss.normalized();up=side.cross(tan).normalized()
  prev=side
  for j in range(rad):
   a=j*2*pi/rad;v.append(tuple(p+side*(cos(a)*r)+up*(sin(a)*r*flat)))
 for i in range(steps-1):
  for j in range(rad):
   q=(j+1)%rad;f.append((i*rad+j,i*rad+q,(i+1)*rad+q,(i+1)*rad+j));idx.append(1 if mat1 and i>steps*.62 else 0)
 f.extend([tuple(reversed(range(rad))),tuple((steps-1)*rad+j for j in range(rad))]);idx.extend([0,0])
 return mesh(name,v,f,[mat0,mat1] if mat1 else [mat0],idx)
# Irregular paired ridges along exposed arch, offset spacing and heights.
for k,i in enumerate([18,25,34,44,54,64,71]):
 p,tan,side,up,r=frames[i]
 for sign in [-1,1]:
  if k==0 and sign==-1:continue
  q=p+side*sign*r*.61+up*r*.37
  tip=q+side*sign*(.38+.09*sin(k*2.04+sign))+up*(.40+.12*cos(k*1.6+sign))-tan*.29
  mid=q+side*sign*.22+up*.25
  lobe('Organic raised flank fold %d %d'%(k,sign),[(*q,.17),(*mid,.13),(*tip,.012)],crest,None,steps=10,rad=8,flat=.52)
# Head silhouette: asymmetrical swept crown around closed end, broad soft organic lobes.
for k,(q,mid,tip) in enumerate([
 ((.46,-.16,3.44),(.27,-.03,3.85),(.10,.16,3.98)),
 ((.77,-.20,3.43),(1.02,-.25,3.74),(1.16,-.07,3.75)),
 ((.12,-.30,3.36),(-.21,-.39,3.61),(-.43,-.27,3.71)),
 ((.76,-.35,3.08),(1.05,-.44,3.22),(1.25,-.35,3.38)),
 ((.09,-.34,3.09),(-.18,-.46,3.19),(-.38,-.42,3.21))
]):
 lobe('Asymmetric soft crown ridge %02d'%k,[(*q,.24),(*mid,.15),(*tip,.018)],crest,None,steps=16,rad=10,flat=.59)
def sphere(name,loc,dim,m):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=1,location=loc);o=bpy.context.object;o.name=name;link(o,asset);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=True
 return o
# Small clustered closed eye motifs on face, deliberately off-center, no gore or open anatomy.
for k,(x,y,z,sz) in enumerate([(.39,-.77,3.41,.156),(.62,-.71,3.38,.129),(.22,-.76,3.26,.115),(.52,-.85,3.22,.12),(.72,-.72,3.20,.085)]):
 sphere('Muted eye surround %02d'%k,(x,y+.035,z),(sz*.82,.09,sz*1.52),deep)
 sphere('Muted eye motif %02d'%k,(x,y-.012,z),(sz*.37,.048,sz*1.14),eye)
# Ground origin and one merged visual mesh; no rig/animation/collision.
parts=list(asset.objects);bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=body;bpy.ops.object.join();o=bpy.context.object;o.name='TF_ART90_AbyssWorm_StaticCandidate';o.data.name=o.name+'_Mesh'
# Remove truly unused slots; keep mesh faces and named materials.
bpy.ops.object.material_slot_remove_unused()
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
o.data.calc_loop_triangles();minimum=[min(v.co[j] for v in o.data.vertices) for j in range(3)];maximum=[max(v.co[j] for v in o.data.vertices) for j in range(3)]
# Align lowest visible geometry to ground without changing composition.
for v in o.data.vertices:v.co.z-=minimum[2]
o.data.update();o.data.calc_loop_triangles()
h=hashlib.sha256()
for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+('i'*len(p.vertices)),*p.vertices))
rec={'asset':o.name,'mesh_objects':1,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'materials':[m.name for m in o.data.materials],'dimensions_art_units':list(o.dimensions),'ground_min':min(v.co.z for v in o.data.vertices),'origin':list(o.location),'geometry_sha256':h.hexdigest(),'external_textures':0,'animation':False,'rig':False,'game_integration':False}
# Neutral gray stage, preview only.
floor=mat('Review neutral slate',((.055,.065,.075),(.08,.092,.105)),.85,0)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.015));g=bpy.context.object;g.name='Review floor only';link(g,stage);g.data.materials.append(floor)
def area(name,l,e,c,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=e;d.color=c;d.size=size;q=bpy.data.objects.new(name,d);stage.objects.link(q);q.location=l;q.rotation_euler=(Vector((-.2,.2,1.5))-q.location).to_track_quat('-Z','Y').to_euler()
area('Cool daylight soft key',(-5,-6,9),1350,(.88,.93,1),7);area('Warm edge', (4,4,7),950,(1,.87,.76),5);area('Cool fill',(4,-3,5),430,(.78,.91,1),5)
s.world=bpy.data.worlds.new('Review soft world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.14,.19,.25,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.40
d=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',d);stage.objects.link(cam);s.camera=cam;d.type='ORTHO'
def view(vec,scale,center):
 c=Vector(center);cam.location=c+Vector(vec).normalized()*15;cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler();d.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=600;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.view_settings.view_transform='AgX'
view((-.60,-.82,1.65),6.7,(-.92,.2,1.78));bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART90_AbyssWorm_Candidate.blend'),compress=True)
for key,vec,scale,center in [('RTS',(-.60,-.82,1.65),6.7,(-.92,.2,1.78)),('Near',(-.75,-1.5,.78),6.6,(-.92,.2,1.85)),('Head',(-.45,-1.7,.68),3.1,(.46,-.05,3.00))]:
 view(vec,scale,center);s.render.filepath=str(out/(key+'.png'));bpy.ops.render.render(write_still=True)
rec['render_count']=3;rec['renderer']='Blender 4.3.2 Cycles CPU 2 threads 16 samples';(out/'checks.json').write_text(json.dumps(rec,indent=2));print('ART90 PASS',rec,flush=True)
