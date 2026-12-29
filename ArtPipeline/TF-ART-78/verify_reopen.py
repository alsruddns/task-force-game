"""Reopen ART78 source to verify 3 independent visible-effect collections and actual transform samples."""
import bpy, json, sys
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene
names=('01 Revive','02 Momentum','03 Reveal')
counts={};temporal={}
for n in names:
 c=bpy.data.collections[n];assert len(c.objects)>0
 counts[n]={'mesh':len(c.objects),'animated':sum(o.animation_data is not None for o in c.objects),'visibleDefault':not c.hide_render}
 assert counts[n]['mesh']==counts[n]['animated']
 o=next(o for o in c.objects if o.type=='MESH');samples=[]
 for f in (1,8,18,30,36):
  s.frame_set(f);bpy.context.view_layer.update();samples.append([f,tuple(o.scale)])
 assert len({tuple(x[1]) for x in samples})==5
 temporal[n]=samples
assert counts['01 Revive']['visibleDefault'] and not counts['02 Momentum']['visibleDefault'] and not counts['03 Reveal']['visibleDefault']
assert s.cycles.device=='CPU' and s.render.threads==2 and s.render.fps==30 and s.frame_start==1 and s.frame_end==36
assert not any(im.source=='FILE' for im in bpy.data.images)
(root/'Docs/Art/TFART78/reopen_checks.json').write_text(json.dumps({'counts':counts,'samples':temporal,'fps':30,'frameRange':[1,36],'sourceExternalImages':0,'status':'PASS'},indent=2))
print('ART78 REOPEN PASS',counts)
