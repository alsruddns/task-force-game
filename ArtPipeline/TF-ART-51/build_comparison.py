from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
d=Path('Docs/Art/TFART51');font=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf',24);small=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf',17)
sheet=Image.new('RGB',(1260,830),(28,33,35));p=ImageDraw.Draw(sheet);p.text((18,13),'ETHAN / original cloth sculpt A–B',font=font,fill='white')
for j,mode in enumerate(['Idle','Walk']):
 for i,phase in enumerate(['Before','After']):
  x=20+(j*2+i)*310;y=88
  p.text((x,y-32),f'{mode.upper()} · {phase}',font=font,fill='white')
  src=Image.open(d/f'{mode}_{phase}.png').convert('RGB').crop((790,220,1120,930))
  sheet.paste(src.resize((287,616),Image.Resampling.LANCZOS),(x,y))
p.text((20,718),'Actual matched Unity camera/light, same approved body/rig and mocap pose. Crop for garment detail.',font=small,fill='white')
p.text((20,755),'Original sculpted sleeve and trouser folds, stitched textile panel + side flap; not final character art.',font=small,fill='white')
sheet.save(d/'Cloth_Comparison.jpg',quality=95)
