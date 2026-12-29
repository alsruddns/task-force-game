"""ART75 material-only study on exact ART74 candidate mesh copies.
Packed original procedural texture maps, no external asset or actual render engine.
"""
from pathlib import Path
import bpy, math, sys, json, hashlib
import numpy as np
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-75';docs=root/'Docs/Art/TFART75'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def meshes():return [o for o in bpy.context.scene.objects if o.type=='MESH']
def snapshot():
 result={}
 for o in meshes():
  h=hashlib.sha256()
  for v in o.data.vertices:
   h.update(repr((tuple(v.co),tuple((g.group,g.weight) for g in v.groups))).encode())
  for p in o.data.polygons:h.update(repr(tuple(p.vertices)).encode())
  result[o.name]=(len(o.data.vertices),len(o.data.polygons),h.hexdigest())
 return result
def skeleton():
 r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
 return [(b.name,b.parent.name if b.parent else None,tuple(b.head_local),tuple(b.tail_local),tuple(tuple(v) for v in b.matrix_local)) for b in r.data.bones]
N=256
yy,xx=np.mgrid[0:N,0:N]/N;T=math.tau
# Palette in linear color values. Non-emissive, low saturation, differentiated cloth vs dry/soft tissue.
pal={
 'skin':((.205,.237,.212),(.026,.012,.028),.69),
 'cloth':((.138,.185,.204),(.013,.012,.018),.92),
 'pants':((.112,.155,.175),(.012,.012,.013),.94),
 'trim':((.055,.062,.062),(.016,.014,.013),.86),
 'eye':((.115,.118,.092),(.022,.011,.015),.64),
 'hive':((.173,.215,.200),(.030,.018,.034),.77),
 'fold':((.198,.153,.222),(.025,.022,.035),.55),
}
def maps(key):
 c,accent,rough=pal[key]; rng=np.random.default_rng(7590+list(pal).index(key))
 # periodic multi-frequency domain warp; organic non-geometric creases and subtle micrograin
 u=xx+.07*np.sin(T*(2*yy+xx))+.024*np.sin(T*(5*yy-3*xx))
 v=yy+.07*np.cos(T*(2*xx-yy))
 cloud=(np.sin(T*(3*u+2*v))+.48*np.cos(T*(5*v-2*u))+.22*np.sin(T*(13*u+9*v)))/1.7
 fold=(.5+.5*np.cos(T*(5*u+3*v+.21*np.sin(T*2*v))))**5
 crease=(.5+.5*np.cos(T*(8*v-2*u+.45*np.sin(T*2*u))))**11
 micro=rng.normal(0,.018,(N,N))
 if key in ('cloth','pants','trim'):
  weave=np.sin(T*64*xx)*np.cos(T*64*yy)
  h=.065*cloud+.027*weave+micro*.45;variation=.92+.16*cloud+micro
  color=np.array(c)[None,None,:]*variation[:,:,None]
 elif key=='eye':
  h=.008*cloud; color=np.array(c)[None,None,:]*(.95+.08*cloud[:,:,None])
 else:
  # Broad broken bands are visible on the actual mesh, pores only close.
  h=.055*cloud+.042*fold-.035*crease+micro*.12
  color=np.array(c)[None,None,:]*(.94+.12*cloud[:,:,None]) + np.array(accent)[None,None,:]*(.45*fold[:,:,None]-.50*crease[:,:,None])
  color*=1+.25*micro[:,:,None]
 dy,dx=np.gradient(h);norm=np.stack((-dx*4,-dy*4,np.ones_like(dx)),axis=-1);norm/=np.linalg.norm(norm,axis=-1)[...,None]
 return np.clip(color,.022,.42),norm*.5+.5,rough
def packed(name,arr,normal=False):
 im=bpy.data.images.new(name,width=N,height=N,alpha=False,float_buffer=False)
 if normal:im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(np.concatenate([arr,np.ones((N,N,1))],axis=2).astype(np.float32).ravel())
 im.pack();return im
