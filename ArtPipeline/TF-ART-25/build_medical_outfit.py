"""TF-ART-25 original tailored outfit, unchanged ART19 native Claire body and mocap.
Separate clothing topology, structured UVs, locally generated fabric maps. Art only.
"""
import bpy,bmesh,sys,math,json,numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-25';dest=root/'Game/Assets/TaskForce/Art/TFART25';tex=dest/'Textures'
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-19/MPFB_Claire_Fitted.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
body=bpy.data.objects['Base_MpfbClothedBody'];mesh=body.data
original=[v.co.copy() for v in mesh.vertices];origWeights=[{body.vertex_groups[g.group].name:g.weight for g in v.groups} for v in mesh.vertices]
dom=[max(w,key=w.get) if w else 'pelvis' for w in origWeights]
kd=KDTree(len(original))
for i,p in enumerate(original):kd.insert(p,i)
kd.balance()
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def g(x,c,w):return math.exp(-((x-c)/w)**2)
def lrp(a,b,t):return a*(1-t)+b*t
def mat(name,c):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*c,1);return m
palette={
 'Art25_Jacket':(.195,.245,.265),'Art25_Trousers':(.098,.133,.152),'Art25_Binding':(.080,.110,.125),
 'Art25_Stitch':(.265,.320,.326),'Art25_Vest':(.125,.170,.192),'Art25_Panel':(.195,.255,.271),
 'Art25_Boot':(.070,.090,.103),'Art25_Sole':(.048,.058,.064),'Art25_Helmet':(.135,.186,.202),'Art25_Hood':(.061,.077,.087),
 'Art25_Glove':(.075,.092,.105),'Art25_Closure':(.175,.234,.249),'Art25_MedicalTeal':(.085,.29,.30),'Art25_MedicalIvory':(.63,.69,.65)
}
mats={n:mat(n,c) for n,c in palette.items()}
def gen_maps():
 N=1024;y,x=np.mgrid[0:N,0:N]/N;rng=np.random.default_rng(2519)
 # A low-frequency irregular worn appearance plus fine cloth weave, not generic noisy checkerboard.
 broad=(np.sin(x*math.tau*3+y*5)+np.cos(y*math.tau*4-x*7)*.65+np.sin((x*11+y*17)*math.tau)*.19)/1.84
 scuff=np.maximum(0,np.sin((x*7+y*5+.2*np.sin(x*34))*math.tau))**12
 grain=rng.normal(0,1,(N,N));tw=np.sin((x*180+y*13)*math.tau);fw=np.sin((y*180-x*9)*math.tau);weave=tw*fw
 for name,col in palette.items():
  c=np.array(col);cloth=not any(t in name for t in ('Boot','Sole','Helmet','Closure'))
  if name.endswith('Stitch'):
   # Ribbon UVs: multiple short lock-stitch impressions distributed along longitudinal axis.
   dash=(np.cos(y*math.tau*40)>.08).astype(float);ridge=np.exp(-((x-.5)*8)**2)*dash
   v=.55+.65*ridge+.12*broad;h=.10*weave+.24*ridge
  elif cloth:
   v=.88+.24*broad+.045*weave+.021*grain-.075*scuff;h=.22*broad+.15*weave+.025*grain
  else:
   v=.90+.17*broad+.024*grain-.05*scuff;h=.15*broad+.055*grain-.08*scuff
  dy,dx=np.gradient(h);normal=np.stack([-dx*1.8,-dy*1.8,np.ones_like(h)],axis=-1);normal/=np.linalg.norm(normal,axis=-1)[...,None]
  for suff,data in [('Albedo',c[None,None,:]*v[...,None]),('Normal',normal*.5+.5)]:
   im=bpy.data.images.new(name+'_'+suff,width=N,height=N,alpha=True)
   if suff=='Normal':im.colorspace_settings.name='Non-Color'
   im.pixels.foreach_set(np.concatenate([np.clip(data,0,1),np.ones((N,N,1))],axis=2).astype(np.float32).ravel());im.filepath_raw=str(tex/(name+'_'+suff+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
def nearest(p,allowed=None):
 w={}
 for _,index,d in kd.find_n(p,6):
  factor=1/max(.003,d)**2
  for name,value in origWeights[index].items():
   if allowed is None or allowed(name):w[name]=w.get(name,0)+factor*value
 if not w:w={'pelvis':1}
 return w
def set_mat(o,name):
 o.data.materials.clear();o.data.materials.append(mats[name]);
 for f in o.data.polygons:f.material_index=0;f.use_smooth=True
def make(n,vertices,faces,material,uvs=None,weight=None):
 m=bpy.data.meshes.new(n+'_Geometry');m.from_pydata(vertices,[],faces);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o);o.parent=rig;set_mat(o,material)
 for bone in rig.data.bones:o.vertex_groups.new(name=bone.name)
 for i,p in enumerate(vertices):
  w=weight(p,i) if weight else nearest(p)
  total=sum(w.values());top=sorted(w.items(),key=lambda q:-q[1])[:4];total=sum(v for k,v in top)
  for name,v in top:
   if v/total>.0001:o.vertex_groups[name].add([i],v/total,'REPLACE')
 mod=o.modifiers.new('Native garment skin','ARMATURE');mod.object=rig
 uv=m.uv_layers.new(name='PatternUV')
 for poly in m.polygons:
  for k,li in enumerate(poly.loop_indices):
   idx=m.loops[li].vertex_index
   uv.data[li].uv=uvs[poly.index][k] if uvs else (vertices[idx].x*3,vertices[idx].z*3)
 return o
def grid_mesh(name,rows,mat,weight=None):
 n=len(rows[0]);verts=[p for row in rows for p in row];f=[];uv=[]
 for j in range(len(rows)-1):
  for i in range(n):
   f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
   uv.append(((i/n,j/(len(rows)-1)),((i+1)/n,j/(len(rows)-1)),((i+1)/n,(j+1)/(len(rows)-1)),(i/n,(j+1)/(len(rows)-1))))
 if name.startswith('Base_OriginalTrouser'):
  f=[tuple(reversed(q)) for q in f];uv=[tuple(reversed(q)) for q in uv]
 return make(name,verts,f,mat,uv,weight)
def strip(name,rows,idx,width,mat,weight=None,offset=.004):
 # Surface-woven seam ribbon, no isolated floating cylinders.
 n=len(rows[0]);p=[]
 for row in rows:
  a=row[idx%n];b=row[(idx+1)%n];prev=row[(idx-1)%n];t=(b-prev).normalized();normal=(a-(sum(row,Vector())/n)).normalized()
  p.extend([a-t*width/2+normal*offset,a+t*width/2+normal*offset])
 faces=[(i,i+1,i+3,i+2) for i in range(0,len(p)-2,2)]
 uv=[((0,j/(len(rows)-1)),(1,j/(len(rows)-1)),(1,(j+1)/(len(rows)-1)),(0,(j+1)/(len(rows)-1))) for j in range(len(rows)-1)]
 return make(name,p,faces,mat,uv,weight)
# Physically remove anatomical torso and limbs underneath jacket/trousers. Keep only head/neck and opaque hands.
keep=[i for i,n in enumerate(dom) if n.startswith(('head','neck','hand','thumb','index','middle','ring','pinky'))]
bm=bmesh.new();bm.from_mesh(mesh);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in set(keep)],context='VERTS');bm.to_mesh(mesh);bm.free();mesh.update()
# Material swaps keep existing opaque gloves and face skin only.
for i,m in enumerate(mesh.materials):
 if m and 'Glove' in m.name:mesh.materials[i]=mats['Art25_Glove']
