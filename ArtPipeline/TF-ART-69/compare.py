"""Proof layouts from actual Unity renders. No invented scene imagery or geography changes."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2];d=root/'Docs/Art/TFART69'
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',27);title=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',34);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',19);badge=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',22)
def read(name):
    im=Image.open(d/f'{name}.png').convert('RGB');assert im.size==(1920,1080);return im
bg=(18,25,31);white=(239,243,240); muted=(181,194,195); teal=(111,204,181)
# Crop only the unused side margins; map pixels themselves retained at near-native scale.
map_box=(447,27,1473,1053)
hero=Image.new('RGB',(1920,1080),bg);dr=ImageDraw.Draw(hero);dr.text((20,7),'ART69  /  CIVILIAN REGION VISUAL STUDY',font=title,fill=white);dr.text((1055,12),'1:10 schematic • NOT GAMEPLAY • layout approval pending',font=small,fill=muted)
mp=read('Overview_Revised').crop(map_box).resize((1000,1000),Image.Resampling.LANCZOS);hero.paste(mp,(20,57))
# Numbered labels are explanatory overlays only, no raster alterations to the source render or actual map design.
for i,(px,py) in enumerate([(1250,489),(993,821),(1400,831)],1):
    x=20+(px-map_box[0])*1000/(map_box[2]-map_box[0]);y=57+(py-map_box[1])*1000/(map_box[3]-map_box[1]);dr.ellipse((x-15,y-15,x+15,y+15),fill=bg,outline=teal,width=2);dr.text((x-6,y-14),str(i),font=badge,fill=white)
for i,(region,label,note) in enumerate([('City','1 / CIVILIAN CITY','Three low-rise samples • original clinic retained'),('Industry','2 / CIVILIAN INDUSTRY','Two warehouse samples within prior proxy bounds'),('Harbor','3 / CIVILIAN HARBOR','Original near art • reduced overview sample')]):
    y=63+i*318;dr.text((1043,y),label,font=font,fill=white);dr.text((1043,y+34),note,font=small,fill=muted);# retain aspect using centered crop instead of distortion
    r=read(region+'_Revised');r=r.crop((180,0,1740,1080));r.thumbnail((806,260),Image.Resampling.LANCZOS);hero.paste(r,(1043+(806-r.width)//2,y+61))
dr.text((1043,1020),'All 7 anchors and geography unchanged; woodland retained.',font=small,fill=teal);hero.save(d/'Overview_Summary.jpg',quality=94,subsampling=0)
# Matched samples: original/revised at identical camera.
for region in ['City','Industry','Overview','Harbor']:
    if region=='Overview':
        canvas=Image.new('RGB',(1920,1080),bg);dr=ImageDraw.Draw(canvas);dr.text((12,12),'ART69 / MATCHED OVERVIEW • ORIGINAL',font=font,fill=white);dr.text((972,12),'REVISED CIVILIAN VISUAL SAMPLES',font=font,fill=white);dr.text((12,48),'Original 1:10 geography, same camera • NOT GAMEPLAY',font=small,fill=muted);dr.text((972,48),'7 anchors, river and road mesh unchanged',font=small,fill=muted)
        for i,name in enumerate(['Original','Revised']):canvas.paste(read(region+'_'+name).crop(map_box).resize((930,930),Image.Resampling.LANCZOS),(15+960*i,92))
    else:
        canvas=Image.new('RGB',(1920,608),bg);dr=ImageDraw.Draw(canvas)
        for i,name in enumerate(['Original','Revised']):
            x=i*960;canvas.paste(read(region+'_'+name).resize((960,540),Image.Resampling.LANCZOS),(x,68));dr.text((x+12,5),f'ART69 / {region.upper()} / {name.upper()}',font=font,fill=white);dr.text((x+12,36),'Original near artwork retained' if region=='Harbor' else 'Same camera • representative exterior only',font=small,fill=muted)
    canvas.save(d/f'{region}_Comparison.jpg',quality=93,subsampling=0)
