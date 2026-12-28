"""Original Task Force UI symbols. Pixel grid 64px, 4x AA, shared white alpha atlas."""
from PIL import Image, ImageDraw
from pathlib import Path
import math
ROOT=Path(__file__).resolve().parents[2]
S=4
atlas=Image.new("RGBA",(256*S,256*S))
W=(240,245,248,255)
def icon(name,draw):
    im=Image.new("RGBA",(64*S,64*S)); d=ImageDraw.Draw(im)
    def coords(ps): return [(round(x*S),round(y*S)) for x,y in ps]
    def line(ps,w=4):
        p=coords(ps);d.line(p,fill=W,width=round(w*S),joint="curve")
        for x,y in (p[0],p[-1]):
            r=w*S/2;d.ellipse((x-r,y-r,x+r,y+r),fill=W)
    def polygon(ps):d.polygon(coords(ps),fill=W)
    def circle(x,y,r,w=4):d.ellipse(((x-r)*S,(y-r)*S,(x+r)*S,(y+r)*S),outline=W,width=round(w*S))
    def rect(x,y,x2,y2,w=4,r=0):
        d.rounded_rectangle((x*S,y*S,x2*S,y2*S),radius=r*S,outline=W,width=round(w*S))
    def fillrect(x,y,x2,y2,r=0): d.rounded_rectangle((x*S,y*S,x2*S,y2*S),radius=r*S,fill=W)
    draw(line,polygon,circle,rect,fillrect,d)
    i=len(names);names.append(name); atlas.alpha_composite(im,((i%4)*64*S,(i//4)*64*S))
names=[]
icon("health",lambda l,p,c,r,f,d:(p([(9,24),(13,17),(22,14),(32,23),(42,14),(51,17),(55,24),(53,34),(32,52),(11,34)])))
icon("energy",lambda l,p,c,r,f,d:p([(34,6),(14,34),(29,34),(27,58),(50,26),(34,26)]))
icon("stamina",lambda l,p,c,r,f,d:(l([(12,48),(20,20),(32,20),(33,35),(53,42),(54,50),(12,50)],4),l([(25,31),(35,33)],3),l([(23,37),(36,39)],3)))
icon("clock",lambda l,p,c,r,f,d:(c(32,32,23),l([(32,15),(32,32),(44,38)])))
icon("sun",lambda l,p,c,r,f,d:(c(32,32,13),[l([(32+math.cos(a)*21,32+math.sin(a)*21),(32+math.cos(a)*27,32+math.sin(a)*27)],3.5) for a in [i*math.pi/4 for i in range(8)]]))
icon("fog",lambda l,p,c,r,f,d:(l([(10,19),(42,19)]),l([(22,31),(54,31)]),l([(10,43),(43,43)])))
def snow(l,p,c,r,f,d):
    for a in [i*math.pi/3 for i in range(6)]:
        ux,uy=math.cos(a),math.sin(a);vx,vy=-uy,ux
        def pt(t,b=0):return (32+ux*t+vx*b,32+uy*t+vy*b)
        l([pt(0),pt(25)],3.5)
        l([pt(22,7),pt(14),pt(22,-7)],3.4)
icon("snow",snow)
icon("rain",lambda l,p,c,r,f,d:(l([(11,33),(9,26),(14,19),(23,18),(30,11),(40,12),(46,20),(53,21),(56,28),(51,34),(11,34)]),l([(19,42),(15,50)],3.5),l([(33,42),(29,54)],3.5),l([(47,42),(43,50)],3.5)))
icon("inventory",lambda l,p,c,r,f,d:[r(x,y,x+17,y+17,3,2) for x in (11,36) for y in (11,36)])
icon("campfire",lambda l,p,c,r,f,d:(p([(32,8),(39,21),(37,29),(45,23),(51,38),(47,45),(32,49),(18,45),(13,37),(22,23),(25,32)]),l([(15,55),(49,49)],3),l([(15,49),(49,55)],3)))
icon("recovery",lambda l,p,c,r,f,d:(r(20,20,44,54,4,6),r(23,10,41,19,3,2),l([(25,39),(30,44),(39,33)],4)))
def settings(l,p,c,r,f,d):
    pts=[]
    for i in range(8):
        a=i*math.pi/4
        for delta,rad in [(-.39,19),(-.20,19),(-.16,26),(.16,26),(.20,19),(.39,19)]:
            pts.append((32+math.cos(a+delta)*rad,32+math.sin(a+delta)*rad))
    l(pts+[pts[0]],4);c(32,32,8,4)
icon("settings",settings)
icon("save",lambda l,p,c,r,f,d:(l([(11,10),(44,10),(54,20),(54,54),(11,54),(11,10)]),r(20,10,39,26,3,1),r(20,35,45,54,3,2)))
icon("map",lambda l,p,c,r,f,d:(l([(9,17),(24,11),(40,17),(55,11),(55,48),(40,54),(24,48),(9,54),(9,17)]),l([(24,11),(24,48)],3),l([(40,17),(40,54)],3)))
icon("journal",lambda l,p,c,r,f,d:(r(19,9,53,55,4,4),l([(12,9),(12,55)],3),l([(28,21),(44,21)],3),l([(28,32),(44,32)],3),l([(28,43),(39,43)],3)))
icon("sound",lambda l,p,c,r,f,d:(p([(9,26),(20,26),(32,15),(32,49),(20,38),(9,38)]),l([(40,23),(45,28),(46,33),(44,39),(40,42)],3),l([(47,15),(53,21),(56,29),(56,36),(53,44),(47,49)],3)))
assert len(names)==16
atlas.resize((256,256),Image.Resampling.LANCZOS).save(ROOT/"Game/Assets/TaskForce/Art/TFART43/IconAtlas.png")
print(names)