# Remove all old placeholder torso ornament/hem/cuffs/pockets; preserve boots and head cosmetic pieces.
for o in list(bpy.context.scene.objects):
 if o.type!='MESH' or o==body:continue
 n=o.name
 if n.startswith('Base_') and not any(k in n for k in ('FittedBoot','Pupil','Iris')):
  bpy.data.objects.remove(o,do_unlink=True);continue
 if n.startswith(('Heavy_','Light_')) and 'Helmet' not in n:
  bpy.data.objects.remove(o,do_unlink=True);continue
 if 'Helmet' in n:set_mat(o,'Art25_Helmet')
 if n.startswith('Face_Hood'):set_mat(o,'Art25_Hood')
 if 'FittedBoot' in n:
  for i,ma in enumerate(o.data.materials):o.data.materials[i]=mats['Art25_Sole' if i==1 else 'Art25_Boot']
# The jacket uses a real independent fabric torso surface, open neck and hem; slight front/back shape, no painted anatomy.
N=48
profiles=[(.889,.179,.127,.125),(.904,.184,.137,.128),(.923,.185,.145,.129),(.946,.177,.147,.121),(.985,.164,.150,.107),(1.022,.161,.153,.103),(1.067,.164,.160,.101),(1.111,.175,.168,.112),(1.154,.188,.173,.121),(1.196,.194,.166,.122),(1.240,.194,.151,.122),(1.280,.190,.131,.118),(1.318,.171,.110,.110),(1.350,.140,.086,.092),(1.377,.092,.070,.077),(1.406,.071,.064,.070)]
def torso_rows(profs,offset=0,fold=True):
 rows=[]
 for j,(z,rx,fr,bk) in enumerate(profs):
  row=[]
  for i in range(N):
   t=i*math.tau/N;cs=math.cos(t);sn=math.sin(t)
   ease=(.0045*math.sin(t*5+z*20)+.008*g(z,1.015,.07)*math.sin(z*70+t*3)+.004*g(z,1.30,.075)*math.cos(z*31+t*5)) if fold else 0
   # slight flattened chest front; natural broad shoulder shape, not sculpted pectoral outlines
   xx=math.copysign(abs(cs)**.91,cs)*(rx+offset+ease)
   yy=-.035+math.copysign(abs(sn)**.83,sn)*((fr if sn<0 else bk)+offset+ease)
   row.append(Vector((xx,yy,z+.002*math.sin(t*4+z*9))))
  rows.append(row)
 return rows
