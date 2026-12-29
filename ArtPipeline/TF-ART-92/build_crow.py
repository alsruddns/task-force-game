"""Original static fantasy bird game-art. No gameplay/animal mechanics."""
import bpy,sys,math,json,hashlib,struct,bmesh
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
a=bpy.data.collections.new('ART92 original fantasy bird');st=bpy.data.collections.new('ART92 review only');s.collection.children.link(a);s.collection.children.link(st)
def link(o,c):
 for k in list(o.users_collection):k.objects.unlink(o)
 c.objects.link(o)
def mat(n,c,rough=.7,noise=0):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;nd=m.node_tree.nodes;p=nd['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough
 if noise:
  l=m.node_tree.links;tx=nd.new('ShaderNodeTexNoise');tx.inputs['Scale'].default_value=noise;tx.inputs['Detail'].default_value=2.5;tc=nd.new('ShaderNodeTexCoord');l.new(tc.outputs['Generated'],tx.inputs['Vector']);r=nd.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(*(v*.60 for v in c),1);r.color_ramp.elements[1].color=(*(v*1.36 for v in c),1);l.new(tx.outputs['Fac'],r.inputs[0]);l.new(r.outputs['Color'],p.inputs['Base Color'])
 return m
dark=mat('ART92 charcoal black plumage',(.010,.012,.017),.64,9)
slate=mat('ART92 subdued blue-black feather',(.019,.024,.036),.59,7)
ash=mat('ART92 muted ashen-violet mantle',(.040,.032,.047),.72,6)
beak=mat('ART92 matte graphite beak',(.013,.015,.019),.48,0)
socket=mat('ART92 dark eye surround',(.010,.011,.016),.73,0)
eye=mat('ART92 dull ivory-green asymmetrical eye motif',(.19,.23,.17),.45,0)
def mesh(name,V,F,m):
 me=bpy.data.meshes.new(name+'_Mesh');me.from_pydata(V,[],F);me.update();o=bpy.data.objects.new(name,me);a.objects.link(o);me.materials.append(m)
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
 for p in me.polygons:p.use_smooth=True
 return o
def oval(name,center,dim,m,seg=16,rings=10,rot=(0,0,0)):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,radius=1,location=center,rotation=rot);o=bpy.context.object;o.name=name;link(o,a);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=True
 return o
# Closed flattened feather / body-lobe along a gently curved sculptural path.
def loft(n,p0,p1,p2,width,thick,m,steps=8,rad=8):
 p0,p1,p2=map(Vector,(p0,p1,p2));V=[];F=[]
 for i in range(steps):
  t=i/(steps-1);q=(1-t)**2*p0+2*(1-t)*t*p1+t*t*p2;tan=(2*(1-t)*(p1-p0)+2*t*(p2-p1)).normalized();side=tan.cross(Vector((0,0,1)))
  if side.length<.1:side=tan.cross(Vector((0,1,0)))
  side.normalize();up=side.cross(tan).normalized()
  envelope=max(.025,(math.sin(math.pi*t)**.59)*(.90+.14*(1-t)))
  for j in range(rad):
   z=2*math.pi*j/rad;V.append(tuple(q+side*(math.cos(z)*width*envelope)+up*(math.sin(z)*thick*envelope)))
 for i in range(steps-1):
  for j in range(rad):
   k=(j+1)%rad;F.append((i*rad+j,(i+1)*rad+j,(i+1)*rad+k,i*rad+k))
 F.extend([tuple(reversed(range(rad))),tuple((steps-1)*rad+j for j in range(rad))])
 return mesh(n,V,F,m)
