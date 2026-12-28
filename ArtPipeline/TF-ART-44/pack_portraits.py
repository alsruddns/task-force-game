"""Pack nine actual Unity portrait renders into a 512x512 atlas, 144px interiors + 8px edge extrusion."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
IDs=["Ethan","Claire","Noah","Alex","Marcus","Owen","Victor","Logan","Raven"]
atlas=Image.new("RGBA",(512,512),(0,0,0,0))
for i,name in enumerate(IDs):
    im=Image.open(ROOT/"Docs/Art/TFART44"/(name+".png")).convert("RGBA").resize((144,144),Image.Resampling.LANCZOS)
    cell=Image.new("RGBA",(160,160));cell.paste(im,(8,8))
    cell.paste(im.crop((0,0,144,1)).resize((144,8)),(8,0));cell.paste(im.crop((0,143,144,144)).resize((144,8)),(8,152))
    cell.paste(cell.crop((8,0,9,160)).resize((8,160)),(0,0));cell.paste(cell.crop((151,0,152,160)).resize((8,160)),(152,0))
    atlas.paste(cell,((i%3)*160,(i//3)*160))
atlas.save(ROOT/"Game/Assets/TaskForce/Art/TFART44/PortraitAtlas.png")
