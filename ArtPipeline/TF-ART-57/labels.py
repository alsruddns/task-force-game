from PIL import Image, ImageFont, ImageDraw
from pathlib import Path
d=Path('TestResults/TFART57Frames')
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',18)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',15)
bold=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',22)
for name,title in [('side','SIDE VIEW'),('rts','HIGH RTS VIEW')]:
    im=Image.new('RGBA',(1280,720),(0,0,0,0));draw=ImageDraw.Draw(im)
    draw.rectangle((0,0,1280,103),fill=(14,22,25,235))
    draw.text((36,16),'TASK FORCE  /  ART57  •  '+title,font=bold,fill=(230,234,229,255))
    draw.text((36,49),'Same illustrative root path  |  Original generic jump pose comparison · NOT GAMEPLAY',font=small,fill=(185,198,191,255))
    for x,label in zip([245,495,745,995],['ETHAN · IDLE POSE','ETHAN · NEW POSE','CLAIRE · IDLE POSE','CLAIRE · NEW POSE']):
        box=draw.textbbox((0,0),label,font=font);draw.text((x-(box[2]-box[0])/2,79),label,font=font,fill=(130,210,183,255) if 'NEW' in label else (205,210,208,255))
    im.save(d/f'label_{name}.png')
