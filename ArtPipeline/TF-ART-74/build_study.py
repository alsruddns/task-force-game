"""ART74 original geometry study on copies of ART16/27 Blender sources.
No Blender renderer, no engine, no gameplay. Export projected actual evaluated triangles for lightweight CPU contact sheets.
"""
from pathlib import Path
import bpy, math, sys, json, hashlib
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]); out=root/'ArtPipeline/TF-ART-74'; docs=root/'Docs/Art/TFART74'
src=(root/'ArtPipeline/TF-ART-16/build_creatures.py').read_text()
exec(src.split('bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()')[0])
out=root/'ArtPipeline/TF-ART-74'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def meshes():return [o for o in bpy.context.scene.objects if o.type=='MESH']
def rig():return next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
def rig_sig(r):return [(b.name,b.parent.name if b.parent else None,tuple(b.head_local),tuple(b.tail_local),tuple(sum((tuple(v) for v in b.matrix_local),()))) for b in r.data.bones]
def feet(z):
 return {(o.name,v.index):tuple(v.co) for o in meshes() for v in o.data.vertices if v.co.z<z}
def posed_feet(z):
 dg=bpy.context.evaluated_depsgraph_get();d={}
 for o in meshes():
  ev=o.evaluated_get(dg);m=ev.to_mesh()
  for v in o.data.vertices:
   if v.co.z<z:d[(o.name,v.index)]=tuple(ev.matrix_world@m.vertices[v.index].co)
  ev.to_mesh_clear()
 return d
def projection():
 # Same two camera bases before and after, matched pose frame.
 result={}
 dg=bpy.context.evaluated_depsgraph_get()
 for label,cam in [('RTS',Vector((-.62,-.80,1.20)).normalized()),('Side',Vector((1,-.10,.33)).normalized())]:
  right=Vector((0,0,1)).cross(cam).normalized();up=cam.cross(right).normalized()
  faces=[]
  for o in meshes():
   ev=o.evaluated_get(dg);m=ev.to_mesh();m.calc_loop_triangles();world=ev.matrix_world
   verts=[world@v.co for v in m.vertices]
   for t in m.loop_triangles:
    v=[verts[i] for i in t.vertices]; normal=(v[1]-v[0]).cross(v[2]-v[0]).normalized()
    if normal.dot(cam)<0:continue
    mat=m.materials[t.material_index] if t.material_index<len(m.materials) else None
    c=tuple(mat.diffuse_color[:3]) if mat else (.25,.25,.25)
    light=(.44+.56*max(0,normal.dot(Vector((-.35,-.42,.84)).normalized())))
    rgb=[int(255*min(1,max(0,c[i]*light))**.65) for i in range(3)]
    faces.append([sum(p.dot(cam) for p in v)/3,[[p.dot(right),-p.dot(up)] for p in v],rgb])
   ev.to_mesh_clear()
  result[label]=faces
 return result
def loop_shell(name, center, u, v, radii, mat, bone, skew):
 # Integral-looking thick folded annular organic tissue, no loose point/tentacle.
 c=Vector(center);u=Vector(u).normalized();v=Vector(v).normalized();n=u.cross(v).normalized()
 vs=[];fs=[];rings=48;sides=12
 for j in range(rings):
  a=math.tau*j/rings;wave=1+.24*math.sin(2*a+skew)+.13*math.cos(3*a+skew)+.065*math.cos(5*a)
  ctr=c+u*(math.cos(a)*radii[0]*wave)+v*(math.sin(a)*radii[1]*wave)+n*(.09*math.sin(2*a+skew))
  radial=(u*math.cos(a)+v*math.sin(a)).normalized()
  width=radii[2]*(1+.47*math.sin(a+skew)+.15*math.cos(3*a))
  for k in range(sides):
   b=math.tau*k/sides;rr=width*(1+.05*math.sin(4*b+2*a))
   vs.append(ctr+radial*(rr*math.cos(b))+n*(rr*(.43+.17*math.sin(a+skew))*math.sin(b)))
 for j in range(rings):
  for k in range(sides):
   fs.append((j*sides+k,j*sides+(k+1)%sides,((j+1)%rings)*sides+(k+1)%sides,((j+1)%rings)*sides+k))
 o=mesh_obj(name,vs,fs,mat);assign_skin(o,rig(),lambda p:{bone:1});uv_project(o,1.9);return o
