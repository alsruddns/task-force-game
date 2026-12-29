"""Compose the original Blender frames, encode silent H.264 and verify decoded motion."""
from pathlib import Path
import argparse, json, subprocess, hashlib
from PIL import Image, ImageFont, ImageDraw
import cv2
import numpy as np
p=argparse.ArgumentParser();p.add_argument('--frames',required=True,type=Path);p.add_argument('--ffmpeg',required=True);p.add_argument('--ffprobe',required=True);args=p.parse_args()
root=Path(__file__).resolve().parents[2];d=root/'Docs/Art/TFART79'
bg=(17,24,32);white=(239,244,248);muted=(169,186,198)
bold=lambda n: ImageFont.truetype('arialbd.ttf',n)
regular=lambda n: ImageFont.truetype('arial.ttf',n)
keys=[('Recovery','RECOVERY',(134,235,187),'Mint cross + rising motes'),('Revive','REVIVE',(248,219,142),'Gold halo + rising ribbons')]
def canvas(i,phase):
 im=Image.new('RGB',(720,488),bg);dr=ImageDraw.Draw(im)
 dr.text((18,13),'TASK FORCE  |  ART79  SKILL VFX',font=bold(25),fill=white)
 dr.text((20,47),'BLENDER VISUAL STUDY  •  NOT GAMEPLAY',font=regular(16),fill=muted)
 for j,(k,label,col,desc) in enumerate(keys):
  x=22+350*j;dr.text((x,83),label,font=bold(20),fill=col);dr.text((x,110),desc,font=regular(13),fill=muted)
  with Image.open(args.frames/f'{k}_{i:02}.png') as src:
   assert src.size==(320,320)
   im.paste(src.convert('RGB'),(x,135))
  dr.rectangle((x-1,134,x+320,455),outline=(69,90,104))
 dr.text((22,465),phase,font=regular(13),fill=muted)
 return im
hold=[(7,'PEAK PREVIEW  •  HIGH RTS VIEW')]*6
motion=[(i,f'ANIMATED SOURCE  •  {i/12:.2f}s  •  12 fps review') for i in range(15)]
timeline=hold+motion+motion
frame_dir=args.frames/'composite';frame_dir.mkdir(exist_ok=True)
for n,(i,label) in enumerate(timeline):canvas(i,label).save(frame_dir/f'f{n:03}.png')
canvas(7,'PEAK PREVIEW  •  HIGH RTS VIEW').save(d/'ART79_Skill_Motion_Still.png')
clip=d/'ART79_Skill_Motion.mp4'
flags=getattr(subprocess,'CREATE_NO_WINDOW',0)|getattr(subprocess,'BELOW_NORMAL_PRIORITY_CLASS',0)
def run(cmd):return subprocess.run(cmd,check=True,capture_output=True,creationflags=flags)
run([args.ffmpeg,'-hide_banner','-loglevel','error','-y','-threads','2','-framerate','12','-i',str(frame_dir/'f%03d.png'),'-frames:v',str(len(timeline)),'-an','-c:v','libx264','-threads','2','-preset','fast','-crf','19','-pix_fmt','yuv420p','-movflags','+faststart',str(clip)])
probe=json.loads(run([args.ffprobe,'-v','error','-show_streams','-show_format','-of','json',str(clip)]).stdout)
stream=probe['streams'][0];assert len(probe['streams'])==1 and stream['codec_type']=='video' and stream['codec_name']=='h264'
assert int(stream['nb_frames'])==len(timeline) and stream['width']==720 and stream['height']==488
assert abs(float(probe['format']['duration'])-len(timeline)/12)<.01
cv2.setNumThreads(1);cap=cv2.VideoCapture(str(clip));decoded=[]
while True:
 ok,frame=cap.read()
 if not ok:break
 decoded.append(frame)
cap.release();assert len(decoded)==len(timeline)
motion_mae={}
for i,(k,*_) in enumerate(keys):
 x=22+350*i;crop=lambda n:decoded[n][135:455,x:x+320].astype(np.float32)
 delta=[float(np.mean(np.abs(crop(j+1)-crop(j)))) for j in range(6,20)]
 motion_mae[k]=[round(z,3) for z in delta];assert sum(z>.2 for z in delta)>=8
# Verify visibility from encoded frames: decode montage of early/mid/late exactly.
mont=Image.new('RGB',(720,488*3),bg)
for j,n in enumerate([8,13,19]):mont.paste(Image.fromarray(cv2.cvtColor(decoded[n],cv2.COLOR_BGR2RGB)),(0,j*488))
mont.save(args.frames/'decoded_review.png')
check={'frames':len(decoded),'fps':12,'duration_s':float(probe['format']['duration']),'dimensions':[720,488],'video_codec':'h264','audio_streams':0,'encoded_motion_mae_per_effect':motion_mae,'sha256':hashlib.sha256(clip.read_bytes()).hexdigest(),'status':'PASS'}
(d/'video_checks.json').write_text(json.dumps(check,indent=2))
print(json.dumps(check))