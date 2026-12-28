from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
d=Path('Docs/Art/TFART53');font=ImageFont.truetype('C:/Windows/Fonts/malgun.ttf',25)
for name,kinds in [('Prop',['Van','Props']),('RTS',['RTS'])]:
 h=70+len(kinds)*553
 sheet=Image.new('RGB',(1920,h),(26,31,34));dr=ImageDraw.Draw(sheet)
 dr.text((10,8),'TASK FORCE | Original civilian scenery improvements — actual Unity',font=font,fill='white')
 for j,kind in enumerate(kinds):
  for i,phase in enumerate(['Before','After']):
   x=10+i*955;y=70+j*553
   dr.text((x,y-27),f'{kind.upper()} / {phase}',font=font,fill='white')
   im=Image.open(d/f'{kind}_{phase}.png').convert('RGB').resize((940,529),Image.Resampling.LANCZOS);sheet.paste(im,(x,y))
 sheet.save(d/f'{name}_Comparison.jpg',quality=94)
