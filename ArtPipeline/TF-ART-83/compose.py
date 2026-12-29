from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,subprocess,hashlib,sys
d=Path(sys.argv[1]);fontdir=Path(sys.argv[2]) if len(sys.argv)>2 else Path('/usr/share/fonts/truetype/dejavu')
font=lambda n,b=False:ImageFont.truetype(str(fontdir/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
c=json.loads((d/'checks.json').read_text());frames=sorted(d.glob('frame_*.png'));assert len(frames)==len(c['render_frames'])==36
bg=(16,23,30);fg=(235,241,245);mut=(170,187,197)
def canvas(i,label):
 im=Image.new('RGB',(640,530),bg);p=ImageDraw.Draw(im)
 p.text((20,15),'ART83 | TWO-AVATAR MOTION CANDIDATE',font=font(22,True),fill=fg)
 p.text((22,47),'Cloud CPU • original ART26 rigs • visual study only',font=font(16),fill=mut)
 with Image.open(frames[i]) as src:im.paste(src.convert('RGB').resize((430,430),Image.Resampling.LANCZOS),(105,75))
 p.text((22,508),label,font=font(15,True),fill=(123,215,193))
 return im
def label(f):
 return 'APPROACH' if f<=25 else 'SETTLE / KNEEL' if f<=59 else 'ALLY RISES' if f<=109 else 'RETURN / BRIEF CONFIRMATION'
timeline=[(0,'CANDIDATE PREVIEW')]*4+[(i,label(f)) for i,f in enumerate(c['render_frames'])]+[(35,'END OF VISUAL STUDY')]*4
for j,(i,cap) in enumerate(timeline):canvas(i,cap).save(d/f'v_{j:03d}.png')
screen=Image.new('RGB',(1038,850),bg);p=ImageDraw.Draw(screen)
p.text((18,17),'ART83 | TWO-AVATAR MOTION — HIGH RTS',font=font(27,True),fill=fg)
p.text((20,56),'Separate from ART80 • non-gameplay candidate • original character rigs',font=font(16),fill=mut)
for j,(i,cap) in enumerate([(0,'01 APPROACH'),(6,'02 SETTLE'),(14,'03 KNEEL'),(20,'04 WEIGHT SHIFT'),(27,'05 RISE'),(31,'06 CONFIRMATION')]):
 x=18+j%3*342;y=96+j//3*369;p.text((x,y),cap,font=font(17,True),fill=(123,215,193))
 with Image.open(frames[i]) as src:screen.paste(src.convert('RGB'),(x,y+29))
screen.save(d/'ART83_High_RTS_Review.png')
near=Image.new('RGB',(1038,850),bg);p=ImageDraw.Draw(near)
p.text((18,17),'ART83 | NEAR CAMERA CONTACT REVIEW',font=font(27,True),fill=fg)
p.text((20,56),'Pose samples only; not a claim of flawless physical contact',font=font(16),fill=mut)
for j,(f,cap) in enumerate([(25,'SETTLE'),(59,'KNEEL'),(81,'WEIGHT SHIFT'),(109,'RISE'),(125,'CONFIRMATION')]):
 x=18+j%3*342;y=96+j//3*369;p.text((x,y),cap,font=font(17,True),fill=(123,215,193))
 with Image.open(d/f'Near_{f:03d}.png') as src:near.paste(src.convert('RGB'),(x,y+29))
near.save(d/'ART83_Near_Review.png')
out=d/'ART83_TwoAvatar_Candidate.mp4'
subprocess.run(['ffmpeg','-v','error','-y','-framerate','8','-i',str(d/'v_%03d.png'),'-threads','2','-c:v','libx264','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(out)],check=True)
probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-show_format','-of','json',str(out)]));v=probe['streams'][0]
assert len(probe['streams'])==1 and v['codec_name']=='h264' and int(v['nb_frames'])==44
subprocess.run(['ffmpeg','-v','error','-i',str(out),'-f','null','-'],check=True)
c['video']={'frames':44,'fps':8,'duration':float(probe['format']['duration']),'codec':'h264','audio':False,'sha256':hashlib.sha256(out.read_bytes()).hexdigest(),'decode':'PASS'}
c['floor_min_z']=[min(x['claire_mesh_min_z'] for x in c['source_samples']),min(x['ethan_mesh_min_z'] for x in c['source_samples'])]
c['rest_pouch_bottom_min_z']=min(x['pouch_bottom_z'] for x in c['source_samples'] if x['pouch_rest_weight']>.999)
c['carry_handle_gap_max_m']=max(x['pouch_hand_handle_gap_m'] for x in c['source_samples'] if x['pouch_rest_weight']<.001)
c['first_gold_frame']=min(x['frame'] for x in c['source_samples'] if x['gold_scale']>.01)
(d/'checks.json').write_text(json.dumps(c,indent=2));print(c['video'],c['floor_min_z'],c['rest_pouch_bottom_min_z'],c['carry_handle_gap_max_m'])
