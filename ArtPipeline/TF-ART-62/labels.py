from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

frames=Path('TestResults/TFART62Frames')
bold=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',22)
regular=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',14)
for role,title,centers in [('rts','HIGH RTS VIEW',[415,560,702,846]),('close','CLOSER VIEW',[245,495,745,995])]:
    im=Image.new('RGBA',(1280,720),(0,0,0,0));d=ImageDraw.Draw(im)
    d.rectangle((0,0,1280,100),fill=(14,22,25,238))
    d.text((28,10),'TASK FORCE / ART62 | '+title,font=bold,fill=(230,235,231))
    d.text((28,45),'VISUAL STUDY - NOT GAMEPLAY | Matched decorative root path and ordinary walk',font=small,fill=(184,199,190))
    for x,text in zip(centers,['ETHAN / RIGID','ETHAN / PLANTED','CLAIRE / RIGID','CLAIRE / PLANTED']):
        label_font=small if role=='rts' else regular
        bb=d.textbbox((0,0),text,font=label_font);d.text((x-(bb[2]-bb[0])/2,77),text,font=label_font,fill=(142,213,189) if 'PLANTED' in text else (215,217,211))
    im.save(frames/f'label_{role}.png')
