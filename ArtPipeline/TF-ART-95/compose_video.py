from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys,json,subprocess
d=Path(sys.argv[1]);c=json.loads((d/'checks.json').read_text());font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(16,23,30);fg=(236,243,247);mut=(176,192,203);frames=d/'video_frames';frames.mkdir(exist_ok=True)
for i in range(12):
 im=Image.new('RGB',(720,426),bg);p=ImageDraw.Draw(im);p.text((20,13),'TASK FORCE | ART95 NEUTRAL CROW MOTION',font=f(22,True),fill=fg)
 p.text((20,44),'STATIC ART CLONE • VISUAL LOOP ONLY • NO GAMEPLAY',font=f(14),fill=mut)
 for j,mode in enumerate(('RTS','Near')):
  x=26+j*350;im.paste(Image.open(d/f'{mode}_{i:02d}.png').convert('RGB'),(x,82));p.text((x,64),'HIGH RTS' if j==0 else 'CLOSE QUARTER',font=f(14,True),fill=mut)
 p.text((21,405),'1-second authored loop • two views • repeated actual samples',font=f(13),fill=mut)
 im.save(frames/f'frame_{i:02d}.png')
# Repeat the same twelve actually rendered samples for three 1-second cycles.
subprocess.run(['ffmpeg','-v','error','-y','-stream_loop','2','-framerate','12','-i',str(frames/'frame_%02d.png'),'-c:v','libx264','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(d/'ART95_Crow_NeutralMotion.mp4')],check=True)
probe=subprocess.check_output(['ffprobe','-v','error','-show_entries','format=duration:stream=codec_type,codec_name,width,height,r_frame_rate,nb_frames','-of','json',str(d/'ART95_Crow_NeutralMotion.mp4')],text=True);meta=json.loads(probe);streams=meta['streams'];assert len(streams)==1 and streams[0]['codec_type']=='video' and int(streams[0]['nb_frames'])==36 and abs(float(meta['format']['duration'])-3)<.01
subprocess.run(['ffmpeg','-v','error','-i',str(d/'ART95_Crow_NeutralMotion.mp4'),'-f','null','-'],check=True)
(d/'video_checks.json').write_text(json.dumps({'status':'PASS','probe':meta,'decode':'PASS','actual_render_samples':24,'video_frames':36,'repeated_cycles':3,'audio':False},indent=2))
im=Image.new('RGB',(1344,820),bg);p=ImageDraw.Draw(im);p.text((23,13),'TASK FORCE | ART95 NEUTRAL WING MOTION STUDY',font=f(31,True),fill=fg);p.text((25,58),'Actual 4 sampled phases • 5 articulated visual bones • no flight simulation or gameplay',font=f(18),fill=mut)
for i,(frame,label) in enumerate([(0,'NEUTRAL'),(3,'RAISED'),(6,'PASSING'),(9,'LOWERED')]):
 x=18+i*331;p.text((x,100),label,font=f(20,True),fill=fg)
 for j,mode in enumerate(('RTS','Near')):
  y=136+j*340;im.paste(Image.open(d/f'{mode}_{frame:02d}.png').convert('RGB'),(x,y))
p.text((20,801),'High view (top), close view (bottom) • source start/end identical • candidate only',font=f(15),fill=mut);im.save(d/'ART95_Crow_Motion_Review.png')
print('ART95 VIDEO PASS',meta)