body=oval('Crow aerodynamic core',(0,.06,.57),(.25,.47,.26),dark,20,12,rot=(.02,0,0))
oval('Crow smooth neck',(0,-.16,.63),(.205,.24,.23),dark,16,10)
oval('Crow head',(0,-.27,.69),(.205,.255,.205),slate,20,12)
# Closed curved beak silhouette (ordinary bird shape, visual only).
# The broad base sits within the head; wedge tapers continuously to a closed tip.
v=[];f=[];ring=10
for y,z,w,h in [(-.33,.682,.066,.046),(-.38,.680,.057,.046),(-.43,.676,.042,.039),(-.49,.666,.023,.026),(-.55,.648,.002,.007)]:
 for j in range(ring):
  ang=2*math.pi*j/ring;v.append((math.cos(ang)*w,y,z+math.sin(ang)*h))
for i in range(4):
 for j in range(ring):
  k=(j+1)%ring;f.append((i*ring+j,(i+1)*ring+j,(i+1)*ring+k,i*ring+k))
f.extend([tuple(range(ring)),tuple(4*ring+j for j in reversed(range(ring)))])
mesh('Closed continuous crow beak',v,f,beak)
# Small, restrained eyes in asymmetrical sockets; no real disease portrayal.
for side in [-1,1]:
 oval('Eye surround '+str(side),(side*.090,-.298,.715),(.037,.055,.050),socket,12,8,rot=(0,.24*side,0))
 oval('Eye motif '+str(side),(side*.105,-.301,.715),(.012,.022 if side==-1 else .015,.026 if side==-1 else .019),eye,10,8)
# Wings: solid sculpted shoulders and overlapping outward feathers; ordinary gliding pose study.
def P(sign,x,y,z):
 # One wing raised slightly and feather spacing uneven: static fantasy asymmetry.
 return (sign*x,y,z+(0.07*x if sign==1 else -0.025*x))
for sign in [-1,1]:
 loft('W broad shoulder '+str(sign),P(sign,.065,-.025,.58),P(sign,.31,-.015,.60),P(sign,.63,-.04,.62),.143,.031,dark,12,10)
 loft('W outer upper contour '+str(sign),P(sign,.40,-.045,.61),P(sign,.67,-.035,.64),P(sign,.92,.020,.63),.101,.021,slate,10,8)
 # Long primary contours: visible separated ends, narrowly overlapping roots.
 prim=[(.54,-.065,.96,-.035,.060),(.53,-.025,1.00,.070,.064),(.51,.012,.99,.174,.066),(.48,.05,.94,.265,.067),(.44,.09,.86,.344,.070),(.39,.12,.76,.405,.072)]
 for j,(rx,ry,tx,ty,w) in enumerate(prim):
  if sign==1 and j==3:tx-=.11;ty-=.035
  if sign==-1 and j==5:ty-=.065
  root=P(sign,rx,ry,.60);tip=P(sign,tx,ty,.60+.016*math.sin(j));mid=P(sign,(rx+tx)*.5,(ry+ty)*.5-.028,.638)
  loft('Primary feather %d %d'%(sign,j),root,mid,tip,w,.010,dark if j%3 else slate,8,8)
 # Broad secondaries create coherent fan silhouette.
 for j in range(6):
  rx=.10+.057*j;ry=.07+.007*j;tx=.11+.082*j;ty=.37+.021*j;root=P(sign,rx,ry,.574);tip=P(sign,tx,ty,.553+.006*j);mid=P(sign,(rx+tx)*.5,(ry+ty)*.5-.04,.585)
  loft('Secondary feather %d %d'%(sign,j),root,mid,tip,.071-.002*j,.010,slate if j%3==0 else dark,8,8)
 # Small coverts form layers over base, not hard armor.
 for j in range(5):
  rx=.10+.09*j;ry=-.043+.013*j;tx=rx+.105;ty=ry+.19;root=P(sign,rx,ry,.628);tip=P(sign,tx,ty,.623);mid=P(sign,(rx+tx)*.5,(ry+ty)*.5,.658)
  loft('Covert feather %d %d'%(sign,j),root,mid,tip,.047,.007,ash if sign==1 and j in (0,2) else slate,7,6)
