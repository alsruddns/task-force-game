import bpy,sys,numpy as np,json
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1])
for name,file in [('Ethan','TF-ART-22/Ethan_HighToLow_Cloth.blend'),('Claire','TF-ART-25/Claire_OriginalMedicalOutfit.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline'/file))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
 for nm in ['Face_Hood','Face_Goggles','Base_FittedBoot_l','Base_MpfbClothedBody','Heavy_HelmetShell']:
  o=bpy.data.objects[nm];v=np.array([list(x.co) for x in o.data.vertices]);adj=[[] for _ in v]
  for edge in o.data.edges:a,b=edge.vertices;adj[a].append(b);adj[b].append(a)
  ret=[];seen=set()
  for i in range(len(v)):
   if i in seen:continue
   st=[i];grp=[];seen.add(i)
   while st:
    a=st.pop();grp.append(a)
    for b in adj[a]:
     if b not in seen:seen.add(b);st.append(b)
   group=v[grp];ret.append((len(grp),group.min(0).round(4).tolist(),group.max(0).round(4).tolist()))
  print(name,nm,sorted(ret,reverse=True)[:10])
  if nm=='Base_MpfbClothedBody':
   for z in np.linspace(v[:,2].max()-.24,v[:,2].max(),13):
    pts=v[(abs(v[:,2]-z)<.012)&(abs(v[:,0])<.15)]
    if len(pts):print(round(z,4),pts.min(0).round(4),pts.max(0).round(4))
