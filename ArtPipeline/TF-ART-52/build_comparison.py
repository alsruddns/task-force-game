from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
d=Path('Docs/Art/TFART52');font=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf',25);small=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf',18)
for kind in ['Clinic','RTS']:
 sheet=Image.new('RGB',(1920,1170),(26,31,34));dr=ImageDraw.Draw(sheet)
 dr.text((10,7),'NORTH CLINIC | Original architectural surface study — actual Unity',font=font,fill='white')
 for j,mode in enumerate(['Day','Night']):
  for i,phase in enumerate(['Before','After']):
   x=10+i*955;y=70+j*552
   dr.text((x,y-27),f'{mode.upper()} / {phase}',font=font,fill='white')
   img=Image.open(d/f'{kind}_{mode}_{phase}.png').convert('RGB').resize((940,529),Image.Resampling.LANCZOS)
   sheet.paste(img,(x,y))
 sheet.save(d/f'{kind}_Comparison.jpg',quality=94)
