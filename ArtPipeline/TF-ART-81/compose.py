from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,subprocess,hashlib,sys
d=Path(sys.argv[1])
font_dir=Path(sys.argv[2]) if len(sys.argv)>2 else Path('/usr/share/fonts/truetype/dejavu')
c=json.loads((d/'checks.json').read_text())
files=sorted(d.glob('frame_*.png'));assert len(files)==c['sample_count']==22
f=lambda n,b=False: ImageFont.truetype(str(font_dir/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(16,23,30);fg=(231,240,244);mut=(176,195,202)
def draw(i,phase):
 im=Image.new('RGB',(640,500),bg);p=ImageDraw.Draw(im)
 p.text((24,16),'ART81  |  CLOUD MOTION CANDIDATE',font=f(24,True),fill=fg)
 p.text((24,49),'Original Claire rig • non-gameplay pose study',font=f(17),fill=mut)
 p.text((24,75),'CPU review only • ordinary stationary kneel and rise',font=f(15),fill=mut)
 with Image.open(files[i]) as src: im.paste(src.convert('RGB').resize((390,390),Image.Resampling.LANCZOS),(125,99))
 p.text((24,476),phase,font=f(14,True),fill=(125,220,198))
 return im
seq=[(0,'STANDING PREVIEW')]*4+[(i,f'POSE SAMPLE {i+1:02d}/22') for i in range(len(files))]+[(21,'RETURN TO STAND')]*4
for j,(i,label) in enumerate(seq):draw(i,label).save(d/f'v_{j:03d}.png')
# 2x3 contact strip of original rendered source frames
sheet=Image.new('RGB',(1050,820),bg);p=ImageDraw.Draw(sheet)
p.text((22,18),'ART81  |  CLAIRE KNEEL / RISE CANDIDATE',font=f(28,True),fill=fg)
p.text((24,59),'Cloud CPU render • source ART26 FBX • separate from ART80',font=f(17),fill=mut)
for j,(i,label) in enumerate([(0,'01 STAND'),(4,'02 LOWER'),(8,'03 KNEEL'),(11,'04 HOLD'),(15,'05 RISE'),(21,'06 RETURN')]):
 x=24+j%3*342;y=98+j//3*355
 p.text((x,y),label,font=f(17,True),fill=(125,220,198))
 with Image.open(files[i]) as src:sheet.paste(src.convert('RGB').resize((320,320)),(x,y+26))
sheet.save(d/'ART81_Cloud_Kneel_Review.png')
out=d/'ART81_Cloud_Kneel_Candidate.mp4'
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','8','-i',str(d/'v_%03d.png'),'-threads','2','-c:v','libx264','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(out)],check=True)
probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-show_format','-of','json',str(out)]))
v=probe['streams'][0];assert len(probe['streams'])==1 and v['codec_name']=='h264' and int(v['nb_frames'])==30
subprocess.run(['ffmpeg','-v','error','-i',str(out),'-f','null','-'],check=True)
c['video']={'frames':30,'fps':8,'duration':float(probe['format']['duration']),'codec':'h264','audio':False,'sha256':hashlib.sha256(out.read_bytes()).hexdigest(),'decode':'PASS'}
c['minimum_sampled_mesh_z']=min(m['mesh_min_z'] for m in c['source_samples'])
c['sampled_pelvis_height_range']=[min(m['pelvis_height'] for m in c['source_samples']),max(m['pelvis_height'] for m in c['source_samples'])]
(d/'checks.json').write_text(json.dumps(c,indent=2))
print(c['video'],c['minimum_sampled_mesh_z'],c['sampled_pelvis_height_range'])