def torso_weights(p,i):return nearest(p,lambda n:n.startswith(('spine','pelvis','clavicle','neck')))
jacket=torso_rows(profiles);grid_mesh('Base_OriginalJacketTorso',jacket,'Art25_Jacket',torso_weights)
# Front closure, hem binding, and two shallow seam tapes precisely fitted to jacket surface.
strip('Base_JacketClosure',jacket,N*3//4,.026,'Art25_Closure',lambda p,i:torso_weights(p,i),.006)
strip('Base_JacketClosureStitchL',jacket,N*3//4-1,.008,'Art25_Stitch',lambda p,i:torso_weights(p,i),.005)
strip('Base_JacketClosureStitchR',jacket,N*3//4+1,.008,'Art25_Stitch',lambda p,i:torso_weights(p,i),.005)
for side,idx in [('left',0),('right',N//2)]:
 strip('Base_JacketSideSeam_'+side,jacket[:11],idx,.010,'Art25_Binding',torso_weights,.004)
grid_mesh('Base_JacketHemBinding',[jacket[0],jacket[1]],'Art25_Binding',torso_weights)
# Upright collar follows actual native upper neck; separate seam around garment opening.
collar=torso_rows([(1.350,.095,.084,.092),(1.372,.086,.080,.084),(1.405,.080,.074,.082),(1.426,.076,.071,.078)],.005,False)
grid_mesh('Base_JacketStandCollar',collar,'Art25_Binding',torso_weights)
# Fitted articulated sleeve tubes, shoulder cap, elbow fold and cuff. Explicit weights blend through bend.
for side in ('l','r'):
 a=rig.data.bones['upperarm_'+side].head_local;b=rig.data.bones['upperarm_'+side].tail_local;c=rig.data.bones['lowerarm_'+side].tail_local
 d1=(b-a).normalized();d2=(c-b).normalized();rows=[];levels=[(d*.85,r*.87) for d,r in [(-.110,.021),(-.085,.052),(-.052,.076),(-.018,.089),(.020,.094),(.058,.095),(.13,.088),(.20,.075),(.25,.070),(.28,.077),(.31,.074),(.36,.069),(.43,.066),(.49,.055),(.52,.048),(.54,.047)]]
 for j,(dist,rad) in enumerate(levels):
  if dist<= (b-a).length: center=a+d1*dist;d=d1
  else: center=b+d2*(dist-(b-a).length);d=d2
  d=d1.lerp(d2,smooth((dist-.16)/.12)).normalized()
  u=d.cross(Vector((0,1,0))).normalized();w=d.cross(u).normalized();row=[]
  for i in range(32):
   t=i*math.tau/32;fold=.006*g(dist,.221,.072)*math.sin(dist*100+t*2)+.004*g(dist,.408,.047)*math.sin(dist*115-t)
   row.append(center+u*math.cos(t)*(rad+fold)+w*math.sin(t)*(rad*.94+fold))
  rows.append(row)
 def arm_weights(p,i):
  j=max(0,min(len(levels)-1,i//32));dist=levels[j][0]
  cap=1-smooth((dist+.0935)/.136);elbow=smooth((dist-.16)/.12);hand=smooth((dist-.4165)/.04675)
  return {'clavicle_'+side:cap*.65,'spine_03':cap*.35,'upperarm_'+side:(1-cap)*(1-elbow),'lowerarm_'+side:(1-cap)*elbow*(1-hand),'hand_'+side:(1-cap)*elbow*hand}
 grid_mesh('Base_JacketSleeve_'+side,rows,'Art25_Jacket',arm_weights)
 # Curved cloth yoke bridges neckline and sleeve cap, continuous on body instead of pointed open sleeve.
 sgn=1 if side=='l' else -1;ys=[]
 for x,z,d in [(0.060,1.395,.068),(.100,1.377,.080),(.135,1.352,.089),(.167,1.326,.093),(.196,1.296,.088),(.218,1.265,.073)]:
  row=[]
  for t in range(13):
   u=(t/12)*2-1;row.append(Vector((sgn*x,-.035+u*d,z-.067*u*u)))
  ys.append(row)
 pv=[v for row in ys for v in row];ff=[];uv=[]
 for j in range(len(ys)-1):
  for k in range(12):
   q=(j*13+k,(j+1)*13+k,(j+1)*13+k+1,j*13+k+1);ff.append(q if sgn>0 else tuple(reversed(q)));uv.append(((j/5,k/12),((j+1)/5,k/12),((j+1)/5,(k+1)/12),(j/5,(k+1)/12)))
 make('Base_JacketShoulderYoke_'+side,pv,ff,'Art25_Jacket',uv,lambda p,i:nearest(p,lambda n:n.startswith(('spine','clavicle','upperarm','neck'))))
 # Shoulder and elbow panel seams follow the actual garment rows; stripe skin weights sampled locally.
 strip('Base_SleeveSeam_'+side,rows,16,.012,'Art25_Binding',lambda p,i:nearest(p),.004)
 grid_mesh('Base_SleeveCuff_'+side,[rows[-3],rows[-2],rows[-1]],'Art25_Binding',lambda p,i:nearest(p))
 # Broad sleeve colour band and small pale geometric identifier; keep skin weights local.
 band=[]
 for row in rows[5:8]:
  center=sum(row,Vector())/len(row);band.append([p+(p-center).normalized()*.005 for p in row])
 grid_mesh('Base_MedicalSleeveBand_'+side,band,'Art25_MedicalTeal',lambda p,i:nearest(p))
 # Two small contrast seam strips, not a real-world medical emblem.
 grid_mesh('Base_MedicalSleeveTop_'+side,[band[0],[a.lerp(b,.22) for a,b in zip(band[0],band[1])]],'Art25_MedicalIvory',lambda p,i:nearest(p))
# Build a continuous joined jacket outer silhouette from the separate tailored pattern volumes.
# Close pattern volumes in rest coordinates, union them and transfer their genuine pattern UVs.
# Keep seam ribbons, cuffs and collar separate and project their edges onto the joined fabric.
from mathutils.bvhtree import BVHTree
pieces=[bpy.data.objects[n] for n in ['Base_OriginalJacketTorso','Base_JacketSleeve_l','Base_JacketSleeve_r','Base_JacketShoulderYoke_l','Base_JacketShoulderYoke_r']]
for o in pieces:
 bm=bmesh.new();bm.from_mesh(o.data);boundary=[e for e in bm.edges if e.is_boundary]
 if boundary:bmesh.ops.holes_fill(bm,edges=boundary,sides=0)
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
 for mo in list(o.modifiers):o.modifiers.remove(mo)
 o.parent=None
bpy.ops.object.select_all(action='DESELECT')
for o in pieces:o.select_set(True)
bpy.context.view_layer.objects.active=pieces[0];bpy.ops.object.join();pattern=bpy.context.object;pattern.name='SourcePattern_Jacket'
# Duplicate original panel pattern as UV source. The generated pattern remains reproducible in this script.
jacket=pattern.copy();jacket.data=pattern.data.copy();bpy.context.collection.objects.link(jacket);jacket.name='Base_ContinuousJacket'
bpy.ops.object.select_all(action='DESELECT');jacket.select_set(True);bpy.context.view_layer.objects.active=jacket
rm=jacket.modifiers.new('Join cloth pattern volumes','REMESH');rm.mode='VOXEL';rm.voxel_size=.010;rm.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=rm.name)
sm=jacket.modifiers.new('Relax joined garment seams','SMOOTH');sm.factor=1.0;sm.iterations=4;bpy.ops.object.modifier_apply(modifier=sm.name)
tri=sum(len(p.vertices)-2 for p in jacket.data.polygons)
dec=jacket.modifiers.new('Practical tailored outer skin','DECIMATE');dec.ratio=min(1,5400/tri);dec.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=dec.name)
if jacket.data.uv_layers.active is None:jacket.data.uv_layers.new(name='PatternUV')
dt=jacket.modifiers.new('Transfer original pattern UV','DATA_TRANSFER');dt.object=pattern;dt.use_loop_data=True;dt.data_types_loops={'UV'};dt.loop_mapping='POLYINTERP_NEAREST';bpy.ops.object.modifier_apply(modifier=dt.name)
for vg in list(jacket.vertex_groups):jacket.vertex_groups.remove(vg)
for bone in rig.data.bones:jacket.vertex_groups.new(name=bone.name)
for v in jacket.data.vertices:
 w=nearest(v.co,lambda name:name.startswith(('pelvis','spine','neck','clavicle','upperarm','lowerarm','hand')));top=sorted(w.items(),key=lambda q:-q[1])[:4];total=sum(v for k,v in top)
 for name,value in top:jacket.vertex_groups[name].add([v.index],value/total,'REPLACE')
jacket.parent=rig;mo=jacket.modifiers.new('Native continuous garment skin','ARMATURE');mo.object=rig;set_mat(jacket,'Art25_Jacket')
tree=BVHTree.FromPolygons([v.co.copy() for v in jacket.data.vertices],[tuple(p.vertices) for p in jacket.data.polygons])
for o in list(bpy.context.scene.objects):
 if o.type!='MESH' or not any(k in o.name for k in ('JacketClosure','JacketSideSeam','SleeveSeam','JacketHemBinding','MedicalSleeve')):continue
 for v in o.data.vertices:
  hit,n,_,d=tree.find_nearest(v.co)
  if hit is not None and d<.065:v.co=hit+n*(.006 if 'MedicalSleeveTop' in o.name else .0038)
 if 'MedicalSleeve' in o.name or 'SleeveSeam' in o.name:
  for v in o.data.vertices:
   for vg in tuple(v.groups):o.vertex_groups[vg.group].remove([v.index])
   w=nearest(v.co,lambda name:name.startswith(('pelvis','spine','neck','clavicle','upperarm','lowerarm','hand')));top=sorted(w.items(),key=lambda q:-q[1])[:4];total=sum(value for name,value in top)
   for name,value in top:o.vertex_groups[name].add([v.index],value/total,'REPLACE')
bpy.data.objects.remove(pattern,do_unlink=True)
# Extended opaque neck fabric closes the gap without changing the approved head.
shroud=torso_rows([(1.374,.089,.085,.086),(1.403,.092,.102,.088),(1.442,.090,.112,.085),(1.468,.086,.119,.080),(1.486,.078,.112,.069)],.006,False)
grid_mesh('Base_HoodNeckShroud',shroud,'Art25_Hood',lambda p,i:nearest(p,lambda n:n.startswith(('neck','head','spine'))))
# Two custom trouser pattern sections. Top rises overlap at a central seam, jacket hem covers waistband.
for side,s in [('l',1),('r',-1)]:
 a=rig.data.bones['thigh_'+side].head_local;b=rig.data.bones['thigh_'+side].tail_local;c=rig.data.bones['calf_'+side].tail_local
 rows=[];profilesP=[(.997,.092,.132,.127),(.975,.095,.134,.128),(.936,.103,.128,.125),(.87,.105,.112,.108),(.82,.100,.101,.096),(.76,.097,.093,.090),(.69,.091,.090,.087),(.62,.083,.080,.077),(.55,.079,.069,.071),(.51,.078,.073,.071),(.475,.080,.071,.069),(.43,.079,.065,.062),(.37,.075,.060,.057),(.31,.069,.060,.057),(.265,.063,.053,.053),(.234,.060,.049,.048)]
 for z,rx,fr,bk in [(z*.926,rx*.96,fr*.88,bk*.91) for z,rx,fr,bk in profilesP]:
  co=a.lerp(b,max(0,min(1,(a.z-z)/(a.z-b.z)))) if z>=b.z else b.lerp(c,max(0,min(1,(b.z-z)/(b.z-c.z))))
  if z>.81:co.x=s*(.090+(.923-z)*.20)
  row=[]
  for i in range(36):
   t=i*math.tau/36;ease=.004*math.cos(t*4+z*19)+.008*g(z,.454,.093)*math.sin(z*71+t*2)+.006*g(z,.259,.047)*math.sin(z*103-t*2)
   xx=co.x+math.cos(t)*(rx+ease)
   if z>.824 and xx*s<.001:xx=s*.001
   yy=co.y+math.sin(t)*((fr if math.sin(t)<0 else bk)+ease)
   row.append(Vector((xx,yy,z)))
  rows.append(row)
 def leg_weights(p,i):
  z=p.z;pel=smooth((z-.797)/.111);calf=1-smooth((z-.398)/.157);foot=1-smooth((z-.148)/.111)
  return {'pelvis':pel,'thigh_'+side:(1-pel)*(1-calf),'calf_'+side:(1-pel)*calf*(1-foot),'foot_'+side:(1-pel)*calf*foot}
 grid_mesh('Base_OriginalTrouser_'+side,rows,'Art25_Trousers',leg_weights)
 strip('Base_TrouserOuterSeam_'+side,rows,0 if s>0 else 18,.010,'Art25_Binding',lambda p,i:leg_weights(p,i),.004)
 # Shallow reinforced knee panel, smoothly fitted to front of trousers rather than a block.
 panelrows=rows[7:12];n=36;start=24;end=31;v=[];fs=[];uv=[]
 for row in panelrows:
  mean=sum(row,Vector())/len(row)
  for j in range(start,end+1):
   p=row[j];v.append(p+(p-mean).normalized()*.005)
 w=end-start+1
 for j in range(len(panelrows)-1):
  for i in range(w-1):
   fs.append((j*w+i,j*w+i+1,(j+1)*w+i+1,(j+1)*w+i));uv.append(((i/(w-1),j/4),((i+1)/(w-1),j/4),((i+1)/(w-1),(j+1)/4),(i/(w-1),(j+1)/4)))
 make('Base_TrouserKneePanel_'+side,v,[tuple(reversed(q)) for q in fs],'Art25_Panel',[tuple(reversed(q)) for q in uv],leg_weights)
# Compact decorative flexible vest, not functional equipment design. Soft form follows jacket, original curved decorative panels.
for prefix,radius in [('Light',.010),('Heavy',.021)]:
 prof=[(.970,.168,.157,.123),(.995,.172,.161,.121),(1.053,.173,.170,.119),(1.110,.184,.175,.126),(1.170,.198,.181,.134),(1.220,.198,.166,.132),(1.266,.183,.145,.120),(1.291,.159,.122,.107)]
 rows=torso_rows(prof,radius,False)
 grid_mesh(prefix+'_OriginalVest',rows,'Art25_Vest',torso_weights)
 # Separate low relief vest yoke and coherent seam borders, continuous fabric surface.
 grid_mesh(prefix+'_VestLowerBinding',rows[:2],'Art25_Binding',torso_weights)
 grid_mesh(prefix+'_VestTopBinding',rows[-2:],'Art25_Panel',torso_weights)
 for side,idx in [('left',N*3//4-5),('right',N*3//4+5)]:
  strip(prefix+'_VestPanelSeam_'+side,rows,idx,.014,'Art25_Stitch',torso_weights,.005)
 # a restrained asymmetric compact panel sewn into the garment front, a visual silhouette only.
 section=rows[2:6];begin=31;end=35;v=[];fs=[];uv=[]
 for row in section:
  mean=sum(row,Vector())/len(row)
  for k in range(begin,end+1):
   p=row[k];v.append(p+(p-mean).normalized()*(.008+.004*math.sin((k-begin)/(end-begin)*math.pi)))
 w=end-begin+1
 for j in range(len(section)-1):
  for k in range(w-1):
   fs.append((j*w+k,j*w+k+1,(j+1)*w+k+1,(j+1)*w+k));uv.append(((k/(w-1),j/3),((k+1)/(w-1),j/3),((k+1)/(w-1),(j+1)/3),(k/(w-1),(j+1)/3)))
 make(prefix+'_DecorativeCurvedFrontL',v,fs,'Art25_Panel',uv,torso_weights)
 # Mirrored seam panel, separated by center closure rather than broad apron.
 vv=[Vector((-p.x,p.y,p.z)) for p in v];make(prefix+'_DecorativeCurvedFrontR',vv,[tuple(reversed(q)) for q in fs],'Art25_Panel',[tuple(reversed(q)) for q in uv],torso_weights)
# Independent soft cloth medical identity pouches. Purely visual class identifiers:
# compact rounded fabric compartment, stitched rim, teal upper panel and original pale diamond motif.
def pouch(prefix,center,sizes):
 cx,cy,cz=center;rx,dep,rz=sizes
 # closed softly chamfered fabric shell, front surface gently domed.
 vv=[];ff=[];uv=[]
 for j,(fy,scale) in enumerate([(0,.78),(-.018,1),(-dep*.82,.94),(-dep,.76)]):
  for k in range(8):
   t=k*math.tau/8;x=math.copysign(abs(math.cos(t))**.67,math.cos(t))*rx*scale
   z=math.copysign(abs(math.sin(t))**.67,math.sin(t))*rz*scale
   vv.append(Vector((cx+x,cy+fy,cz+z)))
 for j in range(3):
  for k in range(8):ff.append((j*8+k,j*8+(k+1)%8,(j+1)*8+(k+1)%8,(j+1)*8+k))
 ff.extend([tuple(range(7,-1,-1)),tuple(range(24,32))])
 make(prefix+'_MedicalPouch',vv,ff,'Art25_Panel',weight=torso_weights)
 # Original geometric symbol, small diamond ring and two diagonal ticks. No protected Red Cross symbol.
 y=cy-dep-.003;s=.028
 coords=[(0,s),(s,0),(0,-s),(-s,0)]
 vv=[];ff=[]
 for x,z in coords:vv.extend([Vector((cx+x,y,cz+z)),Vector((cx+x*.61,y-.001,cz+z*.61))])
 for i in range(4):ff.append((i*2,((i+1)%4)*2,((i+1)%4)*2+1,i*2+1))
 make(prefix+'_MedicalMark',vv,ff,'Art25_MedicalIvory',weight=torso_weights)
 # Color-coded top panel on the fabric.
 p=[Vector((cx-rx*.66,cy-dep*.75-.004,cz+rz*.55)),Vector((cx+rx*.66,cy-dep*.75-.004,cz+rz*.55)),Vector((cx+rx*.61,cy-dep*.75-.004,cz+rz*.83)),Vector((cx-rx*.61,cy-dep*.75-.004,cz+rz*.83))]
 make(prefix+'_MedicalFlap',p,[(0,1,2,3)],'Art25_MedicalTeal',weight=torso_weights)
 # Seams along sides of pouch.
 for side in (-1,1):
  at=cx+side*rx*.67
  vv=[Vector((at-.003,y,cz-rz*.54)),Vector((at+.003,y,cz-rz*.54)),Vector((at+.003,y,cz+rz*.54)),Vector((at-.003,y,cz+rz*.54))]
  make(prefix+'_MedicalSeam'+str(side),vv,[(0,1,2,3)],'Art25_Stitch',weight=torso_weights)
# Permanent jacket pouch positioned at chest just below shoulder line; outer costume gear hides it naturally.
pouch('Base',(-.075,-.183,1.19),(.053,.025,.061))
pouch('Light',(-.073,-.209,1.17),(.060,.033,.068))
pouch('Heavy',(-.073,-.222,1.17),(.064,.035,.071))
# Preserve exact approved rig and animation actions; no body macro changes.
gen_maps();rig.data.pose_position='POSE';bpy.context.scene.frame_set(1)
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Claire_OriginalMedicalOutfit.blend'),compress=True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(dest/'Models/MPFB_Claire_Comparison.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
metrics={'bones':len(rig.data.bones),'parts':len(parts),'trianglesAll':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts),'baseHeadHandsVertices':len(body.data.vertices),'independentClothes':[o.name for o in parts if 'Jacket' in o.name or 'Trouser' in o.name or 'Vest' in o.name],'animationActions':[a.name for a in bpy.data.actions],'textureSize':1024,'maps':len(palette)*2}
(root/'Docs/Art/TFART25/source_metrics.json').write_text(json.dumps(metrics,indent=2));print('TFART25_SOURCE_PASS',metrics)