def count():return sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes())
reports=[];images={}
for key,folder,name,cut in [('Runner','TF-ART-16','Hollow_Runner',.25),('Hive','TF-ART-27','Hive_Mother',.8)]:
 path=root/'ArtPipeline'/folder/(name+'.blend');beforehash=digest(path)
 bpy.ops.wm.open_mainfile(filepath=str(path));bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
 r=rig();rs=rig_sig(r);oldfeet=feet(cut);oldposed=posed_feet(cut);nt=count()
 images[key]={'Original':projection()}
 if key=='Runner':
  for o in list(meshes()):
   if 'WeatheredGrowth' in o.name:
    bpy.data.objects.remove(o,do_unlink=True);continue
   for vert in o.data.vertices:
    x,y,z=vert.co
    # Continuous asymmetric displacement limited to head/neck and high shoulder.
    w=smooth((z-.98)/.45);side=smooth((x+.15)/.31)
    vert.co.x+=.058*w*(.65+.35*side)
    vert.co.z+=.033*w*math.sin(x*13+z*4)-.030*w
    vert.co.y+=.038*w*math.sin(z*9+x*6)
   o.data.update()
  # Three compressed organic folded bands rising from one shoulder; retain original skin/cloth palette.
  mat=bpy.data.materials['GiantRidge']
  for i in range(2):
   loop_shell('Study74_ShoulderFold'+str(i),(.105+i*.026,-.073+i*.020,1.165+i*.024),(1,.10,.25),(.05,.58,.81),(.054+i*.009,.070+i*.006,.025),mat,'spine_3',.45*i)
 else:
  for o in list(meshes()):
   if 'AbdominalLobe' in o.name or 'DorsalKeel' in o.name:
    bpy.data.objects.remove(o,do_unlink=True);continue
   if 'ContinuousBody' in o.name:
    for vert in o.data.vertices:
     x,y,z=vert.co;w=smooth((z-2.95)/.64)
     vert.co.x+=.33*w*math.sin(y*1.1+.6);vert.co.z+=.15*w*math.sin(x*2+y)
    o.data.update()
  mat=bpy.data.materials['HiveHide']
  # Off-axis, partially embedded annular folds of the upper collective mass.
  # Lower creature/feet remain untouched. No repeated boulder lobes or radiating tentacles.
  loop_shell('Study74_PrimaryFold',(.08,.29,3.69),(.92,.22,.28),(-.22,.58,.79),(1.02,.93,.31),mat,'hips',.3)
  loop_shell('Study74_SecondaryFold',(-.40,.89,3.61),(.65,-.68,.36),(.22,.65,.74),(.77,.79,.31),mat,'hips',1.6)
  loop_shell('Study74_FrontFold',(.55,-.63,3.36),(.79,.15,.52),(-.52,.40,.73),(.56,.61,.26),mat,'spine_1',2.5)
 bpy.context.view_layer.update();assert rig_sig(r)==rs;assert feet(cut)==oldfeet
 newposed=posed_feet(cut); assert set(newposed)==set(oldposed)
 delta=max((Vector(newposed[k])-Vector(oldposed[k])).length for k in oldposed); assert delta<1e-6
 images[key]['Study']=projection()
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Study74.blend')),compress=True)
 assert digest(path)==beforehash
 reports.append(dict(name=name,bones=len(rs),originalTriangles=nt,studyTriangles=count(),referenceFrame=1,lowerVertices=len(oldfeet),lowerRestDelta=0,lowerPosedDelta=delta,sourceSHA256=beforehash))
 print('ART74',reports[-1],flush=True)
(docs/'mesh_metrics.json').write_text(json.dumps(reports,indent=2))
(out/'projected_faces.json').write_text(json.dumps(images,separators=(',',':')))
