"""Check original texture bytes and RGBA source only. No shader equivalence claim."""
from pathlib import Path
from PIL import Image
import hashlib,json,sys
out=Path(sys.argv[1]);p=out/'ART97_TreeStaticManifest.json';m=json.loads(p.read_text())
for a in m['assets']:
 a['imported_image_references_not_validated']=[{'name':n,'basename':Path(f).name} if isinstance(n,str) else n for n,f in a['imported_image_references_not_validated']]
records=[]
for name,sha in m['source_texture_provenance'].items():
 path=out.parent/'art96/base_assets'/name;assert hashlib.sha256(path.read_bytes()).hexdigest()==sha
 im=Image.open(path);r={'name':name,'sha256':sha,'mode':im.mode,'dimensions':list(im.size)}
 if im.mode=='RGBA':
  alpha=im.getchannel('A');h=alpha.histogram();r.update({'alpha_min_max':alpha.getextrema(),'alpha_zero_pixels':h[0],'alpha_opaque_pixels':h[255],'alpha_partial_pixels':sum(h[1:255]),'alpha_plane_sha256':hashlib.sha256(alpha.tobytes()).hexdigest()})
  assert h[0]>0 and h[255]>0 and sum(h[1:255])>0
 records.append(r)
m['source_texture_byte_and_alpha_checks']=records
m['texture_delivery']='Reuse exact existing ART06 project images, not duplicated; SHA provenance above. FBX stripped references, no embedded image dependency guarantee.'
p.write_text(json.dumps(m,indent=2));print('ART97 source textures PASS')
