from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys,json,subprocess,hashlib
before,d=map(Path,sys.argv[1:3]);fontdir=Path(sys.argv[3]) if len(sys.argv)>3 else Path('/usr/share/fonts/truetype/dejavu')
font=lambda n,b=False:ImageFont.truetype(str(fontdir/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(16,23,30);fg=(235,241,245);mut=(170,187,197);accent=(124,217,194)
c=json.loads((d/'checks.json').read_text());a,b=c['before'],c['after']
def rec(arr,f):return next(x for x in arr if x['frame']==f)
def proxy(arr):
 vals=[x['ethan_pelvis_z'] for x in arr if 55<=x['frame']<=113]
 v=[15*(y-x) for x,y in zip(vals,vals[1:])]
 return {'max_vertical_speed_m_s':max(v),'max_abs_finite_difference_accel_m_s2':max(abs((y-x)*15) for x,y in zip(v,v[1:]))}
c['summary']={'before_rise_proxy':proxy(a),'after_rise_proxy':proxy(b),'seat_region_z_f25_before_after':[rec(a,25)['seat_region_min_z'],rec(b,25)['seat_region_min_z']],'prop_gap_f59_before_after':[rec(a,59)['palm_handle_gap_m'],rec(b,59)['palm_handle_gap_m']],'prop_gap_f99_before_after':[rec(a,99)['palm_handle_gap_m'],rec(b,99)['palm_handle_gap_m']],'new_floor_min':[min(x['claire_mesh_min_z'] for x in b),min(x['ethan_mesh_min_z'] for x in b)],'new_bag_bottom_min':min(x['bag_bottom_z'] for x in b)}
sheet=Image.new('RGB',(704,1210),bg);p=ImageDraw.Draw(sheet)
p.text((20,15),'ART84  |  MATCHED CONTACT REVIEW',font=font(25,True),fill=fg)
p.text((20,50),'Cloud CPU • visual candidate, not gameplay',font=font(15),fill=mut)
p.text((20,77),'ART83 BEFORE',font=font(17,True),fill=mut);p.text((364,77),'ART84 REFINED',font=font(17,True),fill=accent)
for i,(f,title) in enumerate([(25,'SEATED CONTACT'),(59,'POUCH PLACEMENT'),(81,'MID-RISE')]):
 y=108+i*367;p.text((20,y),title,font=font(15,True),fill=fg)
 for x,folder in [(20,before),(364,d)]:
  with Image.open(folder/f'Near_{f:03d}.png') as src:sheet.paste(src.convert('RGB'),(x,y+24))
sheet.save(d/'ART84_Matched_Contact_Review.png')
files=sorted(d.glob('frame_*.png'));assert len(files)==29
timeline=[0]*3+list(range(29))+[28]*3
for j,i in enumerate(timeline):
 im=Image.new('RGB',(640,530),bg);p=ImageDraw.Draw(im)
 p.text((20,16),'ART84 | CONTACT & RISE REFINEMENT',font=font(23,True),fill=fg)
 p.text((20,49),'Original game rigs • cloud visual candidate',font=font(16),fill=mut)
 with Image.open(files[i]) as src:im.paste(src.convert('RGB').resize((430,430),Image.Resampling.LANCZOS),(105,75))
 p.text((20,508),'6 fps review • not gameplay • no clinical procedure',font=font(14),fill=accent)
 im.save(d/f'v_{j:03d}.png')
out=d/'ART84_TwoAvatar_Refinement.mp4'
subprocess.run(['ffmpeg','-v','error','-y','-framerate','6','-i',str(d/'v_%03d.png'),'-threads','2','-c:v','libx264','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(out)],check=True)
probe=json.loads(subprocess.check_output(['ffprobe','-v','error','-show_streams','-show_format','-of','json',str(out)]));v=probe['streams'][0]
assert len(probe['streams'])==1 and v['codec_name']=='h264' and int(v['nb_frames'])==35
subprocess.run(['ffmpeg','-v','error','-i',str(out),'-f','null','-'],check=True)
c['video']={'frames':35,'fps':6,'duration':float(probe['format']['duration']),'codec':'h264','audio':False,'sha256':hashlib.sha256(out.read_bytes()).hexdigest(),'decode':'PASS'}
(d/'checks.json').write_text(json.dumps(c,indent=2));print(c['summary'],c['video'])