def material(key):
 col,norm,rough=maps(key);m=bpy.data.materials.new('Study75_'+key);m.diffuse_color=(*pal[key][0],1);m.use_nodes=True
 nodes=m.node_tree.nodes;links=m.node_tree.links;p=nodes.get('Principled BSDF')
 p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=0;p.inputs['Emission Strength'].default_value=0
 tex=nodes.new('ShaderNodeTexImage');tex.name='ART75 original color';tex.image=packed('Study75_'+key+'_Color',col);tex.extension='REPEAT';tex.interpolation='Linear'
 normal=nodes.new('ShaderNodeTexImage');normal.name='ART75 original normal';normal.image=packed('Study75_'+key+'_Normal',norm,True);normal.extension='REPEAT'
 nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.32 if key=='fold' else .25
 links.new(tex.outputs['Color'],p.inputs['Base Color']);links.new(normal.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],p.inputs['Normal'])
 return m,col,norm
def category(obj,old):
 n=old.name.lower()
 if 'study74_' in obj.name.lower():return 'fold'
 if 'eye' in n:return 'eye'
 if 'cloth' in n:return 'cloth'
 if 'pants' in n:return 'pants'
 if 'trim' in n:return 'trim'
 if 'hive' in n:return 'hive'
 if 'ridge' in n or 'plate' in n:return 'fold'
 return 'skin'
def projection(cache=None):
 results={};dg=bpy.context.evaluated_depsgraph_get()
 for label,cam in [('RTS',Vector((-.62,-.80,1.20)).normalized()),('Side',Vector((1,-.10,.33)).normalized())]:
  right=Vector((0,0,1)).cross(cam).normalized();up=cam.cross(right).normalized()
  faces=[]
  for o in meshes():
   ev=o.evaluated_get(dg);m=ev.to_mesh();m.calc_loop_triangles();world=ev.matrix_world;normmat=world.to_3x3().inverted().transposed()
   verts=[world@v.co for v in m.vertices];uv=m.uv_layers.active
   for t in m.loop_triangles:
    vs=[verts[i] for i in t.vertices];norm=(vs[1]-vs[0]).cross(vs[2]-vs[0]).normalized()
    if norm.dot(cam)<0:continue
    mat=m.materials[t.material_index] if t.material_index<len(m.materials) else None
    c=list(mat.diffuse_color[:3]) if mat else [.25]*3
    key=mat.name.removeprefix('Study75_') if mat and mat.name.startswith('Study75_') else ''
    pp=[[v.dot(right),-v.dot(up),v.dot(cam)] for v in vs]
    nn=[]
    for i in t.vertices:
     n=(normmat@m.vertices[i].normal).normalized()
     nn.append([n.x,n.y,n.z])
    uvs=[list(uv.data[i].uv) for i in t.loops] if uv else [[0,0]]*3
    faces.append([pp,nn,uvs,c,key])
   ev.to_mesh_clear()
  results[label]=faces
 return results
reports=[];data={}
for name in ('Hollow_Runner','Hive_Mother'):
 src=root/'ArtPipeline/TF-ART-74'/(name+'_Study74.blend');sha=digest(src)
 bpy.ops.wm.open_mainfile(filepath=str(src));bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
 base=snapshot();rig=skeleton();data[name]={'ART74':projection()}
 slots_before=sum(len(o.data.materials) for o in meshes())
 cache={}
 # Material only on copied scene. No change in topology, vertices, weights, or rig.
 for o in meshes():
  for idx,old in enumerate(list(o.data.materials)):
   if old is None:continue
   key=category(o,old)
   if key not in cache:cache[key]=material(key)
   o.data.materials[idx]=cache[key][0]
 bpy.context.view_layer.update();assert base==snapshot() and rig==skeleton()
 data[name]['ART75']=projection(cache)
 for k,(mat,c,n) in cache.items():
  # Save exact arrays for the CPU preview only, not committed (maps packed into blend).
  np.savez_compressed(out/(k+'_preview.npz'),color=c,normal=n)
 # Material nodes and texture pack state, source hash, exact topology and skin checks.
 report=dict(name=name,bones=len(rig),sourceSHA256=sha,meshCount=len(base),vertices=sum(v[0] for v in base.values()),slotsBefore=slots_before,slotsAfter=sum(len(o.data.materials) for o in meshes()),meshSkinExact=True,rigExact=True,materials=sorted(cache),packedMaps=sum(len([n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and n.image.packed_file]) for m,_,_ in cache.values()))
 reports.append(report);bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Surface75.blend')),compress=True);assert digest(src)==sha;print('ART75',report,flush=True)
(docs/'material_checks.json').write_text(json.dumps(reports,indent=2))
(out/'projected_faces.json').write_text(json.dumps(data,separators=(',',':')))
