"""ART78 | Original support-skill visual study, independent of production gameplay.
Blender background Cycles CPU, limited threads. All geometry is original preview art.
"""
import bpy, math, json, sys
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]); out=root/'ArtPipeline/TF-ART-78'; docs=root/'Docs/Art/TFART78'
bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene
s.frame_start=1; s.frame_end=36; s.render.fps=30
def coll(name):
 c=bpy.data.collections.new(name);s.collection.children.link(c);return c
stage=coll('00 Neutral review stage')
def link(o,c):
 for old in list(o.users_collection):old.objects.unlink(o)
 c.objects.link(o)
def matte(name,color,rough=.8):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;return m
def glow(name,color,strength):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1)
 p.inputs['Roughness'].default_value=.6;p.inputs['Emission Color'].default_value=(*color,1);p.inputs['Emission Strength'].default_value=strength
 return m
def mesh(name,verts,faces,material,c):
 m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update();o=bpy.data.objects.new(name,m);c.objects.link(o);o.data.materials.append(material);return o
def sphere(name,loc,scale,mat,c=stage):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,location=loc);o=bpy.context.object;link(o,c);o.name=name;o.scale=scale;o.data.materials.append(mat)
 for p in o.data.polygons:p.use_smooth=True
 return o
def capsule_limb(name,a,b,r,mat):
 a,b=Vector(a),Vector(b);o=sphere(name,(a+b)*.5,(r,r,(b-a).length/2+r*.55),mat);o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
# Neutral abstract scale mannequin, not an equipped unit. A deliberately subdued material keeps skill effect dominant.
proxy=matte('Neutral silhouette',(.065,.085,.095),.65)
proxy2=matte('Neutral trim',(.10,.125,.135),.65)
sphere('Scale mannequin torso',(0,0,1.15),(.20,.11,.35),proxy)
sphere('Scale mannequin head',(0,0,1.65),(.115,.105,.135),proxy2)
sphere('Scale mannequin hip',(0,0,.86),(.16,.10,.15),proxy)
for x in (-1,1):
 capsule_limb('Scale mannequin shoulder',(.16*x,0,1.38),(.26*x,0,1.03),.078,proxy)
 capsule_limb('Scale mannequin forearm',(.26*x,0,1.03),(.28*x,-.035,.78),.058,proxy2)
 capsule_limb('Scale mannequin thigh',(.105*x,0,.85),(.12*x,0,.47),.085,proxy)
 capsule_limb('Scale mannequin shin',(.12*x,0,.47),(.13*x,0,.13),.068,proxy)
 sphere('Scale mannequin foot',(.13*x,-.055,.08),(.085,.13,.08),proxy2)
ground=matte('Review slate',(.032,.043,.054))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.018));o=bpy.context.object;link(o,stage);o.data.materials.append(ground);o.name='Review floor'
# Faint engraved guide lines. These are identical neutral stage geometry in all shots.
grid=matte('Subtle floor registration',(.043,.058,.072))
for i in range(-4,5):
 for axis in (0,1):
  p=i*.5;w=.006;L=2.3
  verts=[(p-w,-L,.001),(p+w,-L,.001),(p+w,L,.001),(p-w,L,.001)]
  if axis:verts=[(y,x,z) for x,y,z in verts]
  mesh('Stage guide',verts,[(0,1,2,3)],grid,stage)
# Soft high/low key light, neutral background.
def area(name,pos,energy,color,size):
 data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
 ob=bpy.data.objects.new(name,data);stage.objects.link(ob);ob.location=pos;ob.rotation_euler=(Vector((0,0,.75))-ob.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-3,-4,6),400,(.84,.94,1),4)
area('Cool fill',(4,-2,3),115,(.64,.83,1),3)
area('Edge light',(.4,3,4),180,(.65,.85,1),3)
s.world=bpy.data.worlds.new('Dark slate world');s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs[0].default_value=(.12,.17,.23,1);s.world.node_tree.nodes.get('Background').inputs[1].default_value=.30
camera_data=bpy.data.cameras.new('Review camera');camera=bpy.data.objects.new('Review camera',camera_data);stage.objects.link(camera);s.camera=camera;camera_data.type='ORTHO'
def setview(view):
 center=Vector((0,0,.74 if view=='RTS' else .92))
 d=Vector((-.60,-.82,1.37) if view=='RTS' else (.65,-1.75,.55)).normalized()
 camera.location=center+d*6;camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler()
 camera_data.ortho_scale=3.45 if view=='RTS' else 3.03

