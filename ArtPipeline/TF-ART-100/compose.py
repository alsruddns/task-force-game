"""Label prior actual ART84 frames with source time; no new renders."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import hashlib,json,sys
d=Path(sys.argv[1]);src=d.parent/'art84';font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf';out=Image.new('RGB',(960,806),(15,22,28));p=ImageDraw.Draw(out);p.text((20,13),'ART100  /  SOURCE PHASE REFERENCE',font=ImageFont.truetype(bold,25),fill=(235,240,240));p.text((20,46),'Existing ART84 frames • VISUAL STUDY / NOT GAMEPLAY • source timing only',font=ImageFont.truetype(font,16),fill=(141,211,203))
rows=[]
for i,(f,label) in enumerate([(1,'APPROACH START'),(26,'LOWERING START'),(51,'LOWERING / HANDOFF'),(81,'SOURCE RISE'),(111,'SOURCE RECOVERY'),(126,'CONFIRMATION ACCENT')]):
 ix=(f-1)//5;path=src/f'frame_{ix:03}.png';x=20+(i%3)*310;y=82+(i//3)*345
 arr=Image.open(path).convert('RGB');arr.thumbnail((300,300));out.paste(arr,(x,y+28));p.text((x,y),f'{label}  F{f}  {(f-1)/30:.2f}s',font=ImageFont.truetype(bold,13),fill=(226,232,231));rows.append({'frame':f,'elapsed_source_s':(f-1)/30,'original_render':path.name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'label':label})
p.text((20,780),'These original phases overlap. Completion/cancel gating and separate hold/release are pending engine work.',font=ImageFont.truetype(font,14),fill=(163,183,188));out.save(d/'ART100_SourcePhases_Review.png')
(d/'ART100_StillProvenance.json').write_text(json.dumps({'source':'ART84 existing high-view CPU actual renders','source_blend_sha256':hashlib.sha256((src/'ART84_TwoAvatar_Refinement.blend').read_bytes()).hexdigest(),'new_render_count':0,'source_frames':rows},indent=2))
