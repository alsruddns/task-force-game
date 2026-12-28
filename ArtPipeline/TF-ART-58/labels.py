from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

frames = Path('TestResults/TFART58Frames')
regular = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 18)
small = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 15)
bold = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
for name, title in [('side', 'SIDE VIEW'), ('rts', 'HIGH RTS VIEW')]:
    image = Image.new('RGBA', (1280, 720), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 1280, 103), fill=(14, 22, 25, 235))
    draw.text((36, 16), 'TASK FORCE  /  ART58  |  ' + title, font=bold, fill=(230, 234, 229, 255))
    draw.text((36, 49), 'Stationary original seated / low pose and rise | Visual study only, not gameplay', font=small, fill=(185, 198, 191, 255))
    for x, label in zip([245, 495, 745, 995], ['ETHAN - IDLE', 'ETHAN - NEW POSE', 'CLAIRE - IDLE', 'CLAIRE - NEW POSE']):
        box = draw.textbbox((0, 0), label, font=regular)
        draw.text((x - (box[2] - box[0]) / 2, 79), label, font=regular, fill=(130, 210, 183, 255) if 'NEW' in label else (205, 210, 208, 255))
    image.save(frames / f'label_{name}.png')
