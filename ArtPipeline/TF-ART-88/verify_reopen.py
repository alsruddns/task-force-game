import bpy,sys,json,hashlib,struct
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;c=json.loads((d/'checks.json').read_text())
def digest(o):
 h=hashlib.sha256()
 for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
 for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+('i'*len(p.vertices)),*p.vertices))
 return h.hexdigest()
assert all(digest(bpy.data.objects[k])==v for k,v in c['base_mesh_sha256'].items())
fx=bpy.data.collections['ART88 Ambient added visuals'];assert len(fx.objects)==7
assert sum(len(o.data.polygons) for o in fx.objects if o.name.startswith('ART88 Decorative mote'))==100
assert len([o for o in s.objects if o.type=='LIGHT'])==3
assert not bpy.data.images
sample=[]
for f in (1,9,17,28,37,49):
 s.frame_set(f)
 vals={m.name:m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value for m in bpy.data.materials if m.name in ('ART88 Lamp soft indicator','ART88 Warm surface pulse','ART88 Inner soft pulse')}
 sample.append({'frame':f,'emission':vals,'motes':[list(o.location) for o in fx.objects if o.name.startswith('ART88 Decorative mote')]})
assert sample[0]['emission']!=sample[3]['emission'];assert sample[0]['emission']==sample[-1]['emission']
assert sample[0]['motes']!=sample[3]['motes'];assert all(abs(a-b)<.00001 for aa,bb in zip(sample[0]['motes'],sample[-1]['motes']) for a,b in zip(aa,bb))
assert s.frame_end==48 and s.render.fps==24 and s.cycles.device=='CPU' and s.render.threads==2
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','base_meshes_unchanged':3,'optional_objects':7,'existing_scene_light_count':3,'sample_values':sample,'external_textures':0},indent=2))
print('ART88 REOPEN PASS')
