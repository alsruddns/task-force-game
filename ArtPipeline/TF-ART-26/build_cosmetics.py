"""TF-ART-26 original scenic costume cosmetic surfaces for the two approved MPFB rigs.
No face/body/animation edits, no actual protective performance or equipment function.
"""
import bpy,bmesh,sys,math,json,numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-26';dest=root/'Game/Assets/TaskForce/Art/TFART26';tex=dest/'Textures'
palette={
'HoodEthan':(.082,.099,.079),'HoodClaire':(.076,.094,.103),'HoodBinding':(.120,.141,.140),
'Lens':(.026,.047,.053),'LensFrame':(.107,.132,.131),'CapEthan':(.183,.213,.160),'CapClaire':(.150,.213,.236),
'CapBinding':(.092,.114,.108),'CapAccent':(.152,.300,.312),'BootUpper':(.102,.109,.097),'BootToe':(.083,.090,.084),
'BootSole':(.047,.052,.048),'BootLace':(.145,.160,.144),'BootStitch':(.200,.213,.183)}
def maps():
 for name,c in palette.items():
  size=1024 if name in ['HoodEthan','HoodClaire','BootUpper','CapEthan','CapClaire'] else 512
  y,x=np.mgrid[:size,:size]/size;rg=np.random.default_rng(2606+sum(map(ord,name)))
  grain=rg.normal(0,1,(size,size));broad=(np.sin((x*3+y*2)*math.tau)+.6*np.sin((x*7-y*4)*math.tau)+.4*np.cos((x*15+y*11)*math.tau))/2
  weave=np.sin((x*140+y*20)*math.tau)*np.sin((y*140-x*14)*math.tau)
  if 'Hood' in name or 'Cap' in name:
   fiber=.055*weave+.035*grain;h=.13*weave+.07*broad+.018*grain
  elif name in ['BootUpper','BootToe']:
   fiber=.025*grain+.06*broad;h=.075*grain+.14*broad
  elif name=='BootSole':
   fiber=.015*grain;h=.05*grain
  elif name=='Lens':
   fiber=.02*grain;h=.005*grain
  else:
   fiber=.035*weave+.02*grain;h=.055*weave+.024*grain
  shade=np.clip(.89+.16*broad+fiber,.45,1.30)
  col=np.clip(shade[...,None]*np.array(c)[None,None,:],0,1)
  dy,dx=np.gradient(h);n=np.stack([-dx*1.5,-dy*1.5,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=2)[...,None]
  for suff,data in [('Albedo',col),('Normal',n*.5+.5)]:
   im=bpy.data.images.new('Art26_'+name+'_'+suff,width=size,height=size,alpha=True)
   if suff=='Normal':im.colorspace_settings.name='Non-Color'
   im.pixels.foreach_set(np.concatenate([np.clip(data,0,1),np.ones((size,size,1))],axis=2).astype(np.float32).ravel())
   im.filepath_raw=str(tex/('Art26_'+name+'_'+suff+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
maps()
def comp(o):
 adjacency=[[] for _ in o.data.vertices]
 for edge in o.data.edges:
  a,b=edge.vertices;adjacency[a].append(b);adjacency[b].append(a)
 seen=set();groups=[]
 for i in range(len(adjacency)):
  if i in seen:continue
  stack=[i];seen.add(i);g=[]
  while stack:
   idx=stack.pop();g.append(idx)
   for j in adjacency[idx]:
    if j not in seen:seen.add(j);stack.append(j)
  groups.append(g)
 return sorted(groups,key=len,reverse=True)
class Geo:
 def __init__(self):self.v=[];self.f=[];self.m=[];self.uv=[]
 def face(self,verts,mat,uv=None):
  i=len(self.v);self.v.extend([p.copy() for p in verts]);self.f.append(tuple(range(i,i+len(verts))));self.m.append(mat)
  self.uv.append(uv if uv is not None else [(p.x*7,p.z*7+p.y*2) for p in verts])
 def tube(self,points,radius,mat,seg=6):
  # Thin decorative seam/ribbon following the already-authored surface, not functional geometry.
  for idx in range(len(points)-1):
   a,b=points[idx],points[idx+1];d=(b-a)
   if d.length<1e-5:continue
   d.normalize();u=d.cross(Vector((0,0,1)))
   if u.length<.01:u=d.cross(Vector((0,1,0)))
   u.normalize();w=d.cross(u).normalized()
   for j in range(seg):
    t=j*math.tau/seg;s=(j+1)*math.tau/seg
    p=u*math.cos(t)+w*math.sin(t);q=u*math.cos(s)+w*math.sin(s)
    self.face([a+p*radius,a+q*radius,b+q*radius,b+p*radius],mat,[(j/seg,idx*.2),((j+1)/seg,idx*.2),((j+1)/seg,(idx+1)*.2),(j/seg,(idx+1)*.2)])
 def build(self,name,rig,mats,weight):
  mesh=bpy.data.meshes.new(name+'_Geo');mesh.from_pydata(self.v,[],self.f);mesh.update()
  o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.parent=rig
  used=list(dict.fromkeys(self.m))
  for m in used:mesh.materials.append(mats[m])
  uv=mesh.uv_layers.new(name='CosmeticUV')
  for p in mesh.polygons:
   p.material_index=used.index(self.m[p.index]);p.use_smooth=True
   for k,li in enumerate(p.loop_indices):uv.data[li].uv=self.uv[p.index][k]
  # Weld coincident procedural panel vertices only (UVs remain per loop), robust smooth normals.
  bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00002);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
  for b in rig.data.bones:o.vertex_groups.new(name=b.name)
  for v in mesh.vertices:
   w=weight(v.co);w=sorted(w.items(),key=lambda t:-t[1])[:4];s=sum(x[1] for x in w)
   for n,value in w:
    if value>0:o.vertex_groups[n].add([v.index],value/s,'REPLACE')
  mo=o.modifiers.new('Native visual skin','ARMATURE');mo.object=rig
  return o
def fix_normals(o):
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
def tcount(o):return sum(len(p.vertices)-2 for p in o.data.polygons)
def run(who,file):
 bpy.ops.wm.open_mainfile(filepath=str(file));rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
 mats={}
 for n,c in palette.items():
  m=bpy.data.materials.new('Art26_'+n);m.diffuse_color=(*c,1);m.use_nodes=True;pr=m.node_tree.nodes.get('Principled BSDF');pr.inputs['Base Color'].default_value=(*c,1)
  pr.inputs['Roughness'].default_value=.28 if n=='Lens' else .84;mats[n]=m
 before={o.name:tcount(o) for o in bpy.context.scene.objects if o.type=='MESH' and not o.name.startswith('HighDetail_')}
 hood=bpy.data.objects['Face_Hood'];grp=set(comp(hood)[0]);pp=[v.co.copy() for v in hood.data.vertices];polys=[tuple(p.vertices) for p in hood.data.polygons if all(i in grp for i in p.vertices)]
 tree=BVHTree.FromPolygons(pp,polys,all_triangles=False)
 body=bpy.data.objects['Base_MpfbClothedBody'];headIndices=set(comp(body)[0]);hp=[v.co.copy() for v in body.data.vertices]
 headTree=BVHTree.FromPolygons(hp,[tuple(p.vertices) for p in body.data.polygons if all(i in headIndices for i in p.vertices)],all_triangles=False)
 headpoints=np.array([hp[i][:] for i in headIndices])
 v=np.array([pp[i][:] for i in grp]);mn=v.min(0);mx=v.max(0)
 eyes=[bpy.data.objects['Base_Pupil_right'],bpy.data.objects['Base_Pupil_left']]
 eye=sum(sum((v.co.z for v in o.data.vertices))/len(o.data.vertices) for o in eyes)/2
 yc=float((mn[1]+mx[1])*.5);zc=eye;lo=eye-.020;hi=eye+.021
 zrows=sorted(set([round(float(z),6) for z in np.linspace(eye-.180,mx[2]-.007,23)]+[round(lo,6),round(lo+.006,6),round(hi-.006,6),round(hi,6)]))
 N=48;rows=[]
 for z in zrows:
  rr=[];origin=Vector((0,yc,z))
  for i in range(N):
   t=i*math.tau/N;d=Vector((math.cos(t),math.sin(t),0));hit,n,_,distance=tree.ray_cast(origin,d,1)
   if hit is None:
    # Old cap pole may not intersect exactly at the top: smoothly taper.
    f=max(.12,math.sqrt(max(0,1-((z-(mn[2]+mx[2])*.5)/((mx[2]-mn[2])*.5))**2)))
    hit=origin+Vector((d.x*(mx[0]-mn[0])*.5*f,d.y*(mx[1]-mn[1])*.5*f,0))
   fold=.0026*math.sin((z-mn[2])*88+t*3)*math.exp(-((z-(eye-.066))/.056)**2)+.0012*math.sin(t*7+z*30)
   p=hit+d*(.002+fold)
   # Soft continuous lower drape, fitted to measured native jaw silhouette.
   # It smoothly overlaps the separate existing high collar without a protruding chin piece.
   rz=z-eye
   if rz<-.081:
    knots=[-.180,-.151,-.125,-.105,-.081]
    sx=1.0 if who=='Ethan' else .95
    front=[-.145,-.166,-.176,-.182,-.185]
    if who=='Claire':front=[x+.006 for x in front]
    rear=[.045,.047,.049,.052,.057]
    rx=float(np.interp(rz,knots,[.072,.076,.080,.085,.093]))*sx
    yf=float(np.interp(rz,knots,front));yb=float(np.interp(rz,knots,rear))
    mid=(yf+yb)*.5;ry=(yb-yf)*.5
    tailored=Vector((rx*d.x,mid+ry*d.y,z))
    blend=max(0,min(1,(-.081-rz)/.025))
    p=p.lerp(tailored,blend)
   rr.append(p)
  rows.append(rr)
 g=Geo();cloth='Hood'+who;hole=[]
 for j in range(len(rows)-1):
  for i in range(N):
   k=(i+1)%N;mid=(zrows[j]+zrows[j+1])*.5;width=3 if lo+.005<mid<hi-.005 else 2
   pts=[rows[j][i],rows[j][k],rows[j+1][k],rows[j+1][i]]
   if lo-.001<=mid<=hi+.001 and (32-width<=i<32+width or 40-width<=i<40+width):
    hole.append((j,i))
    # Dark smoked cosmetic eye insert set behind actual cloth opening. Native eyes remain untouched.
    shifted=[p-Vector((p.x*.012,-.003,0)) for p in pts]
    g.face(shifted,'Lens',[(i/N,j/len(rows)),((i+1)/N,j/len(rows)),((i+1)/N,(j+1)/len(rows)),(i/N,(j+1)/len(rows))])
   else:g.face(pts,cloth,[(i/N,j/(len(rows)-1)),((i+1)/N,j/(len(rows)-1)),((i+1)/N,(j+1)/(len(rows)-1)),(i/N,(j+1)/(len(rows)-1))])
 # Top hood closed; the actual eye cutout is covered with an original rounded visual insert.
 # Smooth rounded outer eye trim overlays the stepped tessellation edge, preserving native eyes.
 def ringcap(row,z,mat):
  center=sum(row,Vector())/len(row);center.z=z
  for i in range(N):g.face([center,row[i],row[(i+1)%N]],mat)
 ringcap(rows[-1],float(mx[2]+.001),cloth)
 def round_point(a,z,offset):
  direction=Vector((math.cos(a),math.sin(a),0));origin=Vector((0,yc,z))
  hit,_,_,d=tree.ray_cast(origin,direction,.5)
  if hit is None:hit=origin+direction*.10
  return hit+direction*offset
 for centerIndex in (32,40):
  centerAngle=centerIndex*math.tau/N
  loops=[]
  for scale,offset in [(1.0,.005),(.84,.006),(.81,.004)]:
   ring=[]
   for k in range(32):
    t=k*math.tau/32
    dx=math.copysign(abs(math.cos(t))**.60,math.cos(t));dz=math.copysign(abs(math.sin(t))**.64,math.sin(t))
    ring.append(round_point(centerAngle+dx*.46*scale,eye+dz*.026*scale,offset))
   loops.append(ring)
  for l in range(2):
   for k in range(32):g.face([loops[l][k],loops[l][(k+1)%32],loops[l+1][(k+1)%32],loops[l+1][k]],'LensFrame')
  center=round_point(centerAngle,eye,.004)
  for k in range(32):g.face([center,loops[-1][k],loops[-1][(k+1)%32]],'Lens',[(.5,.5),(.5+.5*math.cos(k*math.tau/32),.5+.5*math.sin(k*math.tau/32)),(.5+.5*math.cos((k+1)*math.tau/32),.5+.5*math.sin((k+1)*math.tau/32))])
 g.tube([row[12]+Vector((0,.001,0)) for row in rows],.0017,'HoodBinding',4)

 bpy.data.objects.remove(hood,do_unlink=True);newhood=g.build('Face_Hood',rig,mats,lambda p:{'head':1})
 # Existing independent goggles retained as an optional separate cosmetic. Expand their old visual eye panel
 # slightly and assign contrast opaque lens/frame materials, no functional optical spec.
 goggles=bpy.data.objects['Face_Goggles'];gg=comp(goggles)
 for component in gg:
  if len(component)==96:
   c=sum((goggles.data.vertices[i].co for i in component),Vector())/len(component)
   for i in component:
    a=goggles.data.vertices[i].co;a.x=c.x+(a.x-c.x)*1.09;a.z=eye+(a.z-eye)*1.10
 for i,m in enumerate(goggles.data.materials):goggles.data.materials[i]=mats['Lens' if 'Lens' in m.name else 'LensFrame']
 # Original decorative helmet textile shell with fitted curved upper panels, less exaggerated front rim.
 for prefix in ['Light','Heavy']:
  old=bpy.data.objects[prefix+'_HelmetShell'];v=np.array([v.co[:] for v in old.data.vertices]);mn2=v.min(0);mx2=v.max(0)
  for o in list(bpy.context.scene.objects):
   if o.type=='MESH' and o.name.startswith(prefix+'_Helmet'):bpy.data.objects.remove(o,do_unlink=True)
  cap=Geo();n=36;ar=9;center=(mn2+mx2)/2
  radx=(mx2[0]-mn2[0])*.48;front=(mx2[1]-mn2[1])*.45;rear=(mx2[1]-mn2[1])*.44;middle=(mn2[1]+mx2[1])*.5+.012
  z0=float(mn2[2]-.003);top=float(mx2[2]-.008);R=[]
  for j in range(ar+1):
   phi=j/ar*math.pi*.5
   rr=[]
   for i in range(n):
    t=i*math.tau/n;cs=math.cos(t);sn=math.sin(t);scale=max(.025,math.cos(phi)**.83)
    drop=(.010*(1-abs(sn))+.006*max(0,sn)-.009*max(0,-sn))*math.cos(phi)**5
    x=radx*cs*scale;y=middle+sn*(front if sn<0 else rear)*scale;z=z0+(top-z0)*math.sin(phi)-drop+.0014*math.sin(t*6)*math.cos(phi)**2
    rr.append(Vector((x,y,z)))
   R.append(rr)
  for j in range(ar):
   for i in range(n):cap.face([R[j][i],R[j][(i+1)%n],R[j+1][(i+1)%n],R[j+1][i]],'Cap'+who,[(i/n,j/ar),((i+1)/n,j/ar),((i+1)/n,(j+1)/ar),(i/n,(j+1)/ar)])
  for i in range(n):
   cap.face([R[-1][i],R[-1][(i+1)%n],Vector((0,middle,top+.001))],'Cap'+who)
  cap.tube(R[0]+[R[0][0]],.0027,'CapBinding',5)
  for i in [1,10,19,28]:cap.tube([row[i]+Vector((0,0,.0012)) for row in R[1:-2]],.0015,'CapBinding',5)
  if who=='Claire':
   # Tiny original slate-teal cloth side identifier, not a real insignia/functional accessory.
   for i in [0,18]:
    k=(i+1)%n;cap.face([p+Vector((.001 if i==0 else -.001,0,0)) for p in [R[1][i],R[1][k],R[4][k],R[4][i]]],'CapAccent',[(0,0),(1,0),(1,1),(0,1)])
  cap.build(prefix+'_HelmetArt26',rig,mats,lambda p:{'head':1})
 # Boot material & additional decorative surface meshes use previous approved foot silhouette/skin.
 boots=[]
 for side in 'lr':
  old=bpy.data.objects['Base_FittedBoot_'+side];pts=[v.co.copy() for v in old.data.vertices];oldweights=[{old.vertex_groups[g.group].name:g.weight for g in v.groups} for v in old.data.vertices]
  kd=KDTree(len(pts))
  for i,p in enumerate(pts):kd.insert(p,i)
  kd.balance()
  def weight(p):
   w={}
   for _,idx,d in kd.find_n(p,4):
    for n,value in oldweights[idx].items():w[n]=w.get(n,0)+value/max(.001,d)**2
   return w
  tree=BVHTree.FromPolygons(pts,[tuple(p.vertices) for p in old.data.polygons],all_triangles=False)
  v=np.array([p[:] for p in pts]);bmin=v.min(0);bmax=v.max(0);cx=(bmin[0]+bmax[0])*.5;cy=(bmin[1]+bmax[1])*.5;half=(bmax[0]-bmin[0])*.5
  for i,m in enumerate(old.data.materials):old.data.materials[i]=mats['BootSole' if 'Sole' in m.name else 'BootUpper']
  def down(x,y):
   hit,n,_,d=tree.ray_cast(Vector((x,y,float(bmax[2]+.05))),Vector((0,0,-1)),.6)
   return hit+n*.0025 if hit is not None else None
  def sidehit(y,z,sgn):
   hit,n,_,d=tree.ray_cast(Vector((cx+sgn*(half+.08),y,z)),Vector((-sgn,0,0)),.35)
   return hit+n*.0025 if hit is not None else None
  detail=Geo();bn=32;sole=[]
  for z,w in [(0.004,.001),(0.020,.0035),(0.037,.001)]:
   row=[]
   for i in range(bn):
    t=i*math.tau/bn;d=Vector((math.cos(t),math.sin(t),0));hit,n,_,dist=tree.ray_cast(Vector((cx,cy,z)),d,.4)
    if hit is None:hit=Vector((cx+math.cos(t)*half*.9,cy+math.sin(t)*(bmax[1]-bmin[1])*.46,z))
    row.append(hit+d*w)
   sole.append(row)
  for j in range(len(sole)-1):
   for i in range(bn):detail.face([sole[j][i],sole[j][(i+1)%bn],sole[j+1][(i+1)%bn],sole[j+1][i]],'BootSole',[(i/bn,j/3),((i+1)/bn,j/3),((i+1)/bn,(j+1)/3),(i/bn,(j+1)/3)])
  detail.tube(sole[-1]+[sole[-1][0]],.0013,'BootStitch',4)
  # Toe cap uses existing continuous boot faces, avoiding a detached projected overlay.
  old.data.materials.append(mats['BootToe']);toeIndex=len(old.data.materials)-1
  for poly in old.data.polygons:
   c=poly.center
   if c.y<float(bmin[1]+.075) and c.z>.032:poly.material_index=toeIndex
  edge=[down(float(x),float(bmin[1]+.078)) for x in np.linspace(cx-half*.52,cx+half*.52,8)]
  detail.tube([p for p in edge if p is not None],.0014,'BootStitch',4)
  # V-shaped lace overlays on the upper vamp, directly projected to existing mesh.
  ys=[]
  for y in np.linspace(bmin[1]+.090,bmin[1]+.182,11):
   p=down(cx,float(y))
   if p is not None and .07<p.z<bmax[2]*.80:ys.append(float(y))
  ys=ys[:5]
  for j in range(len(ys)-1):
   for sgn in [-1,1]:
    path=[]
    for k in range(4):
     f=k/3;x=cx+(1-2*f)*sgn*half*.33;y=ys[j]*(1-f)+ys[j+1]*f;p=down(x,y)
     if p is not None:path.append(p+Vector((0,0,.002)))
    if len(path)>1:detail.tube(path,.0023,'BootLace',4)
  for sgn in [-1,1]:
   line=[]
   for z in np.linspace(.055,float(bmax[2]-.018),8):
    y=cy+.025+(z-.06)*.10;p=sidehit(y,float(z),sgn)
    if p is not None:line.append(p)
   if len(line)>1:detail.tube(line,.0014,'BootStitch',4)
   ankle=[]
   for y in np.linspace(cy-.018,bmax[1]-.02,6):
    p=sidehit(float(y),float(bmax[2]-.024),sgn)
    if p is not None:ankle.append(p)
   if len(ankle)>1:detail.tube(ankle,.0015,'BootToe',4)
  boots.append(detail.build('Base_BootDetail_'+side,rig,mats,weight))
 # Retain the exact old native clothing and face data, exclude archived high jacket from exported game FBX.
 parts=[o for o in bpy.context.scene.objects if o.type=='MESH' and not o.name.startswith('HighDetail_')]
 after={o.name:tcount(o) for o in parts}
 rig.data.pose_position='POSE';bpy.context.scene.frame_set(1)
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(who+'_OriginalCosmetics.blend')),compress=True)
 bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(dest/'Models'/('MPFB_'+who+'_Comparison.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
 return {'character':who,'bones':len(rig.data.bones),'beforeAllTriangles':sum(before.values()),'afterAllTriangles':sum(after.values()),'hoodTri':after['Face_Hood'],'oldHoodTri':before['Face_Hood'],'bootDetailsTri':sum(after[o.name] for o in boots),'helmetTriangles':sum(v for k,v in after.items() if 'HelmetArt26' in k),'oldHelmetTriangles':sum(v for k,v in before.items() if 'Helmet' in k),'eyeOpeningFaces':len(hole),'actions':[a.name for a in bpy.data.actions]}
res=[]
for who,rel in [('Ethan','TF-ART-22/Ethan_HighToLow_Cloth.blend'),('Claire','TF-ART-25/Claire_OriginalMedicalOutfit.blend')]:res.append(run(who,root/'ArtPipeline'/rel))
(root/'Docs/Art/TFART26/source_metrics.json').write_text(json.dumps(res,indent=2));print('TFART26_SOURCE_PASS',res,flush=True)