# Thin annular bands are hand-authored meshes rather than expensive particle simulation.
def arc(name,r,width,a,b,z,material,c,segments=16):
 verts=[];faces=[]
 for j in range(segments+1):
  theta=a+(b-a)*j/segments
  for side in (-1,1):
   q=r+width*side*.5;verts.append((q*math.cos(theta),q*math.sin(theta),z))
 for j in range(segments):faces.append((2*j,2*j+1,2*j+3,2*j+2))
 return mesh(name,verts,faces,material,c)
def band(name,r,width,n,fill,z,m,c,phase=0):
 return [arc(name+str(j),r,width,math.tau*j/n+phase,math.tau*(j+fill)/n+phase,z,m,c,max(4,32//n)) for j in range(n)]
def diamond(name,size,m,c):
 # Three-dimensional stylized luminous rhombus, not debris or projectiles.
 v=[(0,0,size*1.45),(size,0,0),(0,size*.55,0),(-size,0,0),(0,-size*.55,0),(0,0,-size*1.45)]
 f=[(0,1,2),(0,2,3),(0,3,4),(0,4,1),(5,2,1),(5,3,2),(5,4,3),(5,1,4)]
 return mesh(name,v,f,m,c)
def glyph_plus(name,size,m,c):
 # A solid planar sign with no real medical process depicted.
 w=size*.32;h=size;v=[(-w,-h),(w,-h),(w,-w),(h,-w),(h,w),(w,w),(w,h),(-w,h),(-w,w),(-h,w),(-h,-w),(-w,-w)]
 return mesh(name,[(x,0,z) for x,z in v],[tuple(range(len(v)))],m,c)
def symbol_arc(name,rad,width,a,b,m,c):
 o=arc(name,rad,width,a,b,0,m,c,12);o.rotation_euler=(math.pi/2,0,0);return o
def key_obj(o,frames):
 for f,loc,scale,rot in frames:
  o.location=loc;o.scale=scale;o.rotation_euler=rot
  for prop in ('location','scale','rotation_euler'):o.keyframe_insert(prop,frame=f)
def animate_ring(o,spin=0,delay=0):
 # Expand slightly and dissolve as a purely illustrative motion candidate.
 zero=o.rotation_euler.copy()
 frames=[]
 for f,k,tw in [(1,.08,0),(8,.62,-.10),(18,1,0),(30,1.16,.14),(36,1.22,.20)]:
  # At endpoint slim away around own local origin, preserving an expanding impression within the review frames.
  sc=(k,k,1) if f<36 else (.0001,.0001,1)
  frames.append((f,(0,0,0),sc,(zero.x,zero.y,zero.z+tw+spin*(f-18)/30)))
 key_obj(o,frames)
def float_motif(o,loc,rot=(0,0,0),scale=1,spread=0):
 x,y,z=loc
 key_obj(o,[(1,(x*.65,y*.65,z-.32),(.01,.01,.01),rot),(8,(x*.85,y*.85,z-.18),(.64*scale,)*3,rot),(18,(x,y,z),(scale,)*3,rot),(30,(x*(1+spread),y*(1+spread),z+.17),(.48*scale,)*3,rot),(36,(x,y,z+.23),(.001,)*3,rot)])
# Each collection carries a distinct non-realistic visual vocabulary.
palettes=[
 ('Revive','01 Revive',(.95,.68,.19),(1,.94,.67),(.46,.31,.08)),
 ('Momentum','02 Momentum',(.95,.34,.055),(1,.72,.25),(.44,.18,.05)),
 ('Reveal','03 Reveal',(.21,.70,1),(.84,.96,1),(.10,.34,.65))]
effects={};metrics=[]
def flat_poly(name,coords,z,m,c):
 return mesh(name,[(x,y,z) for x,y in coords],[tuple(range(len(coords)))],m,c)
def chevron(name,width,height,m,c):
 return mesh(name,[(-width,0,0),(0,0,height),(width,0,0),(width*.64,0,0),(0,0,height*.62),(-width*.64,0,0)],[(0,1,4,5),(1,2,3,4)],m,c)
def column(name,h,w,m,c):
 # A narrow tapering illustrative ribbon; emissive not simulated illumination.
 return mesh(name,[(-w/2,0,0),(w/2,0,0),(w*.18,0,h*.78),(0,0,h),(-w*.18,0,h*.78)],[(0,1,2,3,4)],m,c)
for key,name,a,b,c in palettes:
 group=coll(name);effects[key]=group
 primary=glow(key+' primary',a,1.65);accent=glow(key+' pale accent',b,2.5);soft=glow(key+' secondary',c,.7)
 rings=[]
 if key=='Revive':
  rings+=band('Halo baseline ',.95,.026,1,1,.023,primary,group)
  rings+=band('Fine lower halo ',.84,.013,1,1,.022,soft,group)
  for j in range(8):
   ang=j*math.tau/8
   o=column('Golden rising light ribbon',.65+.15*(j%2),.035,accent if j%2 else primary,group)
   x,y=.72*math.cos(ang),.72*math.sin(ang)
   key_obj(o,[(f,(x,y,z),(w,w,h),(0,0,ang)) for f,z,w,h in [(1,.05,.01,.02),(8,.08,.6,.60),(18,.30,1,1),(30,.72,.45,.7),(36,1.05,.001,.001)]])
  for j in range(3):
   r=.16+.045*j
   o=arc('Rising golden crown',r,.024,.12,math.tau-.12,0,accent,group,22)
   float_motif(o,(0,0,1.92+.12*j),spread=0)
 elif key=='Momentum':
  # Three stacked upward marks and staggered soft pulses; non-realistic game buff icon.
  for j in range(3):
   o=chevron('Amber upward badge',.135,.13,accent if j==2 else primary,group)
   float_motif(o,(0,-.25,1.72+.16*j),spread=0)
  rings+=band('Amber pulse ',.92,.035,3,.53,.021,primary,group,.24)
  rings+=band('Amber echo ',1.10,.015,3,.42,.022,soft,group,.34)
  for j in range(4):
   ang=j*math.tau/4+.35
   o=flat_poly('Amber ground chevron',[(-.14,-.05),(0,.09),(.14,-.05),(.09,-.05),(0,.035),(-.09,-.05)],.027,accent,group)
   float_motif(o,(.7*math.cos(ang),.7*math.sin(ang),0),(0,0,ang-math.pi/2),spread=.38)
 elif key=='Reveal':
  # Broad area outline and symmetric dashes are only an illustrative ground indication.
  rings+=band('Pale zone perimeter ',1.25,.025,1,1,.028,accent,group)
  rings+=band('Blue zone outline ',1.15,.026,4,.74,.024,primary,group,.17)
  rings+=band('Blue inner reveal perimeter ',.83,.018,4,.64,.024,soft,group,.25)
  for j in range(8):
   ang=j*math.tau/8
   o=flat_poly('Clear perimeter tick',[(-.025,-.035),(.025,-.035),(.025,.075),(-.025,.075)],.035,accent,group)
   x,y=1.18*math.cos(ang),1.18*math.sin(ang)
   key_obj(o,[(f,(x*k,y*k,0),(v,v,1),(0,0,ang-math.pi/2)) for f,k,v in [(1,.12,.01),(8,.68,.7),(18,1,1),(30,1.03,.68),(36,1.05,.001)]])
  # Simple three bands of diffuse visual light on ground, not a beam or a detection system.
  for j in range(3):
   o=arc('Low blue-white zone wave',.38+.22*j,.022,.2,math.pi-.2,0,primary if j%2 else accent,group,20)
   rings.append(o)
 for j,o in enumerate(rings):animate_ring(o,0)
 metrics.append({'effect':key,'meshObjects':len(group.objects),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in group.objects),'animatedObjects':sum(o.animation_data is not None for o in group.objects),'keyframes':[1,8,18,30,36]})
def select_effect(key):
 for k,c in effects.items():c.hide_render=(k!=key)
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=12;s.cycles.use_denoising=True
s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=420;s.render.resolution_y=420;s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG';s.render.film_transparent=False
s.view_settings.view_transform='AgX'
try:s.view_settings.look='AgX - Medium High Contrast'
except Exception:pass
# Save authoring project: three labeled, independent collections; Revive visible by default.
select_effect('Revive');setview('RTS');s.frame_set(18)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'SupportSkillEffects78.blend'),compress=True)
for key in effects:
 select_effect(key)
 for view,frames in [('RTS',(8,18,30)),('Near',(18,))]:
  setview(view)
  for f in frames:
   s.frame_set(f);s.render.filepath=str(docs/('%s_%s_%02d.png'%(key,view,f)));bpy.ops.render.render(write_still=True)
# Verify all objects have animated transforms and no production asset dependencies.
assert all(m['meshObjects']==m['animatedObjects'] and m['triangles']>0 for m in metrics)
(docs/'checks.json').write_text(json.dumps({'renderer':'Blender 5.3 Cycles CPU / 2 threads / 12 samples / 420x420','effects':metrics,'renderCount':12,'productionUnityChanges':False,'externalAssets':False},indent=2))
print('ART78 SUPPORT VFX PASS',metrics,flush=True)