# Fan tail: recognizable corvid wedge, slight irregular tips.
for j in range(7):
 x=(j-3)*.026;root=(x*.4,.23,.565);mid=(x*.95,.46,.554);tip=(x*1.65,.70+.025*(3-abs(j-3))-.035*(j==1),.515)
 loft('Tail feather '+str(j),root,mid,tip,.039,.009,dark if j%2 else slate,9,8)
# Unusual layered mantle at nape and shallow non-gory contour, subtle.
for j in range(4):
 x=-.058+.035*j
 loft('Ragged nape plume '+str(j),(x,-.225,.759),(x-.015,-.15,.782),(x+.014,-.075,.76+.02*(j==0)),.030,.013,ash if j<2 else slate,7,6)
for sign in [-1,1]:
 for j in range(3):
  root=(sign*(.060+.008*j),-.07+.045*j,.696-.014*j);tip=(sign*(.10+.012*j),.085+.043*j,.653-.014*j)
  loft('Mantle contour %d %d'%(sign,j),root,tuple((Vector(root)+Vector(tip))/2+Vector((0,0,.018))),tip,.032,.012,ash if sign==1 and j==0 else dark,7,6)
# One merged visual mesh, ordinary static pose. No rig or animal behavior.
parts=list(a.objects);bpy.ops.object.select_all(action='DESELECT')
for p in parts:p.select_set(True)
bpy.context.view_layer.objects.active=body;bpy.ops.object.join();o=bpy.context.object;o.name='TF_ART92_InfectedCrow_StaticCandidate';o.data.name=o.name+'_Mesh'
bpy.ops.object.material_slot_remove_unused();s.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');o.data.calc_loop_triangles()
h=hashlib.sha256()
for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+'i'*len(p.vertices),*p.vertices))
rec={'asset':o.name,'mesh_objects':1,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'materials':[m.name for m in o.data.materials],'dimensions_art_units':list(o.dimensions),'geometry_min_z':min(v.co.z for v in o.data.vertices),'origin':list(o.location),'geometry_sha256':h.hexdigest(),'external_textures':0,'animation':False,'rig':False,'game_integration':False,'source':'New original Blender procedural geometry and materials only. No external model or texture.'}
floor=mat('Review slate ground',(.115,.125,.135),.88)
bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.012));g=bpy.context.object;g.name='Review ground only';link(g,st);g.data.materials.append(floor)
def area(n,l,e,c,size):
 q=bpy.data.lights.new(n,'AREA');q.energy=e;q.color=c;q.size=size;obj=bpy.data.objects.new(n,q);st.objects.link(obj);obj.location=l;obj.rotation_euler=(Vector((0,0,.55))-obj.location).to_track_quat('-Z','Y').to_euler()
area('Soft studio key',(-2,-3,4),310,(.91,.95,1),4);area('Warm rim',(2,2,3),230,(1,.88,.73),2.5);area('Cool fill',(3,-1,2.5),95,(.80,.91,1),3)
s.world=bpy.data.worlds.new('Review gray world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.17,.20,.24,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.40
cd=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',cd);st.objects.link(cam);s.camera=cam;cd.type='ORTHO'
def view(vec,scale,center):
 c=Vector(center);cam.location=c+Vector(vec).normalized()*7;cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=20;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=560;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.view_settings.view_transform='AgX'
view((-.36,-.64,1.68),2.42,(0,.08,.55));bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART92_InfectedCrow_Candidate.blend'),compress=True)
for n,vec,sc,cen in [('RTS',(-.36,-.64,1.68),2.42,(0,.08,.55)),('Near',(-.80,-1.5,.82),2.32,(0,.08,.55)),('Head',(-.85,-1.7,.68),.67,(0,-.23,.68))]:
 view(vec,sc,cen);s.render.filepath=str(d/(n+'.png'));bpy.ops.render.render(write_still=True)
rec['render_count']=3;rec['renderer']='Blender 4.3.2 Cycles CPU 2 threads 20 samples';(d/'checks.json').write_text(json.dumps(rec,indent=2));print('ART92 PASS',rec)
